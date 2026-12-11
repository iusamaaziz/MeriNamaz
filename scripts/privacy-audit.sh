#!/usr/bin/env bash
# Privacy audit of a release APK (TASKS.md REL-2). Checks the built APK, not the source.
#
#   scripts/privacy-audit.sh [path/to/app.apk]
#
# Without an argument it builds Release first and audits the signed APK it produces.
# Exit code 0 means every check passed; each check prints PASS or FAIL.

set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/lib/android.sh"

REPO="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
AAPT2="$(ls -d "$SDK"/build-tools/*/ | sort -V | tail -1)aapt2"
APK="${1:-}"

if [[ -z "$APK" ]]; then
  OUT="$(mktemp -d)"
  dotnet build "$REPO/src/MeriNamaz/MeriNamaz/MeriNamaz.csproj" -f net10.0-android -c Release -o "$OUT" >/dev/null
  APK="$(ls "$OUT"/*-Signed.apk | head -1)"
fi
[[ -f "$APK" ]] || { echo "no APK at $APK" >&2; exit 2; }
echo "auditing $APK"

# The only permissions the APK may ask for (M10, NTF-6): exact alarms (widget tick and notifications),
# rebooking after a restart, posting the app's own local notifications, and the Fajr wake alarm's
# full-screen page (M11, Usama's yes 12 Dec). Anything else fails.
ALLOWED_PERMISSIONS="android.permission.POST_NOTIFICATIONS
android.permission.RECEIVE_BOOT_COMPLETED
android.permission.SCHEDULE_EXACT_ALARM
android.permission.USE_EXACT_ALARM
android.permission.USE_FULL_SCREEN_INTENT"

failed=0
check() { # check <description> <command...>: passes when the command succeeds
  local what="$1"; shift
  if "$@" >/dev/null 2>&1; then echo "PASS  $what"; else echo "FAIL  $what"; failed=1; fi
}
manifest="$("$AAPT2" dump xmltree --file AndroidManifest.xml "$APK")"
permissions="$("$AAPT2" dump permissions "$APK")"
dex="$(unzip -p "$APK" 'classes*.dex' | strings)"

requested="$(sed -nE "s/^uses-permission: name='([^']+)'.*/\1/p" <<<"$permissions" | sort -u)"
check "permissions are exactly the allow list" bash -c '[[ "$1" == "$2" ]]' _ "$requested" "$ALLOWED_PERMISSIONS"
check "no INTERNET permission"              bash -c '! grep -q "android.permission.INTERNET" <<<"$1"' _ "$permissions"
check "no network-state or account permission" bash -c '! grep -qE "ACCESS_NETWORK_STATE|ACCESS_WIFI_STATE|GET_ACCOUNTS" <<<"$1"' _ "$permissions"
check "allowBackup is false"                bash -c 'grep -q "android:allowBackup.*=false" <<<"$1"' _ "$manifest"
check "not debuggable"                      bash -c '! grep -q "android:debuggable" <<<"$1"' _ "$manifest"
check "no DebugReceiver or debug galleries" bash -c '! grep -qE "DebugReceiver|GalleryActivity|Spike" <<<"$1"' _ "$manifest"
check "no analytics or crash reporting"     bash -c '! grep -qiE "firebase|crashlytics|analytics|appcenter|sentry|com/google/android/gms" <<<"$1"' _ "$dex"
check "no push messaging (Firebase Messaging or C2DM)" bash -c '! grep -qiE "firebase/messaging|FirebaseMessaging|c2dm" <<<"$1$2"' _ "$dex" "$manifest"
check "no HTTP client in the .NET code"     bash -c '! unzip -l "$1" | grep -qiE "System\.Net\.Http|okhttp"' _ "$APK"

echo
"$AAPT2" dump permissions "$APK"
if ! [[ "$requested" == "$ALLOWED_PERMISSIONS" ]]; then
  echo; echo "requested vs allowed:"; diff <(echo "$ALLOWED_PERMISSIONS") <(echo "$requested") || true
fi
exit $failed
