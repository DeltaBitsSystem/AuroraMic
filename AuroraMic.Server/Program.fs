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
open AuroraMic.Design
open AuroraMic.Shared
open Material.Icons.Avalonia

module ViewsModule =

    module UI = Components.UI

    let mainView (state: State) (dispatch: Msg -> unit) =
        let page =
            [ match UI.errorBanner state dispatch with
              | Some banner -> yield banner
              | None -> ()
              match UI.updateBanner state dispatch with
              | Some banner -> yield banner
              | None -> ()
              match state.Page with
              | HomePage -> yield! UI.homePage state dispatch
              | SettingsPage -> yield! UI.settingsPage state dispatch ]

        Grid.create [
            Grid.rowDefinitions "Auto, *"
            Grid.children [
                Border.create [ Grid.row 0; Border.child (UI.topBar state dispatch) ]
                ScrollViewer.create [
                    Grid.row 1
                    ScrollViewer.horizontalScrollBarVisibility Primitives.ScrollBarVisibility.Disabled
                    ScrollViewer.content (
                        StackPanel.create [
                            StackPanel.spacing 16.0
                            StackPanel.margin (28.0, 24.0, 28.0, 32.0)
                            StackPanel.maxWidth 1240.0
                            StackPanel.children page
                        ])
                ]
                // Overlay: toasts never push the layout around.
                Border.create [
                    Grid.row 1
                    Border.isHitTestVisible (not state.Toasts.IsEmpty)
                    Border.horizontalAlignment HorizontalAlignment.Right
                    Border.verticalAlignment VerticalAlignment.Bottom
                    Border.child (UI.toastStack state dispatch)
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

        let toastTick =
            if state.Toasts.IsEmpty then []
            else
                [ ([ "auroramic-toast-expiry" ],
                   fun dispatch ->
                       let timer = new DispatcherTimer(Interval = TimeSpan.FromMilliseconds 500.0)
                       timer.Tick.Add(fun _ -> dispatch (ExpireToasts DateTime.Now))
                       timer.Start()
                       { new IDisposable with
                           member _.Dispose() = timer.Stop() }) ]

        uiTick @ updateTick @ toastTick

type MainWindow() as this =
    inherit HostWindow()

    do
        this.Title <- "AuroraMic"
        this.Width <- 1120.0
        this.Height <- 760.0
        this.MinWidth <- 900.0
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
        Styles.install this
        this.Styles.Add(MaterialIconStyles(null))

    override this.OnFrameworkInitializationCompleted() =
        match this.ApplicationLifetime with
        | :? IClassicDesktopStyleApplicationLifetime as desktop ->
            desktop.MainWindow <- MainWindow()
            desktop.ShutdownRequested.Add(fun _ -> SystemTray.prepareForExit())
        | _ -> ()
