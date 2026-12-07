#!/usr/bin/env bash
# Build, install and launch Meri Namaz on a connected device, then follow its log.
#
#   scripts/run.sh [Debug|Release] [--no-log]
#
#   Debug|Release  build configuration (default Debug)
#   --no-log       stop after launching instead of following logcat
#
# Device: the serial in $S, e.g. `S=emulator-5560 scripts/run.sh`. Without $S it uses the
# first connected phone, or the emulator when no phone is connected. `adb devices` lists serials.
#
# The log is `adb logcat` filtered to the app's Linux user id, so it keeps following the app
# across a crash or restart, and includes .NET output (Console.WriteLine, Android.Util.Log and
# unhandled exceptions). Ctrl+C stops following; the app keeps running.

set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/lib/android.sh"

die() { echo "run.sh: $*" >&2; exit 1; }
usage() { sed -n '2,14p' "$0" | sed 's/^# \{0,1\}//'; }

CONFIG=Debug
FOLLOW=1
for arg in "$@"; do
  case "$arg" in
    Debug|debug) CONFIG=Debug ;;
    Release|release) CONFIG=Release ;;
    --no-log) FOLLOW=0 ;;
    -h|--help) usage; exit 0 ;;
    *) usage >&2; die "unknown argument: $arg" ;;
  esac
done

# Serials of devices that are online ("device" state, not "offline" or "unauthorized").
online="$("$ADB" devices | awk 'NR > 1 && $2 == "device" { print $1 }')"

if [[ -n "${S:-}" ]]; then
  if ! grep -qxF "$S" <<<"$online"; then
    [[ "$S" == emulator-* ]] && echo "start the emulator with: scripts/emu.sh start" >&2
    die "device '$S' is not connected and online. Connected: ${online:-none}"
  fi
  SERIAL="$S"
else
  # A phone on wireless debugging can be listed twice (IP:port and an mDNS name); either works.
  SERIAL="$(grep -v '^emulator-' <<<"$online" | head -1 || true)"
  [[ -n "$SERIAL" ]] || SERIAL="$(head -1 <<<"$online")"
  [[ -n "$SERIAL" ]] || die "no device connected. Pair the phone (Rider's Device Manager, or adb pair/connect) or run: scripts/emu.sh start"
  if [[ "$(wc -l <<<"$online" | tr -d ' ')" -gt 1 ]]; then
    echo "several devices are connected; using $SERIAL (set S=<serial> to choose):"
    sed 's/^/  /' <<<"$online"
  fi
fi

model="$("$ADB" -s "$SERIAL" shell getprop ro.product.model | tr -d '\r')"
echo "device: $SERIAL ($model), $CONFIG"

android_install "$SERIAL" "$CONFIG" || die "build or install failed"

# Note the device's clock before launching, so the log starts at this launch.
since="$("$ADB" -s "$SERIAL" shell "date '+%m-%d %H:%M:%S.000'" | tr -d '\r')"
android_launch "$SERIAL" || die "launch failed"

if [[ "$FOLLOW" == 0 ]]; then exit 0; fi

uid="$("$ADB" -s "$SERIAL" shell pm list packages --user current -U "$PKG" | tr -d '\r' | sed -n "s/^package:$PKG uid://p" | head -1)"
[[ -n "$uid" ]] || die "could not find the app's uid"
echo "following the log of $PKG (uid $uid); Ctrl+C to stop"
trap 'exit 0' INT
format=time; [[ -t 1 ]] && format=time,color
"$ADB" -s "$SERIAL" logcat -b main,system,crash -v "$format" -T "$since" --uid="$uid"
