namespace AuroraMic.Client

open System
open System.Threading.Tasks
open Avalonia
open Avalonia.Controls
open Avalonia.Controls.ApplicationLifetimes
open Avalonia.Controls.Shapes
open Avalonia.Controls.Primitives
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Hosts
open Avalonia.FuncUI.Types
open Avalonia.Layout
open Avalonia.Media
open Avalonia.Threading
open AuroraMic.Design
open Material.Icons
open Material.Icons.Avalonia
open Avalonia.FuncUI.Builder

[<AutoOpen>]
module private MaterialIconDsl =
    module MaterialIcon =
        let create (attrs: IAttr<MaterialIcon> list) : IView<MaterialIcon> = ViewBuilder.Create<MaterialIcon>(attrs)

    type MaterialIcon with
        static member kind<'t when 't :> MaterialIcon>(value: MaterialIconKind) : IAttr<'t> =
            AttrBuilder<'t>.CreateProperty<Nullable<MaterialIconKind>>(MaterialIcon.KindProperty, Nullable(value), ValueNone)

/// Everything the phone screen shows, as plain data. The component in
/// MainView owns the side effects; this keeps the layout previewable.
type Phase =
    | Idle
    | Connecting
    | Live
    | Lost

type UpdateView =
    { Available: AppUpdate.Available
      Progress: int option
      Error: string }

type ScreenModel =
    { Phase: Phase
      ServerIp: string
      ServerPort: int
      Servers: DiscoveryListener.DiscoveredServer list
      Rms: float32
      Peak: float32
      PacketsSent: int64
      NoiseSuppression: bool
      NoiseSuppressionNative: bool
      Error: string
      Update: UpdateView option
      ManualOpen: bool }

type ScreenActions =
    { Toggle: unit -> unit
      Select: DiscoveryListener.DiscoveredServer -> unit
      SetIp: string -> unit
      SetPort: int -> unit
      SetNoiseSuppression: bool -> unit
      SetManualOpen: bool -> unit
      InstallUpdate: AppUpdate.Available -> unit
      DismissError: unit -> unit }

/// Phone layout. docs/UI_DESIGN.md
module Screen =

    let private text (size: float) (weight: FontWeight) (color: string) (value: string) : IView =
        TextBlock.create [
            TextBlock.text value
            TextBlock.fontSize size
            TextBlock.fontWeight weight
            TextBlock.foreground color
            TextBlock.textWrapping TextWrapping.Wrap
        ]

    let private caption (value: string) = text Theme.fontCaption FontWeight.Normal Theme.textSecondary value

    let private overline (value: string) : IView =
        TextBlock.create [
            TextBlock.text (value.ToUpperInvariant())
            TextBlock.fontSize Theme.fontLabel
            TextBlock.fontWeight FontWeight.SemiBold
            TextBlock.foreground Theme.textMuted
        ]

    let private mono (size: float) (color: string) (value: string) : IView =
        TextBlock.create [
            TextBlock.text value
            TextBlock.fontSize size
            TextBlock.fontFamily Theme.mono
            TextBlock.fontWeight FontWeight.SemiBold
            TextBlock.foreground color
        ]

    let private icon (kind: MaterialIconKind) (size: float) (color: string) : IView =
        MaterialIcon.create [
            MaterialIcon.kind kind
            MaterialIcon.width size
            MaterialIcon.height size
            MaterialIcon.foreground color
            MaterialIcon.verticalAlignment VerticalAlignment.Center
        ]

    let private tinted (kind: MaterialIconKind) (size: float) : IView =
        MaterialIcon.create [
            MaterialIcon.kind kind
            MaterialIcon.width size
            MaterialIcon.height size
            MaterialIcon.verticalAlignment VerticalAlignment.Center
        ]

    let private button (classes: string list) (kind: MaterialIconKind option) (label: string) (onClick: unit -> unit) (attrs: IAttr<Button> list) : IView =
        Button.create [
            Button.classes classes
            Button.horizontalContentAlignment HorizontalAlignment.Center
            Button.onClick (fun _ -> onClick ())
            Button.content (
                StackPanel.create [
                    StackPanel.orientation Orientation.Horizontal
                    StackPanel.spacing 8.0
                    StackPanel.children [
                        match kind with
                        | Some k -> tinted k 16.0
                        | None -> ()
                        TextBlock.create [ TextBlock.text label; TextBlock.verticalAlignment VerticalAlignment.Center ]
                    ]
                ])
            yield! attrs
        ]

    let private card (children: IView list) : IView =
        Border.create [
            Border.background Theme.bgCard
            Border.borderBrush Theme.border
            Border.borderThickness 1.0
            Border.cornerRadius Theme.radiusCard
            Border.padding 16.0
            Border.child (StackPanel.create [ StackPanel.spacing 12.0; StackPanel.children children ])
        ]

    let private pill (fg: string) (label: string) : IView =
        Border.create [
            Border.background (Theme.alpha fg 0.14)
            Border.cornerRadius Theme.radiusFull
            Border.padding (10.0, 4.0)
            Border.child (text Theme.fontLabel FontWeight.Bold fg label)
        ]

    let private toggle (isOn: bool) (enabled: bool) (onClick: unit -> unit) : IView =
        ToggleSwitch.create [
            ToggleSwitch.isChecked isOn
            ToggleSwitch.isEnabled enabled
            ToggleSwitch.onContent ""
            ToggleSwitch.offContent ""
            ToggleSwitch.minWidth 0.0
            ToggleSwitch.verticalAlignment VerticalAlignment.Center
            ToggleSwitch.onClick (fun _ -> onClick ())
        ]

    // ── Top bar ──────────────────────────────────────────────────

    let private topBar : IView =
        Border.create [
            Border.padding (20.0, 14.0)
            Border.child (
                StackPanel.create [
                    StackPanel.orientation Orientation.Horizontal
                    StackPanel.spacing 10.0
                    StackPanel.children [
                        Border.create [
                            Border.width 34.0
                            Border.height 34.0
                            Border.cornerRadius 10.0
                            Border.background (Theme.accentGradient ())
                            Border.child (
                                Border.create [
                                    Border.horizontalAlignment HorizontalAlignment.Center
                                    Border.verticalAlignment VerticalAlignment.Center
                                    Border.child (icon MaterialIconKind.Microphone 18.0 Theme.textOnAccent)
                                ])
                        ]
                        StackPanel.create [
                            StackPanel.verticalAlignment VerticalAlignment.Center
                            StackPanel.children [
                                text 17.0 FontWeight.Bold Theme.textPrimary "AuroraMic"
                                text Theme.fontLabel FontWeight.Normal Theme.textMuted "Tu teléfono como micrófono de la PC"
                            ]
                        ]
                    ]
                ])
        ]

    // ── Update ───────────────────────────────────────────────────

    let private updateCard (model: ScreenModel) (actions: ScreenActions) (update: UpdateView) : IView =
        let running = model.Phase <> Idle
        let sizeMb = float update.Available.SizeBytes / (1024.0 * 1024.0)
        Border.create [
            Border.background (Theme.gradient "#2a2357" "#1d2350")
            Border.borderBrush (Theme.alpha Theme.accent 0.35)
            Border.borderThickness 1.0
            Border.cornerRadius Theme.radiusCard
            Border.padding 14.0
            Border.child (
                StackPanel.create [
                    StackPanel.spacing 10.0
                    StackPanel.children [
                        Grid.create [
                            Grid.columnDefinitions "Auto, *, Auto"
                            Grid.children [
                                Border.create [ Grid.column 0; Border.margin (0.0, 0.0, 10.0, 0.0); Border.child (icon MaterialIconKind.ArrowUpCircleOutline 22.0 Theme.accentText) ]
                                StackPanel.create [
                                    Grid.column 1
                                    StackPanel.verticalAlignment VerticalAlignment.Center
                                    StackPanel.children [
                                        text Theme.fontBody FontWeight.SemiBold Theme.textPrimary $"AuroraMic {update.Available.Version}"
                                        caption (
                                            match update.Progress with
                                            | Some p when p >= 100 -> "Abriendo el instalador de Android…"
                                            | Some p -> $"Descargando… {p}%%"
                                            | None when running -> "Detené el micrófono para actualizar."
                                            | None -> $"{sizeMb:F0} MB · tu configuración se mantiene")
                                    ]
                                ]
                                match update.Progress with
                                | None ->
                                    Border.create [
                                        Grid.column 2
                                        Border.child (
                                            button [ "primary"; "compact" ] None "Actualizar" (fun () -> actions.InstallUpdate update.Available)
                                                [ Button.isEnabled (not running) ])
                                    ]
                                | Some _ -> ()
                            ]
                        ]
                        match update.Progress with
                        | Some p ->
                            ProgressBar.create [
                                ProgressBar.minimum 0.0
                                ProgressBar.maximum 100.0
                                ProgressBar.value (float p)
                                ProgressBar.height 6.0
                                ProgressBar.cornerRadius 3.0
                                ProgressBar.foreground (Theme.accentGradient ())
                                ProgressBar.background Theme.bgElevated
                            ]
                        | None -> ()
                        if not (String.IsNullOrWhiteSpace update.Error) then
                            text Theme.fontCaption FontWeight.Normal Theme.warning update.Error
                    ]
                ])
        ]

    // ── Hero: the big mic button ─────────────────────────────────

    let private targetLabel (model: ScreenModel) =
        if String.IsNullOrWhiteSpace model.ServerIp then "ninguna PC elegida"
        else $"{model.ServerIp}:{model.ServerPort}"

    /// The button is the whole point of the app, so it is big, round and
    /// in the middle. The halo grows with the voice level while live.
    let private micButton (model: ScreenModel) (actions: ScreenActions) : IView =
        let color, kind, fill =
            match model.Phase with
            | Idle -> Theme.accent, MaterialIconKind.Microphone, Theme.accentGradient ()
            | Connecting -> Theme.accentText, MaterialIconKind.DotsHorizontal, (SolidColorBrush(Color.Parse Theme.bgElevated) :> IBrush)
            | Live -> Theme.success, MaterialIconKind.Microphone, Theme.gradient "#22c55e" "#0ea5a4"
            | Lost -> Theme.warning, MaterialIconKind.WifiStrengthAlertOutline, Theme.gradient "#f5a524" "#ea580c"

        let level =
            match model.Phase with
            | Live -> float (Math.Clamp((Theme.toDb model.Rms - Theme.meterFloorDb) / -Theme.meterFloorDb, 0.0, 1.0))
            | _ -> 0.0

        let box = 260.0
        let disc = 148.0
        let halo = disc + 40.0 + level * 70.0
        let glow = match model.Phase with Idle -> 0.35 | Connecting -> 0.25 | Live -> 0.3 + level * 0.4 | Lost -> 0.4

        Grid.create [
            Grid.width box
            Grid.height box
            Grid.horizontalAlignment HorizontalAlignment.Center
            Grid.children [
                Ellipse.create [
                    Ellipse.width box
                    Ellipse.height box
                    Ellipse.fill (Theme.radialGlow color glow)
                ]
                Ellipse.create [
                    Ellipse.width halo
                    Ellipse.height halo
                    Ellipse.horizontalAlignment HorizontalAlignment.Center
                    Ellipse.verticalAlignment VerticalAlignment.Center
                    Ellipse.fill (Theme.alpha color 0.12)
                    Ellipse.stroke (Theme.alpha color 0.35)
                    Ellipse.strokeThickness 1.5
                ]
                Button.create [
                    Button.classes [ "round" ]
                    Button.width disc
                    Button.height disc
                    Button.horizontalAlignment HorizontalAlignment.Center
                    Button.verticalAlignment VerticalAlignment.Center
                    Button.background fill
                    Button.borderThickness 0.0
                    Button.isEnabled (model.Phase <> Connecting)
                    Button.onClick (fun _ -> actions.Toggle ())
                    Button.content (
                        Border.create [
                            Border.horizontalAlignment HorizontalAlignment.Center
                            Border.verticalAlignment VerticalAlignment.Center
                            Border.child (
                                match model.Phase with
                                | _ -> icon kind 60.0 (if model.Phase = Connecting then Theme.accentText else Theme.textOnAccent))
                        ])
                ]
            ]
        ]

    let private meter (rms: float32) (peak: float32) : IView =
        let segments = 24
        let floor = Theme.meterFloorDb
        let position (level: float32) = Math.Clamp((Theme.toDb level - floor) / -floor, 0.0, 1.0)
        let lit = int (Math.Round(position rms * float segments))
        let peakIndex = int (position peak * float segments) - 1
        UniformGrid.create [
            UniformGrid.columns segments
            UniformGrid.rows 1
            UniformGrid.height 10.0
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

    let private hero (model: ScreenModel) (actions: ScreenActions) : IView =
        let heading, detail, tone =
            match model.Phase with
            | Idle when String.IsNullOrWhiteSpace model.ServerIp -> "Listo para empezar", "Elegí tu PC abajo y tocá el micrófono.", Theme.textPrimary
            | Idle -> "Tocá para hablar", $"Se va a conectar a {targetLabel model}", Theme.textPrimary
            | Connecting -> "Conectando…", $"Buscando a {targetLabel model}", Theme.accentText
            | Live -> "Transmitiendo", $"Tu voz llega a {targetLabel model}. Tocá el micrófono para detener.", Theme.success
            | Lost -> "Se cortó la señal", "La PC dejó de responder. Revisá la WiFi o tocá para reintentar.", Theme.warning

        StackPanel.create [
            StackPanel.spacing 6.0
            StackPanel.margin (0.0, 4.0, 0.0, 4.0)
            StackPanel.children [
                micButton model actions
                TextBlock.create [
                    TextBlock.text heading
                    TextBlock.fontSize 24.0
                    TextBlock.fontWeight FontWeight.Bold
                    TextBlock.foreground tone
                    TextBlock.horizontalAlignment HorizontalAlignment.Center
                ]
                TextBlock.create [
                    TextBlock.text detail
                    TextBlock.fontSize Theme.fontBody
                    TextBlock.foreground Theme.textSecondary
                    TextBlock.textAlignment TextAlignment.Center
                    TextBlock.textWrapping TextWrapping.Wrap
                    TextBlock.horizontalAlignment HorizontalAlignment.Center
                    TextBlock.maxWidth 300.0
                ]
            ]
        ]

    let private liveCard (model: ScreenModel) : IView =
        card [
            Grid.create [
                Grid.columnDefinitions "*, Auto"
                Grid.children [
                    Border.create [ Grid.column 0; Border.child (overline "Nivel de tu voz") ]
                    Border.create [ Grid.column 1; Border.child (mono Theme.fontCaption Theme.textSecondary (Theme.formatDb model.Rms)) ]
                ]
            ]
            meter model.Rms model.Peak
            WrapPanel.create [
                WrapPanel.itemSpacing 8.0
                WrapPanel.lineSpacing 6.0
                WrapPanel.children [
                    pill (if model.Phase = Lost then Theme.warning else Theme.success) (if model.Phase = Lost then "SIN RESPUESTA" else "CONECTADO")
                    (if model.NoiseSuppression then
                         pill Theme.accentText (if model.NoiseSuppressionNative then "SIN RUIDO" else "SIN RUIDO · BÁSICO")
                     else pill Theme.textSecondary "AUDIO ORIGINAL")
                    pill Theme.textSecondary $"{model.PacketsSent} PAQUETES"
                ]
            ]
        ]

    let private errorBanner (model: ScreenModel) (actions: ScreenActions) : IView option =
        if String.IsNullOrWhiteSpace model.Error then None
        else
            Some (
                Border.create [
                    Border.background Theme.dangerSoft
                    Border.borderBrush (Theme.alpha Theme.danger 0.35)
                    Border.borderThickness 1.0
                    Border.cornerRadius 14.0
                    Border.padding (14.0, 10.0, 6.0, 10.0)
                    Border.child (
                        Grid.create [
                            Grid.columnDefinitions "Auto, *, Auto"
                            Grid.children [
                                Border.create [ Grid.column 0; Border.margin (0.0, 0.0, 10.0, 0.0); Border.child (icon MaterialIconKind.AlertCircleOutline 18.0 Theme.danger) ]
                                Border.create [
                                    Grid.column 1
                                    Border.verticalAlignment VerticalAlignment.Center
                                    Border.child (text Theme.fontCaption FontWeight.Medium Theme.textPrimary model.Error)
                                ]
                                Button.create [
                                    Grid.column 2
                                    Button.classes [ "ghost"; "icon" ]
                                    Button.content (tinted MaterialIconKind.Close 16.0)
                                    Button.onClick (fun _ -> actions.DismissError ())
                                ]
                            ]
                        ])
                ])

    // ── Server picker ────────────────────────────────────────────

    let private serverRow (model: ScreenModel) (actions: ScreenActions) (server: DiscoveryListener.DiscoveredServer) : IView =
        let selected = server.Ip = model.ServerIp && server.Port = model.ServerPort
        Button.create [
            Button.classes [ (if selected then "choice-selected" else "choice") ]
            Button.horizontalAlignment HorizontalAlignment.Stretch
            Button.horizontalContentAlignment HorizontalAlignment.Stretch
            Button.padding (12.0, 10.0)
            Button.onClick (fun _ -> actions.Select server)
            Button.content (
                Grid.create [
                    Grid.columnDefinitions "Auto, *, Auto"
                    Grid.children [
                        Border.create [
                            Grid.column 0
                            Border.width 36.0
                            Border.height 36.0
                            Border.cornerRadius 10.0
                            Border.margin (0.0, 0.0, 12.0, 0.0)
                            Border.background (if selected then Theme.accentSoft else Theme.bgElevated)
                            Border.child (
                                Border.create [
                                    Border.horizontalAlignment HorizontalAlignment.Center
                                    Border.verticalAlignment VerticalAlignment.Center
                                    Border.child (icon MaterialIconKind.Monitor 18.0 (if selected then Theme.accentText else Theme.textSecondary))
                                ])
                        ]
                        StackPanel.create [
                            Grid.column 1
                            StackPanel.verticalAlignment VerticalAlignment.Center
                            StackPanel.children [
                                mono Theme.fontBody Theme.textPrimary server.Ip
                                text Theme.fontLabel FontWeight.Normal Theme.textMuted $"Puerto {server.Port}"
                            ]
                        ]
                        Border.create [
                            Grid.column 2
                            Border.child (
                                if selected then icon MaterialIconKind.CheckCircle 20.0 Theme.accent
                                else icon MaterialIconKind.CircleOutline 20.0 Theme.textMuted)
                        ]
                    ]
                ])
        ]

    let private serversCard (model: ScreenModel) (actions: ScreenActions) : IView =
        card [
            Grid.create [
                Grid.columnDefinitions "*, Auto"
                Grid.children [
                    Border.create [ Grid.column 0; Border.child (overline "Tu PC") ]
                    Border.create [
                        Grid.column 1
                        Border.child (
                            if model.Servers.IsEmpty then text Theme.fontLabel FontWeight.Normal Theme.textMuted "Buscando…"
                            else text Theme.fontLabel FontWeight.Normal Theme.textMuted (if model.Servers.Length = 1 then "1 encontrada" else $"{model.Servers.Length} encontradas"))
                    ]
                ]
            ]
            match model.Servers with
            | [] ->
                StackPanel.create [
                    StackPanel.spacing 4.0
                    StackPanel.margin (0.0, 4.0)
                    StackPanel.children [
                        text Theme.fontBody FontWeight.SemiBold Theme.textPrimary "Todavía no aparece ninguna PC"
                        caption "Abrí AuroraMic en la PC, tocá «Iniciar servidor» y usá la misma WiFi."
                    ]
                ]
            | servers ->
                StackPanel.create [
                    StackPanel.spacing 8.0
                    StackPanel.children (servers |> List.map (serverRow model actions))
                ]
            Button.create [
                Button.classes [ "ghost"; "compact" ]
                Button.horizontalAlignment HorizontalAlignment.Stretch
                Button.horizontalContentAlignment HorizontalAlignment.Stretch
                Button.margin (-8.0, 0.0)
                Button.onClick (fun _ -> actions.SetManualOpen (not model.ManualOpen))
                Button.content (
                    Grid.create [
                        Grid.columnDefinitions "Auto, *, Auto"
                        Grid.children [
                            Border.create [ Grid.column 0; Border.margin (0.0, 0.0, 8.0, 0.0); Border.child (tinted MaterialIconKind.KeyboardOutline 16.0) ]
                            TextBlock.create [ Grid.column 1; TextBlock.text "Conectar con IP manual"; TextBlock.verticalAlignment VerticalAlignment.Center ]
                            Border.create [ Grid.column 2; Border.child (tinted (if model.ManualOpen then MaterialIconKind.ChevronUp else MaterialIconKind.ChevronDown) 18.0) ]
                        ]
                    ])
            ]
            if model.ManualOpen then
                Grid.create [
                    Grid.columnDefinitions "*, 10, 110"
                    Grid.children [
                        TextBox.create [
                            Grid.column 0
                            TextBox.text model.ServerIp
                            TextBox.placeHolderText "192.168.1.100"
                            TextBox.fontFamily Theme.mono
                            TextBox.onTextChanged actions.SetIp
                        ]
                        NumericUpDown.create [
                            Grid.column 2
                            NumericUpDown.minimum 1024m
                            NumericUpDown.maximum 65535m
                            NumericUpDown.formatString "0"
                            NumericUpDown.showButtonSpinner false
                            NumericUpDown.value (decimal model.ServerPort)
                            NumericUpDown.onValueChanged (fun value -> if value.HasValue then actions.SetPort (int value.Value))
                        ]
                    ]
                ]
        ]

    let private noiseCard (model: ScreenModel) (actions: ScreenActions) : IView =
        card [
            Grid.create [
                Grid.columnDefinitions "Auto, *, Auto"
                Grid.children [
                    Border.create [
                        Grid.column 0
                        Border.width 40.0
                        Border.height 40.0
                        Border.cornerRadius 12.0
                        Border.margin (0.0, 0.0, 12.0, 0.0)
                        Border.background Theme.accentSoft
                        Border.child (
                            Border.create [
                                Border.horizontalAlignment HorizontalAlignment.Center
                                Border.verticalAlignment VerticalAlignment.Center
                                Border.child (icon MaterialIconKind.Waveform 20.0 Theme.accentText)
                            ])
                    ]
                    StackPanel.create [
                        Grid.column 1
                        StackPanel.spacing 2.0
                        StackPanel.verticalAlignment VerticalAlignment.Center
                        StackPanel.children [
                            text Theme.fontBody FontWeight.SemiBold Theme.textPrimary "Reducir ruido"
                            caption (
                                if model.Phase <> Idle then "Detené el micrófono para cambiarlo."
                                else "Quita ruido de fondo y nivela el volumen.")
                        ]
                    ]
                    Border.create [
                        Grid.column 2
                        Border.child (toggle model.NoiseSuppression (model.Phase = Idle) (fun () -> actions.SetNoiseSuppression (not model.NoiseSuppression)))
                    ]
                ]
            ]
        ]

    let view (model: ScreenModel) (actions: ScreenActions) : IView =
        let body =
            [ match model.Update with
              | Some update -> yield updateCard model actions update
              | None -> ()
              yield hero model actions
              match errorBanner model actions with
              | Some banner -> yield banner
              | None -> ()
              match model.Phase with
              | Live | Lost -> yield liveCard model
              | Idle | Connecting -> yield serversCard model actions
              yield noiseCard model actions ]

        DockPanel.create [
            DockPanel.children [
                Border.create [ DockPanel.dock Dock.Top; Border.child topBar ]
                ScrollViewer.create [
                    ScrollViewer.horizontalScrollBarVisibility Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
                    ScrollViewer.content (
                        StackPanel.create [
                            StackPanel.spacing 14.0
                            StackPanel.margin (16.0, 0.0, 16.0, 24.0)
                            StackPanel.maxWidth 560.0
                            StackPanel.children body
                        ])
                ]
            ]
        ]

module MainView =

    let bgMain = Theme.bgMain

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
            let manualOpen = ctx.useState false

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
                    errorMsg.Set "Elegí tu PC en la lista o escribí su IP."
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

            let model : ScreenModel =
                { Phase =
                    if isConnecting.Current then Connecting
                    elif lost then Lost
                    elif isRunning.Current then Live
                    else Idle
                  ServerIp = serverIp.Current
                  ServerPort = serverPort.Current
                  Servers = discoveredServers.Current
                  Rms = (if isRunning.Current then AndroidMic.rmsLevel () else 0.0f)
                  Peak = (if isRunning.Current then AndroidMic.peakLevel () else 0.0f)
                  PacketsSent = (if isRunning.Current then int64 (AndroidMic.packetsSentCount ()) else 0L)
                  NoiseSuppression = noiseSuppression.Current
                  NoiseSuppressionNative = AndroidMic.noiseSuppressionAvailable ()
                  Error = errorMsg.Current
                  Update =
                    availableUpdate.Current
                    |> Option.map (fun update ->
                        { Available = update; Progress = updateProgress.Current; Error = updateError.Current })
                  ManualOpen = manualOpen.Current }

            let actions : ScreenActions =
                { Toggle =
                    fun () ->
                        if lost then
                            stop ()
                            start ()
                        elif isRunning.Current then stop ()
                        else start ()
                  Select =
                    fun server ->
                        serverIp.Set server.Ip
                        serverPort.Set server.Port
                        errorMsg.Set ""
                  SetIp = serverIp.Set
                  SetPort = serverPort.Set
                  SetNoiseSuppression = updateNoiseSuppression
                  SetManualOpen = manualOpen.Set
                  InstallUpdate = installUpdate
                  DismissError = fun () -> errorMsg.Set "" }

            Screen.view model actions)

type MainWindow() =
    inherit HostControl()

    do
        base.Background <- SolidColorBrush(Color.Parse(MainView.bgMain))
        base.Content <- MainView.view ()

type App() as this =
    inherit Application()

    override _.Initialize() =
        AppDomain.CurrentDomain.ProcessExit.Add(fun _ ->
            DiscoveryListener.stop ()
            if AndroidMic.isRunning () then AndroidMic.stop ())
        Styles.install this
        base.Styles.Add(MaterialIconStyles(null))

    override _.OnFrameworkInitializationCompleted() =
        match base.ApplicationLifetime with
        | :? ISingleViewApplicationLifetime as singleViewApplicationLifetime ->
            singleViewApplicationLifetime.MainView <- MainWindow()
        | _ -> ()
