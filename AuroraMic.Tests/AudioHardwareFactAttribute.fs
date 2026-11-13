module AuroraMic.Tests.AudioHardwareFactAttribute

open SoundFlow.Backends.MiniAudio

/// Returns true if audio playback hardware is available
let hasAudioHardware () =
    try
        use engine = new MiniAudioEngine()
        engine.PlaybackDevices |> Seq.length > 0
    with _ -> false
