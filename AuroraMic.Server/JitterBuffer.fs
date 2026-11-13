namespace AuroraMic.Server

open System
open System.Collections.Generic
open AuroraMic.Shared
open AuroraMic.Shared.Protocol

type JitterBufferConfig =
    { /// How much audio to accumulate before starting playback. 30 ms is a
      /// good compromise between latency and WiFi jitter.
      TargetMs: int
      /// Maximum gap we conceal with PLC. Bigger gaps are skipped instead of
      /// filling the queue with seconds of fake audio.
      MaxGapMs: int
      /// How long to wait for a missing packet before declaring it lost.
      ReorderWindowMs: int
      SampleRate: int }

    static member Default =
        { TargetMs = 30
          MaxGapMs = 60
          ReorderWindowMs = 25
          SampleRate = Protocol.sampleRate }

type JitterBufferStats =
    { PacketsReceived: int64
      PacketsLost: int64
      PacketsLate: int64
      PacketsDuplicate: int64
      PacketsReordered: int64
      ConcealedSamples: int64
      BufferedSamples: int
      BufferedPackets: int
      LastPacketAt: DateTime }

/// Ordered, timestamp-based jitter buffer with packet-loss concealment.
///
/// Not thread-safe by design: callers use the `lock` inside this class, and
/// both the UDP receive loop and the flush timer call Push/Flush.
type JitterBuffer(config: JitterBufferConfig) =

    let gate = obj()
    let packets = Dictionary<int64, float32[]>()
    let arrivals = Dictionary<int64, DateTime>()
    let seen = HashSet<struct (uint32 * int64)>()

    let targetSamples = max 1 (config.SampleRate * config.TargetMs / 1000)
    let maxGapSamples = max targetSamples (config.SampleRate * config.MaxGapMs / 1000)
    let reorderWindow = TimeSpan.FromMilliseconds(float (max 0 config.ReorderWindowMs))

    let mutable origin = 0u
    let mutable hasOrigin = false
    let mutable expected = 0L
    let mutable highestEnd = 0L
    let mutable started = false
    let mutable firstPacketAt = DateTime.MinValue
    let mutable lastPacketAt = DateTime.MinValue
    let mutable lastFrame: float32[] = [||]
    let mutable received = 0L
    let mutable lost = 0L
    let mutable late = 0L
    let mutable duplicate = 0L
    let mutable reordered = 0L
    let mutable concealed = 0L

    let relative (timestamp: uint32) =
        if not hasOrigin then 0L
        else int64 (uint32 (timestamp - origin))

    let conceal (count: int) =
        if count <= 0 then [||]
        elif lastFrame.Length = 0 then Array.zeroCreate<float32> count
        else
            let output = Array.zeroCreate<float32> count
            let fade = max 1 count
            for i in 0 .. count - 1 do
                let gain = 1.0f - (float32 i / float32 fade)
                output.[i] <- lastFrame.[i % lastFrame.Length] * gain
            output

    let drain (now: DateTime) =
        let output = ResizeArray<float32>()

        let findNextKey () =
            let mutable best = Int64.MaxValue
            for key in packets.Keys do
                if key > expected && key < best then best <- key
            if best = Int64.MaxValue then None else Some best

        let mutable running = true
        while running do
            match packets.TryGetValue(expected) with
            | true, frame ->
                output.AddRange(frame)
                lastFrame <- frame
                expected <- expected + int64 frame.Length
                packets.Remove(expected - int64 frame.Length) |> ignore
                arrivals.Remove(expected - int64 frame.Length) |> ignore
            | _ ->
                match findNextKey () with
                | None -> running <- false
                | Some nextKey ->
                    let gap = nextKey - expected
                    if gap > int64 maxGapSamples then
                        // Too much missing audio: skip to the next packet so
                        // the queue does not accumulate minutes of silence.
                        lost <- lost + gap
                        expected <- nextKey
                    elif now - arrivals.[nextKey] >= reorderWindow then
                        let plc = conceal (int gap)
                        output.AddRange(plc)
                        lost <- lost + gap
                        concealed <- concealed + gap
                        expected <- nextKey
                    else
                        running <- false

        output.ToArray()

    new() = JitterBuffer(JitterBufferConfig.Default)

    member _.Push(packet: AudioPacket, now: DateTime) : float32[] =
        lock gate (fun () ->
            if packet.Samples.Length = 0 then
                [||]
            else
                if not hasOrigin then
                    origin <- packet.Timestamp
                    hasOrigin <- true
                    firstPacketAt <- now

                received <- received + 1L
                lastPacketAt <- now

                let start = relative packet.Timestamp
                let count = packet.Samples.Length
                let finish = start + int64 count

                if seen.Contains(struct (packet.Sequence, start)) then
                    duplicate <- duplicate + 1L
                    [||]
                elif started && finish <= expected then
                    late <- late + 1L
                    [||]
                else
                    // Trim a partially late packet instead of replaying audio
                    // that the output device already consumed.
                    let skip =
                        if started && start < expected then int (min (int64 count) (expected - start))
                        else 0

                    if skip >= count then
                        late <- late + 1L
                        [||]
                    else
                        let key = start + int64 skip
                        let frame =
                            if skip = 0 then packet.Samples
                            else packet.Samples.[skip ..]

                        if key < highestEnd && key >= expected then
                            reordered <- reordered + 1L

                        seen.Add(struct (packet.Sequence, start)) |> ignore
                        packets.[key] <- frame
                        arrivals.[key] <- now
                        highestEnd <- max highestEnd finish

                        if not started && (highestEnd - expected >= int64 targetSamples) then
                            started <- true

                        if not started && now - firstPacketAt >= TimeSpan.FromMilliseconds 80.0 then
                            started <- true

                        if started then drain now else [||])

    /// Called periodically by the network layer. Releases packets held for
    /// reordering and conceals gaps whose wait window expired.
    member _.Flush(now: DateTime) : float32[] =
        lock gate (fun () ->
            if not started && hasOrigin && packets.Count > 0
               && now - firstPacketAt >= TimeSpan.FromMilliseconds 80.0 then
                started <- true

            if started then drain now else [||])

    member _.Stats: JitterBufferStats =
        lock gate (fun () ->
            let buffered =
                if packets.Count = 0 then 0
                else packets.Values |> Seq.sumBy (fun s -> s.Length)

            { PacketsReceived = received
              PacketsLost = lost
              PacketsLate = late
              PacketsDuplicate = duplicate
              PacketsReordered = reordered
              ConcealedSamples = concealed
              BufferedSamples = buffered
              BufferedPackets = packets.Count
              LastPacketAt = lastPacketAt })

    member _.Reset() =
        lock gate (fun () ->
            packets.Clear()
            arrivals.Clear()
            seen.Clear()
            hasOrigin <- false
            started <- false
            expected <- 0L
            highestEnd <- 0L
            firstPacketAt <- DateTime.MinValue
            lastPacketAt <- DateTime.MinValue
            lastFrame <- [||]
            received <- 0L
            lost <- 0L
            late <- 0L
            duplicate <- 0L
            reordered <- 0L
            concealed <- 0L)
