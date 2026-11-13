namespace AuroraMic.Client

open System
open System.Threading.Tasks
open Avalonia
open Avalonia.Controls
open Avalonia.Controls.ApplicationLifetimes
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Hosts
open Avalonia.FuncUI.Types
open Avalonia.Layout
open Avalonia.Media
open Avalonia.Styling
open Avalonia.Themes.Fluent
open Avalonia.Threading

module MainView =

    let bgMain = "#111827"
    let private bgCard = "#1f2937"
    let private bgInput = "#374151"
    let private textPrimary = "#f3f4f6"
    let private textSecondary = "#9ca3af"
    let private textMuted = "#6b7280"
    let private primary = "#8b5cf6"
    let private success = "#10b981"
    let private warning = "#f59e0b"
    let private danger = "#ef4444"

    let private card (children: IView list) =
        Border.create [
            Border.background bgCard
            Border.cornerRadius 10.0
            Border.padding 14.0
            Border.horizontalAlignment HorizontalAlignment.Stretch
            Border.child (
                StackPanel.create [
                    StackPanel.spacing 8.0
                    StackPanel.children children
                ]
            )
        ] :> IView

    let private sectionTitle (text: string) =
        TextBlock.create [
            TextBlock.text text
            TextBlock.fontSize 14.0
            TextBlock.fontWeight FontWeight.SemiBold
            TextBlock.foreground textPrimary
        ] :> IView

    let private levelBar (level: float32) =
        let percentage = max 0.0f (min 1.0f level) * 100.0f
        let color =
            if percentage < 30.0f then success
            elif percentage < 70.0f then warning
            else danger

        ProgressBar.create [
            ProgressBar.minimum 0.0
            ProgressBar.maximum 1.0
            ProgressBar.value (float (max 0.0f (min 1.0f level)))
            ProgressBar.height 10.0
            ProgressBar.foreground (SolidColorBrush(Color.Parse color))
            ProgressBar.background (SolidColorBrush(Color.Parse bgInput))
        ] :> IView

    let private statusBadge (text: string) (color: string) =
        Border.create [
            Border.background (color + "33")
            Border.cornerRadius 10.0
            Border.padding (10.0, 4.0)
            Border.child (
                TextBlock.create [
                    TextBlock.text text
                    TextBlock.fontSize 10.0
                    TextBlock.fontWeight FontWeight.Bold
                    TextBlock.foreground color
                ]
            )
        ] :> IView

    let view () =
        Component(fun ctx ->
            let settings = ctx.useStateLazy (fun () -> ClientConfig.load ())
            let isRunning = ctx.useState false
            let isConnecting = ctx.useState false
            let serverIp = ctx.useState settings.Current.LastServerIp
            let serverPort = ctx.useState settings.Current.LastServerPort
            let errorMsg = ctx.useState ""
            let connectionLost = ctx.useState false
            let discoveredServers = ctx.useState ([]: DiscoveryListener.DiscoveredServer list)
            let discoveryActive = ctx.useState false
            let tick = ctx.useState 0
            let noiseSuppression = ctx.useState settings.Current.NoiseSuppression
            let availableUpdate = ctx.useState (None: AppUpdate.Available option)
            // None = idle, Some n = downloading (0..100).
            let updateProgress = ctx.useState (None: int option)
            let updateError = ctx.useState ""

            // One check per launch: the phone app is short-lived, and a
            // failure (offline, rate limit) is silent because it is not
            // something the user asked for.
            ctx.useEffect(
                (fun () ->
                    if AppUpdate.isSupported () then
                        async {
                            try
                                let! found = AppUpdate.check ()
                                Dispatcher.UIThread.Post(fun () -> availableUpdate.Set found)
                            with ex ->
                                printfn "Update check failed: %s" ex.Message
                        }
                        |> Async.Start),
                [ EffectTrigger.AfterInit ])

            if not discoveryActive.Current then
                discoveryActive.Set true
                DiscoveryListener.start (fun server ->
                    let current = discoveredServers.Current
                    let exists =
                        current
                        |> List.exists (fun s -> s.Ip = server.Ip && s.Port = server.Port)

                    // Do not re-render for the periodic "LastSeen" refresh;
                    // only when the visible set actually changes.
                    if not exists then
                        discoveredServers.Set (server :: current))

            // Mic meter + connection health. 100 ms is enough for a smooth bar
            // without re-rendering the whole view too often.
            ctx.useEffect(
                (fun () ->
                    let timer = new DispatcherTimer(Interval = TimeSpan.FromMilliseconds 100.0)
                    timer.Tick.Add(fun _ ->
                        if isRunning.Current then
                            tick.Set (tick.Current + 1)
                            connectionLost.Set (not (AndroidMic.connectionHealthy ())))
                    timer.Start()
                    { new IDisposable with
                        member _.Dispose() = timer.Stop() }),
                [ EffectTrigger.AfterInit ])

            // Refresh discovery list (and drop stale entries) once per second.
            ctx.useEffect(
                (fun () ->
                    let timer = new DispatcherTimer(Interval = TimeSpan.FromSeconds 1.0)
                    timer.Tick.Add(fun _ ->
                        if not isRunning.Current then
                            let now = DateTime.UtcNow
                            let fresh =
                                DiscoveryListener.getServers ()
                                |> List.filter (fun s -> (now - s.LastSeen).TotalSeconds < 5.0)
                                |> List.sortBy (fun s -> s.Ip, s.Port)

                            let keys (items: DiscoveryListener.DiscoveredServer list) =
                                items |> List.map (fun s -> s.Ip, s.Port) |> List.sort

                            if keys fresh <> keys discoveredServers.Current then
                                discoveredServers.Set fresh)
                    timer.Start()
                    { new IDisposable with
                        member _.Dispose() = timer.Stop() }),
                [ EffectTrigger.AfterInit ])

            let updateNoiseSuppression enabled =
                noiseSuppression.Set enabled
                let updated = { settings.Current with NoiseSuppression = enabled }
                settings.Set updated
                ClientConfig.save updated

            let start () =
                let ip = serverIp.Current.Trim()
                let port = serverPort.Current
                if String.IsNullOrWhiteSpace ip then
                    errorMsg.Set "Introduce la IP del servidor o elige uno descubierto."
                else
                    isConnecting.Set true
                    errorMsg.Set ""
                    connectionLost.Set false
                    // Negotiation can block up to ~2.5 s on old servers, so run
                    // it off the UI thread and post the result back.
                    Task.Run(fun () ->
                        let result =
                            try
                                AndroidMic.start ip port
                                Ok()
                            with ex -> Error ex.Message
                        Dispatcher.UIThread.Post(fun () ->
                            match result with
                            | Ok () ->
                                isRunning.Set true
                                isConnecting.Set false
                                let updated = { settings.Current with LastServerIp = ip; LastServerPort = port }
                                settings.Set updated
                                ClientConfig.save updated
                            | Error message ->
                                AndroidMic.stop ()
                                isRunning.Set false
                                isConnecting.Set false
                                errorMsg.Set message))
                    |> ignore

            let stop () =
                AndroidMic.stop ()
                isRunning.Set false
                isConnecting.Set false
                connectionLost.Set false
                errorMsg.Set ""

            let installUpdate (update: AppUpdate.Available) =
                updateError.Set ""
                updateProgress.Set (Some 0)
                async {
                    try
                        do! AppUpdate.install update (fun percent ->
                            Dispatcher.UIThread.Post(fun () -> updateProgress.Set (Some percent)))
                        Dispatcher.UIThread.Post(fun () -> updateProgress.Set None)
                    with ex ->
                        Dispatcher.UIThread.Post(fun () ->
                            updateProgress.Set None
                            updateError.Set ex.Message)
                }
                |> Async.Start

            let lost = connectionLost.Current && isRunning.Current

            let statusCard =
                card [
                    StackPanel.create [
                        StackPanel.orientation Orientation.Horizontal
                        StackPanel.spacing 10.0
                        StackPanel.children [
                            Border.create [
                                Border.width 12.0
                                Border.height 12.0
                                Border.cornerRadius 6.0
                                Border.background (
                                    if lost then danger
                                    elif isRunning.Current then success
                                    else textMuted)
                                Border.verticalAlignment VerticalAlignment.Center
                            ] :> IView
                            TextBlock.create [
                                TextBlock.text (
                                    if isConnecting.Current then "Conectando..."
                                    elif lost then "Conexión perdida"
                                    elif isRunning.Current then $"Enviando a {serverIp.Current}:{serverPort.Current}"
                                    else "Micrófono detenido")
                                TextBlock.fontSize 15.0
                                TextBlock.fontWeight FontWeight.SemiBold
                                TextBlock.foreground textPrimary
                                TextBlock.textWrapping TextWrapping.Wrap
                            ] :> IView
                        ]
                    ] :> IView
                    TextBlock.create [
                        TextBlock.text (
                            if lost then "El servidor dejó de responder. Pulsa Detener y vuelve a iniciar, o revisa la WiFi."
                            elif isRunning.Current then "Mantén la app en primer plano o usa el servicio en segundo plano del sistema."
                            else "Pulsa Iniciar micrófono cuando el servidor esté escuchando.")
                        TextBlock.fontSize 11.0
                        TextBlock.foreground textSecondary
                        TextBlock.textWrapping TextWrapping.Wrap
                    ] :> IView
                ]

            let micCard =
                if not isRunning.Current then None
                else
                    Some (
                        card [
                            StackPanel.create [
                                StackPanel.orientation Orientation.Horizontal
                                StackPanel.spacing 8.0
                                StackPanel.children [
                                    sectionTitle "Nivel de micrófono"
                                    let nsLabel =
                                        if not noiseSuppression.Current then "NS OFF"
                                        elif AndroidMic.noiseSuppressionAvailable () then "NS ON"
                                        else "NS FALLBACK"

                                    statusBadge nsLabel (if noiseSuppression.Current then success else textMuted)
                                ]
                            ] :> IView
                            levelBar (AndroidMic.rmsLevel ())
                            TextBlock.create [
                                TextBlock.text $"RMS {AndroidMic.rmsLevel():F2} · Peak {AndroidMic.peakLevel():F2} · Enviados {AndroidMic.packetsSentCount()}"
                                TextBlock.fontSize 10.0
                                TextBlock.foreground textSecondary
                            ] :> IView
                        ])

            let errorCard =
                if String.IsNullOrWhiteSpace errorMsg.Current then None
                else
                    Some (
                        Border.create [
                            Border.background "#7f1d1d"
                            Border.borderBrush danger
                            Border.borderThickness 1.0
                            Border.cornerRadius 8.0
                            Border.padding 10.0
                            Border.child (
                                TextBlock.create [
                                    TextBlock.text errorMsg.Current
                                    TextBlock.fontSize 12.0
                                    TextBlock.foreground "#fecaca"
                                    TextBlock.textWrapping TextWrapping.Wrap
                                ]
                            )
                        ] :> IView)

            let discoveredCard =
                if isRunning.Current then None
                else
                    let servers = discoveredServers.Current

                    let rows =
                        if servers.IsEmpty then
                            [ TextBlock.create [
                                  TextBlock.text "Buscando servidores en la WiFi..."
                                  TextBlock.fontSize 12.0
                                  TextBlock.foreground textMuted
                                  TextBlock.padding (0.0, 10.0)
                              ] :> IView ]
                        else
                            servers
                            |> List.map (fun server ->
                                Button.create [
                                    Button.content $"{server.Ip}:{server.Port}"
                                    Button.background bgInput
                                    Button.foreground textPrimary
                                    Button.padding (12.0, 7.0)
                                    Button.cornerRadius 7.0
                                    Button.height 36.0
                                    Button.fontSize 12.0
                                    Button.horizontalAlignment HorizontalAlignment.Stretch
                                    Button.onClick (fun _ ->
                                        serverIp.Set server.Ip
                                        serverPort.Set server.Port
                                        errorMsg.Set "")
                                ] :> IView)

                    Some (
                        card [
                            sectionTitle "Servidores encontrados"
                            TextBlock.create [
                                TextBlock.text "Toca uno para rellenar la IP y el puerto."
                                TextBlock.fontSize 11.0
                                TextBlock.foreground textSecondary
                            ] :> IView
                            // Fixed height: adding/removing a discovered server
                            // must not move the rest of the form.
                            Border.create [
                                Border.height 72.0
                                Border.clipToBounds true
                                Border.child (
                                    ScrollViewer.create [
                                        ScrollViewer.verticalScrollBarVisibility Avalonia.Controls.Primitives.ScrollBarVisibility.Auto
                                        ScrollViewer.content (
                                            StackPanel.create [
                                                StackPanel.spacing 8.0
                                                StackPanel.children rows
                                            ]
                                        )
                                    ]
                                )
                            ] :> IView
                        ])

            let settingsCard =
                card [
                    sectionTitle "Conexión"
                    TextBlock.create [
                        TextBlock.text "Servidor IP"
                        TextBlock.fontSize 11.0
                        TextBlock.foreground textSecondary
                    ] :> IView
                    TextBox.create [
                        TextBox.text serverIp.Current
                        TextBox.onTextChanged (fun text -> serverIp.Set text)
                        TextBox.placeHolderText "192.168.1.100"
                        TextBox.fontSize 13.0
                        TextBox.padding (10.0, 6.0)
                    ] :> IView
                    TextBlock.create [
                        TextBlock.text "Puerto UDP"
                        TextBlock.fontSize 11.0
                        TextBlock.foreground textSecondary
                    ] :> IView
                    NumericUpDown.create [
                        NumericUpDown.minimum 1024m
                        NumericUpDown.maximum 65535m
                        NumericUpDown.value (decimal serverPort.Current)
                        NumericUpDown.onValueChanged (fun value ->
                            if value.HasValue then serverPort.Set (int value.Value))
                        NumericUpDown.fontSize 13.0
                        NumericUpDown.padding (10.0, 6.0)
                    ] :> IView
                    CheckBox.create [
                        CheckBox.content "Cancelación de ruido y AGC"
                        CheckBox.fontSize 12.0
                        CheckBox.isChecked noiseSuppression.Current
                        CheckBox.onIsCheckedChanged (fun _ -> updateNoiseSuppression (not noiseSuppression.Current))
                        CheckBox.foreground textSecondary
                        CheckBox.isEnabled (not isRunning.Current)
                    ] :> IView
                    TextBlock.create [
                        TextBlock.text "Se aplica al iniciar el micrófono. Usa WebRTC APM (supresión de ruido, filtro de graves y ganancia automática)."
                        TextBlock.fontSize 10.0
                        TextBlock.foreground textMuted
                        TextBlock.textWrapping TextWrapping.Wrap
                    ] :> IView
                ]

            let updateCard =
                match availableUpdate.Current with
                | None -> None
                | Some update ->
                    let sizeMb = float update.SizeBytes / (1024.0 * 1024.0)
                    Some (
                        card [
                            StackPanel.create [
                                StackPanel.orientation Orientation.Horizontal
                                StackPanel.spacing 8.0
                                StackPanel.children [
                                    sectionTitle "Actualización disponible"
                                    statusBadge update.Version primary
                                ]
                            ] :> IView
                            match updateProgress.Current with
                            | Some percent ->
                                ProgressBar.create [
                                    ProgressBar.minimum 0.0
                                    ProgressBar.maximum 100.0
                                    ProgressBar.value (float percent)
                                    ProgressBar.height 8.0
                                    ProgressBar.foreground (SolidColorBrush(Color.Parse primary))
                                    ProgressBar.background (SolidColorBrush(Color.Parse bgInput))
                                ] :> IView
                                TextBlock.create [
                                    TextBlock.text (
                                        if percent >= 100 then "Abriendo el instalador de Android…"
                                        else $"Descargando… {percent}%%")
                                    TextBlock.fontSize 11.0
                                    TextBlock.foreground textSecondary
                                ] :> IView
                            | None ->
                                TextBlock.create [
                                    TextBlock.text (
                                        $"AuroraMic {update.Version} ({sizeMb:F0} MB). Android te va a pedir confirmar la instalación; tu configuración se mantiene.")
                                    TextBlock.fontSize 11.0
                                    TextBlock.foreground textSecondary
                                    TextBlock.textWrapping TextWrapping.Wrap
                                ] :> IView
                                if not (String.IsNullOrWhiteSpace updateError.Current) then
                                    TextBlock.create [
                                        TextBlock.text updateError.Current
                                        TextBlock.fontSize 11.0
                                        TextBlock.foreground warning
                                        TextBlock.textWrapping TextWrapping.Wrap
                                    ] :> IView
                                Button.create [
                                    Button.content "Actualizar"
                                    Button.background primary
                                    Button.foreground "#ffffff"
                                    Button.cornerRadius 8.0
                                    Button.padding (14.0, 8.0)
                                    Button.isEnabled (not isRunning.Current)
                                    Button.onClick (fun _ -> installUpdate update)
                                ] :> IView
                                if isRunning.Current then
                                    TextBlock.create [
                                        TextBlock.text "Detené el micrófono para actualizar."
                                        TextBlock.fontSize 10.0
                                        TextBlock.foreground textMuted
                                    ] :> IView
                        ])

            let cards =
                (updateCard |> Option.toList)
                @ [ statusCard ]
                @ (micCard |> Option.toList)
                @ (errorCard |> Option.toList)
                @ (discoveredCard |> Option.toList)
                @ [ settingsCard ]

            let footer =
                Button.create [
                    Button.content (
                        if isConnecting.Current then "Conectando..."
                        elif isRunning.Current then "Detener micrófono"
                        else "Iniciar micrófono")
                    Button.background (
                        if isConnecting.Current then textMuted
                        elif isRunning.Current then danger
                        else primary)
                    Button.foreground "#ffffff"
                    Button.padding (18.0, 11.0)
                    Button.cornerRadius 9.0
                    Button.fontSize 15.0
                    Button.fontWeight FontWeight.Bold
                    Button.isEnabled (not isConnecting.Current)
                    Button.horizontalAlignment HorizontalAlignment.Stretch
                    Button.onClick (fun _ ->
                        if isRunning.Current then stop () else start ())
                ] :> IView

            DockPanel.create [
                DockPanel.children [
                    Border.create [
                        DockPanel.dock Dock.Top
                        Border.background primary
                        Border.padding (14.0, 10.0)
                        Border.child (
                            StackPanel.create [
                                StackPanel.spacing 1.0
                                StackPanel.children [
                                    TextBlock.create [
                                        TextBlock.text "AuroraMic"
                                        TextBlock.fontSize 24.0
                                        TextBlock.fontWeight FontWeight.Bold
                                        TextBlock.foreground "#ffffff"
                                        TextBlock.horizontalAlignment HorizontalAlignment.Center
                                    ] :> IView
                                    TextBlock.create [
                                        TextBlock.text "Micrófono inalámbrico para tu PC"
                                        TextBlock.fontSize 11.0
                                        TextBlock.foreground "#e9d5ff"
                                        TextBlock.horizontalAlignment HorizontalAlignment.Center
                                    ] :> IView
                                ]
                            ]
                        )
                    ] :> IView
                    Border.create [
                        DockPanel.dock Dock.Bottom
                        Border.padding (16.0, 10.0)
                        Border.background bgCard
                        Border.borderBrush bgInput
                        Border.borderThickness (0.0, 1.0, 0.0, 0.0)
                        Border.child footer
                    ] :> IView
                    ScrollViewer.create [
                        ScrollViewer.padding (14.0, 12.0)
                        ScrollViewer.horizontalScrollBarVisibility Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
                        ScrollViewer.content (
                            StackPanel.create [
                                StackPanel.spacing 10.0
                                StackPanel.horizontalAlignment HorizontalAlignment.Stretch
                                StackPanel.children cards
                            ]
                        )
                    ] :> IView
                ]
            ])

type MainWindow() =
    inherit HostControl()

    do
        base.Background <- SolidColorBrush(Color.Parse(MainView.bgMain))
        base.Content <- MainView.view ()

type App() =
    inherit Application()

    override _.Initialize() =
        AppDomain.CurrentDomain.ProcessExit.Add(fun _ ->
            DiscoveryListener.stop ()
            if AndroidMic.isRunning () then AndroidMic.stop ())
        base.Styles.Add(FluentTheme())
        base.RequestedThemeVariant <- ThemeVariant.Default

    override _.OnFrameworkInitializationCompleted() =
        match base.ApplicationLifetime with
        | :? ISingleViewApplicationLifetime as singleViewApplicationLifetime ->
            singleViewApplicationLifetime.MainView <- MainWindow()
        | _ -> ()
