# Distribution checklist

## Artefacts per release

| Platform | Artefact | Built by |
|---|---|---|
| Linux | `AuroraMic-<version>-linux-x64.zip`, optional `.AppImage` | `packaging/build-appimage.sh` |
| Windows | `AuroraMic-<version>-win-x64.zip` | `packaging/build-windows.ps1` |
| macOS arm64 | `AuroraMic-<version>-osx-arm64.dmg` | `packaging/build-macos.sh` |
| macOS Intel | `AuroraMic-<version>-osx-x64.dmg` | `packaging/build-macos.sh` |
| Android | `AuroraMic-<version>-android.apk` | `dotnet build AuroraMic.Client.Android` |
| Checksums | `SHA256SUMS` | GitHub Actions release job |

The release workflow builds all of the above when a `v*` tag is pushed.

## Signing before a paid release

1. **Windows:** buy an Authenticode certificate, sign `AuroraMic.exe` with
   `signtool`, and timestamp it. Unsigned executables trigger SmartScreen.
2. **macOS:** join the Apple Developer Program, sign with a Developer ID
   Application certificate and notarize with `notarytool`. The current script
   only ad-hoc signs.
3. **Android:** create a production keystore, configure `AndroidKeyStore` in the
   fsproj or sign in CI, and keep the keystore out of the repository. Store the
   password in GitHub Secrets.
4. **License keys:** keep `auroramic-private.pem` in a password manager/HSM and
   back it up. Never put it in CI logs or release assets.

## Stores and package managers

### GitHub Releases (primary)

Every tag triggers `.github/workflows/release.yml`. Attach the ZIP/DMG/APK and
`SHA256SUMS`; the Free build is the same binary as Pro with an in-app trial.

### Homebrew (macOS)

Template: `packaging/homebrew/auroramic.rb`. After publishing a DMG:

```bash
shasum -a 256 AuroraMic-3.0.0-osx-arm64.dmg
# update version + sha256 in the cask, then submit a PR to homebrew-cask
```

### Winget (Windows)

After the ZIP is public, generate a manifest with `wingetcreate new <zip-url>`
and submit the pull request to `microsoft/winget-pkgs`. The installer should be
a ZIP with `AuroraMic.exe` or an MSIX.

### Flathub / Snap (Linux)

The AppImage and ZIP cover most users. Flathub requires a Flatpak manifest with
`--socket=pulseaudio` and `--device=all` (microphone) permissions; Snap needs
`audio-record` and `audio-playback` plugs. Start after the AppImage has users.

### Google Play

Upload the signed AAB/APK, complete the Data Safety form (the app does not send
audio or telemetry off the LAN), provide a privacy policy and microphone
permission rationale. The current foreground service type is `microphone`.

## Support workflow for Pro

1. Buyer receives a key by email.
2. If activation fails, ask for the exact error, OS, app version and the
   diagnostics export (`Ajustes → Exportar diagnóstico`).
3. Never ask for the private key. Never log full license keys.
4. Refund window: 14 days, matching the trial.

## Version and changelog

- Bump `Version` in `Directory.Build.props`.
- Update `CHANGELOG.md`, the README badge and the Android display version.
- Tag `vX.Y.Z`; the release workflow validates semver.
