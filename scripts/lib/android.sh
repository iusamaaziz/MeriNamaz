# Shared by scripts/run.sh and scripts/emu.sh: SDK paths, and build+install and launch
# against one adb serial. Source it; don't run it.

SDK="${ANDROID_HOME:-${ANDROID_SDK_ROOT:-$HOME/Library/Android/sdk}}"
export ANDROID_HOME="$SDK" ANDROID_SDK_ROOT="$SDK"
export JAVA_HOME="${JAVA_HOME:-/Library/Java/JavaVirtualMachines/microsoft-17.jdk/Contents/Home}"

PKG="com.usamaaziz.merinamaz"
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
CSPROJ="$ROOT/src/MeriNamaz/MeriNamaz/MeriNamaz.csproj"

ADB="$SDK/platform-tools/adb"
[[ -x "$ADB" ]] || ADB="$(command -v adb || true)"
[[ -n "$ADB" ]] || { echo "adb not found under $SDK/platform-tools or on PATH" >&2; exit 1; }

# Build the app and install it on one device: android_install <serial> [Debug|Release]
# -t:Install is the .NET Android target that builds, signs and installs. The csproj embeds the
# assemblies in the APK in Debug too (EmbedAssembliesIntoApk), so wiping the app's data
# (Clear storage, `pm clear`) can't leave it unable to start. MN_FAST_DEPLOY=1 switches back to
# fast deployment (assemblies pushed into the app's data folder): quicker installs, but after
# any data wipe the app aborts at launch until the next install.
android_install() {
  local serial="$1" config="${2:-Debug}" extra=()
  [[ "${MN_FAST_DEPLOY:-0}" == 1 ]] && extra+=(-p:EmbedAssembliesIntoApk=false)
  dotnet build "$CSPROJ" -f net10.0-android -c "$config" -t:Install -p:AdbTarget="-s $serial" ${extra[@]+"${extra[@]}"} -nologo -v:q || return 1
  if ! "$ADB" -s "$serial" shell pm list packages --user current "$PKG" | tr -d '\r' | grep -qx "package:$PKG"; then
    echo "$PKG is not installed on $serial" >&2; return 1
  fi
  echo "installed $PKG ($config) on $serial"
}

# Start the launcher activity from scratch: android_launch <serial>
# force-stop first, because an install can leave the old process running.
android_launch() {
  local serial="$1" activity
  activity="$("$ADB" -s "$serial" shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER "$PKG" | tr -d '\r' | tail -1)"
  if [[ "$activity" != "$PKG/"* ]]; then echo "no launcher activity for $PKG on $serial; is it installed?" >&2; return 1; fi
  "$ADB" -s "$serial" shell am force-stop "$PKG"
  "$ADB" -s "$serial" shell am start -W -n "$activity" >/dev/null || return 1
  echo "launched $activity"
}
