#!/usr/bin/env bash
# Creates the Android release keystore and stores it as GitHub secrets.
#
#   packaging/android-signing.sh create   # once, ever
#   packaging/android-signing.sh upload   # push the secrets to GitHub (needs `gh auth login`)
#
# Every APK must be signed with this same key forever: if it is lost,
# installed copies can no longer be updated and users must uninstall and
# reinstall. BACK UP THE WHOLE DIRECTORY (password manager, encrypted drive).
#
# The password is random and never printed. It lives next to the keystore
# with 600 permissions.
set -euo pipefail

DIR="${AURORAMIC_SIGNING_DIR:-$HOME/.config/auroramic-signing}"
KEYSTORE="$DIR/auroramic-release.keystore"
PASSWORD_FILE="$DIR/keystore-password"
ALIAS="auroramic"
REPO="${AURORAMIC_REPO:-DeltaBitsSystem/AuroraMic}"

create() {
    if [ -e "$KEYSTORE" ]; then
        echo "A keystore already exists at $KEYSTORE; refusing to overwrite it."
        exit 1
    fi
    umask 077
    mkdir -p "$DIR"
    openssl rand -base64 32 | tr -d '\n/+=' | head -c 32 > "$PASSWORD_FILE"

    # PKCS12 uses one password for the store and the key.
    keytool -genkeypair -v \
        -keystore "$KEYSTORE" -storetype PKCS12 \
        -alias "$ALIAS" -keyalg RSA -keysize 4096 -validity 10000 \
        -storepass:file "$PASSWORD_FILE" \
        -dname "CN=AuroraMic, O=DeltaBits" >/dev/null 2>&1

    echo "Created $KEYSTORE (alias: $ALIAS)."
    keytool -list -keystore "$KEYSTORE" -storepass:file "$PASSWORD_FILE" | grep -i fingerprint || true
    echo
    echo "Back up $DIR now. Then run: $0 upload"
}

upload() {
    [ -f "$KEYSTORE" ] || { echo "No keystore at $KEYSTORE. Run: $0 create"; exit 1; }
    base64 -w0 "$KEYSTORE" | gh secret set ANDROID_KEYSTORE_BASE64 --repo "$REPO"
    gh secret set ANDROID_KEYSTORE_PASSWORD --repo "$REPO" < "$PASSWORD_FILE"
    printf '%s' "$ALIAS" | gh secret set ANDROID_KEY_ALIAS --repo "$REPO"
    echo "Secrets ANDROID_KEYSTORE_BASE64, ANDROID_KEYSTORE_PASSWORD and ANDROID_KEY_ALIAS set on $REPO."
}

case "${1:-}" in
    create) create ;;
    upload) upload ;;
    *) echo "usage: $0 create|upload"; exit 2 ;;
esac
