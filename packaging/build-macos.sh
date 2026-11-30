#!/usr/bin/env bash
set -euo pipefail

VERSION="${1:-1.0.0}"
RID="${2:-osx-arm64}"
SCRIPT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
PUBLISH_DIR="$SCRIPT_DIR/publish/macos-$RID"
APP_DIR="$SCRIPT_DIR/publish/AuroraMic.app"
OUTPUT="$SCRIPT_DIR/publish/AuroraMic-${VERSION}-${RID}.dmg"

if [[ "$(uname -s)" != "Darwin" ]]; then
    echo "Error: macOS packaging must run on macOS (hdiutil/codesign)."
    exit 1
fi

echo "=== AuroraMic macOS Builder ==="
echo "Version: $VERSION"
echo "RID:     $RID"

dotnet publish "$SCRIPT_DIR/AuroraMic.Server.Desktop/AuroraMic.Server.Desktop.fsproj" \
    -c Release \
    -r "$RID" \
    -p:Version="$VERSION" \
    -o "$PUBLISH_DIR"

find "$PUBLISH_DIR" -name '*.pdb' -delete 2>/dev/null || true
rm -rf "$APP_DIR"
mkdir -p "$APP_DIR/Contents/MacOS" "$APP_DIR/Contents/Resources"
cp -R "$PUBLISH_DIR/." "$APP_DIR/Contents/MacOS/"
cp "$SCRIPT_DIR/packaging/icons/512x512/auroramic.png" "$APP_DIR/Contents/Resources/auroramic.png"
ICON_NAME="auroramic.png"
if command -v sips >/dev/null 2>&1 && command -v iconutil >/dev/null 2>&1; then
    ICONSET="$SCRIPT_DIR/publish/auroramic.iconset"
    rm -rf "$ICONSET"; mkdir -p "$ICONSET"
    for size in 16 32 64 128 256 512; do
        sips -z $size $size "$SCRIPT_DIR/packaging/icons/512x512/auroramic.png"             --out "$ICONSET/icon_${size}x${size}.png" >/dev/null
        sips -z $((size*2)) $((size*2)) "$SCRIPT_DIR/packaging/icons/512x512/auroramic.png"             --out "$ICONSET/icon_${size}x${size}@2x.png" >/dev/null
    done
    iconutil -c icns "$ICONSET" -o "$APP_DIR/Contents/Resources/auroramic.icns" 2>/dev/null && ICON_NAME="auroramic.icns"
fi

cat > "$APP_DIR/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleName</key><string>AuroraMic</string>
  <key>CFBundleDisplayName</key><string>AuroraMic</string>
  <key>CFBundleIdentifier</key><string>com.auroramic.server</string>
  <key>CFBundleVersion</key><string>${VERSION}</string>
  <key>CFBundleShortVersionString</key><string>${VERSION}</string>
  <key>CFBundleExecutable</key><string>AuroraMic</string>
  <key>CFBundleIconFile</key><string>${ICON_NAME}</string>
  <key>LSMinimumSystemVersion</key><string>12.0</string>
  <key>NSHighResolutionCapable</key><true/>
  <key>LSApplicationCategoryType</key><string>public.app-category.utilities</string>
</dict>
</plist>
PLIST

chmod +x "$APP_DIR/Contents/MacOS/AuroraMic"
codesign --force --deep --sign - "$APP_DIR" 2>/dev/null || echo "Ad-hoc codesign skipped."

rm -f "$OUTPUT"
hdiutil create -volname "AuroraMic $VERSION" -srcfolder "$APP_DIR" -ov -format UDZO "$OUTPUT"

echo "Output: $OUTPUT"
ls -lh "$OUTPUT"
