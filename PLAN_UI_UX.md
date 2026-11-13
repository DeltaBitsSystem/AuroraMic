# AuroraMic UI/UX Improvement Plan (v2)

> **Basado en:** FootballEngine + PragmaERP patterns
> **Stack:** Avalonia 11.3 + FuncUI + FluentTheme Dark + Material.Icons

---

## 📐 Arquitectura de UI Propuesta

### 1. Theme Module Centralizado

```fsharp
// AuroraMic.Client/Views/Theme.fs (y Server/Views/Theme.fs)
module AuroraMic.Theme

// ── Backgrounds ──────────────────────────────────────────────
let BgMain = "#111827"      // Fondo principal
let BgCard = "#1f2937"      // Cards
let BgSidebar = "#0f172a"   // Si hubiera sidebar
let BgHover = "#374151"     // Hover states

// ── Borders ──────────────────────────────────────────────────
let Border = "#374151"
let BorderLight = "#4b5563"

// ── Text ─────────────────────────────────────────────────────
let TextPrimary = "#f3f4f6"
let TextSecondary = "#9ca3af"
let TextMuted = "#6b7280"

// ── Brand ────────────────────────────────────────────────────
let Accent = "#8b5cf6"       // Violeta principal
let AccentLight = "#8b5cf633" // Violeta transparente

// ── Status ───────────────────────────────────────────────────
let Success = "#10b981"      // Verde
let SuccessLight = "#10b98133"
let Warning = "#f59e0b"      // Amarillo
let WarningLight = "#f59e0b33"
let Danger = "#ef4444"       // Rojo
let DangerLight = "#ef444433"
let Info = "#3b82f6"         // Azul
let InfoLight = "#3b82f633"

// ── Audio Level Colors ───────────────────────────────────────
let levelLow = "#10b981"     // Verde: 0-30%
let levelMid = "#f59e0b"     // Amarillo: 30-70%
let levelHigh = "#ef4444"    // Rojo: 70-100%

// ── Helpers ──────────────────────────────────────────────────
let levelColor (level: float32) =
    let pct = level * 100.0f
    if pct < 30.0f then levelLow
    elif pct < 70.0f then levelMid
    else levelHigh

let formatDb (level: float32) =
    if level > 0.0f then $"{20.0 * Math.Log10(float level):F0} dB"
    else "-∞ dB"
```

### 2. Icons Module (Material.Icons)

```fsharp
// AuroraMic.Client/Views/Icons.fs
module AuroraMic.Icons

open Material.Icons
open Material.Icons.Avalonia
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Types
open Avalonia.Layout

// ── Navigation ───────────────────────────────────────────────
let mic = MaterialIconKind.Microphone
let speaker = MaterialIconKind.Speaker
let settings = MaterialIconKind.CogOutline

// ── Actions ──────────────────────────────────────────────────
let play = MaterialIconKind.PlayOutline
let pause = MaterialIconKind.PauseOutline
let stop = MaterialIconKind.StopOutline
let record = MaterialIconKind.RecordCircleOutline
let copy = MaterialIconKind.ContentCopy
let refresh = MaterialIconKind.Refresh

// ── Status ───────────────────────────────────────────────────
let connected = MaterialIconKind.CheckCircleOutline
let disconnected = MaterialIconKind.CloseCircleOutline
let warning = MaterialIconKind.AlertOutline
let info = MaterialIconKind.InformationOutline

// ── Audio ────────────────────────────────────────────────────
let volumeHigh = MaterialIconKind.VolumeHigh
let volumeLow = MaterialIconKind.VolumeLow
let volumeMute = MaterialIconKind.VolumeMute
let audioLevel = MaterialIconKind.ChartBar

// ── Helper ───────────────────────────────────────────────────
let icon (kind: MaterialIconKind) (size: float) (color: string) : IView =
    MaterialIcon.create
        [ MaterialIcon.kind kind
          MaterialIcon.width size
          MaterialIcon.height size
          MaterialIcon.foreground color
          MaterialIcon.verticalAlignment VerticalAlignment.Center ]

let iconSm (kind: MaterialIconKind) (color: string) = icon kind 16.0 color
let iconMd (kind: MaterialIconKind) (color: string) = icon kind 24.0 color
let iconLg (kind: MaterialIconKind) (color: string) = icon kind 32.0 color
```

### 3. UI Components Module

```fsharp
// AuroraMic.Client/Views/Components/UI.fs
module AuroraMic.UI

open Avalonia.Controls
open Avalonia.FuncUI.DSL
open Avalonia.Layout
open AuroraMic.Theme
open AuroraMic.Icons

// ── Badges ───────────────────────────────────────────────────

let badge (text: string) (bg: string) (fg: string) : IView =
    Border.create
        [ Border.background bg
          Border.cornerRadius 4.0
          Border.padding (8.0, 3.0)
          Border.child (
              TextBlock.create
                  [ TextBlock.text text
                    TextBlock.foreground fg
                    TextBlock.fontSize 11.0
                    TextBlock.fontWeight FontWeight.SemiBold ]
          ) ]

let statusBadge (status: string) : IView =
    let bg, fg, icon =
        match status with
        | "connected" -> SuccessLight, Success, Some connected
        | "recording" -> DangerLight, Danger, Some record
        | "warning" -> WarningLight, Warning, Some warning
        | _ -> InfoLight, Info, Some info
    
    Border.create
        [ Border.background bg
          Border.cornerRadius 12.0
          Border.padding (10.0, 6.0)
          Border.child (
              StackPanel.create
                  [ StackPanel.orientation Orientation.Horizontal
                    StackPanel.spacing 6.0
                    StackPanel.children
                        [ match icon with
                          | Some i -> iconSm i fg
                          | None -> ()
                          TextBlock.create
                              [ TextBlock.text (status.ToUpper())
                                TextBlock.foreground fg
                                TextBlock.fontSize 10.0
                                TextBlock.fontWeight FontWeight.Bold ] ] ]
          ) ]

// ── Buttons ──────────────────────────────────────────────────

let primaryButton (label: string) (icon: MaterialIconKind option) (onClick: _ -> unit) : IView =
    Button.create
        [ Button.background Accent
          Button.foreground BgMain
          Button.fontWeight FontWeight.Bold
          Button.padding (20.0, 12.0)
          Button.cornerRadius 8.0
          Button.onClick onClick
          Button.content (
              StackPanel.create
                  [ StackPanel.orientation Orientation.Horizontal
                    StackPanel.spacing 8.0
                    StackPanel.children
                        [ match icon with
                          | Some k -> iconSm k BgMain
                          | None -> ()
                          TextBlock.create
                              [ TextBlock.text label
                                TextBlock.fontWeight FontWeight.Bold ] ] ]
          ) ]

let dangerButton (label: string) (onClick: _ -> unit) : IView =
    Button.create
        [ Button.background Danger
          Button.foreground "#ffffff"
          Button.fontWeight FontWeight.Bold
          Button.padding (20.0, 12.0)
          Button.cornerRadius 8.0
          Button.onClick onClick
          Button.content label ]

let ghostButton (label: string) (onClick: _ -> unit) : IView =
    Button.create
        [ Button.background "Transparent"
          Button.foreground TextMuted
          Button.borderBrush Border
          Button.borderThickness 1.0
          Button.padding (16.0, 8.0)
          Button.cornerRadius 6.0
          Button.onClick onClick
          Button.content label ]

let iconButton (icon: MaterialIconKind) (tooltip: string) (onClick: _ -> unit) : IView =
    Button.create
        [ Button.content (iconSm icon TextSecondary)
          Button.background "Transparent"
          Button.cornerRadius 6.0
          Button.padding (8.0, 6.0)
          ToolTip.tip tooltip
          Button.onClick onClick ]

// ── Cards ────────────────────────────────────────────────────

let sectionCard (title: string) (icon: MaterialIconKind option) (content: IView list) : IView =
    Border.create
        [ Border.background BgCard
          Border.cornerRadius 12.0
          Border.padding 20.0
          Border.child (
              StackPanel.create
                  [ StackPanel.spacing 12.0
                    StackPanel.children
                        [ StackPanel.create
                              [ StackPanel.orientation Orientation.Horizontal
                                StackPanel.spacing 8.0
                                StackPanel.children
                                    [ match icon with
                                      | Some i -> iconSm i Accent
                                      | None -> ()
                                      TextBlock.create
                                          [ TextBlock.text title
                                            TextBlock.fontSize 14.0
                                            TextBlock.fontWeight FontWeight.SemiBold
                                            TextBlock.foreground TextPrimary ] ] ]
                          yield! content ] ]
          ) ]

let statCard (icon: MaterialIconKind) (label: string) (value: string) (sub: string) (color: string) : IView =
    Border.create
        [ Border.background BgCard
          Border.cornerRadius 10.0
          Border.padding (16.0, 12.0)
          Border.child (
              Grid.create
                  [ Grid.columnDefinitions "Auto, *"
                    Grid.rowDefinitions "Auto, Auto"
                    Grid.children
                        [ Border.create
                              [ Grid.column 0
                                Grid.rowSpan 2
                                Border.background (color + "20")
                                Border.cornerRadius 8.0
                                Border.padding 10.0
                                Border.margin (0.0, 0.0, 12.0, 0.0)
                                Border.verticalAlignment VerticalAlignment.Center
                                Border.child (iconMd icon color) ]
                          TextBlock.create
                              [ Grid.column 1
                                Grid.row 0
                                TextBlock.text label
                                TextBlock.fontSize 11.0
                                TextBlock.foreground TextMuted ]
                          StackPanel.create
                              [ Grid.column 1
                                Grid.row 1
                                StackPanel.orientation Orientation.Horizontal
                                StackPanel.spacing 6.0
                                StackPanel.children
                                    [ TextBlock.create
                                          [ TextBlock.text value
                                            TextBlock.fontSize 18.0
                                            TextBlock.fontWeight FontWeight.Bold
                                            TextBlock.foreground TextPrimary ]
                                      if sub <> "" then
                                          TextBlock.create
                                              [ TextBlock.text sub
                                                TextBlock.fontSize 10.0
                                                TextBlock.foreground TextMuted ] ] ] ] ]
          ) ]

// ── Audio Level Bar ──────────────────────────────────────────

let levelBar (level: float32) (label: string) : IView =
    let percentage = max 0.0f (min 1.0f level) * 100.0f
    let color = levelColor level
    let db = formatDb level
    
    Border.create
        [ Border.background BgHover
          Border.cornerRadius 4.0
          Border.height 24.0
          Border.margin (0.0, 2.0)
          Border.clipToBounds true
          Border.child (
              Grid.create
                  [ Grid.columnDefinitions "*, Auto"
                    Grid.children
                        [ // Fill bar
                          Border.create
                              [ Grid.column 0
                                Border.background color
                                Border.cornerRadius 4.0
                                Border.horizontalAlignment HorizontalAlignment.Left
                                Border.width (float percentage * 2.5) ]
                          // Text overlay
                          TextBlock.create
                              [ Grid.columnSpan 2
                                TextBlock.text $"  {label}: {level:F2} ({db})"
                                TextBlock.fontSize 11.0
                                TextBlock.foreground "#ffffff"
                                TextBlock.fontWeight FontWeight.Medium
                                TextBlock.verticalAlignment VerticalAlignment.Center ] ] ]
          ) ]

// ── Volume Slider ────────────────────────────────────────────

let volumeSlider (value: float32) (onChange: float32 -> unit) : IView =
    let percentage = value * 100.0f
    let db = formatDb value
    let iconKind = 
        if value = 0.0f then volumeMute
        elif value < 0.5f then volumeLow
        else volumeHigh
    
    StackPanel.create
        [ StackPanel.spacing 8.0
          StackPanel.children
              [ Grid.create
                    [ Grid.columnDefinitions "Auto, *, Auto"
                      Grid.children
                          [ iconSm iconKind TextMuted
                            Slider.create
                                [ Grid.column 1
                                  Slider.minimum 0.0
                                  Slider.maximum 2.0
                                  Slider.value (float value)
                                  Slider.onValueChanged (fun v -> onChange (float32 v)) ]
                            iconSm volumeHigh TextMuted ] ]
                TextBlock.create
                    [ TextBlock.text $"{percentage:F0}% ({db})"
                      TextBlock.fontSize 12.0
                      TextBlock.foreground TextMuted
                      TextBlock.horizontalAlignment HorizontalAlignment.Center ] ] ]

// ── Copy Button con feedback ─────────────────────────────────

let copyButton (text: string) : IView =
    Component(fun ctx ->
        let isCopied = ctx.useState false
        
        let doCopy () =
            async {
                // Copy to clipboard
                let topLevel = TopLevel.GetTopLevel(ctx.control)
                if topLevel <> null then
                    topLevel.Clipboard.SetTextAsync(text) |> ignore
                isCopied.Set true
                do! Async.Sleep 2000
                isCopied.Set false
            } |> Async.Start
        
        Button.create
            [ Button.content (
                  StackPanel.create
                      [ StackPanel.orientation Orientation.Horizontal
                        StackPanel.spacing 4.0
                        StackPanel.children
                            [ if isCopied.Current then
                                  iconSm connected Success
                              else
                                  iconSm copy TextMuted
                              TextBlock.create
                                  [ TextBlock.text (if isCopied.Current then "Copied!" else "Copy")
                                    TextBlock.fontSize 12.0 ] ] ]
              )
              Button.background (if isCopied.Current then SuccessLight else BgHover)
              Button.foreground (if isCopied.Current then Success else TextSecondary)
              Button.cornerRadius 6.0
              Button.padding (10.0, 6.0)
              Button.onClick (fun _ -> doCopy()) ]
    )

// ── Empty State ──────────────────────────────────────────────

let emptyState (icon: MaterialIconKind) (title: string) (subtitle: string) : IView =
    StackPanel.create
        [ StackPanel.verticalAlignment VerticalAlignment.Center
          StackPanel.horizontalAlignment HorizontalAlignment.Center
          StackPanel.spacing 12.0
          StackPanel.margin (0.0, 40.0)
          StackPanel.children
              [ iconLg icon TextMuted
                TextBlock.create
                    [ TextBlock.text title
                      TextBlock.fontSize 14.0
                      TextBlock.fontWeight FontWeight.SemiBold
                      TextBlock.foreground TextMuted
                      TextBlock.horizontalAlignment HorizontalAlignment.Center ]
                if subtitle <> "" then
                    TextBlock.create
                        [ TextBlock.text subtitle
                          TextBlock.fontSize 12.0
                          TextBlock.foreground TextMuted
                          TextBlock.horizontalAlignment HorizontalAlignment.Center ] ] ]

// ── Toast Notification ───────────────────────────────────────

type ToastKind = Success | Error | Warning | Info

let toast (kind: ToastKind) (message: string) (onDismiss: _ -> unit) : IView =
    let bgColor, fgColor, borderColor, icon =
        match kind with
        | Success -> SuccessLight, Success, Success, Status.success
        | Error -> DangerLight, Danger, Danger, Status.error
        | Warning -> WarningLight, Warning, Warning, Status.warning
        | Info -> InfoLight, Info, Info, Status.info
    
    Border.create
        [ Border.background BgCard
          Border.borderBrush borderColor
          Border.borderThickness (3.0, 0.0, 0.0, 0.0)
          Border.cornerRadius 8.0
          Border.padding (16.0, 12.0)
          Border.child (
              DockPanel.create
                  [ DockPanel.lastChildFill true
                    DockPanel.children
                        [ StackPanel.create
                              [ DockPanel.dock Dock.Right
                                StackPanel.orientation Orientation.Horizontal
                                StackPanel.spacing 8.0
                                StackPanel.margin (12.0, 0.0, 0.0, 0.0)
                                StackPanel.children
                                    [ iconButton Action.close "Dismiss" onDismiss ] ]
                          StackPanel.create
                              [ StackPanel.orientation Orientation.Horizontal
                                StackPanel.spacing 10.0
                                StackPanel.verticalAlignment VerticalAlignment.Center
                                StackPanel.children
                                    [ iconMd icon fgColor
                                      TextBlock.create
                                          [ TextBlock.text message
                                            TextBlock.foreground TextPrimary
                                            TextBlock.fontSize 13.0 ] ] ] ] ]
          ) ]
```

---

## 🎨 Componentes para AuroraMic

### Server Components

#### 1. Status Banner (reemplaza card actual)

```fsharp
let statusBanner (isRunning: bool) (clientIp: string option) (port: int) =
    let color = if isRunning then Success else TextMuted
    let icon = if isRunning then connected else disconnected
    let text = 
        if not isRunning then "Server stopped"
        elif clientIp.IsNone then $"Listening on port {port}"
        else $"Receiving audio from {clientIp.Value}"
    
    UI.statusCard icon "Status" text "" color
```

#### 2. Audio Level Section

```fsharp
let audioLevelSection (rms: float32) (peak: float32) =
    UI.sectionCard "Audio Level" (Some audioLevel) [
        UI.levelBar rms "RMS"
        UI.levelBar peak "Peak"
    ]
```

#### 3. Connection Addresses con Copy

```fsharp
let connectionAddresses (ips: string[]) (port: int) =
    UI.sectionCard "Connection Addresses" (Some wifi) [
        if ips.Length = 0 then
            UI.emptyState wifi "No network" "Connect to a network"
        else
            yield! ips |> Array.map (fun ip ->
                Border.create
                    [ Border.background BgHover
                      Border.cornerRadius 8.0
                      Border.padding (12.0, 10.0)
                      Border.child (
                          StackPanel.create
                              [ StackPanel.orientation Orientation.Horizontal
                                StackPanel.spacing 12.0
                                StackPanel.children
                                    [ TextBlock.create
                                          [ TextBlock.text $"{ip}:{port}"
                                            TextBlock.fontFamily "Consolas, Monaco, monospace"
                                            TextBlock.foreground Accent
                                            TextBlock.fontSize 14.0 ]
                                      UI.copyButton $"{ip}:{port}" ] ]
                      ) ] :> IView
            )
    ]
```

#### 4. Volume Control

```fsharp
let volumeControl (volume: float32) (onChange: float32 -> unit) =
    UI.sectionCard "Volume" (Some volumeHigh) [
        UI.volumeSlider volume onChange
    ]
```

#### 5. Recording Status

```fsharp
let recordingStatus (isRecording: bool) (autoRecord: bool) (elapsed: TimeSpan) (fileSize: int64) (filePath: string option) =
    UI.sectionCard "Recording" (Some record) [
        if isRecording then
            // Active recording
            Border.create
                [ Border.background DangerLight
                  Border.cornerRadius 8.0
                  Border.padding 12.0
                  Border.child (
                      Grid.create
                          [ Grid.columnDefinitions "Auto, *, Auto"
                            Grid.children
                                [ UI.iconMd record Danger
                                  StackPanel.create
                                      [ Grid.column 1
                                        StackPanel.margin (12.0, 0.0)
                                        StackPanel.children
                                            [ TextBlock.create
                                                  [ TextBlock.text $"REC {elapsed:hh\\:mm\\:ss}"
                                                    TextBlock.foreground Danger
                                                    TextBlock.fontWeight FontWeight.Bold
                                                    TextBlock.fontFamily "Consolas" ]
                                              match filePath with
                                              | Some path -> 
                                                  TextBlock.create
                                                      [ TextBlock.text (IO.Path.GetFileName(path))
                                                        TextBlock.foreground TextMuted
                                                        TextBlock.fontSize 11.0 ]
                                              | None -> () ] ]
                                  TextBlock.create
                                      [ Grid.column 2
                                        TextBlock.text $"{fileSize / (1024L * 1024L):F1} MB"
                                        TextBlock.foreground Danger ] ]
                  ) ]
        
        // Controls
        StackPanel.create
            [ StackPanel.orientation Orientation.Horizontal
              StackPanel.spacing 8.0
              StackPanel.children
                  [ if isRecording then
                        UI.dangerButton "Stop Recording" ignore
                    else
                        UI.primaryButton "Start Recording" (Some record) ignore ] ]
        
        // Auto-record toggle
        CheckBox.create
            [ CheckBox.content "Auto-record on start"
              CheckBox.isChecked autoRecord
              CheckBox.foreground TextSecondary ]
    ]
```

### Client Components

#### 1. Connection Status Card

```fsharp
let connectionStatus (isRunning: bool) (serverIp: string) (serverPort: int) (connectionLost: bool) =
    let color = 
        if connectionLost then Danger
        elif isRunning then Success
        else TextMuted
    let icon =
        if connectionLost then disconnected
        elif isRunning then connected
        else disconnected
    let text =
        if connectionLost then "Connection lost"
        elif isRunning then $"Streaming to {serverIp}:{serverPort}"
        else "Microphone stopped"
    
    UI.statusCard icon "Status" text "" color
```

#### 2. Mic Level Card (ARRIBA de Connection Settings)

```fsharp
let micLevelCard (rms: float32) (peak: float32) (isRunning: bool) =
    if not isRunning then None
    else
        Some (UI.sectionCard "Mic Level" (Some mic) [
            UI.levelBar rms "RMS"
            UI.levelBar peak "Peak"
        ])
```

#### 3. Discovered Servers

```fsharp
let discoveredServers (servers: DiscoveredServer list) (onSelect: string -> int -> unit) =
    if servers.IsEmpty then None
    else
        Some (UI.sectionCard "Discovered Servers" (Some wifi) [
            yield! servers |> List.map (fun server ->
                Button.create
                    [ Button.content (
                          StackPanel.create
                              [ StackPanel.orientation Orientation.Horizontal
                                StackPanel.spacing 8.0
                                StackPanel.children
                                    [ iconSm connected Success
                                      TextBlock.create
                                          [ TextBlock.text $"{server.Ip}:{server.Port}"
                                            TextBlock.foreground TextPrimary ] ] ]
                      )
                      Button.background BgHover
                      Button.foreground TextPrimary
                      Button.cornerRadius 8.0
                      Button.padding (16.0, 12.0)
                      Button.horizontalAlignment HorizontalAlignment.Stretch
                      Button.onClick (fun _ -> onSelect server.Ip server.Port) ] :> IView
            )
        ])
```

#### 4. Connection Settings (Collapsible)

```fsharp
let connectionSettings (ip: string) (port: int) (isConnected: bool) (onIpChange: string -> unit) (onPortChange: int -> unit) =
    Component(fun ctx ->
        let isExpanded = ctx.useState (not isConnected)
        
        let header =
            Border.create
                [ Border.background BgHover
                  Border.cornerRadius 8.0
                  Border.padding (16.0, 12.0)
                  Border.cursor Avalonia.Input.Cursor.Hand
                  Border.onTapped (fun _ -> isExpanded.Set (not isExpanded.Current))
                  Border.child (
                      StackPanel.create
                          [ StackPanel.orientation Orientation.Horizontal
                            StackPanel.spacing 8.0
                            StackPanel.children
                                [ iconSm settings TextSecondary
                                  TextBlock.create
                                      [ TextBlock.text "Connection Settings"
                                        TextBlock.foreground TextPrimary
                                        TextBlock.fontSize 14.0
                                        TextBlock.fontWeight FontWeight.SemiBold ]
                                  TextBlock.create
                                      [ TextBlock.text (if isExpanded.Current then "▲" else "▼")
                                        TextBlock.foreground TextMuted
                                        TextBlock.horizontalAlignment HorizontalAlignment.Right ] ] ]
                  ) ]
        
        let content =
            if not isExpanded.Current then None
            else
                Some (StackPanel.create
                    [ StackPanel.spacing 16.0
                      StackPanel.margin (0.0, 12.0, 0.0, 0.0)
                      StackPanel.children
                          [ // IP Input
                            StackPanel.create
                                [ StackPanel.spacing 6.0
                                  StackPanel.children
                                      [ TextBlock.create
                                            [ TextBlock.text "Server IP Address"
                                              TextBlock.foreground TextMuted
                                              TextBlock.fontSize 12.0 ]
                                        TextBox.create
                                            [ TextBox.text ip
                                              TextBox.onTextChanged onIpChange
                                              TextBox.watermark "192.168.1.100"
                                              TextBox.fontSize 14.0
                                              TextBox.padding (12.0, 10.0) ] ] ]
                            // Port Input
                            StackPanel.create
                                [ StackPanel.spacing 6.0
                                  StackPanel.children
                                      [ TextBlock.create
                                            [ TextBlock.text "Server Port"
                                              TextBlock.foreground TextMuted
                                              TextBlock.fontSize 12.0 ]
                                        NumericUpDown.create
                                            [ NumericUpDown.minimum 1024m
                                              NumericUpDown.maximum 65535m
                                              NumericUpDown.value (decimal port)
                                              NumericUpDown.onValueChanged (fun v ->
                                                  if v.HasValue then onPortChange (int v.Value))
                                              NumericUpDown.fontSize 14.0
                                              NumericUpDown.padding (12.0, 10.0) ] ] ] ] ])
        
        UI.sectionCard "" None ([
            header
            match content with
            | Some c -> c
            | None -> StackPanel.create [] :> IView
        ])
    )
```

---

## 📋 Resumen de Cambios

### Nuevos Archivos

```
AuroraMic.Client/Views/
├── Theme.fs           # Design tokens centralizados
├── Icons.fs           # Material.Icons wrapper
├── Components/
│   └── UI.fs          # Componentes reutilizables
└── Pages/
    └── MainView.fs    # UI principal (refactorizada)

AuroraMic.Server/Views/
├── Theme.fs           # Mismo theme
├── Icons.fs           # Mismos icons
├── Components/
│   └── UI.fs          # Mismos componentes
└── MainView.fs        # UI principal (refactorizada)
```

### Mejoras por Prioridad

| # | Mejora | Complejidad | Archivos |
|---|--------|-------------|----------|
| 1 | Theme + Icons modules | Baja | Theme.fs, Icons.fs |
| 2 | UI Components module | Media | UI.fs |
| 3 | Audio Level Bars | Baja | MainView.fs |
| 4 | Copy Button feedback | Baja | UI.fs |
| 5 | Volume con dB | Baja | MainView.fs |
| 6 | Recording status | Media | MainView.fs |
| 7 | Mic Level visible (Client) | Baja | MainView.fs |
| 8 | Collapsible settings | Media | MainView.fs |
| 9 | Toast notifications | Media | UI.fs |

---

## ✅ Acceptance Criteria

### Para cada componente:

- [ ] Usa Theme module para colores (no hardcodeados)
- [ ] Usa Icons module (no emojis)
- [ ] Reutilizable entre Server y Client
- [ ] Responsive (se adapta a tamaño)
- [ ] Accessible (contraste 4.5:1)
- [ ] Con tooltip donde aplica

---

## 🔨 Implementation Order

```
1. Theme.fs + Icons.fs (shared)
   └── Copiar patrones de FootballEngine/PragmaERP

2. UI.fs (shared)
   └── Componentes básicos: badge, buttons, cards

3. Server/MainView.fs refactor
   └── Usar nuevos componentes

4. Client/MainView.fs refactor
   └── Usar nuevos componentes + mic level visible

5. Toast notifications
   └── Para feedback de acciones

6. Animations (opcional)
   └── Pulse para recording, fade para transitions
```

---

## 📚 Referencias

- **FootballEngine:** `Views/Components/UI.fs` - statCard, sectionHeader, badges
- **PragmaERP:** `Views/Components/UI.fs` - toast, searchBar, pagination
- **Theme patterns:** FootballEngine `Theme.fs` - design tokens
- **Icons:** PragmaERP `Icons.fs` - Material.Icons wrapper
