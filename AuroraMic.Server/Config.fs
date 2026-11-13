namespace AuroraMic.Server

open System
open System.IO
open AuroraMic.Shared

module Config =

    type Settings =
        { Port: int
          OutputDevice: string
          Volume: float32
          AutoRecord: bool
          RecordingsPath: string
          /// Whether the one-click virtual microphone was enabled last time.
          VirtualMicEnabled: bool
          /// PulseAudio source that was default before AuroraMic changed it.
          PreviousDefaultSource: string }

    let defaults =
        { Port = 50006
          OutputDevice = ""
          Volume = 1.0f
          AutoRecord = false
          RecordingsPath = "recordings"
          VirtualMicEnabled = false
          PreviousDefaultSource = "" }

    /// AppImage/Windows/macOS installs must not write next to the binary
    /// (it may be read-only). Tests and power users can override the directory.
    let configDirectory () =
        match Environment.GetEnvironmentVariable "AURORAMIC_CONFIG_DIR" with
        | null | "" ->
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "AuroraMic")
        | custom -> custom

    let defaultPath = Path.Combine(configDirectory (), "settings.json")

    let private normalize (settings: Settings) =
        let output =
            if obj.ReferenceEquals(settings.OutputDevice, null) then defaults.OutputDevice
            else settings.OutputDevice

        let recordings =
            if String.IsNullOrWhiteSpace settings.RecordingsPath then defaults.RecordingsPath
            else settings.RecordingsPath

        let volume =
            if Single.IsNaN settings.Volume || Single.IsInfinity settings.Volume then defaults.Volume
            else Math.Clamp(settings.Volume, 0.0f, 2.0f)

        { settings with
            OutputDevice = output
            RecordingsPath = recordings
            Volume = volume
            PreviousDefaultSource =
                if obj.ReferenceEquals(settings.PreviousDefaultSource, null) then ""
                else settings.PreviousDefaultSource }

    let loadFromFile (filePath: string) =
        try
            if not (File.Exists filePath) then
                defaults
            else
                let json = File.ReadAllText filePath

                match JsonUtil.tryParseDocument json with
                | None -> defaults
                | Some document ->
                    use document = document
                    let root = document.RootElement

                    { Port = JsonUtil.tryInt "Port" root |> Option.defaultValue defaults.Port
                      OutputDevice =
                        JsonUtil.tryString "OutputDevice" root
                        |> Option.defaultValue defaults.OutputDevice
                      Volume =
                        JsonUtil.tryFloat "Volume" root
                        |> Option.defaultValue defaults.Volume
                      AutoRecord =
                        JsonUtil.tryBool "AutoRecord" root
                        |> Option.defaultValue defaults.AutoRecord
                      RecordingsPath =
                        JsonUtil.tryString "RecordingsPath" root
                        |> Option.defaultValue defaults.RecordingsPath
                      VirtualMicEnabled =
                        JsonUtil.tryBool "VirtualMicEnabled" root
                        |> Option.defaultValue defaults.VirtualMicEnabled
                      PreviousDefaultSource =
                        JsonUtil.tryString "PreviousDefaultSource" root
                        |> Option.defaultValue defaults.PreviousDefaultSource }
                    |> normalize
        with ex ->
            printfn "Config load error: %s" ex.Message
            defaults

    let saveToFile (filePath: string) (settings: Settings) =
        try
            let settings = normalize settings

            match Path.GetDirectoryName filePath |> Option.ofObj with
            | Some directory when not (String.IsNullOrWhiteSpace directory) ->
                Directory.CreateDirectory(directory) |> ignore
            | _ -> ()

            let volume = settings.Volume.ToString("R", System.Globalization.CultureInfo.InvariantCulture)
            let autoRecord = settings.AutoRecord.ToString().ToLowerInvariant()
            let virtualMic = settings.VirtualMicEnabled.ToString().ToLowerInvariant()

            let json =
                String.concat
                    "\n"
                    [ "{"
                      $"  \"Port\": {settings.Port},"
                      $"  \"OutputDevice\": {JsonUtil.quote settings.OutputDevice},"
                      $"  \"Volume\": {volume},"
                      $"  \"AutoRecord\": {autoRecord},"
                      $"  \"RecordingsPath\": {JsonUtil.quote settings.RecordingsPath},"
                      $"  \"VirtualMicEnabled\": {virtualMic},"
                      $"  \"PreviousDefaultSource\": {JsonUtil.quote settings.PreviousDefaultSource}"
                      "}" ]

            let tmp = filePath + ".tmp"
            File.WriteAllText(tmp, json)
            File.Move(tmp, filePath, true)
        with ex -> printfn "Config save error: %s" ex.Message

    let load () =
        if File.Exists defaultPath then
            loadFromFile defaultPath
        else
            // v2 and earlier wrote settings.json next to the executable.
            // Migrate once instead of silently losing the user's devices.
            let legacy = Path.Combine(Directory.GetCurrentDirectory(), "settings.json")
            if File.Exists legacy then
                let migrated = loadFromFile legacy
                saveToFile defaultPath migrated
                migrated
            else
                loadFromFile defaultPath

    let save (settings: Settings) = saveToFile defaultPath settings

    /// Expand `~` so the default recordings path works from any working dir.
    let resolveRecordingsPath (path: string) =
        if String.IsNullOrWhiteSpace path then Path.Combine(configDirectory (), "recordings")
        elif path.StartsWith "~" then
            let home = Environment.GetFolderPath Environment.SpecialFolder.UserProfile
            Path.Combine(home, path.TrimStart('~', '/', '\\'))
        elif Path.IsPathRooted path then path
        else Path.Combine(configDirectory (), path)
