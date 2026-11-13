module AuroraMic.Tests.NoiseSuppressionTests

open Xunit
open AuroraMic.Client
open AuroraMic.Client.FrameAssembler

[<Fact>]
let ``frameAssembler_keepsRemainder`` () =
    let samples = Array.init 1000 float32
    let full, rest = push 480 [||] samples
    Assert.Equal(960, full.Length)
    Assert.Equal(40, rest.Length)
    Assert.Equal(samples.[0], full.[0])
    Assert.Equal(samples.[999], rest.[39])

[<Fact>]
let ``frameAssembler_combinesLeftover`` () =
    let leftover = Array.init 20 float32
    let samples = Array.init 700 float32
    let full, rest = push 480 leftover samples
    Assert.Equal(480, full.Length)
    Assert.Equal(240, rest.Length)

[<Fact>]
let ``frameAssembler_emptyInput`` () =
    let full, rest = push 480 [| 1.0f |] [||]
    Assert.Empty(full)
    Assert.Equal<float32[]>( [| 1.0f |], rest)

[<Fact>]
let ``processor_disabled_returnsInput`` () =
    let settings = { ClientConfig.defaults with NoiseSuppression = false }
    use processor = new NoiseSuppressionProcessor(settings)
    let input = [| 0.1f; 0.2f; 0.3f |]
    let output = processor.Process(System.Span<float32>(input))
    Assert.Equal<float32[]>(input, output)
    Assert.False processor.Available

[<Fact>]
let ``processor_enabled_buffersTenMillisecondFrames`` () =
    let settings = { ClientConfig.defaults with NoiseSuppression = true }
    use processor = new NoiseSuppressionProcessor(settings)
    let output = processor.Process(System.Span<float32>(Array.zeroCreate 240))
    Assert.Empty(output)

[<Fact>]
let ``processor_enabled_returnsFiniteSamples`` () =
    let settings = { ClientConfig.defaults with NoiseSuppression = true }
    use processor = new NoiseSuppressionProcessor(settings)
    let input = Array.init 960 (fun i -> if i % 2 = 0 then 0.12f else -0.12f)
    let output = processor.Process(System.Span<float32>(input))
    Assert.Equal(960, output.Length)
    Assert.All(output, fun sample -> Assert.True(System.Single.IsFinite sample))

[<Fact>]
let ``forceDsp_usesFallbackAndProcessesSamples`` () =
    let settings = { ClientConfig.defaults with NoiseSuppression = true }
    use processor = new NoiseSuppressionProcessor(settings, true)
    let input = Array.init 960 (fun i -> if i % 2 = 0 then 0.1f else -0.1f)
    let output = processor.Process(System.Span<float32>(input))
    Assert.True processor.UsingFallback
    Assert.False processor.UsingNativeApm
    Assert.True processor.Available
    Assert.Equal(960, output.Length)
    Assert.All(output, fun sample -> Assert.True(System.Single.IsFinite sample))

[<Fact>]
let ``simpleDsp_highPassRemovesDcOffset`` () =
    let state = SimpleDsp.create ()
    let input = Array.create 4800 0.5f
    let output = SimpleDsp.apply state input
    let tail = output.[2400..]
    let rms = sqrt (tail |> Array.averageBy (fun s -> float (s * s)))
    Assert.True(rms < 0.01, $"DC should be removed, RMS={rms}")

[<Fact>]
let ``simpleDsp_gateAttenuatesQuietNoise`` () =
    let state = SimpleDsp.create ()
    let input = Array.init 4800 (fun _ -> 0.001f)
    let output = SimpleDsp.apply state input
    let tail = output.[2400..]
    let rms = sqrt (tail |> Array.averageBy (fun s -> float (s * s)))
    Assert.True(rms < 0.0005, $"Quiet noise should be gated, RMS={rms}")

[<Fact>]
let ``simpleDsp_preservesLoudVoice`` () =
    let state = SimpleDsp.create ()
    let input = Array.init 4800 (fun i -> 0.2f * sin (2.0f * System.MathF.PI * 440.0f * float32 i / 48000.0f))
    let output = SimpleDsp.apply state input
    let tail = output.[2400..]
    let rms = sqrt (tail |> Array.averageBy (fun s -> float (s * s)))
    Assert.True(rms > 0.02, $"Voice should pass, RMS={rms}")
