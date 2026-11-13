namespace AuroraMic.Client

open System
open SoundFlow.Extensions.WebRtc.Apm

/// A tiny, testable 10 ms frame assembler. WebRTC APM only accepts fixed
/// 10 ms frames, while MiniAudio callbacks can have arbitrary sizes.
module FrameAssembler =

    /// Returns (full frames, leftover). `fullFrames` is a flat array whose
    /// length is a multiple of frameSize.
    let push (frameSize: int) (leftover: float32[]) (samples: float32[]) : float32[] * float32[] =
        if frameSize <= 0 then
            invalidArg "frameSize" "frameSize must be positive"

        if obj.ReferenceEquals(samples, null) || samples.Length = 0 then
            [||], (if obj.ReferenceEquals(leftover, null) then [||] else leftover)
        else
            let pending = if obj.ReferenceEquals(leftover, null) then [||] else leftover
            let combined = Array.zeroCreate<float32> (pending.Length + samples.Length)
            if pending.Length > 0 then Array.blit pending 0 combined 0 pending.Length
            Array.blit samples 0 combined pending.Length samples.Length

            let fullCount = combined.Length / frameSize * frameSize
            let full = Array.zeroCreate<float32> fullCount
            Array.blit combined 0 full 0 fullCount
            let rest = Array.zeroCreate<float32> (combined.Length - fullCount)
            if rest.Length > 0 then Array.blit combined fullCount rest 0 rest.Length
            full, rest

/// Pure F# fallback used when WebRTC APM is unavailable (for example on
/// Android builds without libc++_shared.so). It is deliberately conservative:
/// a 80 Hz high-pass removes rumble, a soft noise gate attenuates steady hiss,
/// and a slow AGC brings quiet voices up without pumping.
module SimpleDsp =

    type State =
        { mutable HpPrevX: float32
          mutable HpPrevY: float32
          mutable Envelope: float32
          mutable GateGain: float32
          mutable AgcEnvelope: float32
          mutable AgcGain: float32 }

    let create () =
        { HpPrevX = 0.0f
          HpPrevY = 0.0f
          Envelope = 0.0f
          GateGain = 1.0f
          AgcEnvelope = 0.0f
          AgcGain = 1.0f }

    let apply (state: State) (samples: float32[]) : float32[] =
        if obj.ReferenceEquals(samples, null) || samples.Length = 0 then
            [||]
        else
            let output = Array.zeroCreate<float32> samples.Length
            // 80 Hz one-pole high-pass at 48 kHz.
            let hpAlpha = 0.9896f
            let gateThreshold = 0.004f
            let gateAttack = 0.02f
            let envelopeRelease = 0.9995f

            for i in 0 .. samples.Length - 1 do
                let x =
                    if Single.IsNaN samples.[i] then 0.0f
                    else Math.Clamp(samples.[i], -1.0f, 1.0f)

                let hp = hpAlpha * (state.HpPrevY + x - state.HpPrevX)
                state.HpPrevX <- x
                state.HpPrevY <- hp

                state.Envelope <- max (abs hp) (state.Envelope * envelopeRelease)
                let targetGate =
                    if state.Envelope < gateThreshold then 0.03f
                    else 1.0f

                state.GateGain <- state.GateGain + (targetGate - state.GateGain) * gateAttack
                let gated = hp * state.GateGain

                state.AgcEnvelope <- state.AgcEnvelope * 0.999f + abs gated * 0.001f
                let desiredGain =
                    if state.AgcEnvelope < 0.0001f then 1.0f
                    else Math.Clamp(0.08f / state.AgcEnvelope, 0.5f, 4.0f)

                state.AgcGain <- state.AgcGain + (desiredGain - state.AgcGain) * 0.001f
                output.[i] <- Math.Clamp(gated * state.AgcGain, -1.0f, 1.0f)

            output

/// Gentle post-APM expander. WebRTC NS reduces steady noise but leaves a
/// residual hiss between words; this gate removes it without cutting quiet
/// speech (hysteresis + slow release).
module NoiseGate =

    type State =
        { mutable Envelope: float32
          mutable Gain: float32
          mutable Open: bool }

    let create () =
        { Envelope = 0.0f
          Gain = 1.0f
          Open = false }

    let apply (state: State) (samples: float32[]) : float32[] =
        if obj.ReferenceEquals(samples, null) || samples.Length = 0 then
            [||]
        else
            let output = Array.zeroCreate<float32> samples.Length
            let openThreshold = 0.004f
            let closeThreshold = 0.0025f
            let floorGain = 0.08f
            let envelopeRelease = 0.9995f

            for i in 0 .. samples.Length - 1 do
                let x = samples.[i]
                state.Envelope <- max (abs x) (state.Envelope * envelopeRelease)

                if not state.Open && state.Envelope > openThreshold then
                    state.Open <- true
                elif state.Open && state.Envelope < closeThreshold then
                    state.Open <- false

                let target = if state.Open then 1.0f else floorGain
                let smoothing = if target > state.Gain then 0.35f else 0.02f
                state.Gain <- state.Gain + (target - state.Gain) * smoothing
                output.[i] <- Math.Clamp(x * state.Gain, -1.0f, 1.0f)

            output

/// Avoid retrying the APM native load on every microphone start after the
/// library is known to be missing (Android without libc++_shared, etc.).
module private ApmAvailability =
    let mutable knownBroken = false

/// WebRTC APM wrapper: noise suppression, high-pass filter and automatic gain
/// control. If the native library cannot be loaded it falls back to `SimpleDsp`
/// instead of silently disabling noise suppression.
type NoiseSuppressionProcessor(config: ClientConfig.Settings, ?forceDsp: bool) =

    let forceDsp = defaultArg forceDsp false
    let frameSize = 480 // 10 ms at 48 kHz
    let mutable leftover: float32[] = [||]
    let mutable apm: AudioProcessingModule option = None
    let mutable streamConfig: StreamConfig option = None
    let mutable fallback: SimpleDsp.State option = None
    let mutable gate: NoiseGate.State option = None
    let mutable initialized = false

    let initialize () =
        if not initialized then
            initialized <- true

            if config.NoiseSuppression then
                if not forceDsp && not ApmAvailability.knownBroken then
                    try
                        let processing = new AudioProcessingModule()
                        use apmConfig = new ApmConfig()
                        apmConfig.SetNoiseSuppression(true, NoiseSuppressionLevel.VeryHigh)
                        apmConfig.SetGainController1(true, GainControlMode.AdaptiveDigital, 0, 12, true)
                        apmConfig.SetGainController2(true)
                        apmConfig.SetHighPassFilter(true)
                        processing.ApplyConfig apmConfig |> ignore
                        processing.Initialize() |> ignore
                        apm <- Some processing
                        streamConfig <- Some(new StreamConfig(48000, 1))
                        gate <- Some(NoiseGate.create ())
                    with ex ->
                        ApmAvailability.knownBroken <- true
                        printfn "WebRTC APM unavailable, using built-in DSP: %s" ex.Message

                if apm.IsNone then
                    fallback <- Some(SimpleDsp.create ())

    let processFrame (frame: float32[]) =
        match apm, streamConfig with
        | Some processing, Some stream ->
            try
                let input = [| frame |]
                let output = [| Array.zeroCreate<float32> frame.Length |]
                processing.ProcessStream(input, stream, stream, output) |> ignore
                match gate with
                | Some state -> NoiseGate.apply state output.[0]
                | None -> output.[0]
            with ex ->
                ApmAvailability.knownBroken <- true
                printfn "WebRTC APM frame error, switching to built-in DSP: %s" ex.Message
                fallback <- Some(SimpleDsp.create ())
                apm <- None
                gate <- None
                SimpleDsp.apply fallback.Value frame
        | _ -> frame

    member _.Enabled = config.NoiseSuppression
    member _.UsingFallback
        with get () =
            initialize ()
            fallback.IsSome
    member _.UsingNativeApm
        with get () =
            initialize ()
            apm.IsSome
    member _.Available
        with get () =
            initialize ()
            apm.IsSome || fallback.IsSome
    member _.FrameSize = frameSize

    /// Process an arbitrary capture buffer. With native APM the returned array
    /// may be shorter than the input while a 10 ms frame is incomplete; the
    /// DSP fallback returns exactly the input length.
    member _.Process(samples: Span<float32>) : float32[] =
        if not config.NoiseSuppression || samples.Length = 0 then
            samples.ToArray()
        else
            initialize ()
            match apm, streamConfig, fallback with
            | Some _, Some _, _ ->
                let full, rest = FrameAssembler.push frameSize leftover (samples.ToArray())
                leftover <- rest
                if full.Length = 0 then
                    [||]
                else
                    let output = Array.zeroCreate<float32> full.Length
                    let mutable offset = 0
                    while offset < full.Length do
                        let frame = Array.zeroCreate<float32> frameSize
                        Array.blit full offset frame 0 frameSize
                        let processed = processFrame frame
                        Array.blit processed 0 output offset (min frameSize processed.Length)
                        offset <- offset + frameSize
                    output
            | _, _, Some state -> SimpleDsp.apply state (samples.ToArray())
            | _ -> samples.ToArray()

    /// Flush a partial APM frame at end of stream. The DSP fallback has no
    /// frame buffer, so it returns an empty tail.
    member _.Flush() : float32[] =
        if leftover.Length = 0 then
            [||]
        else
            let tail = leftover
            leftover <- [||]
            if not config.NoiseSuppression || apm.IsNone then tail
            else
                let padded = Array.zeroCreate<float32> frameSize
                Array.blit tail 0 padded 0 tail.Length
                let processed = processFrame padded
                Array.sub processed 0 tail.Length

    interface IDisposable with
        member _.Dispose() =
            apm |> Option.iter (fun p -> try p.Dispose() with _ -> ())
            streamConfig |> Option.iter (fun s -> try s.Dispose() with _ -> ())
            apm <- None
            streamConfig <- None
            fallback <- None
            gate <- None
