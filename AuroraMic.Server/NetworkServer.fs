namespace AuroraMic.Server

open System
open System.Net
open System.Net.Sockets
open System.Threading
open System.Threading.Tasks
open AuroraMic.Shared

type NetworkStats =
    { PacketsReceived: int64
      PacketsLost: int64
      PacketsLate: int64
      PacketsDuplicate: int64
      PacketsReordered: int64
      RejectedPackets: int64
      ConcealedSamples: int64
      BufferedSamples: int
      LastPacketAgeMs: int
      ClientIp: string option }

module NetworkServer =

    let private debug (message: string) = printfn "%s" message

    let mutable private udpClient: UdpClient option = None
    let mutable private cts: CancellationTokenSource option = None
    let mutable private receiveTask: Task option = None
    let mutable private serverPort = 0
    let mutable private lastReceived = DateTime.Now
    let mutable private clientEndpoint: IPEndPoint option = None
    let mutable private clientConnectedAt = DateTime.MinValue
    let mutable private keepaliveTimer: Timer option = None
    let mutable private flushTimer: Timer option = None
    let mutable private rejectedPackets = 0L
    let mutable private jitter: JitterBuffer = JitterBuffer()
    let private writeLock = obj()

    let isRunning() = udpClient.IsSome
    let port() = serverPort
    let lastActivity() = lastReceived
    let lastClientIp() = clientEndpoint |> Option.map (fun ep -> ep.Address.ToString())
    let clientConnected() = clientEndpoint.IsSome

    let validateHandshake (data: byte[]) =
        data.Length = 4 && Text.Encoding.ASCII.GetString(data) = Protocol.recvLegacy

    let private classifyHandshake (data: byte[]) =
        if data.Length = 4 && Text.Encoding.ASCII.GetString data = Protocol.recvLegacy then
            Some Protocol.readyLegacy
        elif data.Length = 5 && Text.Encoding.ASCII.GetString data = Protocol.recvV2 then
            Some Protocol.readyV2
        else
            None

    let private sendBytes (udp: UdpClient) (endpoint: IPEndPoint) (payload: byte[]) =
        try
            udp.SendAsync(payload, payload.Length, endpoint) |> ignore
        with ex -> printfn "UDP send error: %s" ex.Message

    let private sendKeepalive (udp: UdpClient) =
        match clientEndpoint with
        | Some ep -> sendBytes udp ep (Protocol.controlBytes Protocol.alive)
        | None -> ()

    let private emit (samples: float32[]) =
        if samples.Length > 0 then
            lock writeLock (fun () -> AudioEngine.writeAudio (ReadOnlySpan<float32>(samples)))

    let private flushJitter () =
        try
            jitter.Flush(DateTime.UtcNow) |> emit
        with ex -> printfn "Jitter flush error: %s" ex.Message

    let stop () =
        // Close the listening socket before waiting for the receive loop.
        // ReceiveAsync does not always observe cancellation promptly; closing
        // first guarantees the UDP port is released even if the loop is stuck.
        let udp = udpClient
        udpClient <- None
        debug "NetworkServer.stop: closing socket"
        cts |> Option.iter (fun source -> try source.Cancel() with ex -> printfn "Cancel error: %s" ex.Message)
        udp |> Option.iter (fun socket ->
            try
                socket.Close()
                socket.Dispose()
            with ex -> printfn "UDP close error: %s" ex.Message)
        cts |> Option.iter (fun source -> try source.Dispose() with _ -> ())
        keepaliveTimer |> Option.iter (fun t -> try t.Dispose() with _ -> ())
        flushTimer |> Option.iter (fun t -> try t.Dispose() with _ -> ())
        // Give the loop a short grace period, but never block the UI thread on
        // a broken network stack.
        receiveTask
        |> Option.iter (fun t ->
            try
                if not (t.Wait 150) then
                    debug "NetworkServer.stop: receive task still winding down"
            with ex -> printfn "Task wait error: %s" ex.Message)
        cts <- None
        receiveTask <- None
        serverPort <- 0
        clientEndpoint <- None
        clientConnectedAt <- DateTime.MinValue
        keepaliveTimer <- None
        flushTimer <- None
        rejectedPackets <- 0L
        jitter.Reset()
        debug "NetworkServer.stop: done"

    let start (port: int) : Result<unit, string> =
        if isRunning() && serverPort = port then
            // Idempotent Start: a queued/repeated command must not tear down a
            // socket and strand a phone that already completed the handshake.
            Ok()
        else
            if isRunning() then stop()
            try
                if port < 1024 || port > 65535 then
                    Error "El puerto debe estar entre 1024 y 65535."
                else
                    let source = new CancellationTokenSource()
                    let udp = new UdpClient(port)
                    udp.Client.ReceiveBufferSize <- 256 * 1024
                    jitter <- JitterBuffer()

                    let acceptClient (remote: IPEndPoint) (response: string) =
                        // Every handshake starts a new stream: the client resets
                        // its timestamp and sequence to zero, even if the OS reuses
                        // the same UDP port. Reset the jitter buffer or the whole
                        // new stream would be treated as "late".
                        jitter.Reset()
                        clientEndpoint <- Some remote
                        clientConnectedAt <- DateTime.UtcNow
                        lastReceived <- DateTime.UtcNow
                        sendBytes udp remote (Protocol.controlBytes response)

                    let receiveLoop () = task {
                        Thread.CurrentThread.Priority <- ThreadPriority.AboveNormal
                        while not source.Token.IsCancellationRequested do
                            try
                                let! result = udp.ReceiveAsync(source.Token)
                                let data = result.Buffer
                                let remote = result.RemoteEndPoint

                                match classifyHandshake data with
                                | Some response ->
                                    acceptClient remote response
                                | None ->
                                    let isActiveClient =
                                        match clientEndpoint with
                                        | Some ep -> ep = remote
                                        | None -> false

                                    if not isActiveClient then
                                        Interlocked.Increment(&rejectedPackets) |> ignore
                                    elif data.Length = 4 && Text.Encoding.ASCII.GetString data = Protocol.alive then
                                        lastReceived <- DateTime.UtcNow
                                    else
                                        match Protocol.decodeAudioPacket data with
                                        | Some packet ->
                                            lastReceived <- DateTime.UtcNow
                                            jitter.Push(packet, DateTime.UtcNow) |> emit
                                        | None when Protocol.hasV2Magic data ->
                                            // A v2-looking datagram with a bad
                                            // version/length is not audio.
                                            Interlocked.Increment(&rejectedPackets) |> ignore
                                        | None ->
                                            match Protocol.tryDecodeLegacySamples data with
                                            | Some samples ->
                                                lastReceived <- DateTime.UtcNow
                                                AudioEngine.writeAudio (ReadOnlySpan<float32>(samples))
                                            | None ->
                                                Interlocked.Increment(&rejectedPackets) |> ignore
                            with
                            | :? OperationCanceledException -> ()
                            | :? SocketException -> ()
                            | ex -> printfn $"Receive error: {ex.Message}"
                    }

                    udpClient <- Some udp
                    cts <- Some source
                    receiveTask <- Some (receiveLoop())
                    serverPort <- port
                    lastReceived <- DateTime.UtcNow
                    keepaliveTimer <- Some (new Timer((fun _ -> sendKeepalive udp), null, 2000, 2000))
                    flushTimer <- Some (new Timer((fun _ -> flushJitter()), null, 20, 20))
                    Ok()
            with
            | :? SocketException -> Error $"El puerto {port} ya está en uso."
            | ex -> Error $"Error de red: {ex.Message}"

    let stats () : NetworkStats =
        let j = jitter.Stats
        { PacketsReceived = j.PacketsReceived
          PacketsLost = j.PacketsLost
          PacketsLate = j.PacketsLate
          PacketsDuplicate = j.PacketsDuplicate
          PacketsReordered = j.PacketsReordered
          RejectedPackets = Interlocked.Read(&rejectedPackets)
          ConcealedSamples = j.ConcealedSamples
          BufferedSamples = j.BufferedSamples
          LastPacketAgeMs =
            if j.LastPacketAt = DateTime.MinValue then -1
            else int (DateTime.UtcNow - j.LastPacketAt).TotalMilliseconds
          ClientIp = lastClientIp() }

    /// Exposed for tests and diagnostics.
    let jitterBuffer () = jitter
    let connectedAt () = clientConnectedAt
