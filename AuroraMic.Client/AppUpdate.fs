namespace AuroraMic.Client

open System
open System.Net.Http
open System.Reflection
open AuroraMic.Shared

/// Self-update for the phone app, outside any store.
///
/// The shared client only finds the update; installing it is
/// platform-specific, so the Android head registers an installer with
/// `setInstaller`. When no installer is registered (Play Store build, or a
/// platform without one) the UI hides the feature.
module AppUpdate =

    let private releasesApi = "https://api.github.com/repos/DeltaBitsSystem/AuroraMic/releases?per_page=20"

    /// Stable file name attached to every release by the release workflow.
    let apkAssetName = "AuroraMic-android.apk"

    type Available =
        { Version: string
          DownloadUrl: string
          SizeBytes: int64 }

    /// downloadUrl -> progress (0..100) -> completes when the system
    /// installer has been launched.
    type Installer = string -> (int -> unit) -> Async<unit>

    let mutable private installer: Installer option = None

    let setInstaller (install: Installer) = installer <- Some install

    let isSupported () = installer.IsSome

    /// Version stamped by `-p:Version=` in CI.
    let currentVersion () =
        let assembly = typeof<Available>.Assembly
        match assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>() with
        | null -> string (assembly.GetName().Version)
        | attribute ->
            match attribute.InformationalVersion.IndexOf '+' with
            | -1 -> attribute.InformationalVersion
            | index -> attribute.InformationalVersion.Substring(0, index)

    let private http =
        lazy (
            let client = new HttpClient(Timeout = TimeSpan.FromSeconds 15.0)
            // GitHub rejects API requests without a User-Agent.
            client.DefaultRequestHeaders.UserAgent.ParseAdd("AuroraMic-Updater")
            client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json")
            client)

    /// Returns the newer release, if any. Errors (offline, rate limit)
    /// surface as exceptions for the caller to show or ignore.
    let check () : Async<Available option> =
        async {
            match ReleaseFeed.tryParse (currentVersion ()) with
            | None -> return None
            | Some current ->
                let! json = http.Force().GetStringAsync(releasesApi) |> Async.AwaitTask
                return
                    ReleaseFeed.parseReleases json
                    |> ReleaseFeed.pickUpdate current apkAssetName
                    |> Option.map (fun (release, asset) ->
                        { Version = string release.Version
                          DownloadUrl = asset.DownloadUrl
                          SizeBytes = asset.Size })
        }

    let install (update: Available) (onProgress: int -> unit) : Async<unit> =
        match installer with
        | Some run -> run update.DownloadUrl onProgress
        | None -> async { return failwith "La actualización automática no está disponible en esta versión." }

    /// Shared by the installer implementations.
    let download (url: string) (destination: string) (onProgress: int -> unit) : Async<unit> =
        async {
            use! response =
                http.Force().GetAsync(url, HttpCompletionOption.ResponseHeadersRead)
                |> Async.AwaitTask
            response.EnsureSuccessStatusCode() |> ignore
            let total = response.Content.Headers.ContentLength |> Option.ofNullable |> Option.defaultValue 0L

            use! source = response.Content.ReadAsStreamAsync() |> Async.AwaitTask
            let partial = destination + ".part"
            do!
                async {
                    use target = IO.File.Create partial
                    let buffer = Array.zeroCreate<byte> 81920
                    let mutable read = -1
                    let mutable written = 0L
                    let mutable last = -1
                    while read <> 0 do
                        let! n = source.ReadAsync(buffer, 0, buffer.Length) |> Async.AwaitTask
                        read <- n
                        if n > 0 then
                            do! target.WriteAsync(buffer, 0, n) |> Async.AwaitTask
                            written <- written + int64 n
                            if total > 0L then
                                let percent = int (written * 100L / total)
                                if percent <> last then
                                    last <- percent
                                    onProgress percent
                }
            // Only a complete file gets the final name, so a dropped
            // connection never hands a truncated APK to the installer.
            IO.File.Move(partial, destination, true)
            onProgress 100
        }
