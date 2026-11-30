#!/usr/bin/env bash
set -euo pipefail

VERSION="${1:-1.0.0}"
ARCH="${2:-x86_64}"
case "$ARCH" in
    x86_64|amd64) RID="linux-x64" ;;
    aarch64|arm64) RID="linux-arm64" ;;
    *) RID="linux-$ARCH" ;;
esac
SCRIPT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
PUBLISH_DIR="$SCRIPT_DIR/publish/server-linux-$ARCH"
OUTPUT="$SCRIPT_DIR/publish/AuroraMic-${VERSION}-${ARCH}.AppImage"
ICON="$SCRIPT_DIR/packaging/icons/256x256/auroramic.png"

echo "=== AuroraMic AppImage Builder ==="
echo "Version: $VERSION"
echo "Arch:    $ARCH"
echo

if ! command -v dotnetpackager >/dev/null 2>&1; then
    echo "Error: dotnetpackager is required."
    echo "Install it with: dotnet tool install -g DotnetPackaging.Tool"
    exit 1
fi

echo "[1/3] Publishing self-contained server..."
dotnet publish "$SCRIPT_DIR/AuroraMic.Server.Desktop/AuroraMic.Server.Desktop.fsproj" \
    -c Release \
    -r "$RID" \
    -p:Version="$VERSION" \
    -o "$PUBLISH_DIR"

echo "[2/3] Preparing icon..."
find "$PUBLISH_DIR" -name '*.pdb' -delete 2>/dev/null || true
mkdir -p "$PUBLISH_DIR"
# The server project already copies auroramic.png into a RID publish; keep a
# fallback for custom publish directories.
if [ ! -f "$PUBLISH_DIR/auroramic.png" ]; then
    cp "$ICON" "$PUBLISH_DIR/auroramic.png"
fi

echo "[3/3] Building AppImage..."
dotnetpackager appimage from-directory \
    --directory "$PUBLISH_DIR" \
    --output "$OUTPUT" \
    --application-name "AuroraMic" \
    --executable-name AuroraMic \
    --version "$VERSION" \
    --icon "$PUBLISH_DIR/auroramic.png" \
    --summary "Wireless desktop microphone via UDP" \
    --main-category Audio

chmod +x "$OUTPUT"
echo
echo "=== Done ==="
echo "Output: $OUTPUT"
ls -lh "$OUTPUT"
