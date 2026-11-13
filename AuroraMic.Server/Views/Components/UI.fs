namespace AuroraMic.Server.Views.Components

open System
open Avalonia
open Avalonia.Controls
open Avalonia.Controls.Primitives
open Avalonia.Controls.Shapes
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Types
open Avalonia.Input.Platform
open Avalonia.Layout
open Avalonia.Media
open Material.Icons
open AuroraMic.Server.Views
open AuroraMic.Design
open AuroraMic.Server
open AuroraMic.Shared

/// Building blocks and screens. Layout and tokens: docs/UI_DESIGN.md.
module UI =

    // ── Effects used by views ────────────────────────────────────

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
            use _ = System.Diagnostics.Process.Start(System.Diagnostics.ProcessStartInfo(url, UseShellExecute = true))
            ()
        with ex -> printfn "Could not open URL: %s" ex.Message

    let private driverUrl () =
        if OperatingSystem.IsWindows() then "https://vb-audio.com/Cable/"
        elif OperatingSystem.IsMacOS() then "https://existential.audio/blackhole/"
        else "https://github.com/DeltaBitsSystem/AuroraMic#virtual-microphone-per-platform"

    let private driverName () =
        if OperatingSystem.IsWindows() then "VB-Cable"
        elif OperatingSystem.IsMacOS() then "BlackHole"
        else "PipeWire o PulseAudio"

    // ── Typography ───────────────────────────────────────────────

    let text (size: float) (weight: FontWeight) (color: string) (value: string) : IView =
        TextBlock.create [
            TextBlock.text value
            TextBlock.fontSize size
            TextBlock.fontWeight weight
            TextBlock.foreground color
            TextBlock.textWrapping TextWrapping.Wrap
        ]

    let headline = text Theme.fontHeadline FontWeight.Bold Theme.textPrimary
    let title = text Theme.fontTitle FontWeight.SemiBold Theme.textPrimary
    let body = text Theme.fontBody FontWeight.Normal Theme.textSecondary
    let caption = text Theme.fontCaption FontWeight.Normal Theme.textMuted
    let overline (value: string) = text Theme.fontLabel FontWeight.SemiBold Theme.textMuted (value.ToUpperInvariant())

    let mono (size: float) (color: string) (value: string) : IView =
        TextBlock.create [
            TextBlock.text value
            TextBlock.fontSize size
            TextBlock.fontWeight FontWeight.SemiBold
            TextBlock.fontFamily Theme.mono
            TextBlock.foreground color
            TextBlock.verticalAlignment VerticalAlignment.Center
        ]

    // ── Primitives ───────────────────────────────────────────────

    let private hstack (spacing: float) (children: IView list) : IView =
        StackPanel.create [
            StackPanel.orientation Orientation.Horizontal
            StackPanel.spacing spacing
            StackPanel.children children
        ]

    let private vstack (spacing: float) (children: IView list) : IView =
        StackPanel.create [ StackPanel.spacing spacing; StackPanel.children children ]

    /// Button with a style class from `Styles` (primary, secondary, ghost,
    /// soft-danger, …). Extra classes such as "compact" go after the variant.
    let button (classes: string list) (icon: MaterialIconKind option) (label: string) (onClick: unit -> unit) (attrs: IAttr<Button> list) : IView =
        Button.create [
            Button.classes classes
            Button.horizontalContentAlignment HorizontalAlignment.Center
            Button.verticalContentAlignment VerticalAlignment.Center
            Button.onClick (fun _ -> onClick ())
            Button.content (
                hstack 8.0 [
                    match icon with
                    | Some kind -> Icons.tinted kind 16.0
                    | None -> ()
                    if label <> "" then
                        TextBlock.create [ TextBlock.text label; TextBlock.verticalAlignment VerticalAlignment.Center ]
                ])
            yield! attrs
        ]

    let iconButton (icon: MaterialIconKind) (tooltip: string) (onClick: Avalonia.Interactivity.RoutedEventArgs -> unit) : IView =
        Button.create [
            Button.classes [ "ghost"; "icon" ]
            ToolTip.tip tooltip
            Button.onClick onClick
            Button.content (Icons.tinted icon 18.0)
        ]

    let card (children: IView list) : IView =
        Border.create [
            Border.background Theme.bgCard
            Border.borderBrush Theme.border
            Border.borderThickness 1.0
            Border.cornerRadius Theme.radiusCard
            Border.padding 20.0
            Border.child (vstack 14.0 children)
        ]

    let pill (fg: string) (bg: string) (label: string) : IView =
        Border.create [
            Border.background bg
            Border.cornerRadius Theme.radiusFull
            Border.padding (10.0, 4.0)
            Border.verticalAlignment VerticalAlignment.Center
            Border.child (text Theme.fontLabel FontWeight.Bold fg label)
        ]

    let dotPill (fg: string) (bg: string) (label: string) : IView =
        Border.create [
            Border.background bg
            Border.cornerRadius Theme.radiusFull
            Border.padding (10.0, 5.0)
            Border.verticalAlignment VerticalAlignment.Center
            Border.child (
                hstack 6.0 [
                    Ellipse.create [ Ellipse.width 7.0; Ellipse.height 7.0; Ellipse.fill fg; Ellipse.verticalAlignment VerticalAlignment.Center ]
                    text Theme.fontCaption FontWeight.SemiBold fg label
                ])
        ]

    let iconTile (kind: MaterialIconKind) (fg: string) (bg: string) : IView =
        Border.create [
            Border.width 42.0
            Border.height 42.0
            Border.cornerRadius 13.0
            Border.background bg
            Border.verticalAlignment VerticalAlignment.Center
            Border.child (
                Border.create [
                    Border.horizontalAlignment HorizontalAlignment.Center
                    Border.verticalAlignment VerticalAlignment.Center
                    Border.child (Icons.icon kind 22.0 fg)
                ])
        ]

    let private divider : IView =
        Border.create [ Border.height 1.0; Border.background Theme.border; Border.margin (0.0, 2.0) ]

    /// A card whose content is one row: tile · title/subtitle · trailing.
    let rowCard (tile: IView) (heading: string) (subtitle: IView) (trailing: IView list) : IView =
        Border.create [
            Border.background Theme.bgCard
            Border.borderBrush Theme.border
            Border.borderThickness 1.0
            Border.cornerRadius Theme.radiusCard
            Border.padding (18.0, 16.0)
            Border.child (
                Grid.create [
                    Grid.columnDefinitions "Auto, *, Auto"
                    Grid.children [
                        Border.create [ Grid.column 0; Border.child tile; Border.margin (0.0, 0.0, 14.0, 0.0) ]
                        StackPanel.create [
                            Grid.column 1
                            StackPanel.spacing 3.0
                            StackPanel.verticalAlignment VerticalAlignment.Center
                            StackPanel.children [ title heading; subtitle ]
                        ]
                        StackPanel.create [
                            Grid.column 2
                            StackPanel.orientation Orientation.Horizontal
                            StackPanel.spacing 8.0
                            StackPanel.margin (12.0, 0.0, 0.0, 0.0)
                            StackPanel.verticalAlignment VerticalAlignment.Center
                            StackPanel.children trailing
                        ]
                    ]
                ])
        ]

    let private toggle (isOn: bool) (onClick: unit -> unit) (enabled: bool) : IView =
        // onClick, not onIsCheckedChanged: the reducer owns the value, and a
        // re-render must never be mistaken for a user toggle.
        ToggleSwitch.create [
            ToggleSwitch.isChecked isOn
            ToggleSwitch.isEnabled enabled
            ToggleSwitch.onContent ""
            ToggleSwitch.offContent ""
            ToggleSwitch.minWidth 0.0
            ToggleSwitch.verticalAlignment VerticalAlignment.Center
            ToggleSwitch.onClick (fun _ -> onClick ())
        ]

    // ── Derived view data ────────────────────────────────────────

    type private Phase =
        | Idle
        | Waiting
        | Streaming of client: string
        | Stalled of client: string * seconds: int

    let private phaseOf (state: State) =
        match state.Status with
        | Stopped -> Idle
        | Running None -> Waiting
        | Running (Some client) ->
            if state.Network.LastPacketAgeMs > 3000 then Stalled (client, state.Network.LastPacketAgeMs / 1000)
            else Streaming client

    let private quality (state: State) =
        let received = state.Network.PacketsReceived
        let lost = state.Network.PacketsLost
        let total = received + lost
        let lossPct = if total = 0L then 0.0 else float lost / float total * 100.0
        let label, tone =
            if state.Network.LastPacketAgeMs < 0 then "Esperando audio", Theme.textMuted
            elif lossPct < 1.0 && state.Network.LastPacketAgeMs < 1500 then "Excelente", Theme.success
            elif lossPct < 5.0 && state.Network.LastPacketAgeMs < 3000 then "Buena", Theme.warning
            else "Inestable", Theme.danger
        label, tone, lossPct, total

    let private virtualMicActive (state: State) = state.VirtualMicEnabled && state.VirtualMic.Enabled

    // ── Top bar ──────────────────────────────────────────────────

    let private logo : IView =
        Border.create [
            Border.width 34.0
            Border.height 34.0
            Border.cornerRadius 11.0
            Border.background (Theme.accentGradient ())
            Border.child (
                Border.create [
                    Border.horizontalAlignment HorizontalAlignment.Center
                    Border.verticalAlignment VerticalAlignment.Center
                    Border.child (Icons.icon MaterialIconKind.Microphone 20.0 Theme.textOnAccent)
                ])
        ]

    let private planChip (state: State) (dispatch: Msg -> unit) : IView =
        let label, fg, bg =
            if Licensing.isPro state.License then
                if state.License.IsTrial then
                    let days = state.License.DaysRemaining |> Option.map (fun d -> $" · {d} DÍAS") |> Option.defaultValue ""
                    "PRUEBA" + days, Theme.warning, Theme.warningSoft
                else "PRO", Theme.accentText, Theme.accentSoft
            else "FREE", Theme.textSecondary, Theme.bgElevated

        Button.create [
            Button.classes [ "ghost" ]
            Button.padding 0.0
            Button.verticalAlignment VerticalAlignment.Center
            ToolTip.tip "Licencia y AuroraMic Pro"
            Button.onClick (fun _ -> dispatch (Navigate SettingsPage))
            Button.content (pill fg bg label)
        ]

    let private navTabs (state: State) (dispatch: Msg -> unit) : IView =
        let tab page (label: string) icon =
            Button.create [
                Button.classes [ (if state.Page = page then "nav-active" else "nav") ]
                Button.onClick (fun _ -> dispatch (Navigate page))
                Button.content (hstack 6.0 [ Icons.tinted icon 15.0; TextBlock.create [ TextBlock.text label ] ])
            ] :> IView

        Border.create [
            Border.background Theme.bgCard
            Border.borderBrush Theme.border
            Border.borderThickness 1.0
            Border.cornerRadius 12.0
            Border.padding 3.0
            Border.child (
                hstack 2.0 [
                    tab HomePage "Inicio" MaterialIconKind.HomeVariantOutline
                    tab SettingsPage "Ajustes" MaterialIconKind.TuneVariant
                ])
        ]

    let topBar (state: State) (dispatch: Msg -> unit) : IView =
        Border.create [
            Border.padding (28.0, 14.0)
            Border.borderBrush Theme.border
            Border.borderThickness (0.0, 0.0, 0.0, 1.0)
            Border.child (
                Grid.create [
                    Grid.columnDefinitions "Auto, *, Auto, Auto"
                    Grid.children [
                        StackPanel.create [
                            Grid.column 0
                            StackPanel.orientation Orientation.Horizontal
                            StackPanel.spacing 10.0
                            StackPanel.children [
                                logo
                                StackPanel.create [
                                    StackPanel.verticalAlignment VerticalAlignment.Center
                                    StackPanel.children [
                                        text 16.0 FontWeight.Bold Theme.textPrimary "AuroraMic"
                                        text Theme.fontLabel FontWeight.Normal Theme.textMuted "Micrófono inalámbrico"
                                    ]
                                ]
                            ]
                        ]
                        Border.create [ Grid.column 2; Border.margin (12.0, 0.0); Border.child (navTabs state dispatch) ]
                        Border.create [ Grid.column 3; Border.child (planChip state dispatch) ]
                    ]
                ])
        ]

    // ── Banners ──────────────────────────────────────────────────

    let errorBanner (state: State) (dispatch: Msg -> unit) : IView option =
        if String.IsNullOrEmpty state.ErrorMsg then None
        else
            Some (
                Border.create [
                    Border.background Theme.dangerSoft
                    Border.borderBrush "#55f43f5e"
                    Border.borderThickness 1.0
                    Border.cornerRadius 14.0
                    Border.padding (14.0, 10.0)
                    Border.child (
                        Grid.create [
                            Grid.columnDefinitions "Auto, *, Auto"
                            Grid.children [
                                Border.create [ Grid.column 0; Border.margin (0.0, 0.0, 10.0, 0.0); Border.child (Icons.icon MaterialIconKind.AlertCircleOutline 20.0 Theme.danger) ]
                                Border.create [ Grid.column 1; Border.verticalAlignment VerticalAlignment.Center; Border.child (text Theme.fontBody FontWeight.Medium "#fecdd3" state.ErrorMsg) ]
                                Border.create [ Grid.column 2; Border.child (iconButton MaterialIconKind.Close "Cerrar" (fun _ -> dispatch ClearError)) ]
                            ]
                        ])
                ])

    let updateBanner (state: State) (dispatch: Msg -> unit) : IView option =
        let strip (icon: MaterialIconKind) (content: IView list) (trailing: IView option) =
            Border.create [
                Border.background Theme.accentSoft
                Border.borderBrush "#558b5cf6"
                Border.borderThickness 1.0
                Border.cornerRadius 14.0
                Border.padding (14.0, 10.0)
                Border.child (
                    Grid.create [
                        Grid.columnDefinitions "Auto, *, Auto"
                        Grid.children [
                            Border.create [ Grid.column 0; Border.margin (0.0, 0.0, 10.0, 0.0); Border.child (Icons.icon icon 20.0 Theme.accentText) ]
                            StackPanel.create [ Grid.column 1; StackPanel.spacing 6.0; StackPanel.verticalAlignment VerticalAlignment.Center; StackPanel.children content ]
                            match trailing with
                            | Some view -> Border.create [ Grid.column 2; Border.margin (10.0, 0.0, 0.0, 0.0); Border.child view ]
                            | None -> ()
                        ]
                    ])
            ] :> IView

        match state.Update with
        | DownloadingUpdate (version, percent) ->
            Some (
                strip MaterialIconKind.Download [
                    text Theme.fontBody FontWeight.SemiBold Theme.textPrimary $"Descargando AuroraMic {version} · {percent}%%"
                    ProgressBar.create [
                        ProgressBar.minimum 0.0
                        ProgressBar.maximum 100.0
                        ProgressBar.value (float percent)
                        ProgressBar.height 4.0
                        ProgressBar.minHeight 4.0
                        ProgressBar.foreground Theme.accent
                        ProgressBar.background "#14ffffff"
                    ]
                ] None)
        | UpdateReady version ->
            let streaming = match state.Status with Running (Some _) -> true | _ -> false
            Some (
                strip MaterialIconKind.ArrowUpCircleOutline [
                    text Theme.fontBody FontWeight.SemiBold Theme.textPrimary $"AuroraMic {version} está lista"
                    caption (
                        if streaming then "Se instala al cerrar la app. Si reiniciás ahora, el teléfono se reconecta solo."
                        else "Se instala sola la próxima vez que abras AuroraMic.")
                ] (Some (button [ "primary"; "compact" ] (Some MaterialIconKind.Restart) "Reiniciar" (fun () -> dispatch (Update RestartToUpdate)) [])))
        | UpdatesUnsupported | UpToDate | CheckingForUpdate | UpdateFailed _ -> None

    // ── Home: hero ───────────────────────────────────────────────

    /// Status orb: a glow halo around a tinted disc. Sized for the hero
    /// column of the desktop layout.
    let private orb (icon: MaterialIconKind) (color: string) (glow: float) : IView =
        let halo, disc = 190.0, 112.0
        Grid.create [
            Grid.width halo
            Grid.height halo
            Grid.horizontalAlignment HorizontalAlignment.Center
            Grid.children [
                Ellipse.create [ Ellipse.width halo; Ellipse.height halo; Ellipse.fill (Theme.radialGlow color glow) ]
                Border.create [
                    Border.width disc
                    Border.height disc
                    Border.cornerRadius (disc / 2.0)
                    Border.background (Theme.alpha color 0.13)
                    Border.borderBrush (Theme.alpha color 0.4)
                    Border.borderThickness 2.0
                    Border.horizontalAlignment HorizontalAlignment.Center
                    Border.verticalAlignment VerticalAlignment.Center
                    Border.child (
                        Border.create [
                            Border.horizontalAlignment HorizontalAlignment.Center
                            Border.verticalAlignment VerticalAlignment.Center
                            Border.child (Icons.icon icon 48.0 color)
                        ])
                ]
            ]
        ]

    /// 32-segment meter on a −48..0 dB scale with a peak-hold segment.
    let meter (rms: float32) (peak: float32) : IView =
        let segments = 32
        let floor = Theme.meterFloorDb
        let position (level: float32) = Math.Clamp((Theme.toDb level - floor) / -floor, 0.0, 1.0)
        let lit = int (Math.Round(position rms * float segments))
        let peakIndex = int (position peak * float segments) - 1

        vstack 8.0 [
            Grid.create [
                Grid.columnDefinitions "*, Auto"
                Grid.children [
                    Border.create [ Grid.column 0; Border.child (overline "Nivel de entrada") ]
                    Border.create [ Grid.column 1; Border.child (mono Theme.fontCaption Theme.textSecondary (Theme.formatDb rms)) ]
                ]
            ]
            UniformGrid.create [
                UniformGrid.columns segments
                UniformGrid.rows 1
                UniformGrid.height 12.0
                UniformGrid.children [
                    for i in 0 .. segments - 1 do
                        let segmentDb = floor + (-floor) * float (i + 1) / float segments
                        Border.create [
                            Border.margin (1.5, 0.0)
                            Border.cornerRadius 3.0
                            Border.background (
                                if i < lit then Theme.meterColorDb segmentDb
                                elif i = peakIndex then Theme.alpha (Theme.meterColorDb segmentDb) 0.65
                                else Theme.bgElevated)
                        ]
                ]
            ]
        ]

    let hero (state: State) (dispatch: Msg -> unit) : IView =
        let phase = phaseOf state
        let icon, color, glow, heading, detail =
            match phase with
            | Idle ->
                MaterialIconKind.MicrophoneOff, Theme.textMuted, 0.18,
                "Servidor detenido", "Inicialo para que tu teléfono pueda conectarse."
            | Waiting ->
                MaterialIconKind.AccessPoint, Theme.accent, 0.45,
                "Esperando al teléfono", "Abrí AuroraMic en el teléfono y tocá esta PC en la lista."
            | Streaming client ->
                MaterialIconKind.Microphone, Theme.success, 0.25 + float (min 0.5f state.RmsLevel),
                "Recibiendo audio", $"Desde {client}"
            | Stalled (client, seconds) ->
                MaterialIconKind.WifiStrengthAlertOutline, Theme.warning, 0.4,
                "Señal interrumpida", $"Sin audio de {client} hace {seconds} s. Revisá la WiFi del teléfono."

        let running = state.Status <> Stopped

        let action =
            if running then
                button [ "soft-danger" ] (Some MaterialIconKind.Stop) "Detener servidor" (fun () -> dispatch (Server Toggle))
                    [ Button.horizontalAlignment HorizontalAlignment.Stretch ]
            else
                button [ "primary" ] (Some MaterialIconKind.Play) "Iniciar servidor" (fun () -> dispatch (Server Toggle))
                    [ Button.horizontalAlignment HorizontalAlignment.Stretch; Button.padding (16.0, 13.0); Button.fontSize Theme.fontTitle ]

        let live =
            match phase with
            | Streaming _ | Stalled _ ->
                let label, tone, lossPct, total = quality state
                let bufferMs = state.Network.BufferedSamples / 48
                [ meter state.RmsLevel state.PeakLevel
                  WrapPanel.create [
                      WrapPanel.orientation Orientation.Horizontal
                      WrapPanel.horizontalAlignment HorizontalAlignment.Center
                      WrapPanel.children [
                          for chip in
                              [ dotPill tone (Theme.alpha tone 0.14) label
                                pill Theme.textSecondary Theme.bgElevated (if total = 0L then "SIN DATOS" else $"{lossPct:F1}%% PÉRDIDA")
                                pill Theme.textSecondary Theme.bgElevated $"BÚFER {bufferMs} MS" ] do
                              Border.create [ Border.margin (4.0, 0.0); Border.child chip ]
                      ]
                  ] :> IView ]
            | Idle | Waiting -> []

        Border.create [
            Border.background Theme.bgCard
            Border.borderBrush Theme.border
            Border.borderThickness 1.0
            Border.cornerRadius 22.0
            Border.padding (28.0, 24.0)
            Border.child (
                vstack 18.0 [
                    StackPanel.create [
                        StackPanel.spacing 6.0
                        StackPanel.margin (0.0, 4.0, 0.0, 6.0)
                        StackPanel.children [
                            orb icon color glow
                            TextBlock.create [
                                TextBlock.text heading
                                TextBlock.fontSize 24.0
                                TextBlock.fontWeight FontWeight.Bold
                                TextBlock.foreground Theme.textPrimary
                                TextBlock.horizontalAlignment HorizontalAlignment.Center
                            ]
                            TextBlock.create [
                                TextBlock.text detail
                                TextBlock.fontSize Theme.fontBody
                                TextBlock.foreground Theme.textSecondary
                                TextBlock.textWrapping TextWrapping.Wrap
                                TextBlock.textAlignment TextAlignment.Center
                                TextBlock.horizontalAlignment HorizontalAlignment.Center
                                TextBlock.maxWidth 380.0
                            ]
                        ]
                    ]
                    yield! live
                    action
                ])
        ]

    // ── Home: setup guide ────────────────────────────────────────

    let setupGuide (state: State) (dispatch: Msg -> unit) : IView option =
        let vmicDone = virtualMicActive state
        let serverDone = state.Status <> Stopped
        let phoneDone = match state.Status with Running (Some _) -> true | _ -> false

        // Once audio flows the guide has done its job, even if the user
        // chose not to use the virtual mic.
        if phoneDone then None
        else
            let steps =
                [ "Micrófono virtual", vmicDone
                  "Iniciar el servidor", serverDone
                  "Conectar el teléfono", phoneDone ]
            let current = steps |> List.findIndex (snd >> not)

            let detailAndAction index : IView list =
                match index with
                | 0 when state.VirtualMic.DriverAvailable ->
                    [ caption "Hace que Discord, OBS o Zoom vean tu teléfono como un micrófono."
                      button [ "secondary"; "compact" ] (Some MaterialIconKind.Microphone) "Activar micrófono virtual" (fun () -> dispatch (Server ToggleVirtualMic)) [ Button.horizontalAlignment HorizontalAlignment.Left ] ]
                | 0 ->
                    [ caption $"Instalá {driverName ()} una vez (es gratis) para que otras apps vean el micrófono. Podés saltearlo si solo querés escuchar."
                      WrapPanel.create [
                          WrapPanel.orientation Orientation.Horizontal
                          WrapPanel.itemSpacing 8.0
                          WrapPanel.lineSpacing 6.0
                          WrapPanel.children [
                              button [ "secondary"; "compact" ] (Some MaterialIconKind.OpenInNew) $"Descargar {driverName ()}" (fun () -> openUrl (driverUrl ())) []
                              button [ "ghost"; "compact" ] (Some MaterialIconKind.Refresh) "Ya lo instalé" (fun () -> dispatch (Server RescanVirtualMic)) [] ]
                      ] ]
                | 1 -> [ caption "Tocá Iniciar servidor, arriba." ]
                | _ ->
                    [ caption "Abrí la app y tocá esta PC. Si no aparece, usá la dirección de abajo."
                      button [ "ghost"; "compact" ] (Some MaterialIconKind.Android) "Descargar la app Android" (fun () -> openUrl (Updater.repositoryUrl + "/releases/latest")) [ Button.horizontalAlignment HorizontalAlignment.Left ] ]

            let stepRow index (label: string, isDone: bool) : IView =
                let isCurrent = index = current
                let marker : IView =
                    Border.create [
                        Border.width 26.0
                        Border.height 26.0
                        Border.cornerRadius 13.0
                        Border.verticalAlignment VerticalAlignment.Top
                        Border.background (
                            if isDone then Theme.success
                            elif isCurrent then Theme.accent
                            else Theme.bgElevated)
                        Border.child (
                            Border.create [
                                Border.horizontalAlignment HorizontalAlignment.Center
                                Border.verticalAlignment VerticalAlignment.Center
                                Border.child (
                                    if isDone then Icons.icon MaterialIconKind.Check 16.0 Theme.textOnAccent
                                    else text Theme.fontCaption FontWeight.Bold (if isCurrent then Theme.textOnAccent else Theme.textMuted) (string (index + 1)))
                            ])
                    ]

                Border.create [
                    Border.background (if isCurrent then "#08ffffff" else "#00000000")
                    Border.cornerRadius 14.0
                    Border.padding (12.0, 10.0)
                    Border.child (
                        Grid.create [
                            Grid.columnDefinitions "Auto, *"
                            Grid.children [
                                Border.create [ Grid.column 0; Border.margin (0.0, 0.0, 12.0, 0.0); Border.child marker ]
                                StackPanel.create [
                                    Grid.column 1
                                    StackPanel.spacing 6.0
                                    StackPanel.verticalAlignment VerticalAlignment.Center
                                    StackPanel.children [
                                        text Theme.fontBody FontWeight.SemiBold
                                            (if isDone then Theme.textSecondary elif isCurrent then Theme.textPrimary else Theme.textMuted)
                                            label
                                        if isCurrent then yield! detailAndAction index
                                    ]
                                ]
                            ]
                        ])
                ]

            Some (
                Border.create [
                    Border.background Theme.bgCard
                    Border.borderBrush Theme.border
                    Border.borderThickness 1.0
                    Border.cornerRadius Theme.radiusCard
                    Border.padding (8.0, 12.0)
                    Border.child (
                        vstack 2.0 [
                            Border.create [ Border.padding (12.0, 2.0, 12.0, 6.0); Border.child (overline "Primeros pasos") ]
                            yield! steps |> List.mapi stepRow
                        ])
                ])

    // ── Home: phone address, virtual mic, recording ─────────────

    let connectCard (state: State) (dispatch: Msg -> unit) : IView option =
        match phaseOf state with
        | Streaming _ | Stalled _ -> None
        | Idle | Waiting ->
            match state.LocalIps with
            | [] ->
                Some (card [
                    overline "Conectá tu teléfono"
                    body "No hay ninguna red activa. Conectá esta PC a la misma WiFi que el teléfono." ])
            | primary :: others ->
                let address = $"{primary}:{state.Port}"
                Some (card [
                    overline "Conectá tu teléfono"
                    Grid.create [
                        Grid.columnDefinitions "*, Auto"
                        Grid.children [
                            StackPanel.create [
                                Grid.column 0
                                StackPanel.orientation Orientation.Horizontal
                                StackPanel.verticalAlignment VerticalAlignment.Center
                                StackPanel.children [
                                    mono 24.0 Theme.textPrimary primary
                                    mono 24.0 Theme.textMuted $":{state.Port}"
                                ]
                            ]
                            Button.create [
                                Grid.column 1
                                Button.classes [ "secondary"; "compact" ]
                                Button.verticalAlignment VerticalAlignment.Center
                                Button.onClick (fun args ->
                                    copyToClipboard address args
                                    dispatch (ShowToast (ToastSuccess, $"Copiado: {address}")))
                                Button.content (hstack 6.0 [ Icons.tinted MaterialIconKind.ContentCopy 14.0; TextBlock.create [ TextBlock.text "Copiar" ] ])
                            ]
                        ]
                    ]
                    caption (
                        "Teléfono y PC en la misma WiFi."
                        + (if others.IsEmpty then "" else "  Otras redes de esta PC: " + String.Join(", ", others)))
                ])

    let virtualMicCard (state: State) (dispatch: Msg -> unit) : IView =
        let active = virtualMicActive state
        let driver = state.VirtualMic.DriverAvailable

        let subtitle =
            match state.VirtualMic.SourceName with
            | Some name when active -> text Theme.fontCaption FontWeight.Normal Theme.success $"En Discord, OBS o Zoom elegí «{name}»"
            | _ when driver -> caption "Otras apps verán tu teléfono como un micrófono."
            | _ -> caption $"Necesita {driverName ()}: se instala una vez."

        let trailing : IView list =
            if driver then [ toggle active (fun () -> dispatch (Server ToggleVirtualMic)) true ]
            else
                [ button [ "ghost"; "compact" ] None "Ya lo instalé" (fun () -> dispatch (Server RescanVirtualMic)) []
                  button [ "secondary"; "compact" ] (Some MaterialIconKind.OpenInNew) "Instalar" (fun () -> openUrl (driverUrl ())) [] ]

        rowCard
            (iconTile MaterialIconKind.Microphone (if active then Theme.success else Theme.accentText) (if active then Theme.successSoft else Theme.accentSoft))
            "Micrófono virtual"
            subtitle
            trailing

    let recordingCard (state: State) (dispatch: Msg -> unit) : IView =
        let pro = Licensing.isPro state.License
        match state.RecordingStatus with
        | RecordingStatus.Recording startedAt ->
            let elapsed = (DateTime.Now - startedAt).ToString(@"hh\:mm\:ss")
            let sizeMb = float state.RecordingFileSize / (1024.0 * 1024.0)
            rowCard
                (iconTile MaterialIconKind.RecordCircle Theme.danger Theme.dangerSoft)
                "Grabando"
                (mono Theme.fontCaption Theme.danger $"{elapsed} · {sizeMb:F1} MB")
                [ button [ "soft-danger"; "compact" ] (Some MaterialIconKind.Stop) "Detener" (fun () -> dispatch (Recording StopRecording)) [] ]
        | NotRecording when pro ->
            let running = state.Status <> Stopped
            rowCard
                (iconTile MaterialIconKind.RecordCircleOutline Theme.danger Theme.dangerSoft)
                "Grabación"
                (caption (if running then "Guarda en WAV todo lo que llega del teléfono." else "Disponible con el servidor iniciado."))
                [ button [ "secondary"; "compact" ] (Some MaterialIconKind.Record) "Grabar" (fun () -> dispatch (Recording StartRecording))
                    [ Button.isEnabled running ] ]
        | NotRecording ->
            rowCard
                (iconTile MaterialIconKind.RecordCircleOutline Theme.textMuted Theme.bgElevated)
                "Grabación"
                (caption "Disponible en AuroraMic Pro.")
                [ button [ "ghost"; "compact" ] (Some MaterialIconKind.CrownOutline) "Ver Pro" (fun () -> dispatch (Navigate SettingsPage)) [] ]

    let private statTile (label: string) (value: string) : IView =
        Border.create [
            Border.background Theme.bgElevated
            Border.cornerRadius 12.0
            Border.padding (12.0, 10.0)
            Border.margin 4.0
            Border.child (vstack 2.0 [ overline label; mono Theme.fontTitle Theme.textPrimary value ])
        ]

    /// Live connection details; takes the place of the connect card once
    /// the phone is streaming.
    let sessionCard (state: State) : IView option =
        match phaseOf state with
        | Idle | Waiting -> None
        | Streaming client | Stalled (client, _) ->
            let n = state.Network
            let thisPc =
                match state.LocalIps with
                | ip :: _ -> $"{ip}:{state.Port}"
                | [] -> $":{state.Port}"
            Some (card [
                overline "Sesión"
                UniformGrid.create [
                    UniformGrid.columns 2
                    UniformGrid.margin (-4.0)
                    UniformGrid.children [
                        statTile "Teléfono" client
                        statTile "Esta PC" thisPc
                        statTile "Paquetes" (string n.PacketsReceived)
                        statTile "Perdidos" (string n.PacketsLost)
                    ]
                ]
            ])

    /// Desktop layout: two columns that each stack their cards. The window's
    /// minimum width keeps both columns readable.
    let private columns (left: IView list) (right: IView list) : IView =
        let column (col: int) (children: IView list) : IView =
            StackPanel.create [
                Grid.column col
                StackPanel.spacing 16.0
                StackPanel.children children
            ]
        Grid.create [
            Grid.columnDefinitions "*, 20, 1.15*"
            Grid.children [ column 0 left; column 2 right ]
        ]

    let homePage (state: State) (dispatch: Msg -> unit) : IView list =
        let guide = setupGuide state dispatch
        // While the guide is on its first step it already carries the
        // virtual-mic actions; showing the card too would duplicate them.
        let guideOwnsVirtualMic = guide.IsSome && not (virtualMicActive state)
        let right =
            [ match guide with
              | Some view -> yield view
              | None -> ()
              match connectCard state dispatch with
              | Some connect -> yield connect
              | None -> ()
              match sessionCard state with
              | Some session -> yield session
              | None -> ()
              if not guideOwnsVirtualMic then yield virtualMicCard state dispatch
              yield recordingCard state dispatch ]
        [ columns [ hero state dispatch ] right ]

    // ── Settings ─────────────────────────────────────────────────

    let private section (icon: MaterialIconKind) (heading: string) (rows: IView list) : IView =
        card [
            hstack 10.0 [ Icons.icon icon 18.0 Theme.accentText; title heading ]
            yield! rows |> List.mapi (fun i row -> if i = 0 then [ row ] else [ divider; row ]) |> List.concat
        ]

    /// Label + description on the left, control on the right; stacks when
    /// the control is wide.
    let private settingRow (label: string) (description: string) (control: IView) : IView =
        Grid.create [
            Grid.columnDefinitions "*, Auto"
            Grid.children [
                StackPanel.create [
                    Grid.column 0
                    StackPanel.spacing 2.0
                    StackPanel.verticalAlignment VerticalAlignment.Center
                    StackPanel.margin (0.0, 0.0, 16.0, 0.0)
                    StackPanel.children [
                        text Theme.fontBody FontWeight.Medium Theme.textPrimary label
                        if description <> "" then caption description
                    ]
                ]
                Border.create [ Grid.column 1; Border.verticalAlignment VerticalAlignment.Center; Border.child control ]
            ]
        ]

    let private stackedRow (label: string) (description: string) (control: IView) : IView =
        vstack 8.0 [
            vstack 2.0 [
                text Theme.fontBody FontWeight.Medium Theme.textPrimary label
                if description <> "" then caption description
            ]
            control
        ]

    let private audioSection (state: State) (dispatch: Msg -> unit) =
        section MaterialIconKind.SpeakerWireless "Audio" [
            stackedRow "Salida" "Dónde suena el audio del teléfono. El micrófono virtual la elige solo." (
                Grid.create [
                    Grid.columnDefinitions "*, Auto"
                    Grid.children [
                        ComboBox.create [
                            Grid.column 0
                            ComboBox.dataItems state.AvailableOutputs
                            ComboBox.selectedItem state.SelectedOutput
                            ComboBox.horizontalAlignment HorizontalAlignment.Stretch
                            ComboBox.cornerRadius Theme.radiusInput
                            ComboBox.padding (12.0, 9.0)
                            ComboBox.onSelectedItemChanged (fun v ->
                                match v with
                                | :? string as device when not (String.IsNullOrWhiteSpace device) && device <> state.SelectedOutput ->
                                    dispatch (Server (SetOutputDevice device))
                                | _ -> ())
                        ]
                        Border.create [
                            Grid.column 1
                            Border.margin (8.0, 0.0, 0.0, 0.0)
                            Border.child (iconButton MaterialIconKind.Refresh "Buscar dispositivos" (fun _ -> dispatch (Server RefreshDevices)))
                        ]
                    ]
                ])
            stackedRow "Volumen" "" (
                Grid.create [
                    Grid.columnDefinitions "Auto, *, Auto"
                    Grid.children [
                        Border.create [
                            Grid.column 0
                            Border.margin (0.0, 0.0, 10.0, 0.0)
                            Border.child (Icons.icon (if state.Volume = 0.0f then MaterialIconKind.VolumeOff else MaterialIconKind.VolumeHigh) 18.0 Theme.textSecondary)
                        ]
                        Slider.create [
                            Grid.column 1
                            Slider.minimum 0.0
                            Slider.maximum 2.0
                            Slider.value (float state.Volume)
                            Slider.verticalAlignment VerticalAlignment.Center
                            Slider.onValueChanged (fun v -> if abs (float32 v - state.Volume) > 0.001f then dispatch (Server (SetVolume (float32 v))))
                        ]
                        Border.create [
                            Grid.column 2
                            Border.width 52.0
                            Border.child (mono Theme.fontBody Theme.textPrimary $"{state.Volume * 100.0f:F0}%%")
                            Border.margin (10.0, 0.0, 0.0, 0.0)
                        ]
                    ]
                ])
        ]

    let private networkSection (state: State) (dispatch: Msg -> unit) =
        section MaterialIconKind.Lan "Red" [
            settingRow "Puerto UDP"
                (if state.Status = Stopped then "Cambialo solo si otro programa usa el 50006." else "Detené el servidor para cambiarlo.")
                (NumericUpDown.create [
                    NumericUpDown.minimum 1024m
                    NumericUpDown.maximum 65535m
                    NumericUpDown.increment 1m
                    NumericUpDown.formatString "0"
                    NumericUpDown.value (decimal state.Port)
                    NumericUpDown.width 150.0
                    NumericUpDown.cornerRadius Theme.radiusInput
                    NumericUpDown.isEnabled (state.Status = Stopped)
                    NumericUpDown.onValueChanged (fun (v: Nullable<decimal>) ->
                        if v.HasValue && int v.Value <> state.Port then dispatch (Server (SetPort (int v.Value))))
                ])
            stackedRow "Direcciones de esta PC" "" (
                vstack 6.0 [
                    if state.LocalIps.IsEmpty then caption "Sin redes activas."
                    for ip in state.LocalIps do
                        let address = $"{ip}:{state.Port}"
                        Grid.create [
                            Grid.columnDefinitions "*, Auto"
                            Grid.children [
                                Border.create [ Grid.column 0; Border.verticalAlignment VerticalAlignment.Center; Border.child (mono Theme.fontBody Theme.textPrimary address) ]
                                Border.create [ Grid.column 1; Border.child (iconButton MaterialIconKind.ContentCopy "Copiar" (fun args ->
                                    copyToClipboard address args
                                    dispatch (ShowToast (ToastSuccess, $"Copiado: {address}")))) ]
                            ]
                        ]
                ])
        ]

    let private recordingSection (state: State) (dispatch: Msg -> unit) =
        section MaterialIconKind.RecordCircleOutline "Grabación" [
            stackedRow "Carpeta" "" (
                Grid.create [
                    Grid.columnDefinitions "*, Auto"
                    Grid.children [
                        Border.create [
                            Grid.column 0
                            Border.verticalAlignment VerticalAlignment.Center
                            Border.child (
                                TextBlock.create [
                                    TextBlock.text state.RecordingsPath
                                    TextBlock.fontFamily Theme.mono
                                    TextBlock.fontSize Theme.fontCaption
                                    TextBlock.foreground Theme.textSecondary
                                    TextBlock.textTrimming TextTrimming.PrefixCharacterEllipsis
                                ])
                        ]
                        Border.create [ Grid.column 1; Border.child (button [ "ghost"; "compact" ] (Some MaterialIconKind.FolderOpenOutline) "Abrir" (fun () ->
                            IO.Directory.CreateDirectory state.RecordingsPath |> ignore
                            openUrl state.RecordingsPath) []) ]
                    ]
                ])
            settingRow "Grabar al iniciar el servidor" (if Licensing.isPro state.License then "" else "Función Pro.")
                (toggle state.AutoRecord (fun () -> dispatch (Recording ToggleAutoRecord)) (Licensing.isPro state.License))
        ]

    let private licenseSection (state: State) (dispatch: Msg -> unit) =
        let pro = Licensing.isPro state.License
        let status =
            if state.License.IsTrial then
                pill Theme.warning Theme.warningSoft
                    (state.License.DaysRemaining |> Option.map (fun d -> $"PRUEBA · {d} DÍAS") |> Option.defaultValue "PRUEBA")
            elif pro then pill Theme.accentText Theme.accentSoft "PRO ACTIVO"
            else pill Theme.textSecondary Theme.bgElevated "FREE"

        section MaterialIconKind.CrownOutline "AuroraMic Pro" [
            settingRow state.License.Message "Grabación WAV y exportar diagnóstico. La licencia se verifica en tu PC, sin cuenta." status
            if not pro || state.License.IsTrial then
                vstack 10.0 [
                    TextBox.create [
                        TextBox.placeHolderText "Pegá tu clave AURORAMIC1…"
                        TextBox.text state.LicenseKeyInput
                        TextBox.fontFamily Theme.mono
                        TextBox.fontSize Theme.fontCaption
                        TextBox.cornerRadius Theme.radiusInput
                        TextBox.padding (12.0, 9.0)
                        TextBox.onTextChanged (fun value -> if value <> state.LicenseKeyInput then dispatch (License (SetInput value)))
                    ]
                    hstack 8.0 [
                        button [ "primary"; "compact" ] (Some MaterialIconKind.KeyOutline) "Activar" (fun () -> dispatch (License ActivateCurrent))
                            [ Button.isEnabled (not (String.IsNullOrWhiteSpace state.LicenseKeyInput)) ]
                        button [ "ghost"; "compact" ] (Some MaterialIconKind.OpenInNew) "Comprar Pro" (fun () ->
                            openUrl (Updater.repositoryUrl + "/blob/master/PRICING.md")) []
                    ]
                ]
            else
                button [ "ghost"; "compact" ] None "Quitar licencia de esta PC" (fun () -> dispatch (License Deactivate)) [ Button.horizontalAlignment HorizontalAlignment.Left ]
        ]

    let private updatesSection (state: State) (dispatch: Msg -> unit) =
        let status =
            match state.Update with
            | UpdatesUnsupported -> "Esta copia no se actualiza sola: instalala desde GitHub Releases."
            | UpToDate -> "Al día. Se actualiza sola en segundo plano."
            | CheckingForUpdate -> "Buscando actualizaciones…"
            | DownloadingUpdate (version, percent) -> $"Descargando {version} ({percent}%%)…"
            | UpdateReady version -> $"{version} lista; se instala al reiniciar."
            | UpdateFailed _ -> "No se pudo buscar (¿sin internet?). Se reintenta más tarde."

        let action : IView =
            match state.Update with
            | UpdatesUnsupported ->
                button [ "secondary"; "compact" ] (Some MaterialIconKind.OpenInNew) "Ver releases" (fun () -> openUrl (Updater.repositoryUrl + "/releases/latest")) []
            | UpToDate | UpdateFailed _ ->
                button [ "secondary"; "compact" ] (Some MaterialIconKind.Refresh) "Buscar" (fun () -> dispatch (Update (CheckForUpdate true))) []
            | UpdateReady _ ->
                button [ "primary"; "compact" ] (Some MaterialIconKind.Restart) "Reiniciar" (fun () -> dispatch (Update RestartToUpdate)) []
            | CheckingForUpdate | DownloadingUpdate _ ->
                ProgressBar.create [ ProgressBar.isIndeterminate true; ProgressBar.width 80.0; ProgressBar.foreground Theme.accent ]

        section MaterialIconKind.Update "Actualizaciones" [
            settingRow $"AuroraMic {state.AppVersion}" status action
        ]

    let private diagnosticsSection (state: State) (dispatch: Msg -> unit) =
        let stat = statTile
        let n = state.Network
        section MaterialIconKind.ChartBoxOutline "Diagnóstico" [
            UniformGrid.create [
                UniformGrid.columns 3
                UniformGrid.margin (-4.0)
                UniformGrid.children [
                    stat "Recibidos" (string n.PacketsReceived)
                    stat "Perdidos" (string n.PacketsLost)
                    stat "Tardíos" (string n.PacketsLate)
                    stat "Rechazados" (string n.RejectedPackets)
                    stat "Ocultados" (string n.ConcealedSamples)
                    stat "Búfer" $"{n.BufferedSamples / 48} ms"
                ]
            ]
            settingRow "Exportar diagnóstico" "Un archivo de texto para soporte. No incluye audio." (
                button [ "secondary"; "compact" ] (Some MaterialIconKind.FileExportOutline) "Exportar" (fun () -> dispatch (Server ExportDiagnostics)) [])
        ]

    let settingsPage (state: State) (dispatch: Msg -> unit) : IView list =
        [ columns
            [ audioSection state dispatch
              networkSection state dispatch
              recordingSection state dispatch ]
            [ licenseSection state dispatch
              updatesSection state dispatch
              diagnosticsSection state dispatch ] ]

    // ── Toasts (floating) ────────────────────────────────────────

    let private toast (item: Toast) (dispatch: Msg -> unit) : IView =
        let icon, color =
            match item.Kind with
            | ToastSuccess -> MaterialIconKind.CheckCircle, Theme.success
            | ToastError -> MaterialIconKind.AlertCircle, Theme.danger
            | ToastWarning -> MaterialIconKind.Alert, Theme.warning
            | ToastInfo -> MaterialIconKind.Information, Theme.info

        Border.create [
            Border.background Theme.bgElevated
            Border.borderBrush Theme.borderStrong
            Border.borderThickness 1.0
            Border.cornerRadius 14.0
            Border.padding (14.0, 10.0, 6.0, 10.0)
            Border.boxShadow (BoxShadow.Parse "0 10 30 0 #80000000")
            Border.child (
                Grid.create [
                    Grid.columnDefinitions "Auto, *, Auto"
                    Grid.children [
                        Border.create [ Grid.column 0; Border.margin (0.0, 0.0, 10.0, 0.0); Border.child (Icons.icon icon 20.0 color) ]
                        Border.create [ Grid.column 1; Border.verticalAlignment VerticalAlignment.Center; Border.child (text Theme.fontBody FontWeight.Medium Theme.textPrimary item.Message) ]
                        Border.create [ Grid.column 2; Border.child (iconButton MaterialIconKind.Close "Cerrar" (fun _ -> dispatch (DismissToast item.Timestamp))) ]
                    ]
                ])
        ]

    let toastStack (state: State) (dispatch: Msg -> unit) : IView =
        StackPanel.create [
            StackPanel.spacing 8.0
            StackPanel.maxWidth 380.0
            StackPanel.margin 18.0
            StackPanel.horizontalAlignment HorizontalAlignment.Right
            StackPanel.verticalAlignment VerticalAlignment.Bottom
            // Newest at the bottom, closest to where the eye ends.
            StackPanel.children (state.Toasts |> List.rev |> List.map (fun t -> toast t dispatch))
        ]
