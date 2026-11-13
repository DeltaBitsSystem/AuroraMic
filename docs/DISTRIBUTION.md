# Distribution checklist

## Cutting a release

1. Update `CHANGELOG.md`.
2. Tag and push:
   ```bash
   git tag v3.0.1          # stable
   git tag v3.0.1-beta.1   # prerelease, only offered to users already on a prerelease
   git push origin v3.0.1
   ```
3. `.github/workflows/release.yml` builds every platform, creates the GitHub
   release as a draft, uploads all assets and then publishes it.

The version comes **only from the tag**. `Directory.Build.props` holds the
default for local builds; CI passes `-p:Version=` and derives the Android
`versionCode` from it.

### Android versionCode

`MAJOR*1_000_000 + MINOR*10_000 + PATCH*100 + suffix`, where suffix is `99`
for a stable release and the first numeric prerelease identifier otherwise
(`beta.3` → 3, capped at 98). So `3.0.1-beta.1` (3000101) < `3.0.1-beta.2`
(3000102) < `3.0.1` (3000199). Rules that follow from it:

- MINOR and PATCH must stay ≤ 99 (the workflow rejects anything else).
- Number prereleases monotonically across stages: `beta.1`, `beta.2`,
  `rc.3`; not `rc.1` after `beta.2`, which would be a downgrade.

`ReleaseFeed.androidVersionCode` implements the same scheme and is covered by
`ReleaseFeedTests`; keep the bash in the workflow in sync with it.

## Artefacts per release

| Platform | Artefact | Self-update |
|---|---|---|
| Windows x64 | `AuroraMic-win-x64-Setup.exe`, `AuroraMic-win-x64-Portable.zip` | Velopack, channel `win-x64` |
| Linux x64 | `.AppImage` | Velopack, channel `linux-x64` |
| macOS arm64 / x64 | `.pkg`, `-Portable.zip` | Velopack, channels `osx-arm64` / `osx-x64` |
| Android | `AuroraMic-android.apk` | in-app (`AppUpdate` + `ApkInstaller`) |
| Updater feed | `releases.<channel>.json`, `assets.<channel>.json`, `*-full.nupkg`, `*-delta.nupkg` | used by Velopack |
| Checksums | `SHA256SUMS` | — |

Exact Velopack file names are printed by the "Assemble assets" step of the
publish job.

### How desktop updates work

- `VelopackApp.Build().Run()` is the first line of `main`; it handles the
  installer's hooks and applies an update downloaded in a previous session.
- `Updater` checks GitHub Releases at startup and every 6 h, downloads in the
  background (deltas against the previous release when available) and shows
  "Restart and update". If the user ignores it, the update installs on the
  next launch.
- Each runtime is a separate channel, so a Windows install never sees Linux
  packages and vice versa.
- Users on a prerelease receive prereleases; stable users only stable.
- `AURORAMIC_UPDATE_FEED=/path/to/Releases` points an installed copy at a
  local `vpk pack` output to test the full cycle without publishing.
- Copies not installed by Velopack (`dotnet run`, an extracted zip from an
  old release) show "Ver releases" instead.

### How Android updates work

- On launch the app reads `GET /repos/DeltaBitsSystem/AuroraMic/releases` and
  picks the newest release newer than itself that has
  `AuroraMic-android.apk` (`ReleaseFeed.pickUpdate`, pure and tested).
- "Actualizar" downloads to `cache/updates/` (written as `.part` and renamed
  when complete) and opens the system installer through a `FileProvider`.
- Android only installs it if it is signed with the same key as the installed
  app, so the key below is what makes this safe.
- The feature and the `REQUEST_INSTALL_PACKAGES` permission are compiled out
  with `-p:AuroraMicSelfUpdate=false`. **Use that for Google Play**, which
  does not allow apps to update themselves.

## Signing

### Android (required for releases)

All releases must be signed with one permanent key. If it is lost, existing
installs cannot be updated; users would have to uninstall and reinstall.

```bash
packaging/android-signing.sh create   # once: ~/.config/auroramic-signing/
# back up that directory (password manager / encrypted drive)
packaging/android-signing.sh upload   # sets the three GitHub secrets via gh
```

Secrets used by the workflow: `ANDROID_KEYSTORE_BASE64`,
`ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`. The release fails rather
than ship a debug-signed APK. Installs of an older, debug-signed APK must be
uninstalled once before the first signed release.

### Windows

Unsigned `Setup.exe` triggers SmartScreen ("Windows protected your PC") on
first install; updates after that are silent. To remove the warning, sign
with an Authenticode certificate (or Azure Trusted Signing where available)
by adding `--signParams` / `--azureTrustedSignFile` to the `vpk pack` step.

### macOS

The `.pkg` is unsigned, so Gatekeeper asks on first launch. With an Apple
Developer ID, add `--signAppIdentity`, `--signInstallIdentity` and
`--notaryProfile` to the macOS `vpk pack` step.

### License keys

Keep `auroramic-private.pem` in a password manager/HSM and back it up. Never
put it in CI logs or release assets.

## Stores and package managers

### Winget (Windows)

After a stable release, generate a manifest pointing at
`AuroraMic-win-x64-Setup.exe` with `wingetcreate new <url>` and submit the
pull request to `microsoft/winget-pkgs`.

### Homebrew (macOS)

Template: `packaging/homebrew/auroramic.rb`. Update version and sha256 from
`SHA256SUMS`, then submit a PR to homebrew-cask.

### Flathub / Snap (Linux)

The AppImage covers most users. Flathub requires a Flatpak manifest with
`--socket=pulseaudio` and `--device=all`; Snap needs `audio-record` and
`audio-playback`. Flatpak/Snap update through their store, not Velopack.

### Google Play

Build with `-p:AuroraMicSelfUpdate=false`, upload the signed AAB/APK,
complete the Data Safety form (the app does not send audio or telemetry off
the LAN; the GitHub update check is absent in this build), and provide a
privacy policy and microphone permission rationale. The foreground service
type is `microphone`.

## Support workflow for Pro

1. Buyer receives a key by email.
2. If activation fails, ask for the exact error, OS, app version and the
   diagnostics export (`Ajustes → Exportar diagnóstico`).
3. Never ask for the private key. Never log full license keys.
4. Refund window: 14 days, matching the trial.
