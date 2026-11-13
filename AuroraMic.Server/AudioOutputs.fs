namespace AuroraMic.Server

open SoundFlow.Backends.MiniAudio

module AudioOutputs =
    let list() =
        try
            use engine = new MiniAudioEngine()
            engine.PlaybackDevices |> Seq.map _.Name |> Seq.toArray
        with ex -> printfn "Audio device list error: %s" ex.Message; [||]
