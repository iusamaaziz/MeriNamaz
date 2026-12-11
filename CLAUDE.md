# میری نماز (Meri Namaz)

An Android app where each family member tracks their own five daily fard prayers, with a home-screen widget that shows the current prayer window, a minute countdown and the day's progress as five checkpoints. It's for one person per phone, for a city in Punjab (Pakistan) picked from a fixed list (Okara by default; M12), and is installed as an APK directly (not through the Play Store). Data never leaves the phone.

## Where things are

- `docs/میری نماز (Meri Namaz) — Product Requirements (v1).md`: the PRD. It is the source of truth for prayer-time rules, statuses, recording rules and widget behaviour.
- `docs/میری نماز — Design Spec (v1).md`: colours, type, shapes and per-screen layout.
- `designs/میری نماز — Screens & Widget-project/*.dc.html`: HTML artboards (Onboarding, Main = Today, PastDay, ExcusedDay, Widget, WidgetCompact, WidgetSmall, Notifications). To view them, run `python3 -m http.server` in that folder.
- `src/MeriNamaz/`: Rider solution (`MeriNamaz.sln`). It is currently the bare `dotnet new android` template.

## Decisions (these override the PRD where they differ)

- **Stack:** .NET for Android (`net10.0-android`, C#). Not MAUI, and not Kotlin, Compose or Glance. Everything is built and debugged in JetBrains Rider; don't suggest Android Studio.
- **UI:** native Android views (XML layouts plus C#), with RTL throughout (`supportsRtl`, `layoutDirection="rtl"`). Every activity derives from `AppActivity` (RTL window, edge to edge with insets) and uses `Theme.MeriNamaz` (light only in v1). Use `@color/...` and `@dimen/...` from `Resources/values/`, never a hex or size literal in a layout.
- **Widgets:** `AppWidgetProvider` with `RemoteViews`. A widget layout can't use `@font` (the launcher ignores it and shows the system Naskh), so the app draws every piece of widget text in Nastaliq to a bitmap and shows it in an `ImageView`; shapes, circles and the track stay as XML drawables. Text sizes are in sp and shrink to fit the size the launcher gives. Details and slot sizes: `docs/spikes/nastaliq-widget.md` (SPK-1). Ship **all six** layouts as separate widgets: main 4×2, compact A (segmented bar, 4×2), B (name pills, 4×2), C (mini dots, 4×1), D (square ring, 2×2) and the 1×1 time-left ring (WID-10, option E3 of `WidgetSmall.dc.html`, added 7 Dec; no 2×1 for now). D's ring arcs are drawn to a bitmap.
- **minSdk 26** (Android 8.0): font resources loaded from code (`Resources.GetFont`, which the widget text bitmaps need) and pinning a widget from the app.
- **Makrooh:** one makrooh widget state ("مکروہ وقت" plus the minutes until it ends) is reused for sunrise, zawal and the last 15 minutes of Asr. During the end-of-Asr period, Asr keeps its normal state and adds the amber badge.
- **Islamic midnight to Fajr:** the widget and Today keep showing **Isha** and the previous prayer day's date. If Isha is unrecorded it shows red and can still be recorded (the app asks "وقت پر پڑھی یا قضا؟"). Everything resets at Fajr.
- **Countdown refresh:** a non-wakeup `AlarmManager` alarm every minute, plus alarms at each window boundary. Because the APK is sideloaded, use `USE_EXACT_ALARM`, which is granted at install with no prompt. When the screen is off, updates wait and catch up when it turns on.
- **Privacy:** `android:allowBackup="false"`, no `INTERNET` permission, no analytics.

- **Prayer-time code (CORE-1, 7 Dec 2026):** port the needed parts of **adhan-js** (batoulapps, MIT, v4.4.6, actively maintained) into `MeriNamaz.Core` instead of taking a NuGet package. The only C# port is the `Adhan` 0.9.0 package: a one-release fork (Feb 2025, 0 stars) of davidpet86/adhan-csharp, which hasn't changed since 2019; it returns UTC `DateTime`s and would tie the app's core to code nobody maintains. We need only a small part of Adhan (solar coordinates, equation of time, hour angles, Standard Asr shadow, Fajr/Isha at 18°, rounding to the minute, and the "middle of the night" for Islamic midnight), about 300 lines, which keeps Core dependency-free and safe under `TrimMode=full`. Follow adhan-js's behaviour where it matters: Karachi is 18°/18° **with Zuhr = solar noon + 1 minute** (`methodAdjustments.dhuhr = 1`, the safety offset in open decision 5, to be confirmed against CORE-3's timetable), times round to the nearest minute, and Islamic midnight is sunset + (next Fajr − sunset) / 2. Credit Adhan's MIT licence in `docs/licenses/` with the port.

- **Notifications (M10, planned 7 Dec 2026; moves notifications into scope after v1):** **local only**. The app books its own `AlarmManager` alarms and posts with `NotificationManager`: no server, no Firebase Cloud Messaging, no `INTERNET`, and nothing leaves the phone. Two features: **"ending soon"**, 20 minutes before a prayer's window ends if it isn't recorded (window ends from the engine's `DayWindows`; Isha ends at Islamic midnight), with a "نماز ادا کی" action that records it; and **gentle reminders**, at most one a day, picked by a small unit-tested rules engine in Core from the person's own SQLite history, with quiet hours and cooldowns. Nothing is posted on an excused day (women only) or before onboarding. Asr's reminder comes 20 minutes before its makrooh tail (sunset − 35 min). Needs `POST_NOTIFICATIONS`, asked on Android 13+ only in an onboarding step (nobody uses v1, so no upgrade prompt), and two channels; `scripts/privacy-audit.sh` then allows exactly the alarm, boot and notification permissions (and, from M11, `USE_FULL_SCREEN_INTENT` for the wake alarm). Reminders use a wakeup exact alarm (`SetExactAndAllowWhileIdle`), unlike the widget's non-wakeup tick. Notification text is in the system's Urdu font, not Nastaliq. Tasks NTF-1…12 in `docs/TASKS.md`; decisions 8–16 there (all made 7 Dec); draft copy in `docs/notifications-copy.md`.

- **Sleep and Fajr (M11, planned 11 Dec 2026, Usama; decisions 17–20 in `docs/TASKS.md`):** a **bedtime notification**, on by default, on its own `bedtime` channel ("سونے کا وقت"). Sleep target 7 h by default (adjustable 6–9 h), wake offset Fajr start + 15 min by default (0–45). Bedtime = max(Isha start + 30 min, next Fajr + wake offset − sleep target − 15 min); when the second term is earlier it is a **short night**: fire at Isha + 30 and say the hours possible. Bedtime **ignores quiet hours**; on nights it is on, R2's Fajr nudge is skipped; a gentle reminder due within 30 min before bedtime is folded into the bedtime text as one line and logged as that day's reminder; bedtime doesn't count toward the one-a-day cap. An optional **Fajr wake alarm** at Fajr + the wake offset (`AlarmManager.SetAlarmClock`), **off by default, with a 5-minute snooze, and silent on excused days** (Usama, 11 Dec); on a locked phone it opens full screen (`USE_FULL_SCREEN_INTENT`, Usama's yes 12 Dec; used only by the wake alarm). Tasks SLP-1…7.
- **Location (M12, planned 11 Dec 2026, Usama; decisions 21–23 in `docs/TASKS.md`):** the person picks a city from a **fixed list of Punjab places** (80–120, from GeoNames, CC BY 4.0) shipped in the app. **No GPS** (no `ACCESS_COARSE_LOCATION`) and no `INTERNET`; the rest of Pakistan and other countries are out of scope for now. Existing users **stay on Okara** through the schema v3 migration. A change applies from the current prayer day; past days use their own location from the history; recorded statuses are never recomputed. The city shows in onboarding, Settings and the Today header, not on widgets. Built in LOC-1…7 (11–12 Dec): places in `Core/Places/punjab-places.csv` (`scripts/places/build_places.py`; place ids are stored in SQLite, so never rename one), search and Urdu order in `PlaceSearch`, history in `ILocationStore` (schema v3), `IDayService.GetLocation/SetLocation`, and `MainApplication.Calculator` for anything planned outside the day service.

### v1 scope
Onboarding (name and gender, which can't be changed later), Today (one-tap record, automatic colours, undo, late-prayer question), Past days (view only), all five widgets, and the prayer-time engine for Okara (Karachi method 18°/18°, Standard Asr, Isha ending at Islamic midnight).

### Phase 2
- Settings screen (edit name). The header settings button opens Settings since M10 (NTF-11), which has only the notification switches until then.
- The flow for marking a day as excused (عذر). In v1, still ask for gender and keep excused days in the data model and rendering, so phase 2 only adds UI.

- The notification part of the Settings screen (two switches) comes forward into M10 (NTF-11, decided 7 Dec); editing the name stays here.

### After v1: notifications (M10)
Local "ending soon" notifications and gentle reminders, as in Decisions above.

### Out of scope
GPS, and cities outside Punjab, azan or notifications at each prayer's start (other than M10's gentle reminders), push from any server, Jumu'ah, sunnah or witr, stats or streak screens (M10 may mention a streak in a reminder only, open decision 12), Hijri dates, backup, family sync.

### Open questions
- During Islamic midnight to Fajr, which countdown should show: "فجر شروع ہونے میں …" or none? The recommendation is the Fajr countdown, but the user hasn't confirmed it.
- M10 notifications: decisions 8–16 in `docs/TASKS.md` were all made 7 Dec. Usama still checks every Quran/hadith line in `docs/notifications-copy.md` before it ships.

## Planned solution structure

- `MeriNamaz.Core` (`net10.0` class library, no Android references): prayer-time calculation, prayer-day logic (Fajr to Fajr), status and recording rules, and widget "moment" state (in window, makrooh, gap, after midnight). This is pure and deterministic; it takes the clock as input.
- `MeriNamaz.Core.Tests` (xUnit): checks the engine against published timetables (Okara, and since LOC-2 Lahore, Rawalpindi, Multan, Bahawalpur and Dera Ghazi Khan) and the edge cases (window boundaries, midnight to Fajr, makrooh periods, late recording until the next Fajr).
- `MeriNamaz` (Android app): activities, widgets, alarms and the SQLite store (sqlite-net-pcl).

For prayer times we port the needed parts of the open-source Adhan library into `MeriNamaz.Core` (decided in CORE-1, below); there is no NuGet dependency.

## Build order

1. **Project cleanup:**
   - ApplicationId is `com.usamaaziz.Darzi` (copied from another project). Change it to `com.usamaaziz.merinamaz`.
   - Set `SupportedOSPlatformVersion` to 26.
   - Set `allowBackup="false"` and remove `INTERNET`.
   - Set `app_name` to میری نماز.
2. **Spike:** Nastaliq in a `RemoteViews` widget on the real phone, including the 84 px-tall 4×1 layout (C). Check that text isn't clipped.
3. **Frontend first, on fake data:** a view-model contract (`IDayService`) in Core and a fake implementation with named scenarios, switchable over adb in Debug builds. Then the Today screen and recording flow, the main widget then compact widgets A–D, and Onboarding and Past days, all against the fake.
4. **Backend:** the Core engine and its tests, then the data model and storage, with the real `DayService` implementing the same contract.
5. **Wire:** swap the fake for the real service in the composition root, add boundary alarms, and re-run every scenario on the real engine.

The task-level plan, with ids, dependencies and checks, is `docs/TASKS.md`.

## Environment

- macOS on Apple Silicon. Rider 2026.2 with JetBrains' Android plugin.
- JDK: `/Library/Java/JavaVirtualMachines/microsoft-17.jdk/Contents/Home` (Microsoft OpenJDK 17).
- Android SDK: `~/Library/Android/sdk` (platform 36, build-tools 36.0.0). `adb` is on the PATH.
- **Emulator (default for on-device checks):** `scripts/emu.sh` runs a headless Android 16 (API 36, arm64, Google APIs) emulator, AVD `merinamaz_api36`, with the Samsung's screen (1080×2340 at 450 dpi), locale en-GB and time zone Asia/Karachi. Its adb serial is always `emulator-5560`. Commands: `setup` (once), `start` (boots with no window, about 30 s, and waits until installs work), `install [Debug|Release]`, `launch`, `screenshot <file.png>`, `adb <args>`, `stop`. Claude can use it without the phone.
- **Second emulator for parallel work:** when `emulator-5560` is busy with another task, boot a separate AVD (the same AVD can't run twice): `MN_AVD=merinamaz_ui MN_EMU_PORT=5562 scripts/emu.sh setup`, then `... start`; its serial is `emulator-5562`.
- **Samsung (only what the emulator can't prove):** the user's Samsung SM-S711B (Android 16, arm64, One UI), connected over wireless debugging. Use it for One UI's launcher and widget host, Samsung's battery and alarm behaviour (SPK-2, WID-1), and the final release check (REL-3). It can appear twice in `adb devices`, so use `adb -s <serial>`.
- **Debug scenario switch (UI-3, WIRE-1):** the app runs on the real `DayService` (engine + SQLite). In Debug builds, `adb -s emulator-5560 shell am broadcast -n com.usamaaziz.merinamaz/.DebugReceiver --es scenario <name>` puts a `FakeDayService` scenario in front of it and `--es scenario real` puts the real engine back; on the fake, `--es advance 10m` (or `2h`, `1h30m`, `-5m`) moves its clock, which keeps ticking, and `--es excused today|off|yyyy-MM-dd` marks an excused day (shown for a woman's profile only). `--es store show` prints what SQLite holds. For the real engine (WIRE-3): `--es now 2026-12-08T00:30:00+05:00` moves its clock (it keeps ticking), `--ez reset true` restores the phone's clock, `--es seed week|week-female|none` writes a week of history into SQLite or wipes it (`fajr-misses|missed-today|streak-7|idle` write a history that makes one gentle reminder rule fire today, NTF-10), and `--es excused` then acts on SQLite; `--es city rawalpindi` (a place id from `Core/Places/punjab-places.csv`) changes the city from the current prayer day, as Settings does (LOC-6). The adb output prints a one-line summary of the resulting day. Notifications (NTF-8) follow the real engine's clock: `--es notify plan` (today's "ending soon" times and the next gentle reminder), `--es notify log` (sent log), `--es notify sync`, and `--es notify post:ending:asr`, `post:gentle:r1|r1x|r2|r2f|r3|r4` or `post:bedtime:recorded|unrecorded|short|short-unrecorded|folded` (post a sample now, for copy review); `--es sleep target=390,offset=45,bedtime=on,alarm=off` (any subset, or `show`) sets the M11 sleep settings and replans; `--es notify wake` shows the booked wake alarm and `--es notify ring` rings it now; grant the permission first on a fresh install with `pm grant com.usamaaziz.merinamaz android.permission.POST_NOTIFICATIONS`. Logcat tag `MeriNamaz.Notify`. Scenarios are listed in `FakeDayService.ScenarioNames`. Widgets: `adb shell am start -n com.usamaaziz.merinamaz/.WidgetDebugActivity --es pin MainWidget` (or `SegmentWidget`, `PillsWidget`, `DotsWidget`, `RingWidget`, `TimeLeftWidget`) asks the launcher to add one, and `--es previews 1` redraws the picker preview images (see WID-9).
- CLI build: `dotnet build src/MeriNamaz/MeriNamaz/MeriNamaz.csproj -f net10.0-android`.
- **Build, install and launch in one step:** `scripts/run.sh [Debug|Release] [--no-log]` builds, installs (the `-t:Install` target), force-stops and launches the app, then follows `adb logcat` filtered to the app's uid (it keeps following across a crash or restart; Ctrl+C stops). Device: `$S` if set (`S=emulator-5560 scripts/run.sh`), otherwise the first connected phone, otherwise the emulator. Rider has the same as shell run configurations in `src/MeriNamaz/.run/` (folder "Device"): phone Debug, phone Release and emulator Debug. `scripts/emu.sh install` and `launch` share its helpers in `scripts/lib/android.sh`. Switching between Debug and Release makes the install uninstall the app first, which deletes its data and any placed widgets.
- **Debug APKs embed their assemblies** (`EmbedAssembliesIntoApk=true` in the csproj). .NET for Android's default Debug "fast deployment" ships an APK with only the native host and pushes the managed DLLs (the app's and the whole runtime's) into the app's private data folder, `files/.__override__`. Clear storage on the phone or `adb shell pm clear` deletes that folder, and the app then aborts at launch in native code (`No assemblies found in .../files/.__override__/... Fast Deployment. Exiting`, no .NET stack trace); opening it while the push is still running fails the same way (`condition 'corlib' not met`). Embedding costs about a minute per Debug install. `MN_FAST_DEPLOY=1 scripts/run.sh` opts back into fast deployment for a quick loop, but reinstall after any data wipe.
- **Release signing (REL-1):** the release key is `~/.merinamaz/release.keystore` with its password in `~/.merinamaz/keystore.pass`, outside the repo, created by Usama with `scripts/keystore.sh create` (never by Claude); Release builds sign with it automatically, or with the SDK debug key and a warning when it is missing. Raise `ApplicationVersion` for every APK given out. Details: `docs/release.md`.
- **Privacy audit (REL-2):** `scripts/privacy-audit.sh [apk]` checks a Release APK for INTERNET, backup, debuggable, debug components, analytics and HTTP clients; with no argument it builds Release first. Run it before every family release.
- CLI tests: `dotnet test --project src/MeriNamaz/MeriNamaz.Core.Tests` (xUnit v3 on Microsoft.Testing.Platform, selected in `global.json`).
- Fonts (both SIL OFL, licences in `docs/licenses/`): `@font/urdu` is Noto Nastaliq Urdu with Inter's digits merged in, so one `android:fontFamily` gives the design's mix in the app's own screens (widgets draw text to bitmaps instead; see Widgets above). `@font/inter` is an Inter subset for numbers-only views. Regular and bold only. Rebuild with `scripts/fonts/build_fonts.py`. Nastaliq needs a line height of about 1.8–2.1.
- Launcher icon: an adaptive icon (`mipmap-anydpi-v26/appicon.xml`): the hero teal behind a cream mihrab with میری over نماز (logo "1d", chosen 7 Dec 2026). `scripts/icon/build_icon.py` shapes the words with HarfBuzz in `urdu_regular.ttf` and writes the outlines to `drawable/appicon_foreground.xml`, which is also the Android 13+ monochrome layer; edit the script, not that file. `--preview <dir>` renders PNGs. Colours: `appicon_background`, `appicon_mark`. No per-density PNGs, since minSdk 26 always uses the adaptive icon.

## Working with the user

- The user is a solution architect and .NET backend engineer. Explain Android-specific concepts (manifest, widgets, alarms, resources) in .NET terms where it helps.
- Keep every workflow doable from Rider or the terminal.
- Commit only when asked.
