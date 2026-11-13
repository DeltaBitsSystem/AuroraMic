module AuroraMic.Tests.AudioRecorderTests

open System
open System.IO
open System.Text
open Xunit
open AuroraMic.Server

[<Collection("AudioRecorder")>]
type AudioRecorderTests() =

    let readAllBytes path =
        use stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
        let buffer = Array.zeroCreate<byte> (int stream.Length)
        stream.ReadExactly(buffer, 0, buffer.Length)
        buffer

    let int32At (bytes: byte[]) offset = BitConverter.ToInt32(bytes, offset)
    let int16At (bytes: byte[]) offset = BitConverter.ToInt16(bytes, offset)

    [<Fact>]
    member _.``recording_writesValid16BitMonoWavHeader`` () =
        let directory = Path.Combine(Path.GetTempPath(), $"auroramic_rec_{Guid.NewGuid()}")
        try
            let path = AudioRecorder.startRecording directory 48000 1
            AudioRecorder.writeSamples(ReadOnlySpan<float32>([| 0.5f; -0.5f; 0.0f |]))
            let stopped = AudioRecorder.stopRecording()
            Assert.Equal(Some path, stopped)

            let bytes = readAllBytes path
            Assert.Equal("RIFF", Encoding.ASCII.GetString(bytes, 0, 4))
            Assert.Equal("WAVE", Encoding.ASCII.GetString(bytes, 8, 4))
            Assert.Equal("fmt ", Encoding.ASCII.GetString(bytes, 12, 4))
            Assert.Equal(16, int32At bytes 16)
            Assert.Equal(1s, int16At bytes 20)
            Assert.Equal(1s, int16At bytes 22)
            Assert.Equal(48000, int32At bytes 24)
            Assert.Equal(96000, int32At bytes 28)
            Assert.Equal(2s, int16At bytes 32)
            Assert.Equal(16s, int16At bytes 34)
            Assert.Equal("data", Encoding.ASCII.GetString(bytes, 36, 4))

            let dataLength = int32At bytes 40
            Assert.Equal(6, dataLength)
            Assert.Equal(dataLength + 36, int32At bytes 4)
            Assert.Equal(3 * 2 + 44, bytes.Length)

            let first = int16At bytes 44
            let second = int16At bytes 46
            let third = int16At bytes 48
            Assert.InRange(first, 16382s, 16384s)
            Assert.InRange(second, -16384s, -16382s)
            Assert.Equal(0s, third)
        finally
            if Directory.Exists directory then Directory.Delete(directory, true)

    [<Fact>]
    member _.``recording_clampsOutOfRangeSamples`` () =
        let directory = Path.Combine(Path.GetTempPath(), $"auroramic_rec_{Guid.NewGuid()}")
        try
            let path = AudioRecorder.startRecording directory 48000 1
            AudioRecorder.writeSamples(ReadOnlySpan<float32>([| 2.0f; -2.0f; Single.NaN |]))
            AudioRecorder.stopRecording() |> ignore
            let bytes = readAllBytes path
            Assert.Equal(32767s, int16At bytes 44)
            Assert.Equal(-32767s, int16At bytes 46)
            Assert.Equal(0s, int16At bytes 48)
        finally
            if Directory.Exists directory then Directory.Delete(directory, true)

    [<Fact>]
    member _.``recording_createsNestedDirectory`` () =
        let directory = Path.Combine(Path.GetTempPath(), $"auroramic_{Guid.NewGuid()}", "nested")
        try
            let path = AudioRecorder.startRecording directory 48000 1
            AudioRecorder.stopRecording() |> ignore
            Assert.True(File.Exists path)
        finally
            match Path.GetDirectoryName directory |> Option.ofObj with
            | Some root when Directory.Exists root -> Directory.Delete(root, true)
            | _ -> ()

    [<Fact>]
    member _.``recording_startTwice_closesFirstFile`` () =
        let directory = Path.Combine(Path.GetTempPath(), $"auroramic_rec_{Guid.NewGuid()}")
        try
            let first = AudioRecorder.startRecording directory 48000 1
            AudioRecorder.writeSamples(ReadOnlySpan<float32>([| 0.25f |]))
            let second = AudioRecorder.startRecording directory 48000 1
            AudioRecorder.stopRecording() |> ignore
            Assert.NotEqual<string>(first, second)
            Assert.True(File.Exists first)
            Assert.True(File.Exists second)
        finally
            if Directory.Exists directory then Directory.Delete(directory, true)
