namespace AuroraMic.Server

open System
open SoundFlow.Backends.MiniAudio
open SoundFlow.Components
open SoundFlow.Providers
open SoundFlow.Enums
open SoundFlow.Visualization

module AudioEngine =

    type AudioState =
        { Engine: MiniAudioEngine
          Device: IDisposable
          Player: SoundPlayer
          Provider: QueueDataProvider
          Analyzer: LevelMeterAnalyzer
          DeviceName: string }

    let mutable private state: AudioState option = None
    let private writeGate = obj()

    let stop () =
        // Clear the state first so concurrent UDP writers become no-ops instead
        // of touching disposed players/providers during a hot device switch.
        let previous = state
        state <- None
        previous
        |> Option.iter (fun s ->
            [ s.Player :> IDisposable; s.Device; s.Provider; s.Engine :> IDisposable ]
            |> List.iter (fun d ->
                try d.Dispose() with ex -> printfn "Dispose error: %s" ex.Message))

    let start (deviceName: string) : Result<unit, string> =
        stop ()
        let engine = new MiniAudioEngine()
        try
            let format =
                SoundFlow.Structs.AudioFormat(Format = SampleFormat.F32, SampleRate = 48000, Channels = 1)

            let playbackDevices = engine.PlaybackDevices |> Seq.toArray

            let deviceOption =
                if String.IsNullOrWhiteSpace deviceName then
                    playbackDevices |> Array.tryHead
                else
                    playbackDevices
                    |> Array.tryFind (fun d -> d.Name = deviceName)
                    |> Option.orElse (playbackDevices |> Array.tryHead)

            match deviceOption with
            | None ->
                engine.Dispose()
                Error "No hay dispositivos de salida. Conecta altavoces o activa el micrófono virtual."
            | Some deviceInfo ->
                let device = engine.InitializePlaybackDevice(deviceInfo, format)
                // 200 ms of headroom absorbs bursty capture callbacks; steady-state
                // latency is still driven by the jitter buffer target (~30 ms).
                let provider = new QueueDataProvider(format, 9600, QueueFullBehavior.Drop)
                let player = new SoundPlayer(engine, format, provider)
                let analyzer = new LevelMeterAnalyzer(format, null)

                device.MasterMixer.AddComponent(player)
                device.MasterMixer.AddAnalyzer(analyzer)
                device.Start()
                player.Play()

                state <-
                    Some
                        { Engine = engine
                          Device = device
                          Player = player
                          Provider = provider
                          Analyzer = analyzer
                          DeviceName = deviceInfo.Name }
                Ok()
        with ex ->
            try engine.Dispose() with _ -> ()
            Error $"Falló la inicialización de audio: {ex.Message}"

    let volume () =
        match state with
        | Some s -> s.Player.Volume
        | None -> 1.0f

    let setVolume (v: float32) =
        state |> Option.iter (fun s -> s.Player.Volume <- Math.Clamp(v, 0.0f, 2.0f))

    let rmsLevel () =
        match state with
        | Some s -> s.Analyzer.Rms
        | None -> 0.0f

    let peakLevel () =
        match state with
        | Some s -> s.Analyzer.Peak
        | None -> 0.0f

    let currentDevice () = state |> Option.map (fun s -> s.DeviceName)

    let devices () =
        try
            use engine = new MiniAudioEngine()
            engine.PlaybackDevices |> Seq.map (fun d -> d.Name) |> Seq.toArray
        with ex ->
            printfn "Audio device list error: %s" ex.Message
            [||]

    let switchDevice (deviceName: string) =
        match state with
        | Some s ->
            let previous = s.DeviceName
            stop ()
            match start deviceName with
            | Ok () -> Ok()
            | Error message ->
                // Try to recover the previous working output rather than
                // leaving the server silently without audio.
                match start previous with
                | Ok () -> Error $"No se pudo cambiar a '{deviceName}': {message}. Se restauró '{previous}'."
                | Error _ -> Error $"No se pudo cambiar a '{deviceName}': {message}. No hay salida de audio activa."
        | None -> Error "El motor de audio no está iniciado"

    let writeAudio (data: ReadOnlySpan<float32>) =
        match state with
        | Some s ->
            // Copy before the lock: byref-like values cannot be captured by a
            // closure in F#.
            let copy = data.ToArray()
            try
                lock writeGate (fun () ->
                    s.Provider.AddSamples(ReadOnlySpan<float32>(copy))
                    AudioRecorder.writeSamples(ReadOnlySpan<float32>(copy)))
            with ex -> printfn "Audio write error: %s" ex.Message
        | None -> ()
