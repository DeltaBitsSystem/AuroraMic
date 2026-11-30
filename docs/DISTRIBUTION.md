# Distribution

This page tells a maintainer how to make a release.

## Make a release

1. Change `CHANGELOG.md`. Move the items from `Unreleased` to the new version.
2. Commit the change and push it to `master`.
3. Make a tag. Use `vX.Y.Z` for a stable release. Use `vX.Y.Z-beta.N` for a
   prerelease.
4. Push the tag.

```bash
git tag v1.0.0
git push origin v1.0.0
```

The workflow `.github/workflows/release.yml` does these steps:

1. It builds each platform.
2. It makes a draft release.
3. It uploads all files.
4. It publishes the release.

The git tag supplies the version. `Directory.Build.props` supplies the version
for a local build. The workflow supplies the version with `-p:Version=`. The
workflow also calculates the Android `versionCode`.

### Android versionCode

The workflow uses this formula:

```
MAJOR * 1000000 + MINOR * 10000 + PATCH * 100 + suffix
```

The suffix is `99` for a stable release. For a prerelease, the suffix is the
first numeric identifier. Example: `beta.3` gives 3. The maximum suffix for a
prerelease is 98.

Example values:

| Version | versionCode |
|---|---|
| `1.0.0-beta.1` | 1000101 |
| `1.0.0-beta.2` | 1000102 |
| `1.0.0` | 1000099 |

These rules follow from the formula:

- MINOR and PATCH must be 99 or less. The workflow stops on a larger value.
- Prerelease numbers must increase. Example: `beta.1`, `beta.2`, `rc.3`. Do not
  release `rc.1` after `beta.2`, because that version is older.

`ReleaseFeed.androidVersionCode` uses the same formula. `ReleaseFeedTests`
checks this function. If you change the formula, change the workflow too.

## Release files

| Platform | File | Update method |
|---|---|---|
| Windows x64 | `AuroraMic-win-x64-Setup.exe`, `AuroraMic-win-x64-Portable.zip` | Velopack, channel `win-x64` |
| Linux x64 | `AuroraMic-linux-x64.AppImage` | Velopack, channel `linux-x64` |
| macOS arm64 | `AuroraMic-osx-arm64-Setup.pkg`, `AuroraMic-osx-arm64-Portable.zip` | Velopack, channel `osx-arm64` |
| macOS x64 | `AuroraMic-osx-x64-Setup.pkg`, `AuroraMic-osx-x64-Portable.zip` | Velopack, channel `osx-x64` |
| Android | `AuroraMic-android.apk` | In-application update (`AppUpdate` and `ApkInstaller`) |
| Updater data | `releases.<channel>.json`, `assets.<channel>.json`, `RELEASES-<channel>`, `*-full.nupkg`, `*-delta.nupkg` | Velopack |
| Checksums | `SHA256SUMS` | Manual check |

The "Assemble assets" step in the publish job shows the exact file names.

## Desktop updates

- `VelopackApp.Build().Run()` is the first line of `main`. It operates the
  installer hooks. It also installs an update that a previous session
  downloaded.
- `Updater` gets the release list at start and every 6 hours. It downloads the
  update in the background. It uses delta packages when possible. It shows
  **Restart and update**. If the user does not select this button, AuroraMic
  installs the update at the next start.
- Each runtime has a separate channel. A Windows installation thus never gets
  a Linux package, and the opposite is also true.
- A user on a prerelease gets prereleases. A user on a stable release gets only
  stable releases.
- To test the complete update cycle without a release, set
  `AURORAMIC_UPDATE_FEED` to a local folder with `vpk pack` output.
- A copy that Velopack did not install shows **Ver releases** and does not
  update itself. Examples: a `dotnet run` copy or an extracted zip from an old
  release.

## Android updates

- At start, the application gets `GET /repos/DeltaBitsSystem/AuroraMic/releases`.
  It selects the newest release that is newer than the application and that
  contains `AuroraMic-android.apk`. `ReleaseFeed.pickUpdate` does this selection.
  The function has no I/O, and the tests cover it.
- **Actualizar** downloads the file to `cache/updates/`. The application writes
  the data to a `.part` file and renames the file after the download. It then
  opens the system installer with a `FileProvider`.
- Android installs the APK only if the APK has the same signature as the
  installed application. The key in the next section makes this operation safe.
- The build option `-p:AuroraMicSelfUpdate=false` removes the update function
  and the `REQUEST_INSTALL_PACKAGES` permission. Use this option for Google
  Play, because Google Play does not permit an application to update itself.

## Signing

### Android

Each release must have the same signature. If you lose the key, an installed
application cannot get an update. The user must then uninstall the application
and install it again.

```bash
packaging/android-signing.sh create   # one time; uses ~/.config/auroramic-signing/
packaging/android-signing.sh upload   # sets the three GitHub secrets with gh
```

Back up the complete folder `~/.config/auroramic-signing/`. Use a password
manager or an encrypted disk.

The workflow uses these secrets:

- `ANDROID_KEYSTORE_BASE64`
- `ANDROID_KEYSTORE_PASSWORD`
- `ANDROID_KEY_ALIAS`

The release stops if a secret is absent. It does not ship an APK with a debug
signature. An installed copy of an older APK with a debug signature needs one
uninstall before the first signed release.

### Windows

An unsigned `Setup.exe` causes the SmartScreen message "Windows protected your
PC" at the first installation. Updates after that are silent. To remove the
message, sign the installer with an Authenticode certificate. You can also use
Azure Trusted Signing. Add `--signParams` or `--azureTrustedSignFile` to the
`vpk pack` step.

### macOS

The `.pkg` file is unsigned. Gatekeeper thus shows a message at the first
start. If you have an Apple Developer ID, add `--signAppIdentity`,
`--signInstallIdentity`, and `--notaryProfile` to the macOS `vpk pack` step.

## Package managers

### Winget (Windows)

After a stable release, make a manifest for
`AuroraMic-win-x64-Setup.exe`. Run `wingetcreate new <url>`. Send the pull
request to `microsoft/winget-pkgs`.

### Homebrew (macOS)

The template is `packaging/homebrew/auroramic.rb`. Put the new version and the
SHA-256 value from `SHA256SUMS` in the template. Send a pull request to
homebrew-cask.

### Flathub and Snap (Linux)

The AppImage operates on most Linux systems. Flathub needs a Flatpak manifest
with `--socket=pulseaudio` and `--device=all`. Snap needs `audio-record` and
`audio-playback`. Flatpak and Snap update through the store, not through
Velopack.

### Google Play

Build the application with `-p:AuroraMicSelfUpdate=false`. Upload the signed APK
or Android App Bundle (AAB). Complete the Data Safety form. The application
sends no audio and no telemetry off the LAN. The Google Play build has no
GitHub update check. Supply a privacy policy and the reason for the microphone
permission. The foreground service type is `microphone`.

## Support

AuroraMic has no paid support. Use GitHub Issues for a bug report or a feature
request. For a security problem, use the private report function on the
Security tab. Do not put secrets, recordings, or personal data in an issue.
