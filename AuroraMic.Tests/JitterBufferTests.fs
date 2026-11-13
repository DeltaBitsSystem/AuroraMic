module AuroraMic.Tests.JitterBufferTests

open System
open Xunit
open AuroraMic.Server
open AuroraMic.Shared.Protocol

let private config targetMs reorderMs maxGapMs =
    { JitterBufferConfig.TargetMs = targetMs
      MaxGapMs = maxGapMs
      ReorderWindowMs = reorderMs
      SampleRate = 48000 }

let private frameU (ts: uint32) value count =
    { Sequence = ts / 240u
      Timestamp = ts
      Flags = 0uy
      Samples = Array.create count value }

let private frame ts value count = frameU (uint32 ts) value count

[<Fact>]
let ``inOrder_emitsAllSamples`` () =
    let buffer = JitterBuffer(config 10 0 100)
    let now = DateTime.UtcNow
    Assert.Empty(buffer.Push(frame 0 1.0f 240, now))
    let output = buffer.Push(frame 240 2.0f 240, now)
    Assert.Equal(480, output.Length)
    Assert.Equal(1.0f, output.[0])
    Assert.Equal(2.0f, output.[479])
    let more = buffer.Push(frame 480 3.0f 240, now)
    Assert.Equal(240, more.Length)
    Assert.Equal(3.0f, more.[0])

[<Fact>]
let ``outOfOrder_reordersByTimestamp`` () =
    let buffer = JitterBuffer(config 10 50 100)
    let now = DateTime.UtcNow
    buffer.Push(frame 0 1.0f 240, now) |> ignore
    buffer.Push(frame 480 3.0f 240, now) |> ignore
    let output = buffer.Push(frame 240 2.0f 240, now)
    Assert.Equal(480, output.Length)
    Assert.Equal(2.0f, output.[0])
    Assert.Equal(3.0f, output.[240])
    Assert.Equal(1L, buffer.Stats.PacketsReordered)

[<Fact>]
let ``duplicate_isIgnored`` () =
    let buffer = JitterBuffer(config 10 0 100)
    let now = DateTime.UtcNow
    buffer.Push(frame 0 1.0f 240, now) |> ignore
    buffer.Push(frame 240 2.0f 240, now) |> ignore
    Assert.Empty(buffer.Push(frame 240 2.0f 240, now))
    Assert.Equal(1L, buffer.Stats.PacketsDuplicate)

[<Fact>]
let ``latePacket_isDropped`` () =
    let buffer = JitterBuffer(config 10 0 100)
    let now = DateTime.UtcNow
    buffer.Push(frame 0 1.0f 240, now) |> ignore
    buffer.Push(frame 240 2.0f 240, now) |> ignore
    Assert.Empty(buffer.Push({ frame 0 9.0f 240 with Sequence = 99u }, now))
    Assert.Equal(1L, buffer.Stats.PacketsLate)

[<Fact>]
let ``gap_isConcealedWithPlc`` () =
    let buffer = JitterBuffer(config 10 0 1000)
    let now = DateTime.UtcNow
    buffer.Push(frame 0 1.0f 240, now) |> ignore
    let output = buffer.Push(frame 480 3.0f 240, now)
    Assert.Equal(720, output.Length)
    Assert.Equal(1.0f, output.[0])
    Assert.Equal(3.0f, output.[480])
    Assert.Equal(240L, buffer.Stats.PacketsLost)
    Assert.Equal(240L, buffer.Stats.ConcealedSamples)

[<Fact>]
let ``hugeGap_isSkippedNotFilled`` () =
    let buffer = JitterBuffer(config 10 0 100)
    let now = DateTime.UtcNow
    buffer.Push(frame 0 1.0f 240, now) |> ignore
    let output = buffer.Push(frame 48000 2.0f 240, now)
    Assert.Equal(480, output.Length)
    Assert.True(buffer.Stats.PacketsLost > 0L)

[<Fact>]
let ``flush_releasesGapAfterReorderWindow`` () =
    let buffer = JitterBuffer(config 10 1000 1000)
    let now = DateTime.UtcNow
    let first = buffer.Push(frame 0 1.0f 240, now)
    let second = buffer.Push(frame 480 3.0f 240, now)
    let flushed = buffer.Flush(now.AddSeconds 2.0)
    let total = Array.concat [ first; second; flushed ]
    Assert.Equal(720, total.Length)
    Assert.Equal(3.0f, total.[480])

[<Fact>]
let ``timestampWrap_keepsOrder`` () =
    let buffer = JitterBuffer(config 0 0 1000)
    let now = DateTime.UtcNow
    let origin = 0xFFFFFF00u
    let first = buffer.Push(frameU origin 1.0f 512, now)
    let wrapped = frameU (origin + 512u) 2.0f 512
    let output = buffer.Push(wrapped, now)
    Assert.Equal(512, first.Length)
    Assert.Equal(512, output.Length)
    Assert.Equal(2.0f, output.[0])
    Assert.Equal(0L, buffer.Stats.PacketsLost)
