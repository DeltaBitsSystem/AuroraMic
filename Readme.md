# AuroraMic

**A wireless microphone for your computer. Use your Android phone as the microphone.**

AuroraMic is free and open source. It has no account, no subscription, and no
telemetry. The audio goes from the phone to the computer through the local
network. The audio does not go to the internet.

[![CI](https://github.com/DeltaBitsSystem/AuroraMic/actions/workflows/ci.yml/badge.svg)](https://github.com/DeltaBitsSystem/AuroraMic/actions/workflows/ci.yml)
[![Latest release](https://img.shields.io/github/v/release/DeltaBitsSystem/AuroraMic)](https://github.com/DeltaBitsSystem/AuroraMic/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10-purple.svg)](https://dotnet.microsoft.com/)
[![Android 10+](https://img.shields.io/badge/Android-10%2B-3ddc84.svg)](https://www.android.com/)

## Screenshots

| Desktop server | Android client |
|---|---|
| ![Desktop server](docs/screenshots/server-first-run.png) | ![Android client](docs/screenshots/client-strip.png) |

More images: [active session](docs/screenshots/server-streaming-full.png) and
[settings](docs/screenshots/server-settings.png).

## Release 1.0

This is the first public release. AuroraMic was in private development before
this release. The public version starts at 1.0.0.

AuroraMic 1.0.0 includes these functions:

- **Reliable audio:** sequenced and timestamped UDP packets, a jitter buffer,
  and packet-loss concealment (PLC). The protocol uses 5 ms frames that are
  safe for the network maximum transmission unit (MTU).
- **One-click virtual microphone on Linux:** AuroraMic creates the
  PulseAudio/PipeWire null sink and the remapped source. It selects the default
  input. It restores the previous input when you disable the function.
- **Noise cancellation on the phone:** WebRTC audio processing module (APM)
  noise suppression, a high-pass filter, and automatic gain control. These
  functions operate before the audio leaves the phone.
- **New user interface on the computer and the phone:** the computer shows a
  status area, a live level meter, the connection quality, a first-run guide,
  and messages. The phone shows a large microphone button, a server list, and a
  manual IP option. Both applications use the same design system
  (`AuroraMic.Design`).
- **Self-updating builds:** Velopack updates the desktop applications. The
  Android application uses its own updater.
- **All functions are free:** WAV recording, diagnostics, and all other
  functions have no trial, no license key, and no paywall.

See [CHANGELOG.md](CHANGELOG.md) for the complete list of changes.

## Features

AuroraMic has these features:

- An Android 10+ phone operates as a wireless microphone.
- 48 kHz mono float32 audio goes over UDP through the local network (LAN).
- The delay is less than 100 ms on a stable LAN. The interface shows live
  quality data.
- AuroraMic finds servers on the LAN automatically.
- A foreground service keeps the audio stream active when the screen is off.
- Both applications show live audio levels.
- The volume control and the output-device selection stay after a restart.
- The Linux virtual microphone operates with one click. AuroraMic detects
  VB-Cable on Windows and BlackHole on macOS.
- WAV recording includes automatic record and shows the elapsed time and the
  file size.
- An `ALIV` keepalive packet detects a lost connection.
- AuroraMic operates on Windows, Linux, and macOS.
- AuroraMic needs no internet connection after installation.

## Download

Get the latest release from
[GitHub Releases](https://github.com/DeltaBitsSystem/AuroraMic/releases/latest).

| Platform | File |
|---|---|
| Windows x64 | `AuroraMic-win-x64-Setup.exe` (per-user installation, no administrator rights) or `AuroraMic-win-x64-Portable.zip` |
| Linux x64 | `AuroraMic-linux-x64.AppImage` |
| macOS Apple Silicon | `AuroraMic-osx-arm64-Setup.pkg` |
| macOS Intel | `AuroraMic-osx-x64-Setup.pkg` |
| Android | `AuroraMic-android.apk` |

`SHA256SUMS` contains the checksum of each file. The `.nupkg`,
`releases.*.json`, `assets.*.json`, and `RELEASES-*` files are updater files.
You do not need to download these files manually.

**Install AuroraMic one time. AuroraMic then updates itself.** The desktop
application gets the release list from GitHub at start and every 6 hours. It
downloads the update in the background. It uses delta packages when possible.
It installs the update at the next start. To install the update immediately,
select **Reiniciar y actualizar**. The Android application gets the release list
at start. It sends the new APK to the system installer.

The update check is the only network request. AuroraMic sends no audio and no
personal data to GitHub.

## Quick start

1. Install AuroraMic Server on the computer.
2. Select **Activar micrófono virtual (1 clic)**. On Linux, AuroraMic does all
   steps. On Windows or macOS, install VB-Cable or BlackHole when AuroraMic
   shows the instruction.
3. Select **Iniciar servidor**. Write down the address on the screen.
4. Install AuroraMic on the Android phone. Connect the phone and the computer
   to the same WiFi network.
5. Select the server in the list, or type the IP address. Select the large
   microphone button.

The phone audio then goes to the selected output and to the virtual microphone.
Open OBS, Discord, Zoom, or your audio program. Select **AuroraMic Microphone**
as the input.

## Virtual microphone

### Linux

On Linux, the button does these steps:

```bash
pactl load-module module-null-sink sink_name=AuroraMicInput \
  sink_properties=device.description="AuroraMic Virtual Microphone"
pactl load-module module-remap-source master=AuroraMicInput.monitor \
  source_name=AuroraMicMic \
  source_properties=device.description="AuroraMic Microphone"
pactl set-default-source AuroraMicMic
```

To disable the virtual microphone, select the button again. AuroraMic removes
the modules and restores the previous default source. AuroraMic operates with
PulseAudio and PipeWire.

### Windows

1. Install [VB-Cable](https://vb-audio.com/Cable/).
2. Select the AuroraMic virtual microphone button.
3. Select `CABLE Output` as the microphone in the target application.

AuroraMic finds `CABLE Input` and sends the server audio to it.

### macOS

1. Install [BlackHole 2ch](https://existential.audio/blackhole/).
2. Select the AuroraMic virtual microphone button.
3. Select BlackHole as the input in the target application.

AuroraMic finds `BlackHole 2ch` and sends the server audio to it.

### Manual operation on Linux

If `pactl` is not available, run the commands above manually. Then select the
virtual sink in **Audio output device**.

## Recording

All users can use the recording function. A recording file is a 48 kHz mono S16
WAV file. The file has a correct PCM header. VLC, Audacity, ffmpeg, and audio
programs can open the file. A recording uses approximately 5.76 MB per minute.

- Default folder on Linux: `~/.config/AuroraMic/recordings`
- Default folder on Windows: `%APPDATA%\AuroraMic\recordings`
- Default folder on macOS:
  `~/Library/Application Support/AuroraMic/recordings`
- AuroraMic can start a recording when the server starts.
- The user can start and stop a recording manually. The interface shows the
  elapsed time and the file size.

## Privacy

AuroraMic has these privacy properties:

- AuroraMic has no account, no analytics, no advertisements, and no telemetry.
- The audio goes only to the selected server through the local network.
- The desktop updater contacts `api.github.com` and `github.com` to get the
  public release list. The Android updater does the same at application start.
- AuroraMic has no license check, no activation server, and no device
  fingerprint.
- The recordings and the settings stay on the user's computer or phone.

## Installation

### Linux

Download the AppImage from
[Releases](https://github.com/DeltaBitsSystem/AuroraMic/releases), or build an
AppImage:

```bash
packaging/build-appimage.sh 1.0.0 x86_64
```

The AppImage needs FUSE2. On Debian or Ubuntu, install `libfuse2`. On Arch,
install `fuse2`. If FUSE is not available, start the AppImage with
`--appimage-extract-and-run`.

### Windows

Download `AuroraMic-win-x64-Setup.exe` and start it. The installer operates per
user and needs no administrator rights. It makes a Start menu shortcut and a
desktop shortcut. The `-Portable.zip` file needs no installer, and it also
updates itself. AuroraMic needs no .NET runtime.

### macOS

Download the `.pkg` file for the computer:

- Apple Silicon: `osx-arm64`
- Intel: `osx-x64`

Open the `.pkg` file and follow the installer. The build has an ad-hoc
signature. If Gatekeeper prevents the first start, hold Control, select the
application, and select **Open**.

### Android

Download `AuroraMic-android.apk` and install it. Enable "install unknown apps"
for the browser or the file manager. AuroraMic asks for the microphone
permission and the notification permission. The foreground service keeps the
audio stream active when the screen is off.

## Build from source

The build needs the .NET 10 software development kit (SDK). The Android build
also needs the Android workload, the Android SDK, and Java 17. The Android
application package (APK) contains `libc++_shared.so` for each application
binary interface (ABI). This file lets WebRTC noise suppression operate on
Android. The files are in `AuroraMic.Client.Android/lib/<abi>/`. They come from
the Android NDK (Apache-2.0/LLVM).

```bash
# Server (Windows, Linux, macOS)
dotnet publish AuroraMic.Server.Desktop/AuroraMic.Server.Desktop.fsproj -c Release -r linux-x64 -o publish/server

# Android APK (debug signature; use -p:AuroraMicSelfUpdate=false for a store build)
dotnet build AuroraMic.Client.Android/AuroraMic.Client.Android.fsproj -c Release

# Tests (162 unit and integration tests)
dotnet test AuroraMic.Tests/AuroraMic.Tests.fsproj -c Release

# macOS .dmg (run on macOS)
packaging/build-macos.sh 1.0.0 osx-arm64

# Windows zip (run on Windows)
pwsh packaging/build-windows.ps1 -Version 1.0.0
```

A local build does not update itself. Only a copy that a release installs can
update itself. Such a copy is a Velopack installation, an AppImage, a macOS
package, or a signed APK. The workflow `.github/workflows/release.yml` builds a
release when you push a tag with the format `vX.Y.Z`. See
[docs/DISTRIBUTION.md](docs/DISTRIBUTION.md).

The release build is a self-contained single file. NativeAOT is optional. To
enable it, use `-p:EnableNativeAot=true`. NativeAOT is experimental at this
time. SDK 10.0.302 contains an ILCompiler package with a high-severity
advisory. The Avalonia and FuncUI dependencies also show trim warnings. The
default single-file build does not have these problems.

## Configuration

The application does not write settings next to the executable. The settings
are in the application data folder:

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
| `OutputDevice` | string | "" | Output device. An empty value selects the default device. |
| `Volume` | float | 1.0 | 0.0 (mute) to 2.0 (200%). AuroraMic keeps a value of zero. |
| `AutoRecord` | bool | false | Start a recording when the server starts. |
| `RecordingsPath` | string | "recordings" | Folder for WAV files. |
| `VirtualMicEnabled` | bool | false | Create the virtual microphone at start. |
| `PreviousDefaultSource` | string | "" | PulseAudio source that AuroraMic restores at disable. |

The client settings file (`client-settings.json`) contains the last server and
the noise suppression setting. To use a different configuration folder, set
`AURORAMIC_CONFIG_DIR`. To start the server automatically, start AuroraMic with
`AURORAMIC_AUTOSTART=1`.

## Architecture

```
[Android microphone]
    |
    v (48 kHz mono float32, 5 ms frames, v2 header)
[Android application - AuroraMic.Client]
    |
    v (UDP datagrams with a maximum of 1200 bytes)
[Network - WiFi / LAN]
    |
    v (sequence, timestamp, jitter buffer, PLC)
[Desktop server - AuroraMic.Server]
    |
    +--> [SoundPlayer] --> [Output device / virtual sink]
    +--> [AudioRecorder] --> [16-bit PCM WAV]
```

Protocol v2 has a 16-byte header. The header contains the magic value `AMC2`,
the version, the flags, the sequence number, and the sample timestamp. The
server puts the packets in the correct order. It conceals missing packets and
reports the loss. The server also accepts legacy v1 clients (`RECV` and raw
float32 data).

Discovery: the server sends `AURORAMIC:<port>` to UDP port 50007 each second.
Keepalive: the server sends `ALIV` each 2 seconds. The client reports a lost
connection after 6 seconds without a packet.

### Projects

| Project | Target | Description |
|---|---|---|
| `AuroraMic.Shared` | `net10.0` | Protocol, release feed, JSON helpers |
| `AuroraMic.Server` | `net10.0` | Audio engine, jitter buffer, virtual microphone, interface |
| `AuroraMic.Server.Desktop` | `net10.0` | Desktop entry point (Windows, macOS, Linux) |
| `AuroraMic.Client` | `net10.0` | Capture, noise suppression, discovery, interface |
| `AuroraMic.Client.Android` | `net10.0-android` | Android entry point and foreground service |
| `AuroraMic.Design` | `net10.0` | Shared theme and control styles |
| `AuroraMic.Tests` | `net10.0` | 162 unit and integration tests |

## iOS status

AuroraMic does not supply an iOS client at this time. Apple limits background
audio. The iOS build also needs macOS, the iOS workload, Xcode, and a physical
device. See [docs/iOS.md](docs/iOS.md) for the acceptance criteria and the
proposed implementation. The shared capture layer and the interface layer do
not contain platform-specific code.

## Contribute

You can open an issue or a pull request. Before you open a pull request, run
these commands:

```bash
dotnet build AuroraMic.slnx -c Release
dotnet test AuroraMic.Tests/AuroraMic.Tests.fsproj -c Release
```

Keep each change small. Add a test for each behavior change. If a change
changes the user interface or the behavior, update `CHANGELOG.md`. The release
steps are in [docs/DISTRIBUTION.md](docs/DISTRIBUTION.md).

All documentation follows the ASD-STE100 rules. See [docs/STYLE.md](docs/STYLE.md).

## Security

Report a vulnerability through the **Report a vulnerability** button on the
Security tab of the repository. Do not use a public issue for a vulnerability
report. Do not include audio recordings, personal data, or secrets in a report.

## License

AuroraMic is free software under the [MIT License](LICENSE). You can use,
change, and redistribute AuroraMic, also for commercial purposes, if you keep
the copyright notice and the permission notice.
