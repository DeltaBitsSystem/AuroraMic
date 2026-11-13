namespace AuroraMic.Server

open System
open System.IO
open System.Threading

module AudioRecorder =

    /// WAV uses stereo/mono 16-bit PCM on disk. Internally AuroraMic works with
    /// 48 kHz mono float32, so every buffer is converted before writing.
    type RecordingState =
        { Writer: BinaryWriter
          FilePath: string
          SampleRate: int
          Channels: int
          mutable DataLength: int64
          mutable IsRecording: bool
          Lock: obj }

    let private gate = obj()
    let mutable private state: RecordingState option = None

    let private writeWavHeader (writer: BinaryWriter) (sampleRate: int) (channels: int) =
        let bitsPerSample = 16
        let blockAlign = channels * bitsPerSample / 8
        let byteRate = sampleRate * blockAlign

        writer.Write(Text.Encoding.ASCII.GetBytes("RIFF"))
        writer.Write(0) // RIFF chunk size, updated on stop
        writer.Write(Text.Encoding.ASCII.GetBytes("WAVE"))
        writer.Write(Text.Encoding.ASCII.GetBytes("fmt "))
        writer.Write(16) // PCM fmt chunk size
        writer.Write(1us) // PCM format
        writer.Write(int16 channels)
        writer.Write(sampleRate)
        writer.Write(byteRate)
        writer.Write(int16 blockAlign)
        writer.Write(int16 bitsPerSample)
        writer.Write(Text.Encoding.ASCII.GetBytes("data"))
        writer.Write(0) // data chunk size, updated on stop

    let private updateWavHeader (writer: BinaryWriter) (dataLength: int64) =
        // RIFF size = 36 + data size; data size is int32 by WAV spec. Files
        // above 4 GB are not supported (about 12 hours of mono 48 kHz S16).
        let safeLength = min dataLength (int64 Int32.MaxValue - 36L)
        writer.Seek(4, SeekOrigin.Begin) |> ignore
        writer.Write(int32 (safeLength + 36L))
        writer.Seek(40, SeekOrigin.Begin) |> ignore
        writer.Write(int32 safeLength)
        writer.Seek(0, SeekOrigin.End) |> ignore

    let private toPcm16 (samples: ReadOnlySpan<float32>) =
        let bytes = Array.zeroCreate<byte> (samples.Length * sizeof<int16>)
        for i in 0 .. samples.Length - 1 do
            let sample =
                if Single.IsNaN samples.[i] then 0.0f
                else Math.Clamp(samples.[i], -1.0f, 1.0f)

            let value = int16 (MathF.Round(sample * 32767.0f))
            bytes.[i * 2] <- byte (uint16 value &&& 0xFFus)
            bytes.[i * 2 + 1] <- byte ((uint16 value >>> 8) &&& 0xFFus)
        bytes

    let startRecording (outputDir: string) (sampleRate: int) (channels: int) =
        lock gate (fun () ->
            // Never leak an open writer if the caller starts twice.
            match state with
            | Some current ->
                current.IsRecording <- false
                try
                    updateWavHeader current.Writer current.DataLength
                    current.Writer.Dispose()
                with ex -> printfn "Recording close error: %s" ex.Message
                state <- None
            | None -> ()

            let directory =
                if String.IsNullOrWhiteSpace outputDir then "recordings"
                else outputDir

            Directory.CreateDirectory(directory) |> ignore
            let timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")
            let baseName = Path.Combine(directory, $"auroramic_{timestamp}")
            let mutable filePath = baseName + ".wav"
            let mutable suffix = 1
            while File.Exists filePath do
                filePath <- $"{baseName}_{suffix}.wav"
                suffix <- suffix + 1
            let stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.Read)
            let writer = new BinaryWriter(stream)
            writeWavHeader writer sampleRate channels
            stream.Flush()
            state <-
                Some
                    { Writer = writer
                      FilePath = filePath
                      SampleRate = sampleRate
                      Channels = channels
                      DataLength = 0L
                      IsRecording = true
                      Lock = obj() }
            filePath)

    let writeSamples (data: ReadOnlySpan<float32>) =
        if data.Length > 0 then
            let current = lock gate (fun () -> state)
            match current with
            | Some s when s.IsRecording ->
                let pcm = toPcm16 data
                lock s.Lock (fun () ->
                    if s.IsRecording then
                        try
                            s.Writer.Write(pcm)
                            s.DataLength <- s.DataLength + int64 pcm.Length
                        with ex ->
                            printfn "Recording write error: %s" ex.Message
                            s.IsRecording <- false)
            | _ -> ()

    let stopRecording () =
        lock gate (fun () ->
            match state with
            | Some s ->
                lock s.Lock (fun () ->
                    s.IsRecording <- false
                    try
                        updateWavHeader s.Writer s.DataLength
                        s.Writer.Flush()
                        s.Writer.Dispose()
                    with ex -> printfn "Recording close error: %s" ex.Message)
                let path = s.FilePath
                state <- None
                Some path
            | None -> None)

    let isRecording () = lock gate (fun () -> state |> Option.exists (fun s -> s.IsRecording))
    let currentFile () = lock gate (fun () -> state |> Option.map (fun s -> s.FilePath))
    let currentSize () = lock gate (fun () -> state |> Option.map (fun s -> s.DataLength) |> Option.defaultValue 0L)
