module AuroraMic.Tests.NetworkServerTests

open System
open System.Net
open System.Net.Sockets
open System.Text
open Xunit
open AuroraMic.Server.NetworkServer

[<Collection("NetworkServer")>]
type NetworkServerTests() =

    let sendAndReceive (port: int) (payload: string) =
        use udp = new UdpClient()
        udp.Client.ReceiveTimeout <- 2000
        let endpoint = IPEndPoint(IPAddress.Loopback, port)
        let bytes = Encoding.ASCII.GetBytes payload
        udp.Send(bytes, bytes.Length, endpoint) |> ignore
        let mutable remote = IPEndPoint(IPAddress.Any, 0)
        let response = udp.Receive(&remote)
        Encoding.ASCII.GetString response

    [<Fact>]
    member _.``start_portBelow1024_returnsError`` () =
        Assert.True((start 80).IsError)

    [<Fact>]
    member _.``start_portAbove65535_returnsError`` () =
        Assert.True((start 70000).IsError)

    [<Fact>]
    member _.``stop_whenNotRunning_doesNotThrow`` () = stop ()

    [<Fact>]
    member _.``isRunning_whenNotStarted_returnsFalse`` () =
        stop ()
        Assert.False(isRunning ())

    [<Fact>]
    member _.``validateHandshake_validRecv_returnsTrue`` () =
        Assert.True(validateHandshake(Encoding.ASCII.GetBytes "RECV"))

    [<Fact>]
    member _.``validateHandshake_invalidData_returnsFalse`` () =
        Assert.False(validateHandshake(Encoding.ASCII.GetBytes "TEST"))

    [<Fact>]
    member _.``validateHandshake_wrongLength_returnsFalse`` () =
        Assert.False(validateHandshake(Encoding.ASCII.GetBytes "RECVV"))

    [<Fact>]
    member _.``handshake_legacy_returnsRedy`` () =
        try
            Assert.True((start 15210).IsOk)
            Assert.Equal("REDY", sendAndReceive 15210 "RECV")
        finally
            stop ()

    [<Fact>]
    member _.``handshake_v2_returnsRed2`` () =
        try
            Assert.True((start 15211).IsOk)
            Assert.Equal("RED2", sendAndReceive 15211 "RECV2")
        finally
            stop ()

    [<Fact>]
    member _.``audioBeforeHandshake_isRejected`` () =
        try
            Assert.True((start 15212).IsOk)
            use udp = new UdpClient()
            let endpoint = IPEndPoint(IPAddress.Loopback, 15212)
            // One v2 audio datagram from a client that never said RECV.
            let packet: AuroraMic.Shared.Protocol.AudioPacket =
                { Sequence = 0u
                  Timestamp = 0u
                  Flags = 0uy
                  Samples = Array.zeroCreate 240 }
            let datagram = AuroraMic.Shared.Protocol.encodeAudioPacket packet
            udp.Send(datagram, datagram.Length, endpoint) |> ignore
            Threading.Thread.Sleep 150
            Assert.True(stats().RejectedPackets > 0L)
        finally
            stop ()

    [<Fact>]
    member _.``start_samePort_isIdempotentAndKeepsSocket`` () =
        try
            Assert.True((start 15213).IsOk)
            let firstPort = port ()
            Assert.True((start 15213).IsOk)
            Assert.Equal(firstPort, port ())
            Assert.True(isRunning ())
        finally
            stop ()

    [<Fact>]
    member _.``newHandshake_resetsStreamStats`` () =
        try
            Assert.True((start 15214).IsOk)
            Assert.Equal("RED2", sendAndReceive 15214 "RECV2")
            // A second handshake from the same endpoint starts a new stream;
            // the jitter counters must reset so new timestamps are accepted.
            Assert.Equal("RED2", sendAndReceive 15214 "RECV2")
            Assert.Equal(0L, stats().PacketsReceived)
        finally
            stop ()

    [<Fact>]
    member _.``isRunning_afterStart_returnsTrue`` () =
        try
            start 15204 |> ignore
            Assert.True(isRunning ())
        finally
            stop ()
