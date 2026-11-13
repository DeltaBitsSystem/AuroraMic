namespace AuroraMic.Server.Desktop

open System
open Avalonia
open Avalonia.Media
open AuroraMic.Server

module Program =

    let private configureLogging () =
        try
            let directory = AuroraMic.Server.Config.configDirectory ()
            IO.Directory.CreateDirectory(directory) |> ignore
            let path = IO.Path.Combine(directory, "auroramic.log")

            // Keep the log bounded so a long-running server does not fill the
            // disk. 5 MB is plenty for support diagnostics.
            if IO.File.Exists path && (IO.FileInfo path).Length > 5L * 1024L * 1024L then
                IO.File.Move(path, path + ".old", true)

            let stream = new IO.FileStream(path, IO.FileMode.Append, IO.FileAccess.Write, IO.FileShare.Read)
            let writer = new IO.StreamWriter(stream)
            writer.AutoFlush <- true

            Console.SetOut writer
            Console.SetError writer
            printfn "AuroraMic %s starting on %s" (Updater.currentVersion ()) Runtime.InteropServices.RuntimeInformation.OSDescription
        with ex ->
            // Never prevent the app from starting because logging failed.
            Console.Error.WriteLine($"Logging setup error: {ex.Message}")

    [<EntryPoint>]
    let main (args: string[]) =
        // Must run first: Velopack's installer and updater launch the app with
        // hook arguments (install, update, uninstall) and expect it to handle
        // them and exit before any window opens. It also applies an update
        // downloaded in a previous session.
        Velopack.VelopackApp.Build().Run()

        configureLogging ()
        AppDomain.CurrentDomain.ProcessExit.Add(fun _ ->
            Discovery.stop ()
            NetworkServer.stop ()
            AudioRecorder.stopRecording () |> ignore
            AudioEngine.stop ())

        let builder =
            let baseBuilder =
                AppBuilder
                    .Configure<App>()
                    .UsePlatformDetect()
                    .UseSkia()
                    // Same typeface on every OS; the design is tuned for Inter.
                    .WithInterFont()
                    .With(FontManagerOptions(DefaultFamilyName = "fonts:Inter#Inter"))

            // Wayland is Linux-only. Calling it on macOS/Windows can abort
            // startup before Avalonia picks the native backend.
            if OperatingSystem.IsLinux() then baseBuilder.UseWayland() else baseBuilder

        builder.StartWithClassicDesktopLifetime(args)
