namespace AuroraMic.Shared

open System
open System.Buffers.Binary
open System.Text

/// Small helpers kept separate so the hot path avoids extra allocations and
/// the protocol module stays free of unsafe code.
module internal MemoryMarshalShim =
    let float32ToBytes (samples: float32[]) : byte[] =
        let bytes = Array.zeroCreate<byte> (samples.Length * sizeof<float32>)
        Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length)
        bytes

    let bytesToFloat32 (data: byte[]) (offset: int) (count: int) : float32[] =
        let samples = Array.zeroCreate<float32> count
        Buffer.BlockCopy(data, offset, samples, 0, count * sizeof<float32>)
        samples

/// Wire protocol shared by the Android client and the desktop server.
///
/// v1 (legacy): "RECV"/"REDY"/"ALIV" control packets plus raw little-endian
/// float32 audio datagrams with no header. It is still accepted so existing
/// installations keep working.
///
/// v2: every audio datagram has a 16-byte header with magic, version, flags,
/// a packet sequence number and a sample timestamp. That lets the server
/// reorder packets, conceal losses and report quality without guessing.
module Protocol =

    /// UDP port used for LAN discovery broadcasts.
    let broadcastPort = 50007

    /// Discovery marker. Kept identical for v1/v2 interoperability.
    let marker = "AURORAMIC"

    // ── Control packets ────────────────────────────────────────────────────
    let recvLegacy = "RECV"
    let recvV2 = "RECV2"
    let readyLegacy = "REDY"
    let readyV2 = "RED2"
    let alive = "ALIV"

    let controlBytes (text: string) = Encoding.ASCII.GetBytes(text)

    // ── Audio format ──────────────────────────────────────────────────────
    let sampleRate = 48000
    let channels = 1
    let bytesPerSample = sizeof<float32>
    let samplesPer10Ms = sampleRate / 100

    /// Keep datagrams below the smallest common WiFi/Ethernet MTU once IPv4
    /// and UDP headers are added (1500 - 20 - 8 = 1472; 1200 leaves room for
    /// tunnels/VPNs).
    let maxDatagramBytes = 1200

    /// 16-byte header: magic[4], version[1], flags[1], reserved[2],
    /// sequence[4], timestamp[4]. All integers are little-endian.
    let audioHeaderSize = 16
    let audioFormatVersion = 2uy
    let maxPayloadBytes = maxDatagramBytes - audioHeaderSize
    let maxPayloadSamples = maxPayloadBytes / bytesPerSample
    /// 5 ms frames: small enough to survive WiFi/VPN MTUs without IP
    /// fragmentation, and aligned with the jitter buffer/PLC granularity.
    let maxPacketSamples = 240

    let private audioMagic = [| byte 'A'; byte 'M'; byte 'C'; byte '2' |]

    type AudioPacket =
        { Sequence: uint32
          /// Sample offset since the client started streaming.
          Timestamp: uint32
          Flags: byte
          Samples: float32[] }

    let encodeAudioPacket (packet: AudioPacket) : byte[] =
        if packet.Samples.Length > maxPayloadSamples then
            invalidArg "packet" $"Packet has {packet.Samples.Length} samples; maximum is {maxPayloadSamples}."

        let buffer = Array.zeroCreate<byte> (audioHeaderSize + packet.Samples.Length * bytesPerSample)
        Buffer.BlockCopy(audioMagic, 0, buffer, 0, audioMagic.Length)
        buffer.[4] <- audioFormatVersion
        buffer.[5] <- packet.Flags
        // buffer[6..7] reserved = 0
        BinaryPrimitives.WriteUInt32LittleEndian(Span<byte>(buffer, 8, 4), packet.Sequence)
        BinaryPrimitives.WriteUInt32LittleEndian(Span<byte>(buffer, 12, 4), packet.Timestamp)
        let sampleBytes = MemoryMarshalShim.float32ToBytes packet.Samples
        Buffer.BlockCopy(sampleBytes, 0, buffer, audioHeaderSize, sampleBytes.Length)
        buffer

    let decodeAudioPacket (data: byte[]) : AudioPacket option =
        if obj.ReferenceEquals(data, null) || data.Length < audioHeaderSize then
            None
        elif data.[0] <> audioMagic.[0]
             || data.[1] <> audioMagic.[1]
             || data.[2] <> audioMagic.[2]
             || data.[3] <> audioMagic.[3] then
            None
        elif data.[4] <> audioFormatVersion then
            None
        else
            let payloadBytes = data.Length - audioHeaderSize
            if payloadBytes % bytesPerSample <> 0 then
                None
            else
                let sampleCount = payloadBytes / bytesPerSample
                if sampleCount > maxPayloadSamples then
                    None
                else
                    let sequence = BinaryPrimitives.ReadUInt32LittleEndian(Span<byte>(data, 8, 4))
                    let timestamp = BinaryPrimitives.ReadUInt32LittleEndian(Span<byte>(data, 12, 4))
                    let samples = MemoryMarshalShim.bytesToFloat32 data audioHeaderSize sampleCount
                    Some { Sequence = sequence; Timestamp = timestamp; Flags = data.[5]; Samples = samples }

    /// True when the datagram carries a v2 header (whether or not it is valid).
    let hasV2Magic (data: byte[]) =
        not (obj.ReferenceEquals(data, null))
        && data.Length >= 4
        && data.[0] = audioMagic.[0]
        && data.[1] = audioMagic.[1]
        && data.[2] = audioMagic.[2]
        && data.[3] = audioMagic.[3]

    /// Split a capture buffer into MTU-safe packets. Sequences are consecutive
    /// and timestamps advance by the number of samples in each chunk.
    let packetize (startSequence: uint32) (startTimestamp: uint32) (samples: float32[]) : AudioPacket list =
        if obj.ReferenceEquals(samples, null) || samples.Length = 0 then
            []
        else
            let rec loop seq ts offset acc =
                if offset >= samples.Length then
                    List.rev acc
                else
                    let count = min maxPacketSamples (samples.Length - offset)
                    let chunk = Array.zeroCreate<float32> count
                    Array.blit samples offset chunk 0 count
                    let packet =
                        { Sequence = seq
                          Timestamp = ts
                          Flags = 0uy
                          Samples = chunk }
                    loop (seq + 1u) (ts + uint32 count) (offset + count) (packet :: acc)
            loop startSequence startTimestamp 0 []

    /// Extract the v1 raw payload when a datagram is not v2. Returns None for
    /// malformed lengths or control packets.
    let tryDecodeLegacySamples (data: byte[]) : float32[] option =
        if obj.ReferenceEquals(data, null) || data.Length = 0 || data.Length % bytesPerSample <> 0 then
            None
        elif data.Length = 4
             && (Encoding.ASCII.GetString data = recvLegacy
                 || Encoding.ASCII.GetString data = recvV2
                 || Encoding.ASCII.GetString data = alive) then
            None
        else
            Some(MemoryMarshalShim.bytesToFloat32 data 0 (data.Length / bytesPerSample))

    let formatDiscoveryMessage (audioPort: int) = $"{marker}:{audioPort}"

    let parseDiscoveryMessage (text: string) =
        if String.IsNullOrWhiteSpace text then
            None
        else
            let parts = text.Trim().Split(':')
            if parts.Length = 2 && parts.[0] = marker then
                match Int32.TryParse(parts.[1]) with
                | true, port when port >= 1 && port <= 65535 -> Some port
                | _ -> None
            else
                None
