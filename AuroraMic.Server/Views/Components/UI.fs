namespace AuroraMic.Server.Views.Components

open System
open Avalonia
open Avalonia.Controls
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI
open Avalonia.FuncUI.Types
open Avalonia.FuncUI.Hosts
open Avalonia.Layout
open Avalonia.Input
open Avalonia.Input.Platform
open Avalonia.Media
open Material.Icons
open AuroraMic.Server.Views
open AuroraMic.Server
open AuroraMic.Shared

module UI =

    let copyToClipboard (text: string) (args: Avalonia.Interactivity.RoutedEventArgs) =
        try
            match args.Source with
            | :? Visual as visual ->
                match TopLevel.GetTopLevel(visual) with
                | null -> ()
                | topLevel ->
                    match topLevel.Clipboard with
                    | null -> ()
                    | clipboard -> ClipboardExtensions.SetTextAsync(clipboard, text) |> ignore
            | _ -> ()
        with ex -> printfn "Copy error: %s" ex.Message

    let openUrl (url: string) =
        try
            use proc = System.Diagnostics.Process.Start(System.Diagnostics.ProcessStartInfo(url, UseShellExecute = true))
            ()
        with ex -> printfn "Could not open URL: %s" ex.Message

    let badge (text: string) (bg: string) (fg: string) : IView =
        Border.create [
            Border.background bg
            Border.cornerRadius Theme.radiusSm
            Border.padding (8.0, 3.0)
            Border.child (
                TextBlock.create [
                    TextBlock.text text
                    TextBlock.foreground fg
                    TextBlock.fontSize Theme.fontNano
                    TextBlock.fontWeight FontWeight.SemiBold
                ]
            )
        ]

    let statusBadge (status: string) : IView =
        let bg, fg, icon =
            match status with
            | "connected" -> Theme.successLight, Theme.success, TrayIcons.connected
            | "recording" -> Theme.dangerLight, Theme.danger, TrayIcons.recordCircle
            | "warning" -> Theme.warningLight, Theme.warning, TrayIcons.warning
            | _ -> Theme.infoLight, Theme.info, TrayIcons.info
        Border.create [
            Border.background bg
            Border.cornerRadius 12.0
            Border.padding (10.0, 6.0)
            Border.child (
                StackPanel.create [
                    StackPanel.orientation Orientation.Horizontal
                    StackPanel.spacing 6.0
                    StackPanel.children [
                        Icons.iconSm icon fg
                        TextBlock.create [
                            TextBlock.text (status.ToUpper())
                            TextBlock.foreground fg
                            TextBlock.fontSize Theme.fontNano
                            TextBlock.fontWeight FontWeight.Bold
                        ]
                    ]
                ]
            )
        ]

    let primaryButton (label: string) (icon: MaterialIconKind option) (onClick: _ -> unit) : IView =
        Button.create [
            Button.background Theme.accent
            Button.foreground Theme.bgMain
            Button.fontWeight FontWeight.Bold
            Button.padding (20.0, 12.0)
            Button.cornerRadius Theme.radiusMd
            Button.onClick onClick
            Button.content (
                StackPanel.create [
                    StackPanel.orientation Orientation.Horizontal
                    StackPanel.spacing 8.0
                    StackPanel.children [
                        match icon with
                        | Some k -> Icons.iconSm k Theme.bgMain
                        | None -> ()
                        TextBlock.create [
                            TextBlock.text label
                            TextBlock.fontWeight FontWeight.Bold
                        ]
                    ]
                ]
            )
        ]

    let dangerButton (label: string) (onClick: _ -> unit) : IView =
        Button.create [
            Button.background Theme.danger
            Button.foreground "#ffffff"
            Button.fontWeight FontWeight.Bold
            Button.padding (20.0, 12.0)
            Button.cornerRadius Theme.radiusMd
            Button.onClick onClick
            Button.content label
        ]

    let ghostButton (label: string) (onClick: _ -> unit) : IView =
        Button.create [
            Button.background "Transparent"
            Button.foreground Theme.textMuted
            Button.borderBrush Theme.border
            Button.borderThickness 1.0
            Button.padding (16.0, 8.0)
            Button.cornerRadius Theme.radiusMd
            Button.onClick onClick
            Button.content label
        ]

    let iconButton (icon: MaterialIconKind) (tooltip: string) (onClick: _ -> unit) : IView =
        Button.create [
            Button.content (Icons.iconSm icon Theme.textSecondary)
            Button.background "Transparent"
            Button.cornerRadius Theme.radiusSm
            Button.padding (8.0, 6.0)
            ToolTip.tip tooltip
            Button.onClick onClick
        ]

    let sectionCard (title: string) (icon: MaterialIconKind option) (content: IView list) : IView =
        Border.create [
            Border.background Theme.bgCard
            Border.cornerRadius Theme.radiusXl
            Border.padding Theme.spacingXl
            Border.child (
                StackPanel.create [
                    StackPanel.spacing Theme.spacingMd
                    StackPanel.children [
                        if not (String.IsNullOrEmpty title) then
                            StackPanel.create [
                                StackPanel.orientation Orientation.Horizontal
                                StackPanel.spacing Theme.spacingSm
                                StackPanel.children [
                                    match icon with
                                    | Some i -> Icons.iconSm i Theme.accent
                                    | None -> ()
                                    TextBlock.create [
                                        TextBlock.text title
                                        TextBlock.fontSize Theme.fontMedium
                                        TextBlock.fontWeight FontWeight.SemiBold
                                        TextBlock.foreground Theme.textPrimary
                                    ]
                                ]
                            ]
                        yield! content
                    ]
                ]
            )
        ]

    let statCard (icon: MaterialIconKind) (label: string) (value: string) (sub: string) (color: string) : IView =
        Border.create [
            Border.background Theme.bgCard
            Border.cornerRadius Theme.radiusLg
            Border.padding (16.0, 12.0)
            Border.child (
                Grid.create [
                    Grid.columnDefinitions "Auto, *"
                    Grid.rowDefinitions "Auto, Auto"
                    Grid.children [
                        Border.create [
                            Grid.column 0
                            Grid.rowSpan 2
                            Border.background (color + "20")
                            Border.cornerRadius Theme.radiusMd
                            Border.padding 10.0
                            Border.margin (0.0, 0.0, 12.0, 0.0)
                            Border.verticalAlignment VerticalAlignment.Center
                            Border.child (Icons.iconMd icon color)
                        ]
                        TextBlock.create [
                            Grid.column 1
                            Grid.row 0
                            TextBlock.text label
                            TextBlock.fontSize Theme.fontNano
                            TextBlock.foreground Theme.textMuted
                        ]
                        StackPanel.create [
                            Grid.column 1
                            Grid.row 1
                            StackPanel.orientation Orientation.Horizontal
                            StackPanel.spacing 6.0
                            StackPanel.children [
                                TextBlock.create [
                                    TextBlock.text value
                                    TextBlock.fontSize Theme.fontPage
                                    TextBlock.fontWeight FontWeight.Bold
                                    TextBlock.foreground Theme.textPrimary
                                ]
                                if sub <> "" then
                                    TextBlock.create [
                                        TextBlock.text sub
                                        TextBlock.fontSize Theme.fontNano
                                        TextBlock.foreground Theme.textMuted
                                    ]
                            ]
                        ]
                    ]
                ]
            )
        ]

    let levelBar (level: float32) (label: string) : IView =
        let percentage = max 0.0f (min 1.0f level) * 100.0f
        let color = Theme.levelColor level
        let db = Theme.formatDb level
        Border.create [
            Border.background Theme.bgHover
            Border.cornerRadius Theme.radiusSm
            Border.height 28.0
            Border.margin (0.0, 2.0)
            Border.clipToBounds true
            Border.child (
                Grid.create [
                    Grid.columnDefinitions "*, Auto"
                    Grid.children [
                        Border.create [
                            Grid.column 0
                            Border.background color
                            Border.cornerRadius Theme.radiusSm
                            Border.horizontalAlignment HorizontalAlignment.Left
                            Border.width (float percentage * 4.0)
                        ]
                        TextBlock.create [
                            Grid.columnSpan 2
                            TextBlock.text ("  " + label + ": " + level.ToString("F2") + " (" + db + ")")
                            TextBlock.fontSize Theme.fontTiny
                            TextBlock.foreground "#ffffff"
                            TextBlock.fontWeight FontWeight.Medium
                            TextBlock.verticalAlignment VerticalAlignment.Center
                        ]
                    ]
                ]
            )
        ]

    let volumeSlider (value: float32) (onChange: float32 -> unit) : IView =
        let percentage = value * 100.0f
        let db = Theme.formatDb value
        let iconKind =
            if value = 0.0f then TrayIcons.volumeMute
            elif value < 0.5f then TrayIcons.volumeLow
            else TrayIcons.volumeHigh
        StackPanel.create [
            StackPanel.spacing Theme.spacingSm
            StackPanel.children [
                Grid.create [
                    Grid.columnDefinitions "Auto, *, Auto"
                    Grid.children [
                        Icons.iconSm iconKind Theme.textMuted
                        Slider.create [
                            Grid.column 1
                            Slider.minimum 0.0
                            Slider.maximum 2.0
                            Slider.value (float value)
                            Slider.onValueChanged (fun v -> onChange (float32 v))
                        ]
                        Icons.iconSm TrayIcons.volumeHigh Theme.textMuted
                    ]
                ]
                TextBlock.create [
                    TextBlock.text (percentage.ToString("F0") + "% (" + db + ")")
                    TextBlock.fontSize Theme.fontSmall
                    TextBlock.foreground Theme.textMuted
                    TextBlock.horizontalAlignment HorizontalAlignment.Center
                ]
            ]
        ]

    let copyButton (text: string) (onClick: _ -> unit) : IView =
        Button.create [
            Button.content (
                StackPanel.create [
                    StackPanel.orientation Orientation.Horizontal
                    StackPanel.spacing 4.0
                    StackPanel.children [
                        Icons.iconSm TrayIcons.copy Theme.textMuted
                        TextBlock.create [
                            TextBlock.text "Copy"
                            TextBlock.fontSize Theme.fontSmall
                        ]
                    ]
                ]
            )
            Button.background Theme.bgHover
            Button.foreground Theme.textSecondary
            Button.cornerRadius Theme.radiusSm
            Button.padding (10.0, 6.0)
            Button.onClick onClick
        ]

    let emptyState (icon: MaterialIconKind) (title: string) (subtitle: string) : IView =
        StackPanel.create [
            StackPanel.verticalAlignment VerticalAlignment.Center
            StackPanel.horizontalAlignment HorizontalAlignment.Center
            StackPanel.spacing Theme.spacingMd
            StackPanel.margin (0.0, 40.0)
            StackPanel.children [
                Icons.iconLg icon Theme.textMuted
                TextBlock.create [
                    TextBlock.text title
                    TextBlock.fontSize Theme.fontLarge
                    TextBlock.fontWeight FontWeight.SemiBold
                    TextBlock.foreground Theme.textMuted
                    TextBlock.horizontalAlignment HorizontalAlignment.Center
                ]
                if subtitle <> "" then
                    TextBlock.create [
                        TextBlock.text subtitle
                        TextBlock.fontSize Theme.fontSmall
                        TextBlock.foreground Theme.textMuted
                        TextBlock.horizontalAlignment HorizontalAlignment.Center
                    ]
            ]
        ]

    let toast (kind: ToastKind) (message: string) (onDismiss: _ -> unit) : IView =
        let bgColor, fgColor, borderColor, icon =
            match kind with
            | ToastSuccess -> Theme.successLight, Theme.success, Theme.success, TrayIcons.connected
            | ToastError -> Theme.dangerLight, Theme.danger, Theme.danger, TrayIcons.disconnected
            | ToastWarning -> Theme.warningLight, Theme.warning, Theme.warning, TrayIcons.warning
            | ToastInfo -> Theme.infoLight, Theme.info, Theme.info, TrayIcons.info

        Border.create [
            Border.background Theme.bgCard
            Border.borderBrush borderColor
            Border.borderThickness (3.0, 0.0, 0.0, 0.0)
            Border.cornerRadius Theme.radiusMd
            Border.padding (16.0, 12.0)
            Border.child (
                DockPanel.create [
                    DockPanel.lastChildFill true
                    DockPanel.children [
                        StackPanel.create [
                            DockPanel.dock Dock.Right
                            StackPanel.orientation Orientation.Horizontal
                            StackPanel.spacing Theme.spacingSm
                            StackPanel.margin (12.0, 0.0, 0.0, 0.0)
                            StackPanel.children [
                                iconButton TrayIcons.close "Dismiss" onDismiss
                            ]
                        ]
                        StackPanel.create [
                            StackPanel.orientation Orientation.Horizontal
                            StackPanel.spacing 10.0
                            StackPanel.verticalAlignment VerticalAlignment.Center
                            StackPanel.children [
                                Icons.iconMd icon fgColor
                                TextBlock.create [
                                    TextBlock.text message
                                    TextBlock.foreground Theme.textPrimary
                                    TextBlock.fontSize Theme.fontSmall
                                    TextBlock.textWrapping TextWrapping.Wrap
                                ]
                            ]
                        ]
                    ]
                ]
            )
        ]

    let toastList (state: State) (dispatch: Msg -> unit) : IView list =
        state.Toasts
        |> List.map (fun t -> toast t.Kind t.Message (fun _ -> dispatch (DismissToast t.Timestamp)))

    let settingField (label: string) (control: IView) : IView =
        StackPanel.create [
            StackPanel.spacing 8.0
            StackPanel.children [
                TextBlock.create [
                    TextBlock.text label
                    TextBlock.fontSize Theme.fontSmall
                    TextBlock.foreground Theme.textSecondary
                ] :> IView
                control
            ]
        ] :> IView

    let statusBar (state: State) : IView =
        let dot =
            Border.create [
                Border.width 12.0
                Border.height 12.0
                Border.cornerRadius 6.0
                Border.background (
                    match state.Status with
                    | Running _ -> Theme.success
                    | Stopped -> Theme.textMuted
                )
                Border.verticalAlignment VerticalAlignment.Center
            ] :> IView

        let label =
            TextBlock.create [
                TextBlock.text (
                    match state.Status with
                    | Running clientIp ->
                        match clientIp with
                        | Some ip -> $"Recibiendo audio de {ip}"
                        | None -> $"Escuchando en el puerto {state.Port}"
                    | Stopped -> "Servidor detenido"
                )
                TextBlock.fontSize 16.0
                TextBlock.fontWeight FontWeight.SemiBold
                TextBlock.foreground Theme.textPrimary
                TextBlock.textWrapping TextWrapping.Wrap
            ] :> IView

        let hint =
            TextBlock.create [
                TextBlock.text (
                    match state.Status with
                    | Running clientIp ->
                        match clientIp with
                        | Some _ ->
                            if state.Network.LastPacketAgeMs > 3000 then "Sin paquetes recientes: revisa la WiFi o el teléfono."
                            else "Audio activo."
                        | None -> "Abre AuroraMic en tu teléfono; aparecerá en la lista o introduce esta IP."
                    | Stopped -> "Pulsa Iniciar servidor para empezar."
                )
                TextBlock.fontSize Theme.fontSmall
                TextBlock.foreground Theme.textMuted
                TextBlock.textWrapping TextWrapping.Wrap
            ] :> IView

        StackPanel.create [
            StackPanel.spacing 8.0
            StackPanel.children [ StackPanel.create [ StackPanel.orientation Orientation.Horizontal; StackPanel.spacing 10.0; StackPanel.children [ dot; label ] ]; hint ]
        ] :> IView

    let errorBanner (state: State) : IView option =
        if String.IsNullOrEmpty state.ErrorMsg then None
        else
            Some (
                Border.create [
                    Border.background Theme.dangerLight
                    Border.borderBrush Theme.danger
                    Border.borderThickness 1.0
                    Border.cornerRadius Theme.radiusMd
                    Border.padding 12.0
                    Border.child (
                        TextBlock.create [
                            TextBlock.text state.ErrorMsg
                            TextBlock.foreground Theme.danger
                            TextBlock.textWrapping TextWrapping.Wrap
                        ]
                    )
                ] :> IView
            )

    let audioLevelSection (state: State) : IView option =
        match state.Status with
        | Stopped -> None
        | Running _ ->
            Some (
                sectionCard "Nivel de audio" None [
                    levelBar state.RmsLevel "RMS"
                    levelBar state.PeakLevel "Peak"
                    TextBlock.create [
                        TextBlock.text "Si la barra no se mueve, revisa que el teléfono esté enviando y que el micrófono tenga permiso."
                        TextBlock.fontSize Theme.fontTiny
                        TextBlock.foreground Theme.textMuted
                        TextBlock.textWrapping TextWrapping.Wrap
                    ] :> IView
                ]
            )

    let qualitySection (state: State) : IView option =
        match state.Status with
        | Stopped -> None
        | Running _ ->
            let received = state.Network.PacketsReceived
            let lost = state.Network.PacketsLost
            let total = received + lost
            let lossPct = if total = 0L then 0.0 else float lost / float total * 100.0
            let quality, tone =
                if state.Network.LastPacketAgeMs < 0 then "Esperando audio", Theme.textMuted
                elif lossPct < 1.0 && state.Network.LastPacketAgeMs < 1500 then "Excelente", Theme.success
                elif lossPct < 5.0 && state.Network.LastPacketAgeMs < 3000 then "Buena", Theme.warning
                else "Degradada", Theme.danger

            Some (
                sectionCard "Calidad de red" (Some TrayIcons.network) [
                    StackPanel.create [
                        StackPanel.orientation Orientation.Horizontal
                        StackPanel.spacing 8.0
                        StackPanel.children [
                            Border.create [
                                Border.width 10.0
                                Border.height 10.0
                                Border.cornerRadius 5.0
                                Border.background tone
                                Border.verticalAlignment VerticalAlignment.Center
                            ] :> IView
                            TextBlock.create [
                                TextBlock.text quality
                                TextBlock.fontWeight FontWeight.SemiBold
                                TextBlock.foreground tone
                            ] :> IView
                            badge (if total = 0L then "sin datos" else lossPct.ToString("F1") + "% pérdida") Theme.bgHover Theme.textSecondary
                        ]
                    ] :> IView
                    TextBlock.create [
                        TextBlock.text
                            $"Paquetes: {received} · perdidos: {lost} · tardíos: {state.Network.PacketsLate} · rechazados: {state.Network.RejectedPackets} · buffer: {state.Network.BufferedSamples} muestras"
                        TextBlock.fontSize Theme.fontTiny
                        TextBlock.foreground Theme.textMuted
                        TextBlock.textWrapping TextWrapping.Wrap
                    ] :> IView
                ]
            )

    let connectionAddresses (state: State) : IView =
        let items =
            if state.LocalIps.IsEmpty then
                [ TextBlock.create [
                    TextBlock.text "No se encontraron interfaces de red. Conéctate a la misma WiFi que el teléfono."
                    TextBlock.foreground Theme.textMuted
                    TextBlock.fontSize Theme.fontSmall
                    TextBlock.textWrapping TextWrapping.Wrap
                  ] :> IView ]
            else
                state.LocalIps
                |> List.map (fun ip ->
                    let address = $"{ip}:{state.Port}"
                    let copyBtn =
                        Button.create [
                            Button.content "Copiar"
                            Button.padding (8.0, 4.0)
                            Button.cornerRadius Theme.radiusSm
                            Button.fontSize 12.0
                            Button.background Theme.bgTertiary
                            Button.foreground Theme.textPrimary
                            Button.onClick (fun args -> copyToClipboard address args)
                        ] :> IView

                    Border.create [
                        Border.background Theme.bgSecondary
                        Border.cornerRadius Theme.radiusSm
                        Border.padding (12.0, 8.0)
                        Border.child (
                            StackPanel.create [
                                StackPanel.orientation Orientation.Horizontal
                                StackPanel.spacing 8.0
                                StackPanel.children [
                                    TextBlock.create [
                                        TextBlock.text address
                                        TextBlock.fontSize 14.0
                                        TextBlock.foreground Theme.primary
                                        TextBlock.fontFamily "Consolas, Monaco, monospace"
                                        TextBlock.verticalAlignment VerticalAlignment.Center
                                    ] :> IView
                                    copyBtn
                                ]
                            ]
                        )
                    ] :> IView)

        sectionCard "Direcciones de conexión" (Some TrayIcons.network) items

    let virtualMicSection (state: State) (dispatch: Msg -> unit) : IView =
        let active = state.VirtualMicEnabled && state.VirtualMic.Enabled
        let driver = state.VirtualMic.DriverAvailable

        let statusBadge =
            if active then badge "ACTIVO" Theme.successLight Theme.success
            elif driver then badge "DRIVER DETECTADO" Theme.successLight Theme.success
            else badge "FALTA DRIVER" Theme.warningLight Theme.warning

        let guideUrl =
            if OperatingSystem.IsWindows() then "https://vb-audio.com/Cable/"
            elif OperatingSystem.IsMacOS() then "https://existential.audio/blackhole/"
            else "https://github.com/DeltaBitsSystem/AuroraMic#virtual-microphone-per-platform"

        let actions =
            if active then
                [ dangerButton "Desactivar micrófono virtual" (fun _ -> dispatch (Server ToggleVirtualMic)) ]
            elif driver then
                [ primaryButton "Activar micrófono virtual" (Some MaterialIconKind.Microphone) (fun _ -> dispatch (Server ToggleVirtualMic)) ]
            else
                [ ghostButton "Descargar driver virtual" (fun _ -> openUrl guideUrl)
                  ghostButton "Ya lo instalé / detectar" (fun _ -> dispatch (Server RescanVirtualMic)) ]

        let details =
            [ StackPanel.create [
                  StackPanel.orientation Orientation.Horizontal
                  StackPanel.spacing 8.0
                  StackPanel.children [ statusBadge ]
              ] :> IView
              TextBlock.create [
                  TextBlock.text state.VirtualMic.Message
                  TextBlock.fontSize Theme.fontSmall
                  TextBlock.foreground Theme.textSecondary
                  TextBlock.textWrapping TextWrapping.Wrap
              ] :> IView
              match state.VirtualMic.SourceName with
              | Some name when active ->
                  TextBlock.create [
                      TextBlock.text $"En Discord/OBS/DAW elegí como entrada: {name}"
                      TextBlock.fontSize Theme.fontTiny
                      TextBlock.foreground Theme.success
                      TextBlock.textWrapping TextWrapping.Wrap
                  ] :> IView
              | Some name when driver ->
                  TextBlock.create [
                      TextBlock.text $"Después de activar, elegí {name} como micrófono en la app de destino."
                      TextBlock.fontSize Theme.fontTiny
                      TextBlock.foreground Theme.textMuted
                      TextBlock.textWrapping TextWrapping.Wrap
                  ] :> IView
              | _ -> ()
              yield! actions ]

        sectionCard "Micrófono virtual" (Some MaterialIconKind.Microphone) details

    let recordingSection (state: State) (dispatch: Msg -> unit) : IView =
        let isRecording =
            match state.RecordingStatus with
            | RecordingStatus.Recording _ -> true
            | NotRecording -> false

        let elapsed =
            match state.RecordingStatus with
            | RecordingStatus.Recording startedAt -> DateTime.Now - startedAt
            | NotRecording -> TimeSpan.Zero

        let sizeMb = float state.RecordingFileSize / (1024.0 * 1024.0)
        let pro = Licensing.isPro state.License

        let button =
            if isRecording then
                dangerButton "Detener grabación" (fun _ -> dispatch (Recording StopRecording))
            else
                primaryButton
                    (if pro then "Iniciar grabación" else "Grabar (Pro)")
                    (Some MaterialIconKind.RecordCircle)
                    (fun _ -> dispatch (Recording StartRecording))

        let elapsedText = elapsed.ToString(@"hh\:mm\:ss")

        let status =
            if isRecording then
                badge $"REC {elapsedText} · {sizeMb:F1} MB" Theme.dangerLight Theme.danger
            elif pro then
                badge "PRO" Theme.successLight Theme.success
            else
                badge "BLOQUEADO · activa Pro" Theme.warningLight Theme.warning

        let checkbox =
            CheckBox.create [
                CheckBox.content "Grabar automáticamente al iniciar"
                CheckBox.isChecked state.AutoRecord
                CheckBox.onIsCheckedChanged (fun _ -> dispatch (Recording ToggleAutoRecord))
                CheckBox.foreground Theme.textSecondary
            ] :> IView

        sectionCard "Grabación WAV" (Some MaterialIconKind.RecordCircle) [
            StackPanel.create [
                StackPanel.orientation Orientation.Horizontal
                StackPanel.spacing 8.0
                StackPanel.children [ status ]
            ] :> IView
            TextBlock.create [
                TextBlock.text state.RecordingsPath
                TextBlock.fontSize Theme.fontTiny
                TextBlock.foreground Theme.textMuted
                TextBlock.textWrapping TextWrapping.Wrap
            ] :> IView
            StackPanel.create [
                StackPanel.orientation Orientation.Horizontal
                StackPanel.spacing 8.0
                StackPanel.children [ button; checkbox ]
            ] :> IView
        ]

    /// A slim banner only while there is something to say: downloading, or
    /// ready to restart. Up-to-date and unsupported copies show nothing here;
    /// the version and manual check live in `aboutSection`.
    let updateBanner (state: State) (dispatch: Msg -> unit) : IView option =
        match state.Update with
        | DownloadingUpdate (version, percent) ->
            Some (
                sectionCard $"Descargando AuroraMic {version}" (Some MaterialIconKind.Download) [
                    ProgressBar.create [
                        ProgressBar.minimum 0.0
                        ProgressBar.maximum 100.0
                        ProgressBar.value (float percent)
                        ProgressBar.height 6.0
                        ProgressBar.foreground Theme.accent
                    ] :> IView
                    TextBlock.create [
                        TextBlock.text $"{percent}%% · podés seguir usando la app"
                        TextBlock.fontSize Theme.fontTiny
                        TextBlock.foreground Theme.textMuted
                    ] :> IView
                ])
        | UpdateReady version ->
            let streaming = match state.Status with Running (Some _) -> true | _ -> false
            Some (
                sectionCard $"AuroraMic {version} lista" (Some MaterialIconKind.Update) [
                    TextBlock.create [
                        TextBlock.text (
                            if streaming then
                                "Se instala sola la próxima vez que abras AuroraMic. Si reiniciás ahora, el teléfono se reconecta en unos segundos."
                            else
                                "Se instala sola la próxima vez que abras AuroraMic, o reiniciá ahora.")
                        TextBlock.fontSize Theme.fontSmall
                        TextBlock.foreground Theme.textSecondary
                        TextBlock.textWrapping TextWrapping.Wrap
                    ] :> IView
                    primaryButton "Reiniciar y actualizar" (Some MaterialIconKind.Restart) (fun _ ->
                        dispatch (Update RestartToUpdate))
                ])
        | UpdatesUnsupported
        | UpToDate
        | CheckingForUpdate
        | UpdateFailed _ -> None

    let aboutSection (state: State) (dispatch: Msg -> unit) : IView =
        let status =
            match state.Update with
            | UpdatesUnsupported -> "Las actualizaciones automáticas funcionan con el instalador de GitHub Releases."
            | UpToDate -> "Se actualiza sola en segundo plano."
            | CheckingForUpdate -> "Buscando actualizaciones…"
            | DownloadingUpdate (version, percent) -> $"Descargando {version} ({percent}%%)…"
            | UpdateReady version -> $"{version} descargada; se instala al reiniciar."
            | UpdateFailed _ -> "No se pudo buscar actualizaciones (¿sin internet?). Se reintenta más tarde."

        let checkButton =
            match state.Update with
            | CheckingForUpdate
            | DownloadingUpdate _
            | UpdateReady _ -> None
            | UpdatesUnsupported ->
                Some (ghostButton "Ver releases" (fun _ -> openUrl (Updater.repositoryUrl + "/releases/latest")))
            | UpToDate
            | UpdateFailed _ ->
                Some (ghostButton "Buscar actualizaciones" (fun _ -> dispatch (Update (CheckForUpdate true))))

        sectionCard "Acerca de" (Some MaterialIconKind.InformationOutline) [
            TextBlock.create [
                TextBlock.text $"AuroraMic {state.AppVersion}"
                TextBlock.fontSize Theme.fontSmall
                TextBlock.fontWeight FontWeight.SemiBold
                TextBlock.foreground Theme.textPrimary
            ] :> IView
            TextBlock.create [
                TextBlock.text status
                TextBlock.fontSize Theme.fontTiny
                TextBlock.foreground Theme.textMuted
                TextBlock.textWrapping TextWrapping.Wrap
            ] :> IView
            match checkButton with
            | Some button -> button
            | None -> ()
        ]

    let licenseSection (state: State) (dispatch: Msg -> unit) : IView =
        let statusText = state.License.Message

        let badgeView =
            if state.License.IsTrial then
                badge
                    (state.License.DaysRemaining
                     |> Option.map (fun d -> $"PRUEBA · {d} días")
                     |> Option.defaultValue "PRUEBA")
                    Theme.warningLight
                    Theme.warning
            elif Licensing.isPro state.License then
                badge "PRO ACTIVO" Theme.successLight Theme.success
            else
                badge "FREE" Theme.bgHover Theme.textSecondary

        let activateButton =
            primaryButton "Activar licencia" (Some MaterialIconKind.CrownCircle) (fun _ ->
                dispatch (License ActivateCurrent))

        let buyButton =
            ghostButton "Comprar / ver precios" (fun _ ->
                openUrl "https://github.com/DeltaBitsSystem/AuroraMic/blob/master/PRICING.md")

        sectionCard "AuroraMic Pro" (Some MaterialIconKind.CrownCircle) [
            StackPanel.create [
                StackPanel.orientation Orientation.Horizontal
                StackPanel.spacing 8.0
                StackPanel.children [ badgeView ]
            ] :> IView
            TextBlock.create [
                TextBlock.text statusText
                TextBlock.fontSize Theme.fontSmall
                TextBlock.foreground Theme.textSecondary
                TextBlock.textWrapping TextWrapping.Wrap
            ] :> IView
            TextBlock.create [
                TextBlock.text "La licencia es offline: se verifica en tu equipo, no requiere cuenta ni internet."
                TextBlock.fontSize Theme.fontTiny
                TextBlock.foreground Theme.textMuted
                TextBlock.textWrapping TextWrapping.Wrap
            ] :> IView
            TextBox.create [
                TextBox.placeHolderText "Pega aquí tu clave AURORAMIC1..."
                TextBox.text state.LicenseKeyInput
                TextBox.onTextChanged (fun value -> dispatch (License (SetInput value)))
                TextBox.fontSize Theme.fontTiny
            ] :> IView
            StackPanel.create [
                StackPanel.orientation Orientation.Horizontal
                StackPanel.spacing 8.0
                StackPanel.children [ activateButton; buyButton ]
            ] :> IView
        ]

    let onboardingSection (state: State) (dispatch: Msg -> unit) : IView option =
        match state.Status with
        | Running _ -> None
        | Stopped ->
            let step number title detail action =
                StackPanel.create [
                    StackPanel.orientation Orientation.Horizontal
                    StackPanel.spacing 10.0
                    StackPanel.children [
                        Border.create [
                            Border.width 24.0
                            Border.height 24.0
                            Border.cornerRadius 12.0
                            Border.background Theme.primary
                            Border.verticalAlignment VerticalAlignment.Top
                            Border.child (
                                TextBlock.create [
                                    TextBlock.text (string number)
                                    TextBlock.foreground Theme.textOnPrimary
                                    TextBlock.fontWeight FontWeight.Bold
                                    TextBlock.horizontalAlignment HorizontalAlignment.Center
                                    TextBlock.verticalAlignment VerticalAlignment.Center
                                ]
                            )
                        ] :> IView
                        StackPanel.create [
                            StackPanel.spacing 4.0
                            StackPanel.children [
                                TextBlock.create [
                                    TextBlock.text title
                                    TextBlock.foreground Theme.textPrimary
                                    TextBlock.fontWeight FontWeight.SemiBold
                                ] :> IView
                                TextBlock.create [
                                    TextBlock.text detail
                                    TextBlock.fontSize Theme.fontSmall
                                    TextBlock.foreground Theme.textMuted
                                    TextBlock.textWrapping TextWrapping.Wrap
                                ] :> IView
                                action
                            ]
                        ] :> IView
                    ]
                ] :> IView

            Some (
                sectionCard "Empezar en 3 pasos" None [
                    step 1 "Prepará el micrófono virtual" "Linux lo crea solo. En Windows/macOS se instala una vez VB-Cable/BlackHole y después se activa desde acá." (
                        if state.VirtualMicEnabled && state.VirtualMic.Enabled then
                            TextBlock.create [ TextBlock.text "✓ Micrófono virtual activo"; TextBlock.foreground Theme.success ] :> IView
                        elif state.VirtualMic.DriverAvailable then
                            primaryButton "Activar micrófono virtual" (Some MaterialIconKind.Microphone) (fun _ -> dispatch (Server ToggleVirtualMic))
                        else
                            ghostButton "Ver qué driver necesito" (fun _ ->
                                let url =
                                    if OperatingSystem.IsWindows() then "https://vb-audio.com/Cable/"
                                    elif OperatingSystem.IsMacOS() then "https://existential.audio/blackhole/"
                                    else "https://github.com/DeltaBitsSystem/AuroraMic#virtual-microphone-per-platform"
                                openUrl url))
                    step 2 "Inicia el servidor" "AuroraMic mostrará la dirección IP que debe usar el teléfono." (
                        primaryButton "Iniciar servidor" (Some TrayIcons.connected) (fun _ -> dispatch (Server Start)))
                    step 3 "Abre AuroraMic en el teléfono" "Elige el servidor descubierto y pulsa Iniciar micrófono. Ambos en la misma WiFi." (
                        ghostButton "Descargar app Android" (fun _ -> openUrl "https://github.com/DeltaBitsSystem/AuroraMic/releases/latest"))
                ]
            )
    let settingsSection (state: State) (dispatch: Msg -> unit) : IView =
        let outputCombo =
            ComboBox.create [
                ComboBox.dataItems state.AvailableOutputs
                ComboBox.selectedItem state.SelectedOutput
                ComboBox.onSelectedItemChanged (fun v ->
                    match v with
                    | :? string as device when not (String.IsNullOrWhiteSpace device) ->
                        dispatch (Server (SetOutputDevice device))
                    | _ -> ())
                ComboBox.fontSize 14.0
                ComboBox.padding (12.0, 8.0)
            ] :> IView

        let portField =
            NumericUpDown.create [
                NumericUpDown.minimum 1024m
                NumericUpDown.maximum 65535m
                NumericUpDown.value (decimal state.Port)
                NumericUpDown.onValueChanged (fun (v: System.Nullable<decimal>) ->
                    if v.HasValue then dispatch (Server (SetPort (int v.Value))))
                NumericUpDown.fontSize 14.0
                NumericUpDown.padding (12.0, 8.0)
                NumericUpDown.isEnabled (state.Status = Stopped)
            ] :> IView

        let volumeSlider =
            Slider.create [
                Slider.minimum 0.0
                Slider.maximum 2.0
                Slider.value (float state.Volume)
                Slider.onValueChanged (fun v -> dispatch (Server (SetVolume (float32 v))))
            ] :> IView

        let refreshBtn =
            ghostButton "Actualizar dispositivos" (fun _ -> dispatch (Server RefreshDevices))

        let diagnosticsBtn =
            ghostButton "Exportar diagnóstico" (fun _ -> dispatch (Server ExportDiagnostics))

        sectionCard "Ajustes de audio" (Some TrayIcons.settings) [
            settingField "Dispositivo de salida" outputCombo
            TextBlock.create [
                TextBlock.text "Cambiar el dispositivo mientras el servidor está activo aplica el cambio en caliente."
                TextBlock.fontSize Theme.fontTiny
                TextBlock.foreground Theme.textMuted
            ] :> IView
            settingField "Puerto UDP" portField
            settingField ("Volumen: " + (state.Volume * 100.0f).ToString("F0") + "%") volumeSlider
            StackPanel.create [
                StackPanel.orientation Orientation.Horizontal
                StackPanel.spacing 8.0
                StackPanel.children [ refreshBtn; diagnosticsBtn ]
            ] :> IView
        ]
