#!/usr/bin/env bash
# The release signing key for Meri Namaz (REL-1, docs/release.md). Run it yourself: the key
# and its password are yours, and nothing here sends or prints them.
#
#   scripts/keystore.sh create   make ~/.merinamaz/release.keystore and keystore.pass (once, ever)
#   scripts/keystore.sh status   show where the key is and its fingerprint
#   scripts/keystore.sh verify <apk>
#                                show which key signed an APK (it should match status)
#
# MERINAMAZ_SIGNING_DIR moves the folder (default ~/.merinamaz), e.g. to an encrypted volume;
# set it for Rider too if you move it.
#
# Every update of the app must be signed with this key. If it is lost, phones can't take
# updates without uninstalling, which deletes their prayer history. Back up the whole folder.

set -euo pipefail

DIR="${MERINAMAZ_SIGNING_DIR:-$HOME/.merinamaz}"
STORE="$DIR/release.keystore"
PASS="$DIR/keystore.pass"
ALIAS="merinamaz"
JAVA_HOME="${JAVA_HOME:-/Library/Java/JavaVirtualMachines/microsoft-17.jdk/Contents/Home}"
KEYTOOL="$JAVA_HOME/bin/keytool"
SDK="${ANDROID_HOME:-${ANDROID_SDK_ROOT:-$HOME/Library/Android/sdk}}"
APKSIGNER="$(ls -d "$SDK"/build-tools/*/apksigner 2>/dev/null | sort -V | tail -1)"

die() { echo "keystore.sh: $*" >&2; exit 1; }
usage() { sed -n '2,15p' "$0" | sed 's/^# \{0,1\}//'; }

cmd_create() {
  [[ -x "$KEYTOOL" ]] || die "keytool not found at $KEYTOOL (set JAVA_HOME)"
  # Never replace a key: a new key can't update phones that have the old one.
  [[ ! -e "$STORE" ]] || die "$STORE already exists. Keep it; a new key can't update the app on phones that have the old one."

  umask 077
  mkdir -p "$DIR"
  chmod 700 "$DIR"

  echo "Choose a password for the release key (at least 6 characters). It is stored in"
  echo "$PASS, readable only by you, so builds can sign without asking."
  local p1 p2
  read -r -s -p "Password: " p1; echo
  read -r -s -p "Again: " p2; echo
  [[ "$p1" == "$p2" ]] || die "the passwords don't match; nothing was created"
  [[ ${#p1} -ge 6 ]] || die "keytool needs at least 6 characters; nothing was created"
  # Twice, one per line: when one file holds both the keystore and the key password, apksigner
  # reads them as consecutive lines (keytool reads only the first). PKCS12 uses one password for both.
  printf '%s\n%s\n' "$p1" "$p1" >"$PASS"
  unset p1 p2

  # RSA 4096, valid for 100 years: the key has to outlive every update. The name in it is generic.
  if ! "$KEYTOOL" -genkeypair -keystore "$STORE" -storetype PKCS12 -alias "$ALIAS" \
      -keyalg RSA -keysize 4096 -validity 36500 -dname "CN=Meri Namaz" \
      -storepass:file "$PASS" -keypass:file "$PASS" >/dev/null; then
    rm -f "$STORE" "$PASS"
    die "keytool failed; nothing was kept"
  fi
  chmod 600 "$STORE" "$PASS"

  echo "Created $STORE (alias $ALIAS) and $PASS."
  cmd_status
  cat <<EOF

Next:
  1. Back up the folder $DIR now (an encrypted USB stick, or the keystore file plus the
     password in your password manager). Without it, updates mean uninstalling.
  2. Build the release APK: scripts/run.sh Release   (or Rider's "run.sh: phone (Release)")
EOF
}

cmd_status() {
  if [[ ! -e "$STORE" ]]; then
    echo "No release key at $STORE. Release builds use the SDK debug key. Create one with: scripts/keystore.sh create"
    return
  fi
  echo "Release key: $STORE (alias $ALIAS)"
  [[ -e "$PASS" ]] && echo "Password file: $PASS" || echo "Password file: missing ($PASS); Release builds will fail to sign"
  if [[ -e "$PASS" ]]; then
    "$KEYTOOL" -list -v -keystore "$STORE" -storepass:file "$PASS" -alias "$ALIAS" 2>/dev/null \
      | grep -E "SHA256:|Valid from" | sed 's/^[[:space:]]*/  /'
  fi
}

cmd_verify() {
  local apk="${1:?usage: keystore.sh verify <file.apk>}"
  [[ -x "$APKSIGNER" ]] || die "apksigner not found under $SDK/build-tools"
  "$APKSIGNER" verify --print-certs "$apk" | grep -E "Signer #1 certificate (DN|SHA-256)"
}

case "${1:-}" in
  create) cmd_create ;;
  status) cmd_status ;;
  verify) shift; cmd_verify "$@" ;;
  *) usage; exit 1 ;;
esac
