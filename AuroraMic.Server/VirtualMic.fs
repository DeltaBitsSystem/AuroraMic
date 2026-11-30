namespace AuroraMic.Server

open System
open System.Diagnostics
open System.Threading.Tasks

/// One-click virtual microphone.
///
/// Linux (PulseAudio/PipeWire): creates a null sink, a remapped source and
/// makes the source the default input. This is the only platform where the
/// whole flow can be completed without installing a third-party driver.
///
/// Windows/macOS: detects VB-Cable / BlackHole and points the user (and the
/// server output) at the right device. Kernel audio drivers cannot be
/// installed safely from a desktop app.
module VirtualMic =

    type Status =
        { /// Platform has a virtual-audio path (PulseAudio or a known driver).
          Supported: bool
          /// The virtual cable itself was detected (pactl, VB-Cable, BlackHole).
          DriverAvailable: bool
          /// AuroraMic is currently routed through the virtual cable.
          Enabled: bool
          /// Playback device that carries AuroraMic audio.
          RoutingDevice: string option
          /// Input that the target app must select (CABLE Output, BlackHole...).
          SourceName: string option
          Message: string }

    type CommandResult =
        { ExitCode: int
          StdOut: string
          StdErr: string }

    type Runner = string -> string list -> CommandResult

    let sinkName = "AuroraMicInput"
    let sourceName = "AuroraMicMic"
    let sinkDescription = "AuroraMic Virtual Microphone"
    let sourceDescription = "AuroraMic Microphone"

    let private containsToken (token: string) (text: string) =
        text.Split([| ' '; '\t'; '\n'; '\r' |], StringSplitOptions.RemoveEmptyEntries)
        |> Array.exists ((=) token)

    /// Parse `pactl list short modules` output. A module line looks like:
    /// 536870916  module-null-sink  sink_name=PhoneInput sink_properties=...
    let parseModuleIds (modulesText: string) (kind: string) (key: string) (value: string) : int list =
        if String.IsNullOrWhiteSpace modulesText then
            []
        else
            modulesText.Split([| '\n'; '\r' |], StringSplitOptions.RemoveEmptyEntries)
            |> Array.choose (fun line ->
                let fields = line.Split('\t')
                if fields.Length >= 3 && fields.[1].Trim() = kind && containsToken $"{key}={value}" fields.[2] then
                    match Int32.TryParse(fields.[0].Trim()) with
                    | true, id -> Some id
                    | _ -> None
                else
                    None)
            |> Array.toList

    /// Parse `pactl list short sources`; second tab-separated field is the name.
    let sourceExists (sourcesText: string) (name: string) =
        if String.IsNullOrWhiteSpace sourcesText then false
        else
            sourcesText.Split([| '\n'; '\r' |], StringSplitOptions.RemoveEmptyEntries)
            |> Array.exists (fun line ->
                let fields = line.Split('\t')
                fields.Length >= 2 && fields.[1].Trim() = name)

    let isVirtualDeviceName (name: string) =
        if String.IsNullOrWhiteSpace name then false
        else
            let lower = name.ToLowerInvariant()
            lower.Contains "auroramic"
            || lower.Contains "cable input"
            || lower.Contains "blackhole"

    let findPlaybackDevice (outputs: string list) =
        outputs
        |> List.tryFind (fun name ->
            name.IndexOf("AuroraMic", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf(sinkDescription, StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf(sinkName, StringComparison.OrdinalIgnoreCase) >= 0)
        |> Option.orElse
            (outputs
             |> List.tryFind (fun name ->
                 name.IndexOf("CABLE Input", StringComparison.OrdinalIgnoreCase) >= 0
                 || name.IndexOf("BlackHole", StringComparison.OrdinalIgnoreCase) >= 0))

    let private runProcess (file: string) (args: string list) : CommandResult =
        try
            let info = ProcessStartInfo()
            info.FileName <- file
            info.RedirectStandardOutput <- true
            info.RedirectStandardError <- true
            info.UseShellExecute <- false
            info.CreateNoWindow <- true
            for arg in args do
                info.ArgumentList.Add arg

            use proc = new Process()
            proc.StartInfo <- info
            if not (proc.Start()) then
                { ExitCode = -1; StdOut = ""; StdErr = $"Could not start {file}" }
            else
                let stdout = proc.StandardOutput.ReadToEndAsync()
                let stderr = proc.StandardError.ReadToEndAsync()
                if not (proc.WaitForExit 5000) then
                    try proc.Kill(true) with _ -> ()
                    { ExitCode = -1; StdOut = ""; StdErr = $"{file} timed out" }
                else
                    let outText = stdout.GetAwaiter().GetResult()
                    let errText = stderr.GetAwaiter().GetResult()
                    { ExitCode = proc.ExitCode; StdOut = outText; StdErr = errText }
        with ex ->
            { ExitCode = -1; StdOut = ""; StdErr = ex.Message }

    let private ok (result: CommandResult) = result.ExitCode = 0

    let private runPactl (runner: Runner) (args: string list) = runner "pactl" args

    let private linuxStatus (runner: Runner) : Status =
        let info = runPactl runner [ "info" ]
        if not (ok info) then
            { Supported = false
              DriverAvailable = false
              Enabled = false
              RoutingDevice = None
              SourceName = None
              Message = "PulseAudio/PipeWire no está disponible (pactl)." }
        else
            let modules = runPactl runner [ "list"; "short"; "modules" ]
            let sources = runPactl runner [ "list"; "short"; "sources" ]
            let sinkIds = parseModuleIds modules.StdOut "module-null-sink" "sink_name" sinkName
            let sourceIds = parseModuleIds modules.StdOut "module-remap-source" "source_name" sourceName
            let enabled = not sinkIds.IsEmpty && not sourceIds.IsEmpty && sourceExists sources.StdOut sourceName

            { Supported = true
              DriverAvailable = true
              Enabled = enabled
              RoutingDevice = Some sinkDescription
              SourceName = Some sourceDescription
              Message =
                if enabled then "Micrófono virtual activo: las apps pueden usar \"AuroraMic Microphone\"."
                else "Activa el micrófono virtual para que Discord/OBS/DAW reciban el audio del teléfono." }

    /// Name the target application must select as its input.
    let virtualInputName (routingDevice: string) =
        let lower = routingDevice.ToLowerInvariant()
        if lower.Contains "blackhole" then "BlackHole 2ch"
        elif lower.Contains "cable" then "CABLE Output"
        else sourceDescription

    let private driverStatus (outputs: string list) : Status =
        let routing = findPlaybackDevice outputs
        match routing with
        | Some device ->
            { Supported = true
              DriverAvailable = true
              Enabled = false
              RoutingDevice = Some device
              SourceName = Some(virtualInputName device)
              Message =
                if OperatingSystem.IsWindows() then
                    $"VB-Cable detectado ({device}). Activa y elegí CABLE Output en Discord/OBS."
                else
                    $"Driver virtual detectado ({device}). Activa y elegí BlackHole 2ch en la app de destino." }
        | None ->
            let hint =
                if OperatingSystem.IsWindows() then
                    "Windows necesita VB-Cable para que otras apps vean el micrófono. Es gratis y se instala una vez; después reiniciá Windows."
                elif OperatingSystem.IsMacOS() then
                    "macOS necesita BlackHole 2ch para que otras apps vean el micrófono. Es gratis y se instala una vez."
                else
                    "Instala un dispositivo de audio virtual."
            { Supported = true
              DriverAvailable = false
              Enabled = false
              RoutingDevice = None
              SourceName = None
              Message = hint }

    let detectWith (runner: Runner) (outputs: string list) : Status =
        if OperatingSystem.IsLinux() then linuxStatus runner
        else driverStatus outputs

    let private resolveRoutingDevice (status: Status) (outputs: string list) =
        if status.Enabled then
            let actual =
                findPlaybackDevice outputs
                |> Option.orElse status.RoutingDevice
            { status with RoutingDevice = actual }
        else
            status

    let detect () =
        let outputs = AudioOutputs.list() |> Array.toList
        detectWith runProcess outputs |> fun status -> resolveRoutingDevice status outputs

    let private getDefaultSource (runner: Runner) =
        let result = runPactl runner [ "get-default-source" ]
        if ok result then Some(result.StdOut.Trim()) else None

    /// Enable the virtual mic. Returns the previous default source so it can be
    /// restored when the user disables the feature.
    let enableWith (runner: Runner) (outputs: string list) : Result<Status * string option, string> =
        if not (OperatingSystem.IsLinux()) then
            let status = driverStatus outputs
            if status.DriverAvailable then Ok(status, None)
            else Error status.Message
        else
            let info = runPactl runner [ "info" ]
            if not (ok info) then
                Error "PulseAudio/PipeWire no está disponible (pactl)."
            else
                let previous = getDefaultSource runner
                let modules = runPactl runner [ "list"; "short"; "modules" ]
                let sources = runPactl runner [ "list"; "short"; "sources" ]
                let sinkIds = parseModuleIds modules.StdOut "module-null-sink" "sink_name" sinkName
                let sourceIds = parseModuleIds modules.StdOut "module-remap-source" "source_name" sourceName
                let created = ResizeArray<int>()

                let fail message =
                    // Roll back only what this call created; leave modules the
                    // user already had.
                    for id in created do
                        runPactl runner [ "unload-module"; string id ] |> ignore
                    Error message

                let ensureSink =
                    if not sinkIds.IsEmpty then Ok()
                    else
                        let result =
                            runPactl runner
                                [ "load-module"
                                  "module-null-sink"
                                  $"sink_name={sinkName}"
                                  $"sink_properties=device.description={sinkDescription}" ]
                        match Int32.TryParse(result.StdOut.Trim()) with
                        | true, id when ok result ->
                            created.Add id
                            Ok()
                        | _ -> Error(result.StdErr.Trim())

                let ensureSource =
                    if not sourceIds.IsEmpty then Ok()
                    else
                        let result =
                            runPactl runner
                                [ "load-module"
                                  "module-remap-source"
                                  $"master={sinkName}.monitor"
                                  $"source_name={sourceName}"
                                  $"source_properties=device.description={sourceDescription}" ]
                        match Int32.TryParse(result.StdOut.Trim()) with
                        | true, id when ok result ->
                            created.Add id
                            Ok()
                        | _ -> Error(result.StdErr.Trim())

                match ensureSink, ensureSource with
                | Ok(), Ok() ->
                    let setDefault = runPactl runner [ "set-default-source"; sourceName ]
                    if not (ok setDefault) then
                        fail (if String.IsNullOrWhiteSpace setDefault.StdErr then "No se pudo seleccionar el micrófono virtual." else setDefault.StdErr.Trim())
                    else
                        let verifySources = runPactl runner [ "list"; "short"; "sources" ]
                        if not (sourceExists verifySources.StdOut sourceName) then
                            fail "El micrófono virtual no aparece en PulseAudio."
                        else
                            let status =
                                { Supported = true
                                  DriverAvailable = true
                                  Enabled = true
                                  RoutingDevice = Some sinkDescription
                                  SourceName = Some sourceDescription
                                  Message = "Micrófono virtual activo. Selecciona \"AuroraMic Microphone\" en la app de destino." }
                            Ok(status, previous)
                | Error message, _ -> fail message
                | _, Error message -> fail message

    let enable () =
        let before = AudioOutputs.list() |> Array.toList
        match enableWith runProcess before with
        | Ok (status, previous) ->
            let status = { status with Enabled = true }
            // The sink only appears in the playback list after the module is
            // loaded. PipeWire may register it asynchronously, so retry briefly
            // before falling back to the description.
            let rec snapshot attempts =
                let outputs = AudioOutputs.list() |> Array.toList
                if OperatingSystem.IsLinux()
                   && findPlaybackDevice outputs |> Option.isNone
                   && attempts < 5 then
                    Threading.Thread.Sleep 100
                    snapshot (attempts + 1)
                else
                    outputs

            let after = snapshot 0
            Ok(resolveRoutingDevice status after, previous)
        | Error message -> Error message

    /// Disable the virtual mic and restore the previous default source.
    let disableWith (runner: Runner) (previousDefaultSource: string) : Result<unit, string> =
        if not (OperatingSystem.IsLinux()) then
            Ok()
        else
            let info = runPactl runner [ "info" ]
            if not (ok info) then Error "PulseAudio/PipeWire no está disponible (pactl)."
            else
                let modules = runPactl runner [ "list"; "short"; "modules" ]
                let ids =
                    parseModuleIds modules.StdOut "module-remap-source" "source_name" sourceName
                    @ parseModuleIds modules.StdOut "module-null-sink" "sink_name" sinkName

                let mutable failure = None
                for id in ids do
                    let result = runPactl runner [ "unload-module"; string id ]
                    if not (ok result) && failure.IsNone then
                        failure <- Some(if String.IsNullOrWhiteSpace result.StdErr then $"No se pudo descargar el módulo {id}." else result.StdErr.Trim())

                if not (String.IsNullOrWhiteSpace previousDefaultSource) then
                    runPactl runner [ "set-default-source"; previousDefaultSource ] |> ignore

                match failure with
                | Some message -> Error message
                | None -> Ok()

    let disable previousDefaultSource = disableWith runProcess previousDefaultSource

    /// Returns true when the current audio output should be changed to the
    /// routing device after enabling.
    let shouldSwitchOutput (status: Status) = status.Enabled && status.RoutingDevice.IsSome
