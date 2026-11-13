namespace AuroraMic.Server

open System
open Avalonia
open Avalonia.Controls.ApplicationLifetimes
open Avalonia.Themes.Fluent
open Avalonia.FuncUI.Hosts
open Avalonia.Controls
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Types
open Avalonia.Layout
open Avalonia.Media
open Avalonia.Threading
open AuroraMic.Server.Views
open AuroraMic.Shared
open Material.Icons.Avalonia

module ViewsModule =

    let private header (state: State) =
        let proLabel =
            if Licensing.isPro state.License then
                if state.License.IsTrial then
                    state.License.DaysRemaining |> Option.map (fun d -> $"PRUEBA {d}d") |> Option.defaultValue "PRUEBA"
                else "PRO"
            else
                "FREE"

        Border.create [
            DockPanel.dock Dock.Top
            Border.background Theme.primary
            Border.padding (16.0, 14.0)
            Border.child (
                Grid.create [
                    Grid.columnDefinitions "*, Auto"
                    Grid.children [
                        StackPanel.create [
                            Grid.column 0
                            StackPanel.spacing 2.0
                            StackPanel.children [
                                TextBlock.create [
                                    TextBlock.text "AuroraMic"
                                    TextBlock.fontSize 28.0
                                    TextBlock.fontWeight FontWeight.Bold
                                    TextBlock.foreground Theme.textOnPrimary
                                ] :> IView
                                TextBlock.create [
                                    TextBlock.text "Tu teléfono como micrófono inalámbrico"
                                    TextBlock.fontSize 12.0
                                    TextBlock.foreground "#e9d5ff"
                                ] :> IView
                            ]
                        ] :> IView
                        Border.create [
                            Grid.column 1
                            Border.background "#ffffff22"
                            Border.cornerRadius 12.0
                            Border.padding (10.0, 5.0)
                            Border.verticalAlignment VerticalAlignment.Center
                            Border.child (
                                TextBlock.create [
                                    TextBlock.text proLabel
                                    TextBlock.fontSize 10.0
                                    TextBlock.fontWeight FontWeight.Bold
                                    TextBlock.foreground "#ffffff"
                                ]
                            )
                        ] :> IView
                    ]
                ]
            )
        ] :> IView

    let letFooter (state: State) (dispatch: Msg -> unit) =
        let label, background =
            match state.Status with
            | Running _ -> "Detener servidor", Theme.danger
            | Stopped -> "Iniciar servidor", Theme.primary

        Border.create [
            DockPanel.dock Dock.Bottom
            Border.padding (24.0, 16.0)
            Border.background Theme.bgCard
            Border.borderBrush Theme.border
            Border.borderThickness (0.0, 1.0, 0.0, 0.0)
            Border.child (
                Button.create [
                    Button.content label
                    Button.background background
                    Button.foreground Theme.textOnPrimary
                    Button.padding (24.0, 14.0)
                    Button.cornerRadius Theme.radiusMd
                    Button.fontSize 16.0
                    Button.fontWeight FontWeight.Bold
                    Button.horizontalAlignment HorizontalAlignment.Stretch
                    Button.onClick (fun _ -> dispatch (Server Toggle))
                ]
            )
        ] :> IView

    let mainView (state: State) (dispatch: Msg -> unit) =
        let errorItems = Components.UI.errorBanner state |> Option.toList
        let toastItems = Components.UI.toastList state dispatch

        let body =
            [ yield! toastItems
              match Components.UI.updateBanner state dispatch with
              | Some banner -> yield banner
              | None -> ()
              match Components.UI.onboardingSection state dispatch with
              | Some onboarding -> yield onboarding
              | None -> ()
              yield Components.UI.sectionCard "Estado" None [ Components.UI.statusBar state ]
              match Components.UI.audioLevelSection state with
              | Some audio -> yield audio
              | None -> ()
              match Components.UI.qualitySection state with
              | Some quality -> yield quality
              | None -> ()
              yield Components.UI.connectionAddresses state
              yield Components.UI.virtualMicSection state dispatch
              yield Components.UI.recordingSection state dispatch
              yield Components.UI.settingsSection state dispatch
              yield Components.UI.licenseSection state dispatch
              yield Components.UI.aboutSection state dispatch
              yield! errorItems ]

        DockPanel.create [
            DockPanel.children [
                header state
                letFooter state dispatch
                ScrollViewer.create [
                    ScrollViewer.padding (24.0, 20.0)
                    ScrollViewer.content (
                        StackPanel.create [
                            StackPanel.spacing 16.0
                            StackPanel.children body
                        ]
                    )
                ]
            ]
        ]

    /// One timer drives meters, connection health and recording elapsed time.
    /// It is removed when the server is idle to avoid needless re-renders.
    let subscription (state: State) : Elmish.Sub<Msg> =
        let active =
            state.Status <> Stopped
            || state.RecordingStatus <> NotRecording

        let uiTick =
            if not active then
                []
            else
                [ ([ "auroramic-ui-tick" ],
                   fun dispatch ->
                       let timer = new DispatcherTimer(Interval = TimeSpan.FromMilliseconds 250.0)
                       timer.Tick.Add(fun _ -> dispatch Tick)
                       timer.Start()
                       { new IDisposable with
                           member _.Dispose() = timer.Stop() }) ]

        // The server often runs for days from the tray, so re-check
        // periodically instead of only at startup. The reducer ignores the
        // tick while a check or download is already in flight.
        let updateTick =
            match state.Update with
            | UpdatesUnsupported -> []
            | _ ->
                [ ([ "auroramic-update-check" ],
                   fun dispatch ->
                       let timer = new DispatcherTimer(Interval = Updater.checkInterval)
                       timer.Tick.Add(fun _ -> dispatch (Update (CheckForUpdate false)))
                       timer.Start()
                       { new IDisposable with
                           member _.Dispose() = timer.Stop() }) ]

        uiTick @ updateTick

type MainWindow() as this =
    inherit HostWindow()

    do
        this.Title <- "AuroraMic Server"
        this.Width <- 620.0
        this.Height <- 940.0
        this.MinWidth <- 480.0
        this.MinHeight <- 600.0
        this.Background <- SolidColorBrush(Color.Parse(Theme.bgMain))

        try
            let iconPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "auroramic.png")
            if System.IO.File.Exists iconPath then
                this.Icon <- new WindowIcon(new Avalonia.Media.Imaging.Bitmap(iconPath))
        with ex -> printfn "Window icon load error: %s" ex.Message

        Elmish.Program.mkProgram AppState.init AppState.update ViewsModule.mainView
        |> Elmish.Program.withSubscription ViewsModule.subscription
        |> Elmish.Program.withHost this
        |> Elmish.Program.runWithAvaloniaSyncDispatch ()

        SystemTray.initialize (this :> Window)
        this.Closing.Add SystemTray.handleWindowClosing

type App() =
    inherit Application()

    override this.Initialize() =
        this.Styles.Add(FluentTheme())
        this.Styles.Add(MaterialIconStyles(null))

    override this.OnFrameworkInitializationCompleted() =
        match this.ApplicationLifetime with
        | :? IClassicDesktopStyleApplicationLifetime as desktop ->
            desktop.MainWindow <- MainWindow()
            desktop.ShutdownRequested.Add(fun _ -> SystemTray.prepareForExit())
        | _ -> ()
