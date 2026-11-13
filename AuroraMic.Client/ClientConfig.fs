namespace AuroraMic.Client

open System
open System.IO
open System.Text.Json

module ClientConfig =

    type Settings =
        { LastServerIp: string
          LastServerPort: int
          /// WebRTC noise suppression + AGC. Enabled by default; the audio
          /// pipeline falls back to passthrough if the native module is absent.
          NoiseSuppression: bool
          }

    let defaults =
        { LastServerIp = ""
          LastServerPort = 50006
          NoiseSuppression = true }

    let configDirectory () =
        match Environment.GetEnvironmentVariable "AURORAMIC_CONFIG_DIR" with
        | null | "" ->
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "AuroraMic")
        | custom -> custom

    let defaultPath = Path.Combine(configDirectory (), "client-settings.json")

    let loadFromFile (filePath: string) : Settings =
        try
            if not (File.Exists filePath) then
                defaults
            else
                let json = File.ReadAllText filePath
                if String.IsNullOrWhiteSpace json then defaults
                else
                    use doc = JsonDocument.Parse json
                    let root = doc.RootElement
                    let getString name fallback =
                        match tryGetProperty name root with
                        | Some prop ->
                            match prop.GetString() |> Option.ofObj with
                            | Some value when not (String.IsNullOrWhiteSpace value) -> value
                            | _ -> fallback
                        | None -> fallback
                    let getBool name fallback =
                        match tryGetProperty name root with
                        | Some prop ->
                            match prop.ValueKind with
                            | JsonValueKind.True -> true
                            | JsonValueKind.False -> false
                            | _ -> fallback
                        | None -> fallback
                    let getInt name fallback =
                        match tryGetProperty name root with
                        | Some prop ->
                            match prop.TryGetInt32() with
                            | true, value when value >= 1 && value <= 65535 -> value
                            | _ -> fallback
                        | None -> fallback

                    { LastServerIp = getString "LastServerIp" defaults.LastServerIp
                      LastServerPort = getInt "LastServerPort" defaults.LastServerPort
                      NoiseSuppression = getBool "NoiseSuppression" defaults.NoiseSuppression }
        with ex ->
            printfn "Failed to load client settings: %s" ex.Message
            defaults

    let saveToFile (filePath: string) (settings: Settings) =
        try
            match Path.GetDirectoryName filePath |> Option.ofObj with
            | Some directory when not (String.IsNullOrWhiteSpace directory) ->
                Directory.CreateDirectory(directory) |> ignore
            | _ -> ()

            let json =
                String.concat
                    "\n"
                    [ "{"
                      $"  \"LastServerIp\": {AuroraMic.Shared.JsonUtil.quote settings.LastServerIp},"
                      $"  \"LastServerPort\": {settings.LastServerPort},"
                      $"  \"NoiseSuppression\": {settings.NoiseSuppression.ToString().ToLowerInvariant()}"
                      "}" ]

            let tmp = filePath + ".tmp"
            File.WriteAllText(tmp, json)
            File.Move(tmp, filePath, true)
        with ex -> printfn "Failed to save client settings: %s" ex.Message

    let load () = loadFromFile defaultPath
    let save (settings: Settings) = saveToFile defaultPath settings

    /// Backwards-compatible wrapper used by the existing UI/tests.
    let loadClientSettings () =
        let settings = load ()
        settings.LastServerIp, settings.LastServerPort

    let saveClientSettings (ip: string) (port: int) =
        let current = load ()
        save { current with LastServerIp = ip; LastServerPort = port }
