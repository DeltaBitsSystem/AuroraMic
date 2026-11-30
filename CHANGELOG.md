# Changelog

This file contains the important changes to AuroraMic.

The format comes from [Keep a Changelog](https://keepachangelog.com/en/1.0.0/).
AuroraMic uses [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - 2026-11-30

This is the first public release. AuroraMic was in private development before
this release. The public version starts at 1.0.0. All functions are free. The
project uses the MIT license. There is no Pro tier, no trial, no license key,
and no account.

### Added

- **Reliable audio protocol v2.** The protocol has a 16-byte header, sequence
  numbers, and sample timestamps. It uses MTU-safe 5 ms packets. The server has
  a jitter buffer and packet-loss concealment. The server also accepts legacy
  v1 clients.
- **One-click virtual microphone.** On Linux, AuroraMic creates the
  PulseAudio/PipeWire null sink and the remapped source. It selects the default
  input. It restores the previous input at disable. On Windows and macOS,
  AuroraMic detects VB-Cable and BlackHole.
- **WebRTC noise suppression on the phone.** The client has noise suppression,
  a high-pass filter, and automatic gain control. If the native library does
  not load, a built-in digital signal processing (DSP) fallback operates.
- **New user interface on the computer and the phone.** The computer window has
  two columns, a status area, a live level meter, connection quality data, a
  first-run guide, and floating messages. The phone has a large microphone
  button, a server list, and a manual IP option. Both applications use the
  design system in `AuroraMic.Design`.
- **WAV recording for all users.** The files are 48 kHz mono S16 WAV files.
  AuroraMic can start a recording automatically. The user can also start and
  stop a recording manually. The interface shows the elapsed time and the file
  size.
- **Diagnostics export for support.** The export contains packet data, device
  data, and virtual-microphone data. It contains no audio.
- **Automatic server discovery** on the LAN and `ALIV` connection-loss
  detection.
- **Desktop self-update with Velopack.** The Windows installer operates per user
  and needs no administrator rights. The AppImage and the macOS package also
  update themselves. AuroraMic gets the release list at start and every 6
  hours. It downloads the update in the background with delta packages when
  possible. It installs the update at restart or at the next start.
- **Android self-update.** The application gets the release list at start. It
  sends the new APK to the system installer. The build option
  `-p:AuroraMicSelfUpdate=false` removes this function for store builds.
- **About section** with the application version and a manual update check.
- **162 unit and integration tests** for the protocol, jitter buffer, WAV
  output, virtual microphone, discovery, noise suppression, configuration, and
  update feed.

### Changed

- The git tag supplies the version. The Android `versionCode` comes from the
  version: `1.0.0` becomes 1000099. Local builds use 1000099.
- The release workflow makes Velopack packages for each runtime channel. It
  makes a signed APK. It keeps the release as a draft until all files are
  present.
- The Windows executable has the AuroraMic icon.
- AuroraMic writes the settings to the application data folder. It uses an
  atomic write. It does not write the settings next to the executable.

### Fixed

- **The "Detener servidor" button did not stop the server.** FuncUI kept the
  `onClick` closure from the first stopped state. The button thus sent `Start`
  again. The footer, record, and virtual-microphone buttons now send idempotent
  Toggle messages. The reducer reads the current state. Network stop closes the
  socket before it waits. The UDP port is thus free immediately.
- Repeated Start commands and autostart Start commands are idempotent. They no
  longer stop a socket after a phone completes the handshake.
- Android `MainActivity` inherited `Activity()` and not
  `AvaloniaMainActivity()`. The application thus stayed on the splash screen.
- The Android APK contains `libc++_shared.so` for each ABI. WebRTC APM thus
  loads (`NS ON`) and does not use the passthrough fallback.
- The client sends fixed 10 ms frames and requests 10 ms capture periods. When
  noise suppression was off, the raw audio arrived in bursts and had a choppy
  or delayed sound.
- The discovered-server list removes duplicate IP and port pairs. It removes
  stale entries after 6 seconds. It has a fixed height. A ghost server no
  longer moves the complete form.
- The Android layout has a responsive level bar and vertical-only scroll. It
  has smaller cards and controls, a compact server list, and a fixed footer.
  The footer fits a 720x1604 phone without horizontal clipping.
- WAV recordings put float32 samples in a 16-bit PCM header. The recordings are
  now correct mono S16 files.
- The system tray "Quit" function left a zombie process. Shutdown now
  terminates the process correctly.
- The server accepted audio from all LAN devices before a handshake. It now
  accepts audio only from the active client endpoint.
- The application did not send the interface `Tick` message. The meters, the
  recording time, and the connection status thus did not change.
- The client did not read `ALIV`. It thus did not detect a lost connection.
- A volume value of `0` became the default value at load.
- Discovery accepted `AURORAMICX` and a duplicate protocol code.
- The system tray tests and the client configuration tests had no useful
  assertions. New tests use the real behavior.

## Earlier builds

Versions 1.0.0 through 3.0.x were private development builds. They are not part
of the public release history. This release replaces them.
