# iOS client: design and acceptance criteria

> Status: **not released**. AuroraMic adds this target only after a build and a
> test on macOS with Xcode are possible. An untested target would break the
> solution.

## Reason for the delay

- The build needs macOS, Xcode, the `ios` .NET workload, and a physical device.
- Apple limits background audio. The application must be in the foreground for
  a reliable stream. This rule is different from the Android foreground
  service.
- The App Store review needs a microphone usage description, a privacy policy,
  and test instructions.

## Proposed architecture

| Layer | Reuse | iOS-specific work |
|---|---|---|
| Capture | `AuroraMic.Client.AndroidMic` pipeline | AVAudioSession category `.record`, permission request |
| Noise suppression | `NoiseSuppressionProcessor`. The WebRTC APM iOS native library is in the NuGet package. | None |
| Protocol | `AuroraMic.Shared.Protocol` | None |
| Interface | `AuroraMic.Client.MainView` | Safe-area insets, larger touch targets |
| Discovery | UDP broadcast listener | Local network permission prompt (`NSLocalNetworkUsageDescription`) |
| Lifecycle | None | Stop the stream in the background. Show a clear warning. |

## Project skeleton

```
AuroraMic.Client.iOS/
  AuroraMic.Client.iOS.fsproj   net10.0-ios; Avalonia.iOS; reference AuroraMic.Client
  AppDelegate.fs                AvaloniaAppDelegate<App>
  Info.plist                    NSMicrophoneUsageDescription
                                NSLocalNetworkUsageDescription
                                UIBackgroundModes (remove audio for v1)
```

Split `AndroidMic` into a platform-neutral `MicStreamer` and thin platform
adapters. Then iOS does not copy the UDP logic or the noise logic.

## Acceptance criteria

1. The build completes on macOS with `dotnet build -f net10.0-ios -r ios-arm64`.
2. The microphone permission prompt occurs. A denial shows a message with the
   next step.
3. The application finds a desktop server on the same WiFi network.
4. The stream continues for 10 minutes in the foreground. The packet loss is
   less than 1 percent on a stable network. The memory increase is less than
   50 MB.
5. The noise suppression setting stays after a restart. The user can hear the
   difference.
6. A move to the background stops the stream and releases the microphone in
   less than 2 seconds.
7. A TestFlight build installs on a physical iPhone and a physical iPad.
8. The privacy policy and the App Store data are ready before submission.

## Estimated effort

The work needs 3 to 5 days after macOS and Xcode access is available:

1. One day for the project and the permissions.
2. One day for the lifecycle and the background behavior.
3. One day for device tests.
4. One day for TestFlight and the store data.

Do not estimate this work as a desktop port. The background policy is the
primary risk.
