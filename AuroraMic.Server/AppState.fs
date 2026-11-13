namespace AuroraMic.Server

open System
open Elmish
open AuroraMic.Shared

module AppState =

    let private log (message: string) =
        printfn "[%s] %s" (DateTime.Now.ToString("HH:mm:ss.fff")) message

    let private emptyStats =
        { PacketsReceived = 0L
          PacketsLost = 0L
          PacketsLate = 0L
          PacketsDuplicate = 0L
          PacketsReordered = 0L
          RejectedPackets = 0L
          ConcealedSamples = 0L
          BufferedSamples = 0
          LastPacketAgeMs = -1
          ClientIp = None }

    let private settingsOf (state: State) : Config.Settings =
        { Port = state.Port
          OutputDevice = state.SelectedOutput
          Volume = state.Volume
          AutoRecord = state.AutoRecord
          RecordingsPath = state.RecordingsPath
          VirtualMicEnabled = state.VirtualMicEnabled
          PreviousDefaultSource = state.PreviousDefaultSource }

    let private persist (state: State) = Config.save (settingsOf state)

    let init () : State * Cmd<Msg> =
        log "AppState.init"
        let settings = Config.load ()
        let outputs = AudioOutputs.list () |> Array.toList
        let ips = NetworkInfo.localIPv4 () |> Array.toList
        let license = Licensing.evaluate ()
        let virtualMic = VirtualMic.detect ()

        let initialUpdate =
            if not (Updater.isSupported ()) then UpdatesUnsupported
            else
                match Updater.downloadedVersion () with
                | Some version -> UpdateReady version
                | None -> UpToDate

        let validOutput =
            if outputs |> List.contains settings.OutputDevice then settings.OutputDevice
            elif settings.VirtualMicEnabled then
                VirtualMic.findPlaybackDevice outputs
                |> Option.defaultWith (fun () -> if outputs.IsEmpty then "" else outputs.Head)
            elif not outputs.IsEmpty then outputs.Head
            else ""

        let state: State =
            { Status = Stopped
              Port = settings.Port
              SelectedOutput = validOutput
              Volume = settings.Volume
              ErrorMsg = ""
              RmsLevel = 0.0f
              PeakLevel = 0.0f
              Network = emptyStats
              RecordingStatus = NotRecording
              RecordingFileSize = 0L
              AutoRecord = settings.AutoRecord
              RecordingsPath = Config.resolveRecordingsPath settings.RecordingsPath
              VirtualMic = virtualMic
              VirtualMicEnabled = settings.VirtualMicEnabled
              PreviousDefaultSource = settings.PreviousDefaultSource
              License = license
              LicenseKeyInput = ""
              LocalIps = ips
              AvailableOutputs = outputs
              AppVersion = Updater.currentVersion ()
              Update = initialUpdate
              Page = HomePage
              Toasts = [] }

        let autoStart =
            match Environment.GetEnvironmentVariable "AURORAMIC_AUTOSTART" with
            | null -> false
            | value -> value = "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase)

        let updateCheck =
            match initialUpdate with
            | UpToDate -> Cmd.ofMsg (Update (CheckForUpdate false))
            | _ -> Cmd.none

        log $"AppState.init done (autostart={autoStart}, version={state.AppVersion}, update={initialUpdate})"
        state,
        Cmd.batch [ (if autoStart then Cmd.ofMsg (Server Start) else Cmd.none); updateCheck ]

    let private handleStartRecording (state: State) : State * Cmd<Msg> =
        // Re-evaluate so an expired trial is caught even if the app stayed open.
        let state = { state with License = Licensing.evaluate () }
        if not (Licensing.isPro state.License) then
            let next = { state with ErrorMsg = "La grabación es una función Pro. Activa la prueba o una licencia." }
            next, Cmd.ofMsg (ShowToast (ToastWarning, next.ErrorMsg))
        else
            try
                let directory = Config.resolveRecordingsPath state.RecordingsPath
                IO.Directory.CreateDirectory(directory) |> ignore
                let filePath = AudioRecorder.startRecording directory 48000 1
                let next =
                    { state with
                        RecordingStatus = RecordingStatus.Recording DateTime.Now
                        RecordingFileSize = 0L
                        RecordingsPath = directory
                        ErrorMsg = "" }
                next, Cmd.ofMsg (ShowToast (ToastSuccess, "Grabando: " + IO.Path.GetFileName filePath))
            with ex ->
                let next = { state with ErrorMsg = $"No se pudo iniciar la grabación: {ex.Message}" }
                next, Cmd.ofMsg (ShowToast (ToastError, next.ErrorMsg))

    let private handleStopRecording (state: State) : State * Cmd<Msg> =
        match AudioRecorder.stopRecording () with
        | Some path ->
            let next = { state with RecordingStatus = NotRecording; RecordingFileSize = 0L }
            next, Cmd.ofMsg (ShowToast (ToastInfo, "Guardado: " + IO.Path.GetFileName path))
        | None ->
            { state with RecordingStatus = NotRecording; RecordingFileSize = 0L },
            Cmd.ofMsg (ShowToast (ToastWarning, "No había una grabación activa"))

    let private handleServerStart (state: State) : State * Cmd<Msg> =
        log $"handleServerStart begin (status={state.Status})"
        // Make the one-click virtual mic survive a reboot where PulseAudio
        // unloaded the module even though settings said it was enabled.
        let state, vmicError =
            if state.VirtualMicEnabled && not state.VirtualMic.Enabled then
                match VirtualMic.enable () with
                | Ok (status, previous) ->
                    { state with
                        VirtualMic = status
                        PreviousDefaultSource =
                            previous |> Option.defaultValue state.PreviousDefaultSource },
                    None
                | Error message -> state, Some message
            else
                state, None

        match vmicError with
        | Some message ->
            { state with ErrorMsg = $"Micrófono virtual: {message}" },
            Cmd.ofMsg (ShowToast (ToastError, state.ErrorMsg))
        | None ->
            let state =
                if state.VirtualMicEnabled then
                    match VirtualMic.findPlaybackDevice (AudioOutputs.list () |> Array.toList) with
                    | Some routing -> { state with SelectedOutput = routing }
                    | None -> state
                else
                    state

            persist state
            match AudioEngine.start state.SelectedOutput with
            | Error message ->
                { state with ErrorMsg = message }, Cmd.ofMsg (ShowToast (ToastError, message))
            | Ok () ->
                AudioEngine.setVolume state.Volume
                match NetworkServer.start state.Port with
                | Error message ->
                    AudioEngine.stop ()
                    { state with ErrorMsg = message }, Cmd.ofMsg (ShowToast (ToastError, message))
                | Ok () ->
                    Discovery.start state.Port
                    let actualOutput =
                        AudioEngine.currentDevice ()
                        |> Option.defaultValue state.SelectedOutput

                    let running =
                        { state with
                            Status = Running None
                            SelectedOutput = actualOutput
                            ErrorMsg = "" }
                    let startRecording =
                        if running.AutoRecord then
                            let recorded, cmd = handleStartRecording running
                            recorded, Some cmd
                        else
                            running, None

                    match startRecording with
                    | recorded, recordingCmd ->
                        let cmd =
                            match recordingCmd with
                            | Some recording -> Cmd.batch [ Cmd.ofMsg (ShowToast (ToastSuccess, "Servidor iniciado")); Cmd.ofMsg (Server RefreshDevices); recording ]
                            | None -> Cmd.batch [ Cmd.ofMsg (ShowToast (ToastSuccess, "Servidor iniciado")); Cmd.ofMsg (Server RefreshDevices) ]
                        log $"handleServerStart done (device={actualOutput})"
                        recorded, cmd

    let private handleServerStop (state: State) : State * Cmd<Msg> =
        log "AppState.handleServerStop: begin"
        let mutable failure = None

        try
            if state.RecordingStatus <> NotRecording then
                AudioRecorder.stopRecording () |> ignore
        with ex -> failure <- Some $"grabación: {ex.Message}"

        try Discovery.stop () with ex -> failure <- Some $"discovery: {ex.Message}"
        try NetworkServer.stop () with ex -> failure <- Some $"red: {ex.Message}"
        try AudioEngine.stop () with ex -> failure <- Some $"audio: {ex.Message}"

        let newState =
            { state with
                Status = Stopped
                RecordingStatus = NotRecording
                RecordingFileSize = 0L
                Network = emptyStats
                RmsLevel = 0.0f
                PeakLevel = 0.0f
                ErrorMsg = failure |> Option.defaultValue "" }

        log $"AppState.handleServerStop: done (error={failure})"

        match failure with
        | Some message ->
            newState, Cmd.batch [ Cmd.ofMsg (ShowToast (ToastError, $"Servidor detenido con errores: {message}")) ]
        | None ->
            newState, Cmd.ofMsg (ShowToast (ToastInfo, "Servidor detenido"))

    let private handleEnableVirtualMic (state: State) : State * Cmd<Msg> =
        match VirtualMic.enable () with
        | Error message ->
            { state with ErrorMsg = $"Micrófono virtual: {message}" },
            Cmd.ofMsg (ShowToast (ToastError, state.ErrorMsg))
        | Ok (status, previous) ->
            let outputs = AudioOutputs.list () |> Array.toList
            let routing =
                status.RoutingDevice
                |> Option.orElse (VirtualMic.findPlaybackDevice outputs)
                |> Option.defaultValue state.SelectedOutput

            let switched =
                match state.Status with
                | Running _ ->
                    match AudioEngine.switchDevice routing with
                    | Ok () -> Ok outputs
                    | Error message -> Error message
                | Stopped -> Ok outputs

            match switched with
            | Error message ->
                // Keep the app in a coherent stopped state rather than
                // claiming to stream to a device that does not exist.
                Discovery.stop ()
                NetworkServer.stop ()
                AudioEngine.stop ()
                { state with
                    Status = Stopped
                    ErrorMsg = $"No se pudo usar el micrófono virtual: {message}" },
                Cmd.ofMsg (ShowToast (ToastError, state.ErrorMsg))
            | Ok refreshedOutputs ->
                let next =
                    { state with
                        VirtualMic = status
                        VirtualMicEnabled = true
                        PreviousDefaultSource = previous |> Option.defaultValue state.PreviousDefaultSource
                        SelectedOutput = routing
                        AvailableOutputs = refreshedOutputs
                        ErrorMsg = "" }
                persist next
                next, Cmd.ofMsg (ShowToast (ToastSuccess, "Micrófono virtual activo"))

    let private handleActivateLicense (state: State) : State * Cmd<Msg> =
        match Licensing.activate state.LicenseKeyInput with
        | Ok status ->
            { state with License = status; LicenseKeyInput = ""; ErrorMsg = "" },
            Cmd.ofMsg (ShowToast (ToastSuccess, status.Message))
        | Error message ->
            let next = { state with ErrorMsg = message }
            next, Cmd.ofMsg (ShowToast (ToastError, message))

    let private handleExportDiagnostics (state: State) : State * Cmd<Msg> =
        let state = { state with License = Licensing.evaluate () }
        if not (Licensing.isPro state.License) then
            let next = { state with ErrorMsg = "Exportar diagnóstico es una función Pro." }
            next, Cmd.ofMsg (ShowToast (ToastWarning, next.ErrorMsg))
        else
            try
                let directory = Config.configDirectory ()
                IO.Directory.CreateDirectory(directory) |> ignore
                let timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss")
                let path = IO.Path.Combine(directory, $"diagnostics-{timestamp}.txt")
                let stats = state.Network
                let outputDevices = AudioOutputs.list () |> String.concat ", "
                let nowText = DateTime.Now.ToString("O")
                let clientText = stats.ClientIp |> Option.defaultValue "none"

                let content =
                    String.concat
                        "\n"
                        [ $"AuroraMic diagnostics — {nowText}"
                          $"OS: {Environment.OSVersion} / {Runtime.InteropServices.RuntimeInformation.OSDescription}"
                          $"Runtime: {Runtime.InteropServices.RuntimeInformation.FrameworkDescription}"
                          $"Server: {state.Status}"
                          $"Client: {clientText}"
                          $"Port: {state.Port}"
                          $"Volume: {state.Volume}"
                          $"Output: {state.SelectedOutput}"
                          $"Devices: {outputDevices}"
                          $"Packets: received={stats.PacketsReceived} lost={stats.PacketsLost} late={stats.PacketsLate} duplicate={stats.PacketsDuplicate} rejected={stats.RejectedPackets}"
                          $"LastPacketAgeMs: {stats.LastPacketAgeMs}"
                          $"VirtualMic: enabled={state.VirtualMic.Enabled} supported={state.VirtualMic.Supported} message={state.VirtualMic.Message}"
                          $"License: tier={state.License.Tier} trial={state.License.IsTrial} message={state.License.Message}"
                          $"Recording: {state.RecordingStatus} path={state.RecordingsPath}" ]

                IO.File.WriteAllText(path, content)
                let next = { state with ErrorMsg = "" }
                next, Cmd.ofMsg (ShowToast (ToastSuccess, "Diagnóstico guardado: " + path))
            with ex ->
                let next = { state with ErrorMsg = $"No se pudo exportar el diagnóstico: {ex.Message}" }
                next, Cmd.ofMsg (ShowToast (ToastError, next.ErrorMsg))

    let private handleDisableVirtualMic (state: State) : State * Cmd<Msg> =
        match VirtualMic.disable state.PreviousDefaultSource with
        | Error message ->
            { state with ErrorMsg = $"Micrófono virtual: {message}" },
            Cmd.ofMsg (ShowToast (ToastError, state.ErrorMsg))
        | Ok () ->
            let outputs = AudioOutputs.list () |> Array.toList
            let fallback =
                outputs
                |> List.tryFind (fun device -> not (VirtualMic.isVirtualDeviceName device))
                |> Option.defaultValue (if outputs.IsEmpty then "" else outputs.Head)

            let switched =
                match state.Status with
                | Running _ when VirtualMic.isVirtualDeviceName state.SelectedOutput ->
                    match AudioEngine.switchDevice fallback with
                    | Ok () -> Ok()
                    | Error message -> Error message
                | _ -> Ok()

            match switched with
            | Error message ->
                Discovery.stop ()
                NetworkServer.stop ()
                AudioEngine.stop ()
                { state with
                    Status = Stopped
                    ErrorMsg = $"No se pudo restaurar la salida de audio: {message}" },
                Cmd.ofMsg (ShowToast (ToastError, state.ErrorMsg))
            | Ok () ->
                let next =
                    { state with
                        VirtualMic = VirtualMic.detect ()
                        VirtualMicEnabled = false
                        PreviousDefaultSource = ""
                        SelectedOutput =
                            if VirtualMic.isVirtualDeviceName state.SelectedOutput then fallback
                            else state.SelectedOutput
                        AvailableOutputs = outputs
                        ErrorMsg = "" }
                persist next
                next, Cmd.ofMsg (ShowToast (ToastInfo, "Micrófono virtual desactivado"))

    /// Downloads in the background. Velopack reports every percent; only
    /// changes are dispatched so the UI re-renders at most ~100 times.
    let private downloadUpdate (version: string) : Cmd<Msg> =
        Cmd.ofEffect (fun dispatch ->
            let mutable last = -1
            let onProgress percent =
                if percent <> last then
                    last <- percent
                    dispatch (Update (UpdateProgress (version, percent)))

            async {
                try
                    let! downloaded = Updater.download onProgress
                    dispatch (Update (UpdateDownloaded downloaded))
                with ex ->
                    dispatch (Update (UpdateError (ex.Message, false)))
            }
            |> Async.Start)

    let private handleUpdate (msg: UpdateMsg) (state: State) : State * Cmd<Msg> =
        match msg with
        | CheckForUpdate manual ->
            match state.Update with
            | UpdatesUnsupported ->
                state,
                (if manual then
                     Cmd.ofMsg (ShowToast (ToastInfo, "Esta copia no se instaló con el instalador, así que no se actualiza sola. Descargá la última versión desde GitHub."))
                 else Cmd.none)
            // Never start a second check or download on top of the first.
            | CheckingForUpdate
            | DownloadingUpdate _
            | UpdateReady _ -> state, Cmd.none
            | UpToDate
            | UpdateFailed _ ->
                { state with Update = CheckingForUpdate },
                Cmd.OfAsync.either
                    Updater.check
                    ()
                    (function
                     | Some version -> Update (UpdateFound (version, manual))
                     | None -> Update (NoUpdateFound manual))
                    (fun ex -> Update (UpdateError (ex.Message, manual)))
        | UpdateFound (version, manual) ->
            { state with Update = DownloadingUpdate (version, 0) },
            Cmd.batch [
                downloadUpdate version
                (if manual then Cmd.ofMsg (ShowToast (ToastInfo, $"Descargando AuroraMic {version}…")) else Cmd.none) ]
        | NoUpdateFound manual ->
            { state with Update = UpToDate },
            (if manual then Cmd.ofMsg (ShowToast (ToastSuccess, $"Ya tenés la última versión ({state.AppVersion}).")) else Cmd.none)
        | UpdateProgress (version, percent) ->
            match state.Update with
            | DownloadingUpdate _ -> { state with Update = DownloadingUpdate (version, percent) }, Cmd.none
            | _ -> state, Cmd.none
        | UpdateDownloaded version ->
            { state with Update = UpdateReady version },
            Cmd.ofMsg (ShowToast (ToastSuccess, $"AuroraMic {version} está lista. Se instala al reiniciar."))
        | UpdateError (message, manual) ->
            log $"update error: {message}"
            { state with Update = UpdateFailed message },
            (if manual then Cmd.ofMsg (ShowToast (ToastWarning, $"No se pudo buscar actualizaciones: {message}")) else Cmd.none)
        | RestartToUpdate ->
            match state.Update with
            | UpdateReady _ ->
                // Stop recording first so the WAV header is finalized.
                if state.RecordingStatus <> NotRecording then
                    AudioRecorder.stopRecording () |> ignore
                SystemTray.prepareForExit ()
                Updater.applyAndRestart ()
                state, Cmd.none
            | _ -> state, Cmd.none

    let update (msg: Msg) (state: State) : State * Cmd<Msg> =
        match msg with
        | Update updateMsg -> handleUpdate updateMsg state
        | Server serverMsg ->
            match serverMsg with
            | Start ->
                // Start is idempotent: repeated/queued commands must not kill
                // the socket and strand a phone that already handshook.
                if state.Status <> Stopped && NetworkServer.isRunning () then
                    log "handleServerStart ignored: already running"
                    state, Cmd.none
                else
                    handleServerStart state
            | Toggle ->
                // FuncUI can keep a stale onClick closure across renders.
                // Decide from the reducer's current state, never the closure.
                match state.Status with
                | Stopped -> handleServerStart state
                | Running _ -> handleServerStop state
            | Stop -> handleServerStop state
            | SetPort port ->
                let next = { state with Port = port }
                persist next
                next, Cmd.none
            | SetOutputDevice device ->
                let switched =
                    match state.Status with
                    | Running _ when device <> state.SelectedOutput ->
                        match AudioEngine.switchDevice device with
                        | Ok () -> Ok()
                        | Error message -> Error message
                    | _ -> Ok()

                match switched with
                | Ok () ->
                    let next = { state with SelectedOutput = device; ErrorMsg = "" }
                    persist next
                    next, Cmd.none
                | Error message ->
                    { state with ErrorMsg = message }, Cmd.ofMsg (ShowToast (ToastError, message))
            | SetVolume volume ->
                AudioEngine.setVolume volume
                let next = { state with Volume = volume }
                persist next
                next, Cmd.none
            | EnableVirtualMic -> handleEnableVirtualMic state
            | DisableVirtualMic -> handleDisableVirtualMic state
            | ToggleVirtualMic ->
                if state.VirtualMicEnabled && state.VirtualMic.Enabled then
                    handleDisableVirtualMic state
                else
                    handleEnableVirtualMic state
            | RescanVirtualMic ->
                let status = VirtualMic.detect ()
                let message =
                    if status.DriverAvailable then
                        if OperatingSystem.IsWindows() then "VB-Cable detectado. Ya podés activar el micrófono virtual."
                        elif OperatingSystem.IsMacOS() then "BlackHole detectado. Ya podés activar el micrófono virtual."
                        else "Micrófono virtual disponible."
                    else
                        status.Message
                { state with
                    VirtualMic = status
                    ErrorMsg = if status.DriverAvailable then "" else message },
                Cmd.ofMsg (ShowToast ((if status.DriverAvailable then ToastSuccess else ToastWarning), message))
            | ExportDiagnostics -> handleExportDiagnostics state
            | RefreshDevices ->
                let outputs = AudioOutputs.list () |> Array.toList
                let ips = NetworkInfo.localIPv4 () |> Array.toList
                state, Cmd.ofMsg (DevicesLoaded (outputs, ips))
        | Recording recordingMsg ->
            match recordingMsg with
            | StartRecording -> handleStartRecording state
            | StopRecording -> handleStopRecording state
            | ToggleRecording ->
                match state.RecordingStatus with
                | NotRecording -> handleStartRecording state
                | RecordingStatus.Recording _ -> handleStopRecording state
            | SetAutoRecord auto ->
                let next = { state with AutoRecord = auto }
                persist next
                next, Cmd.none
            | ToggleAutoRecord ->
                let next = { state with AutoRecord = not state.AutoRecord }
                persist next
                next, Cmd.none
        | License licenseMsg ->
            match licenseMsg with
            | SetInput key -> { state with LicenseKeyInput = key }, Cmd.none
            | ActivateCurrent -> handleActivateLicense state
            | Activate key ->
                match Licensing.activate key with
                | Ok status ->
                    { state with License = status; LicenseKeyInput = ""; ErrorMsg = "" },
                    Cmd.ofMsg (ShowToast (ToastSuccess, status.Message))
                | Error message ->
                    let next = { state with ErrorMsg = message }
                    next, Cmd.ofMsg (ShowToast (ToastError, message))
            | Deactivate ->
                let status = Licensing.deactivate ()
                { state with License = status }, Cmd.ofMsg (ShowToast (ToastInfo, status.Message))
            | Refresh ->
                { state with License = Licensing.evaluate () }, Cmd.none
        | ShowToast (kind, message) ->
            let toast = { Kind = kind; Message = message; Timestamp = DateTime.Now }
            let toasts = toast :: state.Toasts |> List.truncate 5
            { state with Toasts = toasts }, Cmd.none
        | DismissToast timestamp ->
            let toasts = state.Toasts |> List.filter (fun t -> t.Timestamp <> timestamp)
            { state with Toasts = toasts }, Cmd.none
        | ExpireToasts now ->
            let lifetime (toast: Toast) =
                match toast.Kind with
                | ToastError -> TimeSpan.FromSeconds 10.0
                | ToastWarning -> TimeSpan.FromSeconds 7.0
                | ToastSuccess | ToastInfo -> TimeSpan.FromSeconds 4.0
            let alive = state.Toasts |> List.filter (fun t -> now - t.Timestamp < lifetime t)
            if alive.Length = state.Toasts.Length then state, Cmd.none
            else { state with Toasts = alive }, Cmd.none
        | Navigate page -> { state with Page = page }, Cmd.none
        | ClearError -> { state with ErrorMsg = "" }, Cmd.none
        | Tick ->
            let stats = NetworkServer.stats ()
            let rms = AudioEngine.rmsLevel ()
            let peak = AudioEngine.peakLevel ()
            let clientIp = NetworkServer.lastClientIp ()
            let status = match state.Status with Running _ -> Running clientIp | other -> other
            let size = AudioRecorder.currentSize ()
            { state with
                RmsLevel = rms
                PeakLevel = peak
                Network = stats
                Status = status
                RecordingFileSize = size },
            Cmd.none
        | DevicesLoaded (outputs, ips) ->
            let validOutput =
                if outputs |> List.contains state.SelectedOutput then state.SelectedOutput
                elif state.VirtualMicEnabled then
                    VirtualMic.findPlaybackDevice outputs
                    |> Option.defaultWith (fun () -> if outputs.IsEmpty then "" else outputs.Head)
                elif not outputs.IsEmpty then outputs.Head
                else ""

            { state with
                AvailableOutputs = outputs
                LocalIps = ips
                SelectedOutput = validOutput },
            Cmd.none
