# Security policy

## Supported versions

AuroraMic supplies security fixes for the latest stable release. Use the latest
release from [GitHub Releases](https://github.com/DeltaBitsSystem/AuroraMic/releases/latest).

## Report a vulnerability

Do not use a public issue for a security problem.

1. Open the **Security** tab of the repository.
2. Select **Report a vulnerability**.
3. Give these data:
   - The AuroraMic version and the platform.
   - The steps that show the problem.
   - The possible effect.
   - A log or a screenshot, if possible.

Do not include audio recordings, personal data, license data, or secrets. The
maintainer can thus examine the report without private data.

## Response

The maintainer confirms the report in a maximum of 7 days. The maintainer gives
a plan and a target date for the fix. The fix goes into the next release. The
maintainer can credit the reporter in the release notes if the reporter agrees.

## Scope

These areas are in scope:

- The UDP audio protocol and the handshake.
- The desktop updater and the Android updater.
- The Android permissions and the `FileProvider` configuration.
- The virtual microphone commands.
- A path that writes a file outside the selected folder.

A problem in a third-party dependency is also important. Report it to the
dependency owner and send a copy to the AuroraMic maintainer.
