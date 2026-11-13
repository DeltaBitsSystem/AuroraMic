namespace AuroraMic.Server

open System
open Avalonia
open Avalonia.Controls
open Avalonia.Controls.ApplicationLifetimes

module SystemTray =

    type TrayState =
        { Window: Window
          mutable TrayIcon: TrayIcon option
          mutable IsHidden: bool
          mutable Quitting: bool }

    let mutable private state: TrayState option = None

    /// Pure decision used by the window handler; kept testable without an
    /// Avalonia window.
    let shouldHideOnClose (hasTray: bool) (quitting: bool) = hasTray && not quitting

    let showWindow () =
        state
        |> Option.iter (fun s ->
            s.Window.Show()
            s.Window.Activate()
            s.IsHidden <- false)

    let hideWindow () =
        state
        |> Option.iter (fun s ->
            s.Window.Hide()
            s.IsHidden <- true)

    /// Called by the desktop lifetime after it has already decided to exit.
    /// It must not call Shutdown again (that would re-enter ShutdownRequested).
    let prepareForExit () =
        state
        |> Option.iter (fun s ->
            s.Quitting <- true
            s.TrayIcon |> Option.iter (fun t -> t.IsVisible <- false)
            s.TrayIcon <- None)

    let quit () =
        state
        |> Option.iter (fun s ->
            if not s.Quitting then
                s.Quitting <- true
                s.TrayIcon |> Option.iter (fun t -> t.IsVisible <- false)
                s.TrayIcon <- None
                match Application.Current with
                | null -> s.Window.Close()
                | app ->
                    match app.ApplicationLifetime with
                    | :? IClassicDesktopStyleApplicationLifetime as desktop -> desktop.Shutdown()
                    | _ -> s.Window.Close())

    let initialize (window: Window) =
        try
            let trayIcon = new TrayIcon()

            let menu = new NativeMenu()

            let showItem = new NativeMenuItem("Show AuroraMic")
            showItem.Click.Add(fun _ -> showWindow())
            menu.Add(showItem)

            let hideItem = new NativeMenuItem("Hide")
            hideItem.Click.Add(fun _ -> hideWindow())
            menu.Add(hideItem)

            menu.Add(new NativeMenuItemSeparator())

            let quitItem = new NativeMenuItem("Quit")
            quitItem.Click.Add(fun _ -> quit())
            menu.Add(quitItem)

            trayIcon.Menu <- menu
            trayIcon.ToolTipText <- "AuroraMic Server"
            trayIcon.IsVisible <- true

            try
                let iconPath = IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "auroramic.png")
                if IO.File.Exists iconPath then
                    trayIcon.Icon <- new WindowIcon(new Media.Imaging.Bitmap(iconPath))
            with ex -> printfn "Tray icon load error: %s" ex.Message

            trayIcon.Clicked.Add(fun _ -> showWindow())

            state <-
                Some
                    { Window = window
                      TrayIcon = Some trayIcon
                      IsHidden = false
                      Quitting = false }
        with ex -> printfn "Failed to initialize system tray: %s" ex.Message

    let handleWindowClosing (e: WindowClosingEventArgs) =
        match state with
        | Some s when shouldHideOnClose s.TrayIcon.IsSome s.Quitting ->
            e.Cancel <- true
            hideWindow()
        | _ -> ()
