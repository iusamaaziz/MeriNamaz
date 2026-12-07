#!/usr/bin/env bash
# Headless Android emulator for Meri Namaz checks, so builds can be tested without the phone.
#
#   scripts/emu.sh setup              install the emulator + API 36 arm64 image, create the AVD (idempotent)
#   scripts/emu.sh start              boot headless (no window) and wait until Android has finished booting
#   scripts/emu.sh stop               shut the emulator down
#   scripts/emu.sh status             say whether it is running, and its serial
#   scripts/emu.sh install [Debug|Release]
#                                     build the app and install it on the emulator (default Debug)
#   scripts/emu.sh launch             start the app's launcher activity
#   scripts/emu.sh screenshot <file>  save a PNG of the emulator screen
#   scripts/emu.sh adb <args...>      run adb against the emulator, e.g. `scripts/emu.sh adb shell pm list packages`
#   scripts/emu.sh serial             print the emulator's adb serial (for `adb -s`)
#
# The AVD copies the Samsung SM-S711B's screen (1080x2340 at 450 dpi), locale (en-GB) and
# time zone (Asia/Karachi). It is plain Android, not One UI: Samsung's launcher, battery
# manager and alarm throttling still need the real phone.

set -euo pipefail

SDK="${ANDROID_HOME:-${ANDROID_SDK_ROOT:-$HOME/Library/Android/sdk}}"
export ANDROID_HOME="$SDK" ANDROID_SDK_ROOT="$SDK"
export JAVA_HOME="${JAVA_HOME:-/Library/Java/JavaVirtualMachines/microsoft-17.jdk/Contents/Home}"

AVD="${MN_AVD:-merinamaz_api36}"
PORT="${MN_EMU_PORT:-5560}"          # fixed port, so the serial is always emulator-5560
SERIAL="emulator-$PORT"
IMAGE="system-images;android-36;google_apis;arm64-v8a"
PKG="com.usamaaziz.merinamaz"

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
CSPROJ="$ROOT/src/MeriNamaz/MeriNamaz/MeriNamaz.csproj"
LOG="${TMPDIR:-/tmp}/merinamaz-emulator.log"

SDKMANAGER="$(ls -d "$SDK"/cmdline-tools/*/bin 2>/dev/null | sort -V | tail -1)/sdkmanager"
AVDMANAGER="$(dirname "$SDKMANAGER")/avdmanager"
EMULATOR="$SDK/emulator/emulator"
ADB="$SDK/platform-tools/adb"

die() { echo "emu.sh: $*" >&2; exit 1; }
a() { "$ADB" -s "$SERIAL" "$@"; }
running() { "$ADB" devices | grep -q "^$SERIAL[[:space:]]"; }

cmd_setup() {
  [[ -x "$SDKMANAGER" ]] || die "sdkmanager not found under $SDK/cmdline-tools"
  if [[ ! -x "$EMULATOR" || ! -d "$SDK/system-images/android-36/google_apis/arm64-v8a" ]]; then
    yes | "$SDKMANAGER" --install emulator "$IMAGE" >/dev/null
  fi
  if ! "$EMULATOR" -list-avds | grep -qx "$AVD"; then
    echo no | "$AVDMANAGER" create avd -n "$AVD" -k "$IMAGE" -d pixel_7 --force >/dev/null
  fi
  # Match the Samsung SM-S711B's screen, and give the image room for app installs.
  local cfg="$HOME/.android/avd/$AVD.avd/config.ini"
  set_cfg() { if grep -q "^$1=" "$cfg"; then sed -i '' "s|^$1=.*|$1=$2|" "$cfg"; else echo "$1=$2" >>"$cfg"; fi; }
  set_cfg hw.lcd.width 1080
  set_cfg hw.lcd.height 2340
  set_cfg hw.lcd.density 450
  set_cfg hw.keyboard yes
  set_cfg hw.ramSize 2048
  set_cfg disk.dataPartition.size 6G
  set_cfg showDeviceFrame no
  echo "AVD $AVD ready ($cfg)"
}

cmd_start() {
  if running; then echo "already running: $SERIAL"; return; fi
  [[ -x "$EMULATOR" ]] && "$EMULATOR" -list-avds | grep -qx "$AVD" || cmd_setup
  nohup "$EMULATOR" -avd "$AVD" -port "$PORT" \
    -no-window -no-audio -no-boot-anim -no-snapshot-save \
    -gpu swiftshader_indirect -timezone Asia/Karachi -change-locale en-GB \
    >"$LOG" 2>&1 &
  echo "booting $AVD as $SERIAL (log: $LOG)..."
  "$ADB" -s "$SERIAL" wait-for-device
  local i
  for i in $(seq 1 180); do
    [[ "$(a shell getprop sys.boot_completed 2>/dev/null | tr -d '\r')" == "1" ]] && break
    sleep 1
  done
  [[ "$(a shell getprop sys.boot_completed | tr -d '\r')" == "1" ]] || die "boot did not finish in 3 minutes; see $LOG"
  # boot_completed comes before the package manager is ready; an install that early fails.
  for i in $(seq 1 60); do a shell pm path android >/dev/null 2>&1 && break; sleep 1; done
  sleep 5
  # No screen timeout or lock screen, so screenshots always show the app.
  a shell "settings put system screen_off_timeout 2147483647; svc power stayon true; locksettings set-disabled true; input keyevent KEYCODE_WAKEUP; wm dismiss-keyguard" >/dev/null 2>&1 || true
  echo "ready: $SERIAL"
}

cmd_stop() {
  if running; then a emu kill >/dev/null; echo "stopped $SERIAL"; else echo "not running"; fi
}

cmd_status() { if running; then echo "running: $SERIAL"; else echo "not running"; fi; }

cmd_install() {
  local config="${1:-Debug}"
  running || die "emulator not running; run: scripts/emu.sh start"
  # -t:Install handles .NET's fast deployment in Debug (assemblies are pushed separately, not inside the APK).
  dotnet build "$CSPROJ" -f net10.0-android -c "$config" -t:Install -p:AdbTarget="-s $SERIAL" -nologo -v:q
  if a shell pm list packages "$PKG" | grep "package:$PKG\$" >/dev/null; then echo "installed $PKG ($config) on $SERIAL"; else die "$PKG is not installed"; fi
}

cmd_launch() {
  running || die "emulator not running; run: scripts/emu.sh start"
  local activity
  activity="$(a shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER "$PKG" | tr -d '\r' | tail -1)"
  [[ "$activity" == "$PKG/"* ]] || die "no launcher activity for $PKG; is it installed?"
  a shell am start -W -n "$activity" >/dev/null
  echo "launched $activity"
}

cmd_screenshot() {
  local out="${1:?usage: emu.sh screenshot <file.png>}"
  running || die "emulator not running; run: scripts/emu.sh start"
  mkdir -p "$(dirname "$out")"
  a exec-out screencap -p >"$out"
  echo "$out"
}

case "${1:-}" in
  setup) cmd_setup ;;
  start) cmd_start ;;
  stop) cmd_stop ;;
  status) cmd_status ;;
  install) shift; cmd_install "$@" ;;
  launch) cmd_launch ;;
  screenshot) shift; cmd_screenshot "$@" ;;
  adb) shift; a "$@" ;;
  serial) echo "$SERIAL" ;;
  *) sed -n '2,15p' "$0" | sed 's/^# \{0,1\}//'; exit 1 ;;
esac
