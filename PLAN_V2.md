# AuroraMic v2.0 Plan — Spec-Driven Development (Validated)

> **Goal:** Transform AuroraMic from v1.0 "feature complete" to v2.0 "polished and reliable"
> **Method:** Spec-Driven Development + TDD, orchestrated via multiple agents
> **Estimated Horizon:** 5 phases, ~2 weeks
> **Core principle:** Simple tool, done well. Maximize SoundFlow capabilities.

---

## Phase 1: Code Health (Day 1)
> Low risk, immediate value.

### Specs

#### CH-01: Fix app.manifest
- **File:** `Server.Desktop/app.manifest:6`
- **Task:** Change `name="AvaloniaTest.Desktop"` to `name="AuroraMic"`

#### CH-02: Fix Silent Exception Handlers
- **File:** `Client/App.fs:188,195,203`
- **Task:** Replace `with _ -> ""` and `with _ -> ()` with `printfn` logging

#### CH-03: Fix JSON Serialization in Client Config
- **File:** `Client/App.fs:201`
- **Task:** Replace `sprintf` with `System.Text.Json.JsonSerializer`

#### CH-04: Clean Build Configuration
- **Files:** `Server.fsproj:9`, `Client.fsproj:9`
- **Task:** Remove empty `<AvaloniaResource Include="Assets\**" />` references

#### CH-05: Create ErrorHandlerTests.fs
- **Ordering:** CH-02 MUST complete first
- **Port allocation:** 15200-15203
- **Tests:** 4 tests for error logging and port validation

### Phase 1 Exit Criteria
```
- Zero build warnings
- Zero silent catch blocks
- 58+ tests passing
```

---

## Phase 2: Architecture (Days 2-3)
> Split god files, extract shared code.

### Specs

#### AR-01: Extract Shared Protocol Module
- **New project:** `AuroraMic.Shared/` (Protocol.fs, Errors.fs)
- **Moves:** `broadcastPort`, `marker`, `formatDiscoveryMessage`, `parseDiscoveryMessage`
- **Both Server and Client reference Shared**

#### AR-02: Split Server/App.fs into 7 files
- **CRITICAL: F# compilation order:**
  ```xml
  <Compile Include="Config.fs" />
  <Compile Include="AudioEngine.fs" />
  <Compile Include="NetworkInfo.fs" />
  <Compile Include="AudioOutputs.fs" />
  <Compile Include="NetworkServer.fs" />
  <Compile Include="Discovery.fs" />
  <Compile Include="MainView.fs" />
  ```

#### AR-03: Split Client/App.fs into 4 files
- **Compilation order:**
  ```xml
  <Compile Include="AndroidMic.fs" />
  <Compile Include="DiscoveryListener.fs" />
  <Compile Include="ClientConfig.fs" />
  <Compile Include="MainView.fs" />
  ```

#### AR-04: Modify Directory.Build.props (DO NOT CREATE — already exists)
- **Add:** `<AvaloniaVersion>11.3.14</AvaloniaVersion>` and `<SoundFlowVersion>1.4.1</SoundFlowVersion>`

### Phase 2 Exit Criteria
```
- No duplicated protocol code
- Server split into 7 files, Client into 4 files
- All 58+ tests pass
```

---

## Phase 3: SoundFlow Integration + UI/UX (Days 4-7)
> Maximize SoundFlow capabilities. Add audio feedback.

### SoundFlow Discovery Summary
AuroraMic currently uses ~5% of SoundFlow. Untapped features:
- `LevelMeterAnalyzer` — Built-in RMS + Peak metering (SIMD-optimized)
- `SoundPlayer.Volume` — Volume control on every SoundComponent
- `SoundFlow.Extensions.WebRtc.Apm` — Noise suppression + AGC
- `Recorder` — Record while playing
- `engine.SwitchDevice()` — Hot-switch output device

### Specs

#### UX-01: Audio Input Level Meter (Client) — Use LevelMeterAnalyzer
- **What:** Real-time microphone level indicator
- **Where:** `Client/MainView.fs` + `Client/AndroidMic.fs`
- **How (SoundFlow):**
  ```fsharp
  // In AndroidMic, add analyzer to recorder pipeline:
  let analyzer = LevelMeterAnalyzer(format)
  recorder.AddAnalyzer(analyzer)
  // Expose analyzer.Rms and analyzer.Peak to UI
  ```
- **UI:** Horizontal bar, 0-100%, color-coded (green/yellow/red)
- **Timer:** DispatcherTimer at 50ms reads analyzer values
- **Why:** User needs to confirm mic is working before connecting

#### UX-02: Audio Output Level Meter (Server) — Use LevelMeterAnalyzer
- **What:** Real-time output level indicator
- **Where:** `Server/MainView.fs` + `Server/AudioEngine.fs`
- **How (SoundFlow):**
  ```fsharp
  // In AudioEngine, add analyzer to player:
  let analyzer = LevelMeterAnalyzer(format)
  player.AddAnalyzer(analyzer)
  // Expose analyzer.Rms and analyzer.Peak to UI
  ```
- **Why:** User needs to confirm audio is actually playing

#### UX-03: Volume Control (Server) — Use SoundPlayer.Volume
- **What:** Slider to adjust output volume
- **Where:** `Server/MainView.fs`
- **How (SoundFlow):**
  ```fsharp
  // Bind slider to player.Volume:
  player.Volume <- volumeSlider.Value  // 0.0 to 2.0
  // Save to settings.json:
  { settings with Volume = player.Volume }
  ```
- **Range:** 0.0 (mute) to 2.0 (200%)
- **Persist:** Save to `settings.json` as `"Volume": 0.8`

#### UX-04: Device Hot-Switching (Server) — Use engine.SwitchDevice()
- **What:** Change output device without restarting server
- **Where:** `Server/MainView.fs`
- **How (SoundFlow):**
  ```fsharp
  // When user selects different device from dropdown:
  let newDevice = engine.SwitchDevice(currentDevice, newDeviceInfo)
  ```
- **Why:** Current implementation requires stop → change device → start

#### UX-05: Connection Status Feedback
- **What:** Show when audio is flowing vs just connected
- **Server:** Show "Receiving audio from <ip>" when packets arrive
- **Client:** Show "Streaming to <ip>:<port>" when connected

#### UX-06: Prune Stale Discovery Entries
- **What:** Remove servers not seen for 30 seconds
- **Where:** `Client/DiscoveryListener.fs`
- **How:** Add `LastSeen: DateTime` to `DiscoveredServer`, timer every 10s

#### UX-07: Copyable IP Addresses
- **What:** Add "Copy" button next to each IP
- **Where:** `Server/MainView.fs`
- **How:** `TopLevel.GetTopLevel(this)?.Clipboard?.SetTextAsync(ip)`

#### UX-08: System Tray (Server)
- **What:** Minimize to system tray on close
- **Where:** `Server/MainView.fs`
- **Library:** `Avalonia.Controls.TrayIcon` (included in `Avalonia.Desktop`)
- **Note:** No FuncUI DSL wrapper — must use raw Avalonia API
- **Implementation:**
  - Override `Window.Closing`: `e.Cancel = true; this.Hide()`
  - Create `TrayIcon` with `ContextMenu` (Show, Start/Stop, Quit)
  - Click tray icon → restore window
- **Why:** Server runs in background, not blocking screen

#### UX-09: ALIV Keepalive Protocol
- **What:** Detect server disconnection on client side
- **Protocol change:** Server sends `"ALIV"` (4 bytes UDP) every 2 seconds to client's endpoint
- **Server changes (`NetworkServer.fs`):**
  - Store client endpoint after first RECV received
  - Start keepalive timer: sends ALIV every 2s
  - Stop timer when client disconnects
- **Client changes (`MainView.fs`):**
  - Track `lastAliveReceived: DateTime`
  - Timer checks every 1s: if `DateTime.Now - lastAliveReceived > 5s`, show "Connection lost"
  - Auto-stop recording on disconnect
- **Backward compatibility:** v1.0 clients ignore unknown ALIV packets (UDP is connectionless)
- **Why:** Currently client has no way to know server went offline

#### UX-10: Audio Session Recording (Server)
- **What:** Record incoming audio to WAV file while playing
- **Where:** `Server/AudioRecorder.fs` (new file) + `Server/AudioEngine.fs` + `Server/MainView.fs`
- **Note:** SoundFlow's `Recorder` class only works with `AudioCaptureDevice`, NOT `QueueDataProvider`. We write WAV directly.

##### Architecture
```
UDP Audio → AudioEngine.writeAudio()
                ├──> QueueDataProvider.AddSamples() → SoundPlayer → Output Device
                └──> AudioRecorder.writeSamples()   → WAV File (disk)
```

##### AudioRecorder Module Spec
```fsharp
module AuroraMic.Server.AudioRecorder

open System.IO
open System.Threading

type RecordingState = {
    Writer: BinaryWriter
    FilePath: string
    SampleRate: int
    Channels: int
    mutable DataLength: int64
    mutable IsRecording: bool
    Lock: obj
}

let private state: RecordingState option ref = ref None

// WAV header: 44 bytes
let private writeWavHeader (writer: BinaryWriter) (sampleRate: int) (channels: int) =
    let bitsPerSample = 16us
    let byteRate = sampleRate * channels * int(bitsPerSample / 8us)
    let blockAlign = int16(channels * int(bitsPerSample / 8us))

    writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"))
    writer.Write(0)  // File size placeholder (updated on stop)
    writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"))

    writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "))
    writer.Write(16)  // fmt chunk size
    writer.Write(1us) // PCM format
    writer.Write(int16(channels))
    writer.Write(sampleRate)
    writer.Write(byteRate)
    writer.Write(blockAlign)
    writer.Write(bitsPerSample)

    writer.Write(System.Text.Encoding.ASCII.GetBytes("data"))
    writer.Write(0)  // Data size placeholder (updated on stop)

let private updateWavHeader (writer: BinaryWriter) (dataLength: int64) =
    // Update RIFF file size
    writer.Seek(4, SeekOrigin.Begin) |> ignore
    writer.Write(int32(dataLength + 36))
    // Update data chunk size
    writer.Seek(40, SeekOrigin.Begin) |> ignore
    writer.Write(int32(dataLength))
    writer.Seek(0, SeekOrigin.End) |> ignore

let startRecording (outputDir: string) (sampleRate: int) (channels: int) =
    let timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss")
    let filePath = Path.Combine(outputDir, $"auroramic_{timestamp}.wav")
    let stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None)
    let writer = new BinaryWriter(stream)
    writeWavHeader writer sampleRate channels
    state.Value <- Some {
        Writer = writer
        FilePath = filePath
        SampleRate = sampleRate
        Channels = channels
        DataLength = 0L
        IsRecording = true
        Lock = obj()
    }
    filePath

let writeSamples (data: System.ReadOnlySpan<float32>) =
    match state.Value with
    | Some s when s.IsRecording ->
        lock s.Lock (fun () ->
            if s.IsRecording then
                // Convert F32 [-1.0, 1.0] to S16 [-32768, 32767]
                let buffer = Array.zeroCreate<int16> data.Length
                for i in 0 .. data.Length - 1 do
                    let clamped = max -1.0f (min 1.0f data.[i])
                    buffer.[i] <- int16(clamped * 32767.0f)
                let byteCount = data.Length * sizeof<int16>
                s.Writer.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(buffer.AsSpan()))
                s.DataLength <- s.DataLength + int64(byteCount)
        )
    | _ -> ()

let stopRecording() =
    match state.Value with
    | Some s ->
        lock s.Lock (fun () ->
            s.IsRecording <- false
            updateWavHeader s.Writer s.DataLength
            s.Writer.Dispose()
        )
        let path = s.FilePath
        state.Value <- None
        Some path
    | None -> None

let isRecording() = state.Value |> Option.exists (fun s -> s.IsRecording)
let currentFile() = state.Value |> Option.map (fun s -> s.FilePath)
```

##### Integration with AudioEngine.writeAudio
```fsharp
// In AudioEngine.fs, modify writeAudio:
let writeAudio (data: ReadOnlySpan<float32>) =
    match state with
    | Some s ->
        s.Provider.AddSamples(data)
        AudioRecorder.writeSamples(data)  // ← ADD THIS LINE
    | None -> ()
```

##### Settings Addition
```json
{
  "Port": 50006,
  "OutputDevice": "Speakers (Realtek Audio)",
  "Volume": 0.8,
  "AutoRecord": false,
  "RecordingsPath": "~/AuroraMic_Recordings"
}
```

##### UI Addition (MainView.fs)
- **Record button:** Toggle (Start/Stop recording)
- **Status indicator:** Red dot when recording + elapsed time
- **Auto-record toggle:** "Record automatically when connected"
- **Recordings path:** Display current save location
- **File size display:** Show current recording size in MB

##### File Management
- Auto-naming: `auroramic_20260612_143052.wav`
- Format: 48kHz mono S16 (halves file size vs F32, ~5.76 MB/min)
- No auto-split (manual stop only)
- WAV 4GB limit: ~11.5 hours of recording (sufficient)

##### Thread Safety
- `writeSamples` called from audio thread (UDP receive loop)
- `stopRecording` called from UI thread
- `Lock` object synchronizes access
- `IsRecording` flag prevents writes after stop

##### Acceptance Criteria
- [ ] WAV file plays correctly in VLC/media player
- [ ] Recording starts/stops cleanly without file corruption
- [ ] Simultaneous play + record works (no audio glitches)
- [ ] Auto-record works when enabled
- [ ] File naming follows timestamp pattern
- [ ] Settings persist across restarts
- [ ] Record button shows correct state

### Phase 3 Exit Criteria
```
- Audio meters on both Server and Client (via LevelMeterAnalyzer)
- Volume control with persistence
- Device hot-switching works
- Clear connection status
- Discovery list self-prunes
- IPs are copyable
- System tray works
- ALIV keepalive protocol works
- Audio recording to WAV works
- Client detects server disconnection
```

---

## Phase 4: Test Coverage (Days 8-9)
> Complete gaps from v1.0 plan.

### Specs

#### TC-01: AudioFormatTests Expansion
- **Prerequisite:** Extract `queueCapacity` and `queueBehavior` as constants in `AudioEngine.fs`
- **New tests:** AF-03 (capacity), AF-04 (overflow behavior), AF-05 (bytes/sec)

#### TC-02: NetworkServer Error Path Tests
- **Port allocation:** 15200-15206
- **6 tests:** port-in-use, invalid ports, start/stop, idempotent stop

#### TC-03: Full Handshake Integration Test
- **Test:** Server start → 100ms delay → send RECV → receive REDY → server stops

#### TC-04: AudioOutputs Test (Skip on CI)
- **Mark:** `[<Fact(Skip = "Requires audio hardware")>]`

### Phase 4 Exit Criteria
```
- 70+ tests total
- All tests green
```

---

## Phase 5: Build/CI/Release (Days 10-11)
> Automated releases.

### Specs

#### CI-01: Windows CI Runner
- **Add** `windows-latest` to build matrix

#### CI-02: NuGet Cache
- **Add** `actions/cache` for `~/.nuget/packages`

#### CI-03: Automated Release Workflow
- **New file:** `.github/workflows/release.yml`
- **Trigger:** `push: tags: ['v*']`
- **Jobs:** Linux build, Windows build, Android build, create release

#### CI-04: AppImage in CI
- **Prerequisites:** `dotnet tool install -g DotnetPackaging.Tool`, `apt-get install -y librsvg2-bin`

#### CI-05: Version Badge in README

### Phase 5 Exit Criteria
```
- CI on Ubuntu + Windows
- Tag push triggers release
- Release: Server Linux, Server Windows, Android APK, AppImage
```

---

## Multi-Agent Orchestration

| Agent | Phases | Responsibility |
|-------|--------|----------------|
| **Agent-Health** | 1 | Fix manifest, catches, JSON, tests |
| **Agent-Architecture** | 2 | Split files, extract shared module |
| **Agent-UI** | 3 | SoundFlow integration, audio meters, tray, ALIV |
| **Agent-Tests** | 4 | Write new tests, expand existing |
| **Agent-CI** | 5 | Windows CI, cache, release workflow |

### Execution Order
```
Day 1:    Agent-Health (Phase 1)
Day 2-3:  Agent-Architecture (Phase 2)
Day 4-7:  Agent-UI (Phase 3)
Day 8-9:  Agent-Tests (Phase 4)
Day 10-11: Agent-CI (Phase 5)
```

### Parallelization
- Phase 1 + Phase 5 can run simultaneously
- Phase 4 can start as soon as Phase 2 completes (tests don't need UI)

---

## Success Metrics

| Metric | v1.0 | v2.0 |
|--------|------|------|
| Build warnings | 7 | 0 |
| Test count | 54 | 70+ |
| God files | 2 | 0 |
| SoundFlow usage | ~5% | ~40% |
| Audio feedback | 0 | Meters + volume + device switch |
| Connection reliability | Manual reconnect | Auto-detect + ALIV |
| System tray | No | Yes |
| CI platforms | 1 | 2 |
| Release automation | Manual | Automated |

---

## Risks

| Risk | Mitigation |
|------|------------|
| Phase 2 refactor breaks tests | Run tests after every file split |
| Audio meter impacts performance | LevelMeterAnalyzer is SIMD-optimized |
| NativeAOT breaks on Windows | Test early in Phase 5 |
| WebRTC APM native lib size | Optional dependency, don't force install |
| TrayIcon not in FuncUI DSL | Use raw Avalonia API |
| ALIV breaks v1.0 clients | UDP ignores unknown packets |

---

## Version Numbering

- **v2.0.0-alpha.1** — After Phase 1 + 2
- **v2.0.0-alpha.2** — After Phase 3 + 4
- **v2.0.0** — After Phase 5

---

## Files Modified Per Phase

### Phase 1
- `Server.Desktop/app.manifest`
- `Client/App.fs`
- `Tests/ErrorHandlerTests.fs` (new)

### Phase 2
- `AuroraMic.Shared/` (new project)
- `AuroraMic.slnx`
- `Server/App.fs` → 7 files
- `Client/App.fs` → 4 files
- `Directory.Build.props` (modify)

### Phase 3
- `Server/AudioEngine.fs` — LevelMeterAnalyzer, Volume, SwitchDevice
- `Server/NetworkServer.fs` — ALIV keepalive, client endpoint tracking
- `Server/MainView.fs` — Meters, volume slider, tray, device dropdown, copy button
- `Client/AndroidMic.fs` — LevelMeterAnalyzer
- `Client/DiscoveryListener.fs` — Stale pruning
- `Client/MainView.fs` — Meters, disconnect detection, ALIV handling

### Phase 4
- `Tests/AudioFormatTests.fs`
- `Tests/NetworkServerTests.fs` (new)
- `Tests/AudioOutputsTests.fs` (new)
- `Tests/IntegrationTests.fs`
- `AuroraMic.Tests.fsproj`

### Phase 5
- `.github/workflows/ci.yml`
- `.github/workflows/release.yml` (new)
- `Readme.md`
