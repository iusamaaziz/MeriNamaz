# میری نماز — Build plan and task tracker

Created 7 Dec 2026. `CLAUDE.md` is the source of truth; where this plan and `CLAUDE.md` differ, `CLAUDE.md` wins.
Milestones follow the build order in `CLAUDE.md` (steps 1–7), plus M7 for release. Tick a box when its acceptance checks pass.

**Sizes:** S ≈ under half a day · M ≈ about a day · L ≈ two days or more.
**Statuses:** `[ ]` not started · `[~]` in progress · `[x]` done.

---

## Tracker

### M0 · Project setup and cleanup (build step 1)
- [x] SET-1 Fix app identity, minSdk and privacy flags (S) — Release manifest checks and the install check (on the emulator) pass 7 Dec
- [x] SET-2 Create the Core and Core.Tests projects (S) — tests green, app launches on the emulator, Rider shows three projects (7 Dec); running tests from Rider's gutter not yet confirmed
- [x] SET-3 Bundle Noto Nastaliq Urdu and Inter fonts (S) — Nastaliq with Inter digits renders on the emulator, regular and bold, 7 Dec
- [x] SET-4 Colours, dimensions and base theme from the design spec (S) — all 64 colours match their hex on the emulator screenshot, 7 Dec
- [ ] SET-5 One-command build, install and launch on the Samsung (S)

### M1 · Spikes on the real phone (build step 2)
- [ ] SPK-1 Nastaliq in RemoteViews widgets, 4×2 and 4×1, no clipping (M)
- [ ] SPK-2 Per-minute non-wakeup alarm with USE_EXACT_ALARM on One UI (M)

### M2 · Core engine and tests (build step 3)
- [ ] CORE-1 Decide: existing C# Adhan port or own port (S)
- [ ] CORE-2 Domain types, Okara constants and clock abstraction (S)
- [ ] CORE-3 Okara reference timetable fixtures (S)
- [ ] CORE-4 Daily prayer-time calculation (Karachi 18°/18°, Standard Asr) (L)
- [ ] CORE-5 Islamic midnight and the Fajr-to-Fajr prayer day (M)
- [ ] CORE-6 Prayer windows, makrooh periods and the gap (M)
- [ ] CORE-7 "Moment" resolver: what is happening now (M)
- [ ] CORE-8 Prayer status evaluation (S)
- [ ] CORE-9 Recording and undo policy (M)
- [ ] CORE-10 Day progress (checkpoint track) model (S)
- [ ] CORE-11 Urdu formatting: countdown, times, ranges, dates (M)
- [ ] CORE-12 Next refresh boundary calculator (S)

### M3 · Data model and storage (build step 4)
- [ ] DATA-1 Entities and store interface (S)
- [ ] DATA-2 SQLite store with schema versioning (M)
- [ ] DATA-3 Day service: one facade for Today and the widgets (M)
- [ ] DATA-4 App composition root and database lifecycle on the phone (S)
- [ ] DATA-5 Debug-only clock override and data seeding over adb (M)

### M4 · Today screen and recording (build step 5)
- [ ] TODAY-1 App shell and launch routing (S)
- [ ] TODAY-2 Header and day bar (S)
- [ ] TODAY-3 Checkpoint track custom view (M)
- [ ] TODAY-4 Hero card in every moment state (M)
- [ ] TODAY-5 Five prayer rows with status colours, chips and buttons (M)
- [ ] TODAY-6 Record a prayer, including the "وقت پر پڑھی یا قضا؟" question (M)
- [ ] TODAY-7 Undo ("واپس") (S)
- [ ] TODAY-8 Live refresh while open and rollover at Fajr (S)
- [ ] TODAY-9 Islamic midnight to Fajr behaviour on Today (S)
- [ ] TODAY-10 Excused-day rendering (data only, no marking UI) (S)

### M5 · Widgets (build step 6)
- [ ] WID-1 Widget refresh scheduler (minute + boundary alarms, reboot, time change) (L)
- [ ] WID-2 Main widget 4×2, every state (L)
- [ ] WID-3 Widget tap opens Today focused on the current prayer (S)
- [ ] WID-4 App changes push to every placed widget at once (S)
- [ ] WID-5 Compact A: segmented bar 4×2 (M)
- [ ] WID-6 Compact B: name pills 4×2 (M)
- [ ] WID-7 Compact C: mini dots 4×1 (M)
- [ ] WID-8 Compact D: square ring 2×2, drawn as a bitmap (M)
- [ ] WID-9 Widget picker polish: names, previews, sizes, no-profile state (S)

### M6 · Onboarding and Past days (build step 7)
- [ ] ONB-1 Onboarding screen and first-launch routing (M)
- [ ] ONB-2 Suggest adding the widget after setup (S)
- [ ] PAST-1 Past day screen: navigation, lock banner, summary (M)
- [ ] PAST-2 History bounds and excused past days (S)

### M7 · Release and family rollout (added; not in CLAUDE.md's build order)
- [ ] REL-1 Release build: signing, trimming, version (M)
- [ ] REL-2 Privacy audit of the release APK (S)
- [ ] REL-3 Full regression on the Samsung across a real prayer day (M)
- [ ] REL-4 Install and update guide for family phones (S)

**Total: 51 tasks in 8 milestones.**

---

## Android in .NET terms (quick glossary)

| Android | Closest .NET idea |
| --- | --- |
| `AndroidManifest.xml` | App-level `app.config` plus declared capabilities. The build *merges* it with attributes like `[Activity]` and `[BroadcastReceiver]` into `obj/.../AndroidManifest.xml`, so always check the merged file. |
| Activity | A window/page with a lifecycle (`OnCreate`, `OnResume`, `OnPause`) that the OS can kill and recreate at any time. |
| `Application` subclass | The composition root (`Program.cs` / DI container setup), created once per process. |
| Resources (`res/layout`, `res/values`, `res/font`) | Like `.resx` with folder-based qualifiers (`values-night`, `layout-v31`) chosen at runtime by the OS. |
| Intent | A message/command object ("open Today", "alarm fired"). |
| PendingIntent | A pre-authorised callback token you hand to another process (launcher, AlarmManager) so it can call back into your app later. |
| BroadcastReceiver | A message handler for system or app events; short-lived, ~10 s budget. |
| AppWidgetProvider | A BroadcastReceiver that receives widget lifecycle events. The widget itself is drawn by the **launcher's** process, not yours. |
| RemoteViews | A serialisable *description* of a small view tree (a DTO of UI) sent to the launcher. Only a whitelist of views and setters works; no custom views, so the ring in widget D is a bitmap. |
| AlarmManager | An OS-level scheduler (think Quartz/Hangfire owned by the OS) that fires a PendingIntent at a time, even if your process is dead. |
| `adb` | Remote shell + deploy tool for the phone (like `ssh` + `scp` + `kubectl logs`). |
| `[BroadcastReceiver(Name = "...")]` | .NET Android otherwise generates hashed Java class names (`crc64...`). Give widget providers and receivers a fixed `Name` so a namespace refactor never orphans widgets already placed on the home screen. |

## Conventions for every task

- **Core tests:** `dotnet test --project src/MeriNamaz/MeriNamaz.Core.Tests` on the Mac. No Android needed. (`global.json` opts in to Microsoft.Testing.Platform, which xUnit v3 needs on the .NET 10 SDK, so a path must be given with `--project` or `--solution`.)
- **Device checks run on the emulator by default:** `scripts/emu.sh start`, then `scripts/emu.sh install` and `scripts/emu.sh launch` (serial `emulator-5560`, so `S=emulator-5560` works in the commands below). Wherever a task says "on the phone", the emulator is enough unless the check is in the next bullet.
- **Use the Samsung only for what the emulator can't prove:** One UI's launcher and widget host (a final look at SPK-1 and the widgets), Samsung's battery and exact-alarm behaviour (SPK-2, WID-1), and the release check (REL-3). Set `S=<serial>` from `adb devices` (the Samsung can appear twice, pick one). Install and run with `dotnet build src/MeriNamaz/MeriNamaz/MeriNamaz.csproj -f net10.0-android -t:Run -p:AdbTarget="-s $S"`, or from Rider.
- **Screenshot:** `scripts/emu.sh screenshot shots/<task>-<state>.png` (emulator) or `adb -s $S exec-out screencap -p > shots/<task>-<state>.png`. Compare against the matching artboard in `designs/`.
- **Time-dependent device checks** use the debug clock from DATA-5 instead of waiting for real prayer times.
- **Done means:** acceptance checks pass, `dotnet test` is green, the app builds with no new warnings, and the box above is ticked. Commit only when Usama asks.

---

## M0 · Project setup and cleanup

### SET-1 · Fix app identity, minSdk and privacy flags
- **Depends on:** none
- **Scope:** In `MeriNamaz.csproj`: `ApplicationId` → `com.usamaaziz.merinamaz`, `SupportedOSPlatformVersion` → 26. In `AndroidManifest.xml`: `allowBackup="false"`, remove `INTERNET`, keep `supportsRtl="true"`. `strings.xml`: `app_name` → میری نماز. Remove the template's "Hello" layout text.
- **Test:**
  - Build Release and inspect the merged manifest (`obj/Release/net10.0-android/AndroidManifest.xml`): no `INTERNET`, `allowBackup="false"`, `minSdkVersion="26"`.
  - Note: .NET Android adds `INTERNET` to **Debug** builds automatically so the debugger can attach. That is expected; only Release must be clean (re-checked in REL-2).
  - Install on the phone: launcher shows "میری نماز"; `adb -s $S shell pm list packages | grep merinamaz` shows `com.usamaaziz.merinamaz`.
- **Result (7 Dec, emulator):** app drawer shows "میری نماز" (`shots/SET-1-emulator-app-drawer.png`), `pm list packages` shows `com.usamaaziz.merinamaz` (minSdk 26, targetSdk 36), and the app launches. The title bar is still left-aligned: RTL layout direction comes with the theme work, not SET-1.

### SET-2 · Create the Core and Core.Tests projects
- **Depends on:** SET-1
- **Scope:** `MeriNamaz.Core` (`net10.0` class library, no Android references), `MeriNamaz.Core.Tests` (xUnit), both added to `MeriNamaz.sln`; the app references Core. Optional `Directory.Build.props` for `Nullable`, `ImplicitUsings`, `TreatWarningsAsErrors`.
- **Test:** `dotnet test` runs one placeholder test green; the app still builds and launches; Rider shows three projects and runs tests from the gutter.
- **Result (7 Dec, emulator):** `MeriNamaz.Core` (net10.0) and `MeriNamaz.Core.Tests` (xUnit v3) are in `MeriNamaz.sln`, and the app has a project reference to Core. `src/MeriNamaz/Directory.Build.props` sets `Nullable`, `ImplicitUsings`, `LangVersion=latest` and `TreatWarningsAsErrors` for all three projects; `global.json` at the repo root selects Microsoft.Testing.Platform for `dotnet test`. Two tests pass: the assembly loads, and Core references nothing from Android (`Mono.Android`, `Java.*`, `Xamarin.*`, MAUI), which guards the "pure engine" rule. The solution (Debug) and the app (Release) build with 0 warnings, and the Debug app installs and launches on the emulator (`shots/SET-2-emulator-launch.png`). Usama confirmed Rider shows the three projects; running tests from the gutter is not yet confirmed.

### SET-3 · Bundle Noto Nastaliq Urdu and Inter fonts
- **Depends on:** SET-1
- **Scope:** Font files in `Resources/font/` (lowercase, underscores), font-family XML if needed, OFL licence texts in `docs/licenses/`.
- **Test:** A temporary TextView with "ختم ہونے میں 1 گھنٹہ 22 منٹ" renders in Nastaliq with Inter digits on the phone (screenshot). APK size increase noted.
- **Result (7 Dec, emulator):**
  - Android 8 can't mix two fonts inside one TextView glyph by glyph, and widgets (RemoteViews) can't carry custom spans. So `scripts/fonts/build_fonts.py` builds one font, "MeriNamaz Urdu": Noto Nastaliq Urdu v4.000 with its digits 0–9, colon and en dash replaced by Inter 4.1's, scaled so they match the artboards. Use `android:fontFamily="@font/urdu"` everywhere (add `textStyle="bold"` for the 700 face). `@font/inter` is a small Inter subset for views that show only numbers, where Nastaliq's tall line height isn't wanted. Both come in regular (400) and bold (700) only: Android 8 offers just those two through font-family XML, and Nastaliq ships no static SemiBold.
  - A temporary layout showed the countdown line in regular and bold, a range with a date, the Inter subset and Roboto for comparison (`shots/SET-3-emulator-fonts.png`); it was removed after. The time range only kept its "3:20 – 5:03" order because it was wrapped in LTR isolates (U+2066…U+2069), which confirms CORE-11's plan.
  - APK size: +568 KB of font files, +273 KB inside the APK after compression (Nastaliq 241 KB of that, Inter 32 KB).
  - Licences: `docs/licenses/` (OFL texts and what was changed). Neither font has a Reserved Font Name, so the merge is allowed; each font file also keeps its copyright and OFL notice in its name table.
  - For SET-4: with the template theme on Android 16 (target SDK 36, edge to edge), the action bar covers the top of the content, so the theme work needs to handle insets.

### SET-4 · Colours, dimensions and base theme
- **Depends on:** SET-1
- **Scope:** `values/colors.xml` with every colour from the Design Spec (ground, card, ink, muted, hero, primary, ring, makrooh, and all six status sets), `dimens.xml` for corner radii and text sizes, an app theme using Nastaliq, RTL layout direction, ground background. Light theme only for v1 (see Open decisions).
- **Test:** A swatch screen (debug-only, deleted after) shows each colour labelled; screenshot matches the spec's hex values.
- **Result (7 Dec, emulator):**
  - `values/colors.xml` holds every colour from the Design Spec plus the ones only the artboards use (text on the hero, checkpoint labels, track, halo, pressed primary, outline, scrim, lock banner, selected toggle). Each of the six statuses has `checkpoint`, `dot`, `row_fill`, `row_border`, `chip_fill` and `chip_text`. `values/dimens.xml` has the corner radii, text sizes (sp), touch targets, checkpoint sizes and screen spacing.
  - `values/styles.xml` defines `Theme.MeriNamaz` (set on `<application>`): platform `Theme.Material.Light.NoActionBar`, so no AndroidX package is needed; ground window background; Nastaliq (`@font/urdu`) in ink for every TextView, Button and EditText by default; primary teal for cursor, focus and ripples.
  - `AppActivity` is the base class for every screen. It sets the window to RTL and draws edge to edge on every Android version (forced on 15+ anyway), padding the content by the system bars and any camera cutout. That fixes SET-3's title bar covering the content: there is no title bar, and content starts below the status bar with dark icons on the ground colour. The navigation bar is transparent on API 27+ and a dark see-through scrim on API 26, which can't draw dark navigation icons.
  - Test: a temporary swatch screen listed every colour resource; a script read each swatch's pixel from the screenshot and compared it with its hex (blended over the ground for the translucent ones): 64 checked, 0 mismatches. All 31 hex values in the Design Spec are in `colors.xml`. Screenshots: `shots/SET-4-emulator-swatches-1.png`, `-2.png`. The swatch code was removed after. Debug and Release build with 0 warnings.
  - Not yet seen: Android 8–14 (the edge-to-edge code for those versions is a separate branch), and One UI.

### SET-5 · One-command build, install and launch
- **Depends on:** SET-1
- **Scope:** `scripts/run.sh` (builds, installs to the serial in `$S` or the first device, launches, tails `adb logcat` filtered to the app) plus a Rider run configuration. Document in `CLAUDE.md` → Environment.
- **Test:** From a clean clone, `./scripts/run.sh` installs and opens the app on the Samsung over wireless adb.

---

## M1 · Spikes on the real phone

### SPK-1 · Nastaliq in RemoteViews widgets
- **Depends on:** SET-3
- **Scope:** Throwaway `AppWidgetProvider` with two layouts: 4×2 (main widget text sizes: 24 px prayer name, countdown line, 12 px node labels) and the 84 px-tall 4×1 (layout C). Fonts set by `android:fontFamily="@font/..."` in XML (RemoteViews can't set a Typeface from code). Try `lineSpacingMultiplier`, `includeFontPadding`, and fixed heights to find what avoids clipping.
- **Test (on phone):** Add both widgets to the home screen, screenshot. Descenders (ے ں ی) and dots above letters aren't clipped at default and largest system font size (Settings → Display → Font size). Record findings and the chosen sizes/spacing in `docs/spikes/nastaliq-widget.md` with screenshots. Remove the spike code (or keep on a branch) before M5.

### SPK-2 · Per-minute non-wakeup alarm on One UI
- **Depends on:** SET-1
- **Scope:** Throwaway receiver that logs and reschedules itself with a non-wakeup exact alarm (`AlarmManager.SetExact(AlarmType.Rtc, ...)`) each minute; `USE_EXACT_ALARM` in the manifest. This de-risks WID-1 early: Samsung's battery management is the most likely thing to break the countdown.
- **Test (on phone):**
  - `adb -s $S shell dumpsys package com.usamaaziz.merinamaz | grep -i alarm` shows the permission granted with no prompt.
  - `adb -s $S shell dumpsys alarm | grep -A4 merinamaz` shows the next alarm.
  - Logcat shows a tick every minute with the screen on for 10 min; with the screen off for 10 min there are no ticks, and one arrives within seconds of turning the screen on.
  - Check whether One UI puts the app in "Sleeping apps" and note it in `docs/spikes/alarms.md`.

---

## M2 · Core engine and tests (all pure C#, tested with xUnit on the Mac)

### CORE-1 · Decide: existing C# Adhan port or own port
- **Depends on:** SET-2
- **Scope:** Timeboxed (half a day). Look for maintained C# ports of Adhan; judge licence, last activity, `net10.0` compatibility, Karachi + Standard Asr support, test coverage. If none is good, port only the needed astronomy (sun declination, equation of time, hour angle) into Core.
- **Test:** Decision written into `CLAUDE.md` → Decisions with the reason. No code yet.

### CORE-2 · Domain types, Okara constants and clock
- **Depends on:** SET-2
- **Scope:** `Prayer` enum (Fajr…Isha), `PrayerStatus` (Upcoming, Current, OnTime, Qaza, Missed, Excused), `Location.Okara` (30.81° N, 73.45° E), a fixed `+05:00` offset (Pakistan has no DST; don't rely on the phone's time zone), `IClock` with `SystemClock` and a test `FakeClock`.
- **Test:** Unit tests that `FakeClock` advances, and that converting a UTC instant gives Pakistan local time regardless of the test machine's zone.

### CORE-3 · Okara reference timetable fixtures
- **Depends on:** CORE-2
- **Scope:** Expected Fajr, sunrise, Zuhr, Asr (Standard), Maghrib, Isha for Okara on at least 14 dates: both solstices, both equinoxes, the 1st of every month, and 28 Nov (design sample). Source must use Karachi 18°/18° with Standard (not Hanafi) Asr; record the source in the fixture file. Store as CSV/JSON in the test project.
- **Test:** A test loads the fixture and asserts 14+ rows parse. Source and any known per-prayer offsets documented.

### CORE-4 · Daily prayer-time calculation
- **Depends on:** CORE-1, CORE-2, CORE-3
- **Scope:** `PrayerTimeCalculator.For(DateOnly date) → DailyTimes` (Fajr, sunrise, solar noon/zawal, Zuhr start, Asr, sunset/Maghrib, Isha), as `DateTimeOffset` in +05:00.
- **Test:** Theory over every fixture row: each time within ±1 minute (±2 for Fajr/Isha if the source rounds differently; document it). Also: times strictly increase through the day for all 365 days of 2027.

### CORE-5 · Islamic midnight and the prayer day
- **Depends on:** CORE-4
- **Scope:** Islamic midnight = sunset + (next day's Fajr − sunset) / 2. `PrayerDay` = Fajr(date) up to Fajr(date+1), identified by `date`. `PrayerDay.For(DateTimeOffset now)`.
- **Test:** 00:30 and 1 min before Fajr belong to the previous date's day; exactly at Fajr belongs to the new day; midnight value checked by hand for two fixture dates; 31 Dec → 1 Jan and 28 Feb → 1 Mar rollovers.

### CORE-6 · Prayer windows, makrooh periods and the gap
- **Depends on:** CORE-5
- **Scope:** Windows: Fajr [dawn, sunrise), Zuhr [zawal, Asr), Asr [Asr, sunset), Maghrib [sunset, Isha), Isha [Isha, Islamic midnight). Makrooh (15 min each): sunrise [sunrise, +15), zawal [Zuhr − 15, Zuhr), end of Asr [sunset − 15, sunset). Gap: [sunrise + 15, Zuhr − 15). All intervals half-open `[start, end)`.
- **Test:** For three dates, every boundary checked at −1 s, 0 and +1 s; the windows plus gaps cover the whole prayer day with no overlap except end-of-Asr (Asr + makrooh flag).

### CORE-7 · "Moment" resolver
- **Depends on:** CORE-6
- **Scope:** `MomentResolver.Resolve(now) → Moment`, one of: `InWindow(prayer, range, endsIn, makroohBadge)`, `Makrooh(kind, endsIn)`, `Gap(next: Zuhr, range, startsIn)`, `AfterMidnight(Isha, prayerDay, fajrStartsIn?)`. Midnight-to-Fajr countdown follows the open question (default: show the Fajr countdown, behind one constant).
- **Test:** Table-driven theory with one row per state per boundary, e.g. "Asr at sunset − 16 min → InWindow, no badge", "sunset − 15 → InWindow + badge", "sunrise + 5 → Makrooh(sunrise, 10 min)", "00:30 → AfterMidnight, previous date".

### CORE-8 · Prayer status evaluation
- **Depends on:** CORE-6
- **Scope:** `StatusEvaluator.Evaluate(prayer, record?, isExcused, now) → PrayerStatus`, following the PRD's status table.
- **Test:** Theory covering: before window → Upcoming; inside, no record → Current; record OnTime/Qaza → that; window over, no record → Missed; excused day → Excused for all five regardless of records.

### CORE-9 · Recording and undo policy
- **Depends on:** CORE-8
- **Scope:** `RecordingPolicy.OnTap(prayer, now) → RecordOnTime | AskOnTimeOrQaza | NotAllowed`, and what an undo returns to. Recording allowed only within the current prayer day (until the next Fajr); never for upcoming prayers; never on past days.
- **Test:** Tap inside window → RecordOnTime; tap Zuhr at 20:00 → Ask; tap Isha at 00:30 → Ask (still the previous day); tap yesterday's Zuhr after Fajr → NotAllowed; tap Maghrib before sunset → NotAllowed; undo of the current prayer → Current; undo of an earlier prayer → Missed.

### CORE-10 · Day progress (checkpoint track) model
- **Depends on:** CORE-7, CORE-8
- **Scope:** `DayProgress` = five nodes (status, isCurrent) + "fill up to" index, ordered Fajr→Isha (the UI draws it right-to-left).
- **Test:** Asr current, Fajr on time, Zuhr missed → fill to Asr; gap after sunrise → Fajr green, no fill beyond Fajr; excused → all Excused, no fill, no current; after midnight → Isha current/missed, track full.

### CORE-11 · Urdu formatting
- **Depends on:** CORE-2
- **Scope:** Countdown ("1 گھنٹہ 22 منٹ", "3 گھنٹے 20 منٹ", "45 منٹ" under an hour); 12-hour times without AM/PM ("5:12"); ranges ("5:12 – 6:38") wrapped in Unicode LTR isolates so digits don't reorder inside RTL text; date "ہفتہ، 28 نومبر" with Urdu day and month names; prayer and status names. Rounding: remaining time rounds **up** to the next minute so "0 منٹ" never shows (see Open decisions).
- **Test:** Theory over: 0:59:30 → "1 گھنٹہ", 1:00 → "1 گھنٹہ", 2:05 → "2 گھنٹے 5 منٹ", 0:45 → "45 منٹ", 0:00:20 → "1 منٹ"; 13:05 → "1:05"; all seven weekdays and twelve months.

### CORE-12 · Next refresh boundary
- **Depends on:** CORE-6
- **Scope:** `BoundaryCalculator.Next(now) → DateTimeOffset` returns the next instant the widget state changes (any window or makrooh start/end, Islamic midnight, next Fajr). The widget scheduler (WID-1) sets an alarm for it.
- **Test:** For a full simulated day stepped every minute, the resolver's `Moment` kind only changes at instants returned by `Next`.

---

## M3 · Data model and storage

> **Proposal (needs your OK):** put the SQLite store in a small 4th project, `MeriNamaz.Data` (`net10.0`, sqlite-net-pcl), so it can be tested by xUnit on the Mac like Core. Core keeps only the `IPrayerStore` interface. If you prefer the 3-project layout, the store lives in the app and is checked on the phone only.

### DATA-1 · Entities and store interface
- **Depends on:** CORE-2
- **Scope:** `Profile` (name, gender, createdAt), `PrayerRecord` (prayerDayDate, prayer, status OnTime/Qaza, prayedAt, recordedAt; unique on date + prayer), `ExcusedDay` (date). `IPrayerStore` interface in Core. No prayer times are stored.
- **Test:** Compiles; an in-memory `FakePrayerStore` in the test project passes the shared contract tests written in DATA-2.

### DATA-2 · SQLite store with schema versioning
- **Depends on:** DATA-1
- **Scope:** sqlite-net-pcl implementation, `PRAGMA user_version` for migrations, `[Preserve]`/trimming-safe entity attributes (sqlite-net uses reflection, and Release uses `TrimMode=full`).
- **Test:** Contract tests run against both the fake and a temp-file SQLite DB: insert/update/undo (delete) a record; second insert for the same prayer replaces rather than duplicates; excused toggle; profile is written once; opening an old-version DB migrates it.

### DATA-3 · Day service
- **Depends on:** DATA-1, CORE-7, CORE-9, CORE-10, CORE-11
- **Scope:** `DayService` in Core (uses `IClock` + `IPrayerStore`): `GetToday()` → one view model with header, moment, five rows and progress; `GetDay(date)` for past days; `Record(prayer, answer?)`; `Undo(prayer)`. Today and every widget read only from this, so they can never disagree.
- **Test:** xUnit with `FakeClock` and `FakePrayerStore`: record → status changes; Ask flow with "قضا" → Qaza; undo → Current/Missed; clock advanced past Fajr → new day, old records untouched.

### DATA-4 · Composition root and database lifecycle
- **Depends on:** DATA-2, DATA-3
- **Scope:** `MainApplication : Application` creates singletons (clock, store, DayService). DB file in the app-private files folder (`FilesDir`, like an app-private `%LocalAppData%`).
- **Test (on phone):** A record written via a temporary debug button survives `adb -s $S shell am force-stop com.usamaaziz.merinamaz` and a phone restart. `adb -s $S shell run-as com.usamaaziz.merinamaz ls files` shows the DB (Debug builds only).

### DATA-5 · Debug-only clock override and seeding
- **Depends on:** DATA-4
- **Scope:** In Debug builds only (`#if DEBUG`), a receiver with a fixed name, e.g. `com.usamaaziz.merinamaz.DebugReceiver`, that accepts:
  - `--es now 2026-12-07T16:50:00+05:00` → app and widgets use a fake clock from that instant (it keeps ticking); `--ez reset true` → real clock.
  - `--es seed week` → creates a profile and 7 days of mixed history; `--es excused 2026-12-07` → toggles an excused day; `--es seed none` → wipes data.
  - After each command, refresh Today and all widgets.
- **Test:** `adb -s $S shell am broadcast -n com.usamaaziz.merinamaz/.DebugReceiver --es now 2026-12-08T00:30:00+05:00` makes Today show Isha and the previous date. The Release merged manifest does not contain `DebugReceiver`.

---

## M4 · Today screen and recording
Until ONB-1 exists, use `--es seed week` from DATA-5 to create a profile.

### TODAY-1 · App shell and launch routing
- **Depends on:** DATA-4, SET-4
- **Scope:** `MainActivity` becomes the Today activity (single activity is enough for v1: Today and Past day share one layout). Launch routing: no profile → onboarding placeholder; profile → Today.
- **Test:** With no profile, a placeholder screen shows; after `seed week`, relaunch opens Today. Rotating the phone or switching apps keeps state.

### TODAY-2 · Header and day bar
- **Depends on:** TODAY-1, CORE-11
- **Scope:** Greeting with name, app name, settings button hidden (phase 2). Day bar: previous arrow (wired in PAST-1), date "ہفتہ، 28 نومبر · آج", next arrow greyed.
- **Test:** Screenshot vs `Main.dc.html`; arrows point the right way in RTL; date matches the debug clock.

### TODAY-3 · Checkpoint track custom view
- **Depends on:** CORE-10, SET-4
- **Scope:** A custom `View` subclass that draws the track in `OnDraw` (like overriding `OnPaint` in WinForms), from a `DayProgress`: right-to-left, 36 px nodes, current 44 px with ring, fill to current, status icons. Reused by the hero and PAST-1; WID-8 reuses its drawing code to make a bitmap.
- **Test:** A debug gallery screen shows the five CORE-10 scenarios; screenshots match the artboards.

### TODAY-4 · Hero card
- **Depends on:** TODAY-3, DATA-3
- **Scope:** "موجودہ نماز" / "اگلی نماز" / "مکروہ وقت" states, prayer name, range, countdown, makrooh badge, track.
- **Test:** With the debug clock at 10 times (one per Moment state, plus end-of-Asr badge and excused), screenshot each; text and colours match the PRD widget table.

### TODAY-5 · Prayer rows
- **Depends on:** DATA-3, SET-4
- **Scope:** Five fixed rows (no RecyclerView needed for five items): status dot, name, range, and per status: Current → "نماز ادا کی" button; Missed → chip + outlined "ادا کر لی"; recorded → chip + "واپس"; Upcoming → "باقی" chip. Touch targets ≥ 44 px.
- **Test:** After `seed week`, set the clock to show each status at least once; screenshot vs the Design Spec's status table.

### TODAY-6 · Record a prayer
- **Depends on:** TODAY-5, CORE-9
- **Scope:** Tap on Current → OnTime instantly. Tap "ادا کر لی" on Missed → dialog "وقت پر پڑھی یا قضا؟" → OnTime or Qaza. Saved via DayService; hero, rows and widgets refresh.
- **Test (on phone):** Inside Asr, tap → green, no dialog. Clock at 20:00, tap missed Zuhr → dialog → "قضا" → yellow. Force-stop and reopen → still yellow. Upcoming rows do nothing.

### TODAY-7 · Undo
- **Depends on:** TODAY-6
- **Scope:** "واپس" removes the record. Current prayer → back to Current; earlier → back to Missed.
- **Test:** Both cases on the phone; undo persists after force-stop.

### TODAY-8 · Live refresh and rollover at Fajr
- **Depends on:** TODAY-4, CORE-12
- **Scope:** While Today is visible, a UI-thread timer (`Handler.PostDelayed`, similar to a `DispatcherTimer`) refreshes at each minute and at the next boundary; refresh on `OnResume`; stop in `OnPause`.
- **Test:** Debug clock 30 s before sunset: countdown changes, then Asr turns Missed/green and Maghrib becomes current without reopening. Clock 30 s before Fajr: the day switches and the date changes.

### TODAY-9 · Islamic midnight to Fajr
- **Depends on:** TODAY-6
- **Scope:** Between Islamic midnight and Fajr, Today shows the previous date and Isha. Unrecorded Isha shows red and is still recordable via the question.
- **Test:** Clock 00:30: previous date shown, Isha red, tap → question → green/yellow. Clock at Fajr: new day, yesterday's Isha no longer editable.

### TODAY-10 · Excused-day rendering
- **Depends on:** TODAY-5
- **Scope:** If the day is excused: grey rows, "عذر" chip, no buttons, grey track, footer line. No way to mark it in v1 (phase 2); set via DATA-5 only. Never shown for a male profile.
- **Test:** `--es excused <today>` on a female seed → matches `ExcusedDay.dc.html`; on a male seed it has no effect.

---

## M5 · Widgets

> Design gaps: sunrise/zawal makrooh states and the compact widgets' makrooh, gap and excused states aren't drawn. Each widget task derives them from the main widget's rules; screenshots go to Usama for a quick OK.

### WID-1 · Widget refresh scheduler
- **Depends on:** SPK-2, CORE-12, DATA-4
- **Scope:** `WidgetScheduler`: one non-wakeup exact alarm at the next minute or the next boundary, whichever comes first; each firing updates every placed widget and reschedules. Reschedule on `BOOT_COMPLETED`, `TIME_SET`, `TIMEZONE_CHANGED`, `MY_PACKAGE_REPLACED`, and when the first widget is added; cancel when the last is removed.
- **Test (on phone):** `dumpsys alarm` shows exactly one pending alarm for the app; restart the phone → alarm present again without opening the app; change the phone time manually → widget corrects within a minute; screen off 10 min, then on → widget current within seconds.

### WID-2 · Main widget 4×2
- **Depends on:** SPK-1, WID-1, DATA-3
- **Scope:** Provider with a fixed `Name`, layout per the Widget artboard using SPK-1's sizes; all states: in window, end-of-Asr badge, sunrise/zawal makrooh, gap, after midnight, excused. Nodes are ImageViews with tinted drawables.
- **Test:** Place it on the home screen; step the debug clock through every state; screenshot each and compare with `Widget.dc.html`; the excused state shows plain grey nodes with no label or icon.

### WID-3 · Widget tap opens Today focused
- **Depends on:** WID-2, TODAY-5
- **Scope:** PendingIntent to Today with the current prayer as an extra; Today scrolls to and highlights that row. Works whether the app is running or not.
- **Test:** Kill the app (`am force-stop`), tap widget → Today opens with the current row highlighted; repeat while the app is open in the background.

### WID-4 · Push app changes to widgets
- **Depends on:** WID-2, TODAY-6
- **Scope:** After record, undo, profile or excused changes, update every placed instance of all five providers immediately.
- **Test:** Record in the app, press Home → widget already shows the new colour (no one-minute delay).

### WID-5 · Compact A: segmented bar 4×2
### WID-6 · Compact B: name pills 4×2
### WID-7 · Compact C: mini dots 4×1
- **Depends on:** WID-2 (shared binder code), SPK-1 for C
- **Scope:** Each a separate provider (fixed `Name`) and layout per `WidgetCompact.dc.html`, sharing one "bind from DayService view model" helper with WID-2. All states as in WID-2.
- **Test (each):** Place on the home screen; the same 6 debug-clock states as WID-2; screenshots; no Nastaliq clipping in C at 84 px tall at default and largest font size.

### WID-8 · Compact D: square ring 2×2
- **Depends on:** WID-2, TODAY-3
- **Scope:** Ring arcs drawn to a `Bitmap` with the TODAY-3 drawing code and set via `SetImageViewBitmap`; keep the bitmap small (RemoteViews are sent across processes and have a size limit). Prayer name and countdown in the centre as text.
- **Test:** Same 6 states; the current arc is white; no crash after 30 minutes of updates (check logcat for `TransactionTooLargeException`).

### WID-9 · Widget picker polish
- **Depends on:** WID-5 to WID-8
- **Scope:** Urdu names and descriptions in the widget picker, preview images/layouts, min/target sizes and resize rules for each; before onboarding, every widget shows "ایپ کھولیں" and opens the app.
- **Test:** The picker lists five widgets with previews; each lands at its intended size on One UI; `pm clear` the app → widgets show the placeholder.

---

## M6 · Onboarding and Past days

### ONB-1 · Onboarding
- **Depends on:** TODAY-1, DATA-2
- **Scope:** Per `Onboarding.dc.html`: name field (trimmed, non-empty, sensible max length), مرد/عورت toggle with the "can't be changed" note, Okara/Karachi footer, "شروع کریں" enabled only when both are set. Saves the profile once, opens Today, and removes onboarding from the back stack.
- **Test:** `adb -s $S shell pm clear com.usamaaziz.merinamaz` → launch shows onboarding; Urdu keyboard input works; Back from Today exits the app instead of returning to onboarding; relaunch goes straight to Today.

### ONB-2 · Suggest adding the widget
- **Depends on:** ONB-1, WID-2
- **Scope:** After setup, offer to pin the main widget with `AppWidgetManager.RequestPinAppWidget` (Android's "add to home screen" prompt).
- **Test:** After onboarding, the One UI pin dialog appears and adding it places the main widget; declining leaves Today working.

### PAST-1 · Past day screen
- **Depends on:** TODAY-5, DATA-3
- **Scope:** Previous/next arrows and swipe; lock banner "پچھلے دن صرف دیکھے جا سکتے ہیں"; hero becomes "دن کا خلاصہ" with "5 میں سے N وقت پر" and a full track; rows show chips only.
- **Test:** After `seed week`, go back 7 days and forward to today; counts match the seed; no record/undo buttons on past days; next arrow greyed on today.

### PAST-2 · History bounds and excused past days
- **Depends on:** PAST-1, TODAY-10
- **Scope:** Can't go earlier than the onboarding date (proposal). Excused past days render grey.
- **Test:** The previous arrow is disabled on the first day; an excused seeded day shows grey with the عذر chip.

---

## M7 · Release and family rollout

### REL-1 · Release build
- **Depends on:** all of M6
- **Scope:** Keystore kept outside the repo (losing it means family phones can't update without uninstalling and losing history), `ApplicationVersion`/`ApplicationDisplayVersion`, `TrimMode=full` verified with sqlite-net.
- **Test:** Release APK installs over a Debug-free phone and passes a smoke run (onboarding → record → widget).

### REL-2 · Privacy audit
- **Depends on:** REL-1
- **Scope:** Check the release APK, not the source.
- **Test:** `aapt2 dump permissions <apk>` lists no `INTERNET`; merged manifest has `allowBackup="false"`; no analytics/crash-reporting packages in the dependency graph; no DebugReceiver.

### REL-3 · Full regression across a real prayer day
- **Depends on:** REL-1
- **Scope:** A written checklist run on the real clock from one Fajr to the next, plus reboot, manual time change, `adb install -r` upgrade (data kept), and One UI battery settings.
- **Test:** Every checklist item passes; results saved in `docs/test-runs/`.

### REL-4 · Install and update guide
- **Depends on:** REL-1
- **Scope:** Short guide (Urdu + English) for installing the APK on family phones (allow install from unknown sources, add widget, exclude from "Sleeping apps"), and how updates work (same signing key, install over the top).
- **Test:** A family member follows it without help on a second phone.

---

## Open decisions

| # | Question | Default used in the plan |
| --- | --- | --- |
| 1 | Countdown between Islamic midnight and Fajr ("فجر شروع ہونے میں …" or none)? Open in `CLAUDE.md`. | Show the Fajr countdown, behind one constant (CORE-7). |
| 2 | Add a 4th project `MeriNamaz.Data` so storage is unit-tested on the Mac? | Proposed in M3; falls back to the store in the app. |
| 3 | Countdown rounding: round up (never "0 منٹ") or down? | Round up (CORE-11). |
| 4 | Dark mode in v1? PRD says colours must stay readable in both. | Light theme only for v1; dark is a follow-up. |
| 5 | Zuhr start: exactly solar noon, or noon + a small safety offset as many timetables do? | Decide from CORE-3's source during CORE-4. |
| 6 | Earliest past day: onboarding date? | Yes (PAST-2). |
| 7 | Undrawn widget states (sunrise/zawal makrooh, compact variants). | Derived from the main widget; screenshots for a quick OK. |

---

## What can run in parallel

Dependencies from the task list, grouped into waves. Tasks on the same line can run at the same time.

1. **SET-1** on its own (everything touches the csproj/manifest).
2. **SET-2, SET-3, SET-4, SET-5, SPK-2**.
3. **SPK-1** (needs fonts) · **CORE-1, CORE-2** (need the Core project).
4. **CORE-3, CORE-11, DATA-1** (only need CORE-2's types) · then **DATA-2**.
5. Core critical path: **CORE-4 → CORE-5 → CORE-6**, then **CORE-7, CORE-8, CORE-12** together, then **CORE-9, CORE-10** together.
6. **DATA-3 → DATA-4 → DATA-5** · in parallel: **TODAY-3** (needs CORE-10 + SET-4 only).
7. After DATA-4/5, three independent lanes:
   - Today: TODAY-1 → TODAY-2, TODAY-4, TODAY-5 → TODAY-6 → TODAY-7, TODAY-9, TODAY-10; TODAY-8 after TODAY-4.
   - Widgets: WID-1 → WID-2 → WID-5, WID-6, WID-7, WID-8 together; WID-4 after TODAY-6; WID-3 after TODAY-5.
   - Onboarding: ONB-1 (needs TODAY-1 + DATA-2 only), PAST-1 after TODAY-5.
8. M7 at the end.

**Lanes that never touch each other's files:** the Android lane (SET-3/4/5, SPK-1/2) and the Core lane (CORE-*, DATA-1/2) can run fully in parallel until DATA-3.

**Practical limits:** one phone, so on-device checks are serialised even when coding isn't; tasks that edit `AndroidManifest.xml`, the csproj or `colors.xml` at the same time will conflict, so merge those one at a time.
