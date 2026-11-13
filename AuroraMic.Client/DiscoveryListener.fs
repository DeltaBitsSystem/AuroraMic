namespace AuroraMic.Client

open System
open System.Net
open System.Net.Sockets
open System.Threading
open System.Threading.Tasks
open AuroraMic.Shared

module DiscoveryListener =
    let broadcastPort = Protocol.broadcastPort
    let marker = Protocol.marker

    type DiscoveredServer =
        { Ip: string
          Port: int
          LastSeen: DateTime }

    let parseDiscoveryMessage (text: string) = Protocol.parseDiscoveryMessage text

    let mutable private cts: CancellationTokenSource option = None
    let mutable private listenerTask: Task option = None
    let mutable private servers: DiscoveredServer list = []
    let private lockObj = obj()

    let getServers () = lock lockObj (fun () -> servers)

    let stop () =
        cts |> Option.iter (fun source -> try source.Cancel() with _ -> ())
        cts |> Option.iter (fun source -> source.Dispose())
        cts <- None
        listenerTask <- None
        lock lockObj (fun () -> servers <- [])

    let private pruneStaleServers () =
        lock lockObj (fun () ->
            let now = DateTime.UtcNow
            servers <- servers |> List.filter (fun s -> (now - s.LastSeen).TotalSeconds < 6.0))

    let start (onFound: DiscoveredServer -> unit) =
        stop ()
        let source = new CancellationTokenSource()
        let task = task {
            use udp = new UdpClient(broadcastPort)
            use pruneTimer = new Timer((fun _ -> pruneStaleServers ()), null, 2000, 2000)
            while not source.Token.IsCancellationRequested do
                try
                    let! result = udp.ReceiveAsync(source.Token)
                    let text = Text.Encoding.ASCII.GetString result.Buffer
                    match Protocol.parseDiscoveryMessage text with
                    | Some audioPort ->
                        let serverIp = result.RemoteEndPoint.Address.ToString()
                        let server = { Ip = serverIp; Port = audioPort; LastSeen = DateTime.UtcNow }
                        lock lockObj (fun () ->
                            let existing =
                                servers
                                |> List.tryFind (fun s -> s.Ip = serverIp && s.Port = audioPort)

                            match existing with
                            | Some _ ->
                                servers <-
                                    servers
                                    |> List.map (fun s ->
                                        if s.Ip = serverIp && s.Port = audioPort then server else s)
                            | None -> servers <- server :: servers)
                        onFound server
                    | None -> ()
                with
                | :? OperationCanceledException -> ()
                | :? SocketException -> ()
                | :? ObjectDisposedException -> ()
                | ex -> printfn "Discovery listener error: %s" ex.Message
        }
        cts <- Some source
        listenerTask <- Some task
