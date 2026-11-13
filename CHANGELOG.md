# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Changed
- **New UI on desktop and phone.** Desktop: wider two-column window, a status
  hero with a level meter and connection quality, a "Primeros pasos" guide,
  a copyable address, a live session card, a separate Ajustes page and
  floating notifications. Phone: one big microphone button whose halo
  follows your voice, a selectable list of PCs, manual IP behind a toggle,
  and a clearer noise-reduction switch. Both share one design system
  (`AuroraMic.Design`).

### Added
- **Desktop self-update (Velopack):** Windows installer (`Setup.exe`, per
  user, no admin), self-updating AppImage and macOS `.pkg`. Checks GitHub
  Releases at startup and every 6 hours, downloads in the background with
  delta packages, and installs on restart or on the next launch.
- **Android self-update:** the app checks GitHub Releases on launch and hands
  the new APK to the system installer. Compiled out with
  `-p:AuroraMicSelfUpdate=false` for store builds.
- "Acerca de" section with the app version and a manual update check.

### Changed
- Version comes from the git tag only; Android `versionCode` is derived from
  it (`3.0.1` → 3000199). Local builds use 3000099, above the old 30000.
- Release workflow publishes Velopack packages per runtime channel, a signed
  APK (fails without the release keystore secrets) and creates the release
  as a draft until every asset is uploaded.
- Windows executable now has the AuroraMic icon.

## [3.0.0] - 2026-11-09

### Added
- **Reliable audio protocol v2:** 16-byte header, sequence numbers, sample
  timestamps, MTU-safe 5 ms packets, jitter buffer, packet-loss concealment and
  legacy v1 compatibility.
- **One-click virtual microphone:** Linux PulseAudio/PipeWire automation with
  idempotent setup, default-source restoration, and VB-Cable/BlackHole detection
  on Windows/macOS.
- **WebRTC noise suppression** on the client: noise suppression, high-pass
  filter and automatic gain control with passthrough fallback.
- **Product onboarding:** three-step setup, live quality card (loss, late,
  rejected, buffer), actionable status, visible toasts.
- **Offline Pro licensing:** ECDSA P-256 keys, 14-day trial, clock-rollback
  detection, activation UI and `AuroraMic.LicenseTool`.
- **macOS packaging:** arm64/x64 `.dmg` script and release jobs.
- Client APM native libraries for Android arm64/x64, including the missing
  `libc++_shared.so` per ABI; WebRTC APM now loads on Android instead of falling
  back to passthrough.
- Built-in DSP fallback (high-pass + noise gate + AGC) if a platform cannot load
  the native APM library.
- 149 tests covering protocol, jitter buffer, WAV, virtual mic,
  licensing and noise suppression.

### Fixed
- **"Detener servidor" didn't stop anything**: FuncUI kept the stale `onClick`
  closure from the initial stopped state, so the button dispatched `Start`
  again. The footer/record/virtual-mic buttons now dispatch idempotent Toggle
  messages and the reducer decides from the current state. Network stop closes
  the socket before waiting, so the UDP port is released immediately.
- Repeated/autostart Start commands are idempotent and no longer tear down a
  socket after the phone has handshaked.
- Android `MainActivity` inherited `Activity()` instead of
  `AvaloniaMainActivity()`, leaving the app on the splash screen.
- Android APK now bundles `libc++_shared.so` per ABI, so WebRTC APM loads
  (`NS ON`) instead of falling back to passthrough.
- Client sends fixed 10 ms frames and requests 10 ms capture periods; raw
  audio no longer arrives in bursts that sound choppy or delayed when noise
  suppression is off.
- Discovered-server list deduplicates by IP+port, prunes stale entries after
  6 s and has a fixed height, so a ghost server no longer moves the whole form.
- Android layout: responsive level bar, vertical-only scrolling, tighter
  cards/controls, compact server list and a fixed footer that fits a 720x1604
  phone without horizontal clipping.
- Release build blocked by vulnerable `Microsoft.DotNet.ILCompiler` 10.0.10;
  release now publishes a self-contained single file and NativeAOT is opt-in.
- WAV recordings wrote float32 samples into a 16-bit PCM header; recordings are
  now valid mono S16 files.
- System tray "Quit" left a zombie process; shutdown now terminates cleanly.
- Server accepted audio from any LAN device before a handshake; only the active
  client endpoint is accepted.
- UI `Tick` was never dispatched, so meters, recording elapsed time and
  connection status never updated.
- Client never read `ALIV`, so connection loss was never detected.
- Settings were written next to the executable; now stored in AppData with an
  atomic write and `AURORAMIC_CONFIG_DIR` override.
- Volume `0` was replaced by the default on load.
- Discovery parsing accepted `AURORAMICX` and duplicate protocol code.
- System tray and client-config tests were tautological; replaced with real
  behavior tests.

### Changed
- Smaller 5 ms datagrams avoid IP fragmentation on WiFi/VPN links.
- Server quality statistics are visible in the UI.
- Client discovery deduplicates by IP **and** port.
- Android label is `AuroraMic`, version `3.0.0`, package `com.auroramic.app`.

## [1.1.0] - 2026-07-02

### Added
- System tray support
- Audio level meters (client and server)
- CI/CD semver validation and changelog generation

### Fixed
- Nullability warnings and improved error handling

## [1.0.0] - 2026-06-12

### Added
- Initial release: UDP audio streaming, discovery, ALIV keepalive, WAV
  recording, volume control, Android foreground service, system tray.
