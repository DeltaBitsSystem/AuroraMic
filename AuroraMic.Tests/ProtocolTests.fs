module AuroraMic.Tests.ProtocolTests

open Xunit
open AuroraMic.Shared

let private packet seq ts count : Protocol.AudioPacket =
    { Sequence = seq
      Timestamp = ts
      Flags = 0uy
      Samples = Array.init count (fun i -> float32 i / float32 count) }

[<Fact>]
let ``encodeDecode_roundTrip`` () =
    let original = packet 42u 12345u 240
    let decoded = Protocol.encodeAudioPacket original |> Protocol.decodeAudioPacket
    match decoded with
    | Some actual ->
        Assert.Equal(original.Sequence, actual.Sequence)
        Assert.Equal(original.Timestamp, actual.Timestamp)
        Assert.Equal<float32[]>(original.Samples, actual.Samples)
    | None -> Assert.Fail("Packet should decode")

[<Fact>]
let ``packetize_480Samples_producesTwoMtuSafePackets`` () =
    let packets = Protocol.packetize 10u 0u (Array.zeroCreate 480)
    Assert.Equal(2, packets.Length)
    Assert.Equal(10u, packets.[0].Sequence)
    Assert.Equal(11u, packets.[1].Sequence)
    Assert.Equal(0u, packets.[0].Timestamp)
    Assert.Equal(240u, packets.[1].Timestamp)
    Assert.All(packets, fun p -> Assert.True(Protocol.encodeAudioPacket(p).Length <= Protocol.maxDatagramBytes))

[<Fact>]
let ``packetize_1000Samples_neverExceedsMtu`` () =
    let packets = Protocol.packetize 0u 0u (Array.zeroCreate 1000)
    Assert.Equal(5, packets.Length)
    Assert.All(packets, fun p ->
        Assert.True(p.Samples.Length <= Protocol.maxPayloadSamples)
        Assert.True(Protocol.encodeAudioPacket(p).Length <= Protocol.maxDatagramBytes))
    Assert.Equal(1000, packets |> List.sumBy (fun p -> p.Samples.Length))

[<Fact>]
let ``packetize_empty_returnsEmpty`` () =
    Assert.Empty(Protocol.packetize 0u 0u [||])

[<Fact>]
let ``decode_rejectsWrongMagic`` () =
    let bytes = Protocol.encodeAudioPacket(packet 0u 0u 10)
    bytes.[0] <- byte 'X'
    Assert.True(Protocol.decodeAudioPacket bytes |> Option.isNone)

[<Fact>]
let ``decode_rejectsWrongVersion`` () =
    let bytes = Protocol.encodeAudioPacket(packet 0u 0u 10)
    bytes.[4] <- 99uy
    Assert.True(Protocol.decodeAudioPacket bytes |> Option.isNone)

[<Fact>]
let ``decode_rejectsTruncated`` () =
    Assert.True(Protocol.decodeAudioPacket [| 1uy; 2uy; 3uy |] |> Option.isNone)

[<Fact>]
let ``decode_rejectsPartialSample`` () =
    let bytes = Protocol.encodeAudioPacket(packet 0u 0u 10)
    let truncated = bytes.[0 .. bytes.Length - 2]
    Assert.True(Protocol.decodeAudioPacket truncated |> Option.isNone)

[<Fact>]
let ``legacyDecode_readsRawFloat32`` () =
    let bytes = System.BitConverter.GetBytes(0.25f)
    match Protocol.tryDecodeLegacySamples bytes with
    | Some samples -> Assert.Equal<float32[]>( [| 0.25f |], samples)
    | None -> Assert.Fail("Legacy audio should decode")

[<Fact>]
let ``legacyDecode_ignoresControlPackets`` () =
    Assert.True(Protocol.tryDecodeLegacySamples(Protocol.controlBytes "RECV") |> Option.isNone)
    Assert.True(Protocol.tryDecodeLegacySamples(Protocol.controlBytes "ALIV") |> Option.isNone)

[<Fact>]
let ``discoveryParse_isStrictAboutMarker`` () =
    Assert.Equal(Some 50006, Protocol.parseDiscoveryMessage "AURORAMIC:50006")
    Assert.Equal(None, Protocol.parseDiscoveryMessage "AURORAMICX:50006")
    Assert.Equal(None, Protocol.parseDiscoveryMessage "AURORAMIC:0")
    Assert.Equal(None, Protocol.parseDiscoveryMessage "AURORAMIC:70000")
    Assert.Equal(None, Protocol.parseDiscoveryMessage "")
