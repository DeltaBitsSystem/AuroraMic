namespace AuroraMic.Server

open System.Net
open System.Net.Sockets
open System.Net.NetworkInformation

module NetworkInfo =
    let localIPv4() =
        NetworkInterface.GetAllNetworkInterfaces()
        |> Array.filter (fun n ->
            n.OperationalStatus = OperationalStatus.Up &&
            n.NetworkInterfaceType <> NetworkInterfaceType.Loopback)
        |> Array.collect (fun n -> n.GetIPProperties().UnicastAddresses |> Seq.toArray)
        |> Array.choose (fun a ->
            match a.Address.AddressFamily with
            | AddressFamily.InterNetwork -> Some (string a.Address)
            | _ -> None)
        |> Array.distinct
