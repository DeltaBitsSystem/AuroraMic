module AuroraMic.Tests.IntegrationTests

open Xunit
open AuroraMic.Server.NetworkServer

[<Collection("NetworkServer")>]
type IntegrationTests() =

    [<Fact>]
    member _.``serverStarts_listensOnPort`` () =
        try
            let result = start 15000
            Assert.True(result.IsOk)
            Assert.Equal<int>(15000, port())
        finally
            stop()

    [<Fact>]
    member _.``serverStops_releasesPort`` () =
        try
            start 15001 |> ignore
            stop()
            Assert.Equal<int>(0, port())
        finally
            stop()

    [<Fact>]
    member _.``serverStopStart_cycle_works`` () =
        try
            start 15002 |> ignore
            stop()
            let result = start 15002
            Assert.True(result.IsOk)
        finally
            stop()

    [<Fact>]
    member _.``fullHandshake_serverStartsAndResponds`` () =
        let testPort = 15205
        try
            let startResult = start testPort
            Assert.True(startResult.IsOk)
            System.Threading.Thread.Sleep(200)
            use udp = new System.Net.Sockets.UdpClient()
            let endpoint = System.Net.IPEndPoint(System.Net.IPAddress.Loopback, testPort)
            let recvBytes = System.Text.Encoding.ASCII.GetBytes("RECV")
            udp.Send(recvBytes, recvBytes.Length, endpoint) |> ignore
            udp.Client.ReceiveTimeout <- 2000
            let mutable remote = System.Net.IPEndPoint(System.Net.IPAddress.Any, 0)
            let response = udp.Receive(&remote)
            let responseText = System.Text.Encoding.ASCII.GetString(response)
            Assert.Equal("REDY", responseText)
        finally
            stop()
