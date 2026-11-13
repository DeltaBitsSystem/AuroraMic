namespace AuroraMic.Server

open System
open System.Reflection
open Velopack
open Velopack.Sources

/// Self-update through Velopack, using GitHub Releases as the feed.
///
/// Only builds installed by Velopack (Setup.exe on Windows, the AppImage on
/// Linux, the .pkg on macOS) can update themselves. A `dotnet run` or a
/// manually extracted zip reports `isSupported () = false` and the UI hides
/// the feature instead of failing.
///
/// Nothing is sent to GitHub except the release-list request: no telemetry,
/// no identifiers.
module Updater =

    let repositoryUrl = "https://github.com/DeltaBitsSystem/AuroraMic"

    /// How often a long-running server checks for a new release.
    let checkInterval = TimeSpan.FromHours 6.0

    let private log (message: string) =
        printfn "[%s] Updater: %s" (DateTime.Now.ToString("HH:mm:ss.fff")) message

    /// Version stamped by the build (`-p:Version=` in CI). Used when the app
    /// is not installed by Velopack, e.g. during development.
    let private assemblyVersion () =
        let assembly = Assembly.GetEntryAssembly() |> Option.ofObj |> Option.defaultValue (Assembly.GetExecutingAssembly())
        match assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>() with
        | null -> string (assembly.GetName().Version)
        | attribute ->
            // Strip the "+commit" suffix that SourceLink appends.
            match attribute.InformationalVersion.IndexOf '+' with
            | -1 -> attribute.InformationalVersion
            | index -> attribute.InformationalVersion.Substring(0, index)

    /// Testing hook: point at a local folder (or URL) produced by `vpk pack`
    /// to exercise the full update cycle without publishing a release.
    let private feedOverride () =
        match Environment.GetEnvironmentVariable "AURORAMIC_UPDATE_FEED" with
        | null -> None
        | value when String.IsNullOrWhiteSpace value -> None
        | value -> Some value

    let private createManager () : UpdateManager option =
        try
            match feedOverride () with
            | Some feed ->
                log $"using feed override {feed}"
                let local = UpdateManager(feed)
                if local.IsInstalled then Some local else None
            | None ->
                let probe = UpdateManager(GithubSource(repositoryUrl, null, false))
                if not probe.IsInstalled then
                    None
                else
                    match probe.CurrentVersion with
                    | NonNull version when version.IsPrerelease ->
                        // Beta testers keep receiving betas; stable users only stable.
                        Some (UpdateManager(GithubSource(repositoryUrl, null, true)))
                    | _ -> Some probe
        with ex ->
            log $"disabled: {ex.Message}"
            None

    let private manager = lazy (createManager ())

    /// The update found by the last check, kept here (imperative shell) so
    /// the Elmish state only stores plain version strings.
    let mutable private pending: UpdateInfo option = None

    let isSupported () = manager.Force().IsSome

    let currentVersion () =
        match manager.Force() with
        | Some m ->
            match m.CurrentVersion with
            | NonNull version -> version.ToString()
            | Null -> assemblyVersion ()
        | None -> assemblyVersion ()

    /// An update that was downloaded earlier but not applied yet. Velopack
    /// applies it automatically on the next start; this lets the UI offer to
    /// restart right away.
    let downloadedVersion () : string option =
        match manager.Force() with
        | Some m ->
            match m.UpdatePendingRestart with
            | null -> None
            | asset -> Some (asset.Version.ToString())
        | None -> None

    /// Returns the newer version if one exists.
    let check () : Async<string option> =
        async {
            match manager.Force() with
            | None -> return None
            | Some m ->
                let! info = m.CheckForUpdatesAsync() |> Async.AwaitTask
                match info with
                | null ->
                    pending <- None
                    return None
                | info ->
                    pending <- Some info
                    let version = info.TargetFullRelease.Version.ToString()
                    log $"update available: {version}"
                    return Some version
        }

    /// Downloads the update found by `check`. Progress is 0..100.
    let download (onProgress: int -> unit) : Async<string> =
        async {
            match manager.Force(), pending with
            | Some m, Some info ->
                let progress = Action<int>(onProgress)
                do! m.DownloadUpdatesAsync(info, progress) |> Async.AwaitTask
                let version = info.TargetFullRelease.Version.ToString()
                log $"downloaded {version}"
                return version
            | None, _ -> return failwith "Las actualizaciones automáticas no están disponibles en esta instalación."
            | _, None -> return failwith "No hay ninguna actualización pendiente."
        }

    /// Exits, applies the downloaded update and starts the new version.
    /// Process exit handlers stop the audio engine and network server.
    let applyAndRestart () =
        match manager.Force() with
        | Some m ->
            match m.UpdatePendingRestart with
            | null -> log "restart requested but nothing is downloaded"
            | asset ->
                log $"restarting into {asset.Version}"
                m.ApplyUpdatesAndRestart(asset)
        | None -> ()
