# AuroraMic

Use your phone as a reliable wireless microphone for your desktop computer.

[![Build](https://github.com/DeltaBitsSystem/AuroraMic/actions/workflows/ci.yml/badge.svg)](https://github.com/DeltaBitsSystem/AuroraMic/actions)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10-purple.svg)](https://dotnet.microsoft.com/)
[![Version](https://img.shields.io/badge/version-3.0.0-green.svg)](https://github.com/DeltaBitsSystem/AuroraMic/releases)

## Screenshots

![Server](Screenshots/1.png)
![Client](Screenshots/2.png)

## What's new in 3.0

- **Reliable audio:** sequenced, timestamped UDP packets, a jitter buffer,
  packet-loss concealment and MTU-safe 5 ms frames.
- **One-click virtual microphone on Linux:** creates the PulseAudio/PipeWire
  null sink and remapped source, selects the default input and restores it when
  you turn the feature off.
- **Noise cancellation on the phone:** WebRTC APM noise suppression, high-pass
  filter and automatic gain control before the audio leaves the device.
- **Onboarding and diagnostics:** three-step setup, live levels, loss/jitter
  quality card, actionable errors and toasts.
- **Offline Pro licensing:** 14-day trial, ECDSA-signed keys, no account and no
  telemetry. See [PRICING.md](PRICING.md).
- **macOS builds:** `.dmg` packaging, Apple Silicon and Intel.
- **WAV recording fixed:** real 16-bit PCM mono files that play in VLC/ffmpeg.
- **Real system tray quit:** no more zombie server process.

## Features

- Any Android phone as a wireless microphone
- 48 kHz mono float32 audio over UDP on the local network
- Under 100 ms latency on a stable LAN, quality metrics visible in the UI
- Auto-discovery of servers on the LAN
- Foreground service keeps streaming alive on Android
- Works on Windows, Linux and macOS; Android 10+
- Real-time audio level meters (client and server)
- Volume control, hot output-device switching and persistence
- Recording to WAV (Pro/trial)
- ALIV keepalive and connection-lost detection
- System tray support
- No internet connection required

## Download

Get the latest build from [GitHub Releases](https://github.com/DeltaBitsSystem/AuroraMic/releases/latest):

| Platform | File |
|---|---|
| Windows | `AuroraMic-win-x64-Setup.exe` (no admin needed) or `-Portable.zip` |
| Linux | the `linux-x64` `.AppImage` |
| macOS | the `osx-arm64` (Apple Silicon) or `osx-x64` (Intel) `.pkg` |
| Android | `AuroraMic-android.apk` |

**Install once; AuroraMic updates itself.** The desktop app checks GitHub
Releases at startup and every 6 hours, downloads the update in the background
(only the changed parts when possible) and installs it the next time it
starts, or right away with **Reiniciar y actualizar**. The Android app checks on
launch and hands the new APK to the system installer. The only request is the
public release list; nothing about you or your audio is sent.

## Quick Start

1. Install and open **AuroraMic Server** on your desktop.
2. Press **Activate virtual microphone (1 click)**. On Linux this is fully
   automatic; on Windows/macOS install VB-Cable/BlackHole when prompted.
3. Press **Start server** and note the IP address shown.
4. Install **AuroraMic** on the Android phone and keep both devices on the same
   WiFi.
5. Tap the discovered server (or type the IP) and press **Start microphone**.

The phone audio now flows to the selected output and to the virtual microphone.

## Virtual microphone per platform

### Linux (automatic)

The Linux button runs the equivalent of:

```bash
pactl load-module module-null-sink sink_name=AuroraMicInput \
  sink_properties=device.description="AuroraMic Virtual Microphone"
pactl load-module module-remap-source master=AuroraMicInput.monitor \
  source_name=AuroraMicMic \
  source_properties=device.description="AuroraMic Microphone"
pactl set-default-source AuroraMicMic
```

Select **AuroraMic Microphone** in OBS, Discord, Zoom or your DAW. Disabling the
feature unloads the modules and restores the previous default source.

### Windows

Install [VB-Cable](https://vb-audio.com/Cable/), then use the button. AuroraMic
detects `CABLE Input` and selects it as the server output; select
`CABLE Output` as the microphone in the target app.

### macOS

Install [BlackHole 2ch](https://existential.audio/blackhole/), then use the
button. AuroraMic detects `BlackHole 2ch` and routes the server there; select
BlackHole as the input in the target app.

### Manual fallback (Linux)

If `pactl` is not available, create the modules manually as shown above and
select the virtual sink in **Audio output device**.

## Recording

Recording is a Pro feature with a 14-day trial. Files are 48 kHz mono S16 WAV
(about 5.76 MB/min) and use real PCM headers, so they open in VLC, Audacity,
ffmpeg and any DAW.

- Default location: `~/.config/AuroraMic/recordings` (Linux)
- Auto-record when the server starts
- Manual start/stop with elapsed time and file size

## Installation

### Linux

Download the AppImage from [Releases](https://github.com/DeltaBitsSystem/AuroraMic/releases)
or build one:

```bash
packaging/build-appimage.sh 3.0.0 x86_64
```

AppImages require FUSE2 (`libfuse2` on Debian/Ubuntu, `fuse2` on Arch).

### Windows

Download the `AuroraMic-*-win-x64.zip`, extract it and run `AuroraMic.exe`.
No .NET runtime is required.

### macOS

Download the `.dmg` for your architecture (`osx-arm64` for Apple Silicon,
`osx-x64` for Intel), open it and drag AuroraMic to Applications. The build is
ad-hoc signed; if Gatekeeper blocks the first launch, right-click → Open.

### Android

Download the APK from Releases and install it (enable "install unknown apps"
for your browser/file manager). The app asks for microphone and notification
permissions; the foreground service keeps streaming while the screen is off.

## Build from source

Prerequisites: .NET 10 SDK. Android builds also need the Android workload,
Android SDK and Java 17. The APK bundles `libc++_shared.so` per ABI so WebRTC
noise suppression loads on Android; the files live in
`AuroraMic.Client.Android/lib/<abi>/` (Android NDK, Apache-2.0/LLVM).

```bash
# Server (Windows/Linux/macOS)
dotnet publish AuroraMic.Server.Desktop/AuroraMic.Server.Desktop.fsproj -c Release -r linux-x64 -o publish/server

# Android APK (debug-signed; use -p:AuroraMicSelfUpdate=false for a store build)
dotnet build AuroraMic.Client.Android/AuroraMic.Client.Android.fsproj -c Release

# Tests
dotnet test AuroraMic.Tests/AuroraMic.Tests.fsproj -c Release

# macOS .dmg (run on macOS)
packaging/build-macos.sh 3.0.0 osx-arm64

# Windows zip (run on Windows)
pwsh packaging/build-windows.ps1 -Version 3.0.0
```

Local builds are not self-updating: only copies installed from a release
(Velopack installer/AppImage, signed APK) update themselves. Releases are
built by `.github/workflows/release.yml` when a `vX.Y.Z` tag is pushed; see
[docs/DISTRIBUTION.md](docs/DISTRIBUTION.md).

The release build is a self-contained single file. NativeAOT is opt-in with
`-p:EnableNativeAot=true` and currently experimental: SDK 10.0.302 ships an
ILCompiler package with a high-severity advisory and the Avalonia/FuncUI
dependencies emit trim warnings. The default single-file build avoids both.

## Configuration

Settings live in the app data directory, not next to the executable:

- Linux: `~/.config/AuroraMic/settings.json`
- Windows: `%APPDATA%\AuroraMic\settings.json`
- macOS: `~/Library/Application Support/AuroraMic/settings.json`

```json
{
  "Port": 50006,
  "OutputDevice": "AuroraMic Virtual Microphone",
  "Volume": 1.0,
  "AutoRecord": false,
  "RecordingsPath": "recordings",
  "VirtualMicEnabled": true,
  "PreviousDefaultSource": "alsa_input..."
}
```

| Setting | Type | Default | Description |
|---|---|---|---|
| `Port` | int | 50006 | UDP port for audio (1024-65535) |
| `OutputDevice` | string | "" | Output device; empty = default |
| `Volume` | float | 1.0 | 0.0 (mute) to 2.0 (200%); zero is preserved |
| `AutoRecord` | bool | false | Start recording when the server starts |
| `RecordingsPath` | string | "recordings" | Folder for WAV files |
| `VirtualMicEnabled` | bool | false | Recreate the virtual mic on startup |
| `PreviousDefaultSource` | string | "" | PulseAudio source restored on disable |

Client settings (`client-settings.json`) store the last server and the noise
suppression toggle. Override the config directory with `AURORAMIC_CONFIG_DIR`. Launch with
`AURORAMIC_AUTOSTART=1` to start the server automatically (useful for a login
item or a kiosk).

## Architecture

```
[Android mic]
    |
    v (48 kHz mono float32, 5 ms frames, v2 header)
[Android App - AuroraMic.Client]
    |
    v (UDP datagrams <= 1200 bytes)
[Network - WiFi / LAN]
    |
    v (sequence + timestamp + jitter buffer + PLC)
[Desktop Server - AuroraMic.Server]
    |
    +--> [SoundPlayer] --> [Output device / virtual sink]
    +--> [AudioRecorder] --> [16-bit PCM WAV]
```

Protocol v2 adds a 16-byte header: magic `AMC2`, version, flags, sequence and
sample timestamp. The server reorders packets, conceals gaps and reports loss.
Legacy v1 clients (`RECV` + raw float32) are still accepted.

Discovery: server broadcasts `AURORAMIC:<port>` on UDP 50007 every second.
Keepalive: server sends `ALIV` every 2 seconds; the client marks the connection
lost after 6 seconds without packets.

### Projects

| Project | Target | Description |
|---|---|---|
| `AuroraMic.Shared` | `net10.0` | Protocol, licensing, JSON helpers |
| `AuroraMic.Server` | `net10.0` | Audio engine, jitter buffer, virtual mic, UI |
| `AuroraMic.Server.Desktop` | `net10.0` | Desktop entry point (Windows/macOS/Linux) |
| `AuroraMic.Client` | `net10.0` | Capture, noise suppression, discovery, UI |
| `AuroraMic.Client.Android` | `net10.0-android` | Android entry point + foreground service |
| `AuroraMic.LicenseTool` | `net10.0` | Offline license issuer |
| `AuroraMic.Tests` | `net10.0` | 151 unit/integration tests |

## iOS status

An iOS client is planned but not shipped: Apple limits long-running background
audio and the build requires macOS, the iOS workload, Xcode and a physical
device. See [docs/iOS.md](docs/iOS.md) for the acceptance criteria and the
recommended implementation. The shared capture/UI layer is already
platform-neutral.

## Distribution

See [docs/DISTRIBUTION.md](docs/DISTRIBUTION.md) for signing, stores, Homebrew,
winget and the support workflow.

## License

The source code is MIT licensed — see [LICENSE](LICENSE). AuroraMic Pro is a
commercial usage license for the binaries, updates and support; see
[PRICING.md](PRICING.md). The private licensing key is never committed.
