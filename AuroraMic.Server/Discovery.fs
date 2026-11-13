namespace AuroraMic.Server

open System
open System.Net
open System.Net.Sockets
open System.Threading
open System.Threading.Tasks
open AuroraMic.Shared

module Discovery =
    let broadcastPort = Protocol.broadcastPort
    let marker = Protocol.marker

    let formatDiscoveryMessage (audioPort: int) = Protocol.formatDiscoveryMessage audioPort

    let parseDiscoveryMessage (text: string) = Protocol.parseDiscoveryMessage text

    let mutable private cts: CancellationTokenSource option = None
    let mutable private broadcastTask: Task option = None

    let stop () =
        cts |> Option.iter (fun source -> try source.Cancel() with _ -> ())
        cts |> Option.iter (fun source -> source.Dispose())
        cts <- None
        broadcastTask <- None

    let start (audioPort: int) =
        stop ()
        let source = new CancellationTokenSource()
        let task = task {
            use udp = new UdpClient()
            udp.EnableBroadcast <- true
            let endpoint = IPEndPoint(IPAddress.Broadcast, broadcastPort)
            let message = Text.Encoding.ASCII.GetBytes(Protocol.formatDiscoveryMessage audioPort)
            while not source.Token.IsCancellationRequested do
                try
                    udp.Send(message, message.Length, endpoint) |> ignore
                    do! Task.Delay(1000, source.Token)
                with
                | :? OperationCanceledException -> ()
                | ex -> printfn "Discovery broadcast error: %s" ex.Message
        }
        cts <- Some source
        broadcastTask <- Some task
