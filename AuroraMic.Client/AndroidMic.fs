namespace AuroraMic.Client

open System
open System.Diagnostics
open System.Net
open System.Net.Sockets
open System.Runtime.InteropServices
open System.Threading
open System.Threading.Tasks
open SoundFlow.Abstracts
open SoundFlow.Backends.MiniAudio
open SoundFlow.Backends.MiniAudio.Devices
open SoundFlow.Components
open SoundFlow.Structs
open SoundFlow.Enums
open AuroraMic.Shared

type ReadyMode =
    | NotReady
    | Legacy
    | Framed

module AndroidMic =

    let mutable private recorder: Recorder option = None
    let mutable private device: IDisposable option = None
    let mutable private engine: MiniAudioEngine option = None
    let mutable private udpClient: UdpClient option = None
    let mutable private receiveCts: CancellationTokenSource option = None
    let mutable private receiveTask: Task option = None
    let mutable private processor: NoiseSuppressionProcessor option = None
    let mutable private mode = NotReady
    let mutable private currentRms = 0.0f
    let mutable private currentPeak = 0.0f
    let mutable private lastAliveReceived = DateTime.MinValue
    let mutable private packetsSent = 0L
    let mutable private sendErrors = 0L
    let mutable private nextSequence = 0u
    let mutable private nextTimestamp = 0u
    let mutable private sendResidual: float32[] = [||]
    let mutable private onRecordingStarted: (unit -> unit) option = None
    let mutable onStartCallback: (unit -> unit) option = None
    let mutable onStopCallback: (unit -> unit) option = None

    let isRunning () = recorder.IsSome
    let rmsLevel () = currentRms
    let peakLevel () = currentPeak
    let readyMode () = mode
    let packetsSentCount () = packetsSent
    let sendErrorCount () = sendErrors
    let lastAlive () = lastAliveReceived

    let noiseSuppressionAvailable () =
        processor |> Option.exists (fun p -> p.Available)

    let connectionHealthy () =
        isRunning ()
        && lastAliveReceived <> DateTime.MinValue
        && (DateTime.UtcNow - lastAliveReceived).TotalSeconds < 6.0

    let resetLevelsForTest () =
        currentRms <- 0.0f
        currentPeak <- 0.0f

    let calculateLevels (samples: Span<float32>) =
        if samples.Length > 0 then
            let mutable sumSquares = 0.0
            let mutable maxVal = 0.0f
            for i in 0 .. samples.Length - 1 do
                let s = samples.[i]
                let abs = MathF.Abs s
                sumSquares <- sumSquares + float (s * s)
                if abs > maxVal then maxVal <- abs
            let rms = MathF.Sqrt(float32 (sumSquares / float samples.Length))
            currentRms <- rms
            currentPeak <- maxVal

    let buildRecvPacket () = Text.Encoding.ASCII.GetBytes Protocol.recvLegacy
    let buildRecvV2Packet () = Text.Encoding.ASCII.GetBytes Protocol.recvV2

    let validateRedyResponse (response: byte[]) =
        response.Length = 4 && Text.Encoding.ASCII.GetString response = Protocol.readyLegacy

    let validateReadyResponse (response: byte[]) =
        if response.Length <> 4 then None
        else
            match Text.Encoding.ASCII.GetString response with
            | text when text = Protocol.readyLegacy -> Some Legacy
            | text when text = Protocol.readyV2 -> Some Framed
            | _ -> None

    let private tryReceive (udp: UdpClient) (timeoutMs: int) =
        try
            udp.Client.ReceiveTimeout <- timeoutMs
            let mutable remote = IPEndPoint(IPAddress.Any, 0)
            Some(udp.Receive &remote)
        with
        | :? SocketException -> None
        | ex ->
            printfn "Server check error: %s" ex.Message
            None

    /// Negotiate v2 framing first (300-500 ms), then fall back to the v1
    /// handshake for older servers. This keeps both directions compatible.
    /// Stray ALIV packets are ignored until the deadline.
    let private waitForReady (udp: UdpClient) (timeoutMs: int) =
        let stopwatch = Stopwatch.StartNew()
        let rec loop () =
            let remaining = timeoutMs - int stopwatch.ElapsedMilliseconds
            if remaining <= 0 then NotReady
            else
                match tryReceive udp (max 50 remaining) with
                | Some response ->
                    match validateReadyResponse response with
                    | Some ready -> ready
                    | None -> loop ()
                | None -> loop ()
        loop ()

    let checkServerReady (udp: UdpClient) (serverEndpoint: IPEndPoint) : ReadyMode =
        let v2 = buildRecvV2Packet ()
        try
            udp.Send(v2, v2.Length, serverEndpoint) |> ignore
            let v2Result = waitForReady udp 500
            if v2Result <> NotReady then
                v2Result
            else
                let legacy = buildRecvPacket ()
                udp.Send(legacy, legacy.Length, serverEndpoint) |> ignore
                waitForReady udp 2000
        with ex ->
            printfn "Server check error: %s" ex.Message
            NotReady

    let setCallbacks onStart onStop =
        onStartCallback <- Some onStart
        onStopCallback <- Some onStop

    let private stopReceiveLoop () =
        receiveCts |> Option.iter (fun c -> try c.Cancel() with _ -> ())
        receiveTask |> Option.iter (fun t -> try t.Wait 200 |> ignore with _ -> ())
        receiveCts |> Option.iter (fun c -> c.Dispose())
        receiveCts <- None
        receiveTask <- None

    let stop () =
        stopReceiveLoop ()
        recorder |> Option.iter (fun r -> try r.StopRecordingAsync().Wait 1000 |> ignore with ex -> printfn "Recorder stop error: %s" ex.Message)
        device |> Option.iter (fun d -> try d.Dispose() with ex -> printfn "Capture dispose error: %s" ex.Message)
        engine |> Option.iter (fun e -> try e.Dispose() with ex -> printfn "Engine dispose error: %s" ex.Message)
        udpClient |> Option.iter (fun u -> try u.Close(); u.Dispose() with ex -> printfn "UDP close error: %s" ex.Message)
        processor |> Option.iter (fun p -> try (p :> IDisposable).Dispose() with _ -> ())
        processor <- None
        recorder <- None
        device <- None
        engine <- None
        udpClient <- None
        mode <- NotReady
        sendResidual <- [||]
        currentRms <- 0.0f
        currentPeak <- 0.0f
        lastAliveReceived <- DateTime.MinValue
        onStopCallback |> Option.iter (fun cb -> cb())

    let private startAliveLoop (udp: UdpClient) =
        let source = new CancellationTokenSource()
        let task = task {
            while not source.Token.IsCancellationRequested do
                try
                    let! result = udp.ReceiveAsync(source.Token)
                    if result.Buffer.Length = 4
                       && Text.Encoding.ASCII.GetString result.Buffer = Protocol.alive then
                        lastAliveReceived <- DateTime.UtcNow
                with
                | :? OperationCanceledException -> ()
                | :? ObjectDisposedException -> ()
                | :? SocketException -> ()
                | ex -> printfn "ALIV receive error: %s" ex.Message
        }
        receiveCts <- Some source
        receiveTask <- Some task

    let private sendLegacy (udp: UdpClient) (endpoint: IPEndPoint) (samples: float32[]) =
        let bytes = MemoryMarshal.Cast<float32, byte>(ReadOnlySpan samples).ToArray()
        if bytes.Length > 0 then
            udp.Send(bytes, bytes.Length, endpoint) |> ignore
            Interlocked.Increment(&packetsSent) |> ignore

    let private sendFramed (udp: UdpClient) (endpoint: IPEndPoint) (samples: float32[]) =
        let packets = Protocol.packetize nextSequence nextTimestamp samples
        for packet in packets do
            let datagram = Protocol.encodeAudioPacket packet
            try
                udp.Send(datagram, datagram.Length, endpoint) |> ignore
                Interlocked.Increment(&packetsSent) |> ignore
            with :? SocketException as ex ->
                Interlocked.Increment(&sendErrors) |> ignore
                printfn "UDP send error: %s" ex.Message
        nextSequence <- nextSequence + uint32 packets.Length
        nextTimestamp <- nextTimestamp + uint32 samples.Length

    let start (serverIp: string) (serverPort: int) =
        if isRunning () then stop ()

        let address =
            try IPAddress.Parse serverIp
            with _ -> raise (InvalidOperationException "Formato de IP inválido")
        let eng = new MiniAudioEngine()
        let mutable capDevice: IDisposable option = None
        let mutable udp: UdpClient option = None

        try
            let captureDevice =
                eng.CaptureDevices
                |> Seq.tryHead
                |> Option.defaultWith (fun () ->
                    raise (InvalidOperationException "No se encontró ningún micrófono"))

            let format = AudioFormat(Format = SampleFormat.F32, SampleRate = 48000, Channels = 1)
            let capture = eng.InitializeCaptureDevice(captureDevice, format)
            capDevice <- Some capture
            device <- capDevice
            engine <- Some eng

            let settings = ClientConfig.load ()
            let suppressor = new NoiseSuppressionProcessor(settings)
            processor <- Some suppressor

            let socket = new UdpClient()
            udp <- Some socket
            let serverEndpoint = IPEndPoint(address, serverPort)
            let negotiation = checkServerReady socket serverEndpoint
            if negotiation = NotReady then
                raise (InvalidOperationException "El servidor no está listo para recibir audio")

            mode <- negotiation
            nextSequence <- 0u
            nextTimestamp <- 0u
            sendResidual <- [||]
            packetsSent <- 0L
            sendErrors <- 0L
            lastAliveReceived <- DateTime.UtcNow

            let sendAudio =
                AudioProcessCallback(fun samples _ ->
                    try
                        let processed = suppressor.Process samples
                        let frames, residual = FrameAssembler.push 480 sendResidual processed
                        sendResidual <- residual

                        if frames.Length > 0 then
                            calculateLevels (Span<float32>(frames))
                            match negotiation with
                            | Framed -> sendFramed socket serverEndpoint frames
                            | Legacy -> sendLegacy socket serverEndpoint frames
                            | NotReady -> ()
                    with ex ->
                        Interlocked.Increment(&sendErrors) |> ignore
                        printfn "Audio process/send error: %s" ex.Message)

            let recorderInstance = new Recorder(capture, sendAudio)
            recorder <- Some recorderInstance
            udpClient <- udp
            startAliveLoop socket
            capture.Start()
            onRecordingStarted |> Option.iter (fun cb -> cb ())
            recorderInstance.StartRecording() |> ignore
            onStartCallback |> Option.iter (fun cb -> cb ())
        with ex ->
            try capDevice |> Option.iter (fun d -> d.Dispose()) with _ -> ()
            try eng.Dispose() with _ -> ()
            try udp |> Option.iter (fun u -> u.Close(); u.Dispose()) with _ -> ()
            processor |> Option.iter (fun p -> try (p :> IDisposable).Dispose() with _ -> ())
            recorder <- None
            processor <- None
            device <- None
            engine <- None
            udpClient <- None
            mode <- NotReady
            reraise ()
