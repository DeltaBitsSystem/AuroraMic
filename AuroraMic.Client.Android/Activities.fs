namespace AuroraMic.Client.Android

open System
open Android.App
open Android.Content
open Android.Content.PM
open Android.OS
open Avalonia
open Avalonia.Android
open AuroraMic.Client

[<Service(Name = "com.auroramic.app.AudioStreamingService", ForegroundServiceType = ForegroundService.TypeMicrophone)>]
type AudioStreamingService() =
    inherit Service()
    
    let channelId = "audio_streaming_channel"
    
    override this.OnBind _ = null
    
    override this.OnCreate() =
        base.OnCreate()
        this.CreateNotificationChannel()
    
    override this.OnStartCommand(_, _, _) =
        let notification = this.BuildNotification()
        this.StartForeground(1, notification, ForegroundService.TypeMicrophone)
        StartCommandResult.NotSticky

    override this.OnDestroy() =
        base.OnDestroy()
        if AndroidMic.isRunning() then
            AndroidMic.stop()
    
    member private this.CreateNotificationChannel() =
        if Build.VERSION.SdkInt >= BuildVersionCodes.O then
            let channel = new NotificationChannel(
                channelId,
                "Audio Streaming",
                NotificationImportance.Low
            )
            channel.Description <- "Keeps audio streaming active"
            match this.GetSystemService(Context.NotificationService) with
            | :? NotificationManager as manager -> manager.CreateNotificationChannel(channel)
            | _ -> ()
    
    member private this.BuildNotification() =
        let builder = new Notification.Builder(this, channelId)
        builder
            .SetContentTitle("AuroraMic")
            .SetContentText("Streaming audio...")
            .SetSmallIcon(Android.Resource.Drawable.IcMediaPlay)
            .SetOngoing(true)
            .Build()

module ForegroundServiceHelper =
    let mutable private serviceIntent: Intent option = None
    
    let startService (context: Context) =
        let intent = new Intent(context, typeof<AudioStreamingService>)
        serviceIntent <- Some intent
        if Build.VERSION.SdkInt >= BuildVersionCodes.O then
            context.StartForegroundService(intent) |> ignore
        else
            context.StartService(intent) |> ignore
    
    let stopService (context: Context) =
        serviceIntent |> Option.iter (fun intent ->
            context.StopService(intent) |> ignore
        )
        serviceIntent <- None

#if AURORAMIC_SELF_UPDATE
// Declared here instead of AndroidManifest.xml so a store build
// (-p:AuroraMicSelfUpdate=false) does not request it: Google Play rejects
// apps that use it to update themselves.
[<assembly: UsesPermission("android.permission.REQUEST_INSTALL_PACKAGES")>]
do ()

/// Installs an APK downloaded from GitHub Releases through the system
/// package installer. Android itself refuses the update unless it is signed
/// with the same key as the installed app, so a tampered download cannot
/// replace AuroraMic.
module ApkInstaller =

    let private authority = "com.auroramic.app.fileprovider"
    let private apkMime = "application/vnd.android.package-archive"

    let private openUnknownSourcesSettings (context: Context) =
        let intent =
            new Intent(
                Android.Provider.Settings.ActionManageUnknownAppSources,
                Android.Net.Uri.Parse("package:" + context.PackageName))
        intent.AddFlags(ActivityFlags.NewTask) |> ignore
        context.StartActivity intent

    let install (context: Context) : AppUpdate.Installer =
        fun url onProgress ->
            async {
                // Ask before downloading 50 MB the user may not be able to install.
                if not (context.PackageManager.CanRequestPackageInstalls()) then
                    openUnknownSourcesSettings context
                    failwith "Permití \"Instalar apps desconocidas\" para AuroraMic y tocá Actualizar de nuevo."

                let directory = IO.Path.Combine(context.CacheDir.AbsolutePath, "updates")
                IO.Directory.CreateDirectory directory |> ignore
                let apk = IO.Path.Combine(directory, "AuroraMic-update.apk")

                do! AppUpdate.download url apk onProgress

                let uri = AndroidX.Core.Content.FileProvider.GetUriForFile(context, authority, new Java.IO.File(apk))
                let intent = new Intent(Intent.ActionView)
                intent.SetDataAndType(uri, apkMime) |> ignore
                intent.AddFlags(ActivityFlags.GrantReadUriPermission ||| ActivityFlags.NewTask) |> ignore
                context.StartActivity intent
            }
#endif

[<Application>]
type AndroidApp(javaReference, handleOwnership) =
    inherit AvaloniaAndroidApplication<App>(javaReference, handleOwnership)

    override _.CustomizeAppBuilder(builder) =
        base.CustomizeAppBuilder(builder)
            .WithInterFont()
            .With(Avalonia.Media.FontManagerOptions(DefaultFamilyName = "fonts:Inter#Inter"))

[<Activity(
    Label = "AuroraMic",
    Theme = "@style/MyTheme.NoActionBar",
    MainLauncher = true,
    ConfigurationChanges = (ConfigChanges.Orientation ||| ConfigChanges.ScreenSize ||| ConfigChanges.UiMode))>]
type MainActivity() =
    inherit AvaloniaMainActivity()

    override this.OnRequestPermissionsResult(requestCode, permissions, grantResults) =
        base.OnRequestPermissionsResult(requestCode, permissions, grantResults)

    override this.OnCreate(savedInstanceState) =
        base.OnCreate(savedInstanceState)

        let permissionsToRequest = [|
            yield Android.Manifest.Permission.RecordAudio
            if Build.VERSION.SdkInt >= BuildVersionCodes.Tiramisu then
                yield Android.Manifest.Permission.PostNotifications
        |]
        
        permissionsToRequest
        |> Array.filter (fun p -> this.CheckSelfPermission(p) <> Permission.Granted)
        |> function
           | [||] -> ()
           | denied -> this.RequestPermissions(denied, 0)
        AndroidMic.setCallbacks
            (fun () -> ForegroundServiceHelper.startService this)
            (fun () -> ForegroundServiceHelper.stopService this)

#if AURORAMIC_SELF_UPDATE
        AppUpdate.setInstaller (ApkInstaller.install this.ApplicationContext)
#endif
