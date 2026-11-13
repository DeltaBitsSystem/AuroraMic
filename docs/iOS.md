# iOS client — design and acceptance criteria

> Status: **not shipped**. Implemented only after it can be built and verified on
> macOS with Xcode; adding an untested target would break the solution.

## Why it is not in this session

- Requires macOS + Xcode + the `ios` .NET workload and a physical device.
- Apple restricts long-running background audio; the app must be forward-facing
  for reliable streaming, unlike Android's foreground service.
- The App Store review needs a microphone usage description, privacy policy and
  a test account/instructions.

## Proposed architecture

| Layer | Reuse | iOS-specific work |
|---|---|---|
| Capture | `AuroraMic.Client.AndroidMic` pipeline | AVAudioSession category `.record`, permission request |
| Noise suppression | `NoiseSuppressionProcessor` (WebRTC APM iOS native lib is already in the NuGet package) | None |
| Protocol | `AuroraMic.Shared.Protocol` | None |
| UI | `AuroraMic.Client.MainView` | Safe-area insets, larger touch targets |
| Discovery | UDP broadcast listener | Local network permission prompt (`NSLocalNetworkUsageDescription`) |
| Lifecycle | — | Stop streaming when backgrounded; show a clear warning |

## Project skeleton

```
AuroraMic.Client.iOS/
  AuroraMic.Client.iOS.fsproj   net10.0-ios; Avalonia.iOS; reference AuroraMic.Client
  AppDelegate.fs                AvaloniaAppDelegate<App>
  Info.plist                    NSMicrophoneUsageDescription
                                NSLocalNetworkUsageDescription
                                UIBackgroundModes (remove audio for v1)
```

`AndroidMic` should be split into a platform-neutral `MicStreamer` and thin
platform adapters so iOS does not copy the UDP/noise logic.

## Acceptance criteria

1. Builds on macOS with `dotnet build -f net10.0-ios -r ios-arm64`.
2. Microphone permission prompt appears; denial shows an actionable message.
3. Discovers a desktop server on the same WiFi.
4. Streams for 10 minutes in the foreground with <1 % packet loss on a stable
   network and no memory growth beyond 50 MB.
5. Noise suppression toggle persists and is audible.
6. Backgrounding stops the stream and releases the microphone within 2 seconds.
7. TestFlight build installs on a physical iPhone and an iPad.
8. Privacy policy and App Store metadata are ready before submission.

## Estimated effort

3–5 focused days once macOS/Xcode access exists: 1 day project + permissions,
1 day lifecycle/background UX, 1 day device testing, 1 day TestFlight and
metadata. Do not estimate it as a desktop port; the background policy is the
real risk.
