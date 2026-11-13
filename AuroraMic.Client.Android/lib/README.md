# Android native libraries

`libc++_shared.so` is required by SoundFlow's WebRTC APM
(`libwebrtc-apm.so`). Android does not ship this shared C++ runtime, so it is
packaged per ABI:

- `arm64-v8a/libc++_shared.so`
- `x86_64/libc++_shared.so`

The files come from the Android NDK (r29, sysroot `libc++_shared.so`), stripped
with `llvm-strip --strip-unneeded`. They are distributed under the Apache
License 2.0 with the LLVM exception; see `THIRD-PARTY-NOTICES.txt`.

The .NET Android SDK automatically packages any `lib/<abi>/` native library;
no `AndroidNativeLibrary` item is needed. If you update the NDK, replace both
files and keep the ABI names.
