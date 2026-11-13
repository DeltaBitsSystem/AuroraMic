namespace AuroraMic.Server.Desktop

open System
open Avalonia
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
            printfn "AuroraMic %s starting on %s" "3.0.0" Runtime.InteropServices.RuntimeInformation.OSDescription
        with ex ->
            // Never prevent the app from starting because logging failed.
            Console.Error.WriteLine($"Logging setup error: {ex.Message}")

    [<EntryPoint>]
    let main (args: string[]) =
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

            // Wayland is Linux-only. Calling it on macOS/Windows can abort
            // startup before Avalonia picks the native backend.
            if OperatingSystem.IsLinux() then baseBuilder.UseWayland() else baseBuilder

        builder.StartWithClassicDesktopLifetime(args)
