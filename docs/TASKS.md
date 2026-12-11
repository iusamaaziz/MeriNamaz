# میری نماز — Build plan and task tracker

Created 7 Dec 2026, reordered the same day to build **frontend first**: every screen and widget is built against a fake `IDayService` with named scenarios, then the prayer-time engine and storage are built and wired in behind the same interface. `CLAUDE.md` is the source of truth; where this plan and `CLAUDE.md` differ, `CLAUDE.md` wins.
Tick a box when its acceptance checks pass.

**Sizes:** S ≈ under half a day · M ≈ about a day · L ≈ two days or more.
**Statuses:** `[ ]` not started · `[~]` in progress · `[x]` done.

**Why this works:** UI-1 fixes the contract (like an API spec agreed before the backend exists). The fake implements it now; the real `DayService` implements it in M7; WIRE-1 swaps one registration in the composition root. The same contract tests run against both, so the swap can't silently change behaviour.

---

## Tracker

### M0 · Project setup and cleanup
- [x] SET-1 Fix app identity, minSdk and privacy flags (S) — Release manifest checks and the install check (on the emulator) pass 7 Dec
- [x] SET-2 Create the Core and Core.Tests projects (S) — tests green, app launches on the emulator, Rider shows three projects (7 Dec); running tests from Rider's gutter not yet confirmed
- [x] SET-3 Bundle Noto Nastaliq Urdu and Inter fonts (S) — Nastaliq with Inter digits renders on the emulator, regular and bold, 7 Dec
- [x] SET-4 Colours, dimensions and base theme from the design spec (S) — all 64 colours match their hex on the emulator screenshot, 7 Dec
- [x] SET-5 One-command build, install and launch on the Samsung (S) — `scripts/run.sh` and Rider run configurations; build, install, launch and log checked on the emulator (Debug and Release) 7 Dec; the Samsung run itself is not yet done (phone not connected), and on the Samsung over wireless adb 7 Dec 15:40 (with two emulators connected it picked the phone)

### M1 · Spikes on the real phone
- [x] SPK-1 Nastaliq in RemoteViews widgets, 4×2 and 4×1, no clipping (M) — `@font` is ignored in widgets (on One UI too); Nastaliq drawn to bitmaps doesn't clip at 100–200% font size on the emulator and the Samsung (7 Dec, `docs/spikes/nastaliq-widget.md`)
- [x] SPK-2 Per-minute non-wakeup alarm with USE_EXACT_ALARM on One UI (M) — emulator and Samsung, 7 Dec: permission granted at install, one exact alarm, ticks on the minute with the screen on, held back with it off, the overdue tick fires within 0.3 s of unlocking; not in One UI's sleeping lists (`docs/spikes/alarms.md`)

### M2 · UI contract and fake data
- [x] CORE-2 Domain types, Okara constants and clock abstraction (S)
- [x] CORE-11 Urdu formatting: countdown, times, ranges, dates (M)
- [x] UI-1 View-model contract and `IDayService` (S)
- [x] UI-2 Fake day service with named scenarios (M)
- [x] UI-3 Debug scenario switch over adb (S)

### M3 · Today screen on fake data
- [x] TODAY-1 App shell and launch routing (S)
- [x] TODAY-2 Header and day bar (S)
- [x] TODAY-3 Checkpoint track custom view (M) — the reusable custom `View`
- [x] TODAY-4 Hero card in every moment state (M)
- [x] TODAY-5 Five prayer rows with status colours, chips and buttons (M)
- [x] TODAY-6 Record a prayer, including the "وقت پر پڑھی یا قضا؟" question (M)
- [x] TODAY-7 Undo ("واپس") (S)
- [x] TODAY-8 Live refresh while open and rollover at Fajr (S)
- [x] TODAY-9 Islamic midnight to Fajr behaviour on Today (S)
- [x] TODAY-10 Excused-day rendering (data only, no marking UI) (S)

### M4 · Widgets on fake data
- [x] WID-1 Widget refresh scheduler (minute tick, reboot, time change; boundaries in WIRE-2) (M) — emulator 7 Dec: one exact alarm, a refresh every minute, rebooked on time/zone change and app update, cancelled with the last widget; Samsung 7 Dec: rebooked after a restart without opening the app
- [x] WID-2 Main widget 4×2, every state (L) — every scenario screenshotted on the emulator, 7 Dec (`docs/widgets/wid-2-states.png`); One UI look is with the phone checks
- [x] WID-3 Widget tap opens Today focused on the current prayer (S) — emulator, 7 Dec; after a Settings force-stop the tap does nothing until the app is opened (Android behaviour)
- [x] WID-4 App changes push to every placed widget at once (S) — emulator, 7 Dec
- [x] WID-5 Compact A: segmented bar 4×2 (M) — every scenario on the emulator, 7 Dec (`docs/widgets/wid-5-states.png`)
- [x] WID-6 Compact B: name pills 4×2 (M) — every scenario on the emulator, 7 Dec (`docs/widgets/wid-6-states.png`)
- [x] WID-7 Compact C: mini dots 4×1 (M) — every scenario on the emulator, no clipping at 100% and 200% font size, 7 Dec (`docs/widgets/wid-7-*.png`)
- [x] WID-8 Compact D: square ring 2×2, drawn as a bitmap (M) — every scenario on the emulator; 41 minutes of updates with 7 widgets placed, no `TransactionTooLargeException`, 7 Dec (`docs/widgets/wid-8-states.png`)
- [x] WID-9 Widget picker polish: names, previews, sizes, no-profile state (S) — emulator, 7 Dec (`shots/WID-9-*.png`); landing sizes on One UI seen for the main widget only
- [x] WID-10 1×1 time-left ring (S) — added 7 Dec after v1 (Usama picked option E3 of the WidgetSmall artboard, `docs/widgets/wid-10-design-options.png`; the 2×1 is skipped for now); every scenario on the emulator at 100% and 200% font size (`docs/widgets/wid-10-states.png`); One UI look is with the phone checks

### M5 · Onboarding and Past days on fake data
- [x] ONB-1 Onboarding screen and first-launch routing (M) — typing an Urdu name confirmed by Usama on the Samsung, 7 Dec
- [x] ONB-2 Suggest adding the widget after setup (S)
- [x] ONB-3 Show every widget in onboarding (S) — asked by Usama 12 Dec; replaces ONB-2's offer of the main widget only
- [x] PAST-1 Past day screen: navigation, lock banner, summary (M)
- [x] PAST-2 History bounds and excused past days (S)

### M6 · Core engine (backend)
- [x] CORE-1 Decide: existing C# Adhan port or own port (S)
- [x] CORE-3 Okara reference timetable fixtures (S)
- [x] CORE-4 Daily prayer-time calculation (Karachi 18°/18°, Standard Asr) (L)
- [x] CORE-5 Islamic midnight and the Fajr-to-Fajr prayer day (M)
- [x] CORE-6 Prayer windows, makrooh periods and the gap (M)
- [x] CORE-7 "Moment" resolver: what is happening now (M)
- [x] CORE-8 Prayer status evaluation (S)
- [x] CORE-9 Recording and undo policy (M)
- [x] CORE-10 Day progress (checkpoint track) model (S)
- [x] CORE-12 Next refresh boundary calculator (S)

### M7 · Data model and storage (backend)
- [x] DATA-1 Entities and store interface (S)
- [x] DATA-2 SQLite store with schema versioning (M)
- [x] DATA-3 Real day service behind `IDayService` (M)
- [x] DATA-4 Database lifecycle in the app (S)

### M8 · Wire the backend into the UI
- [x] WIRE-1 Swap the fake for the real day service (S)
- [x] WIRE-2 Boundary alarms for widgets (S)
- [x] WIRE-3 Debug clock and seeding for the real engine (M)
- [x] WIRE-4 End-to-end regression on the real engine (M)

### M9 · Release and family rollout
- [x] REL-1 Release build: signing, trimming, version (M) — signed with Usama's key; installed on the Samsung with no Debug build and passed onboarding → record → widget → force-stop → reopen, 7 Dec (`shots/REL-1-samsung-release-smoke.png`)
- [x] REL-2 Privacy audit of the release APK (S)
- [ ] REL-3 Full regression on the Samsung across a real prayer day (M)
- [ ] REL-4 Install and update guide for family phones (S)

### M10 · Local notifications (planned 7 Dec 2026; decisions 8–16 made by Usama 7 Dec)
- [~] NTF-1 Settle the open decisions, the Urdu copy and the artboards (S) — decisions 8–16 made 7 Dec; artboards in `Notifications.dc.html`, approved by Usama 7 Dec ("look good"); left: Usama checks the five Quran/hadith lines (they ship off until then)
- [x] NTF-2 Notification settings and sent log: types, store, schema v2 (M)
- [x] NTF-3 "Prayer ending soon" planner (M)
- [x] NTF-4 Gentle reminder rules engine (L)
- [x] NTF-5 Urdu notification text (S)
- [x] NTF-6 Channels, small icon, permission and privacy audit (S)
- [x] NTF-7 Ask for the notification permission in onboarding (M)
- [x] NTF-8 Notification scheduler and debug hooks (M)
- [x] NTF-9 Post the "ending soon" notification: tap and "نماز ادا کی" action (M)
- [x] NTF-10 Gentle reminders end to end on the emulator (M)
- [x] NTF-11 Settings screen with the two notification switches (M)
- [ ] NTF-12 Samsung check and notification release (S)

### M11 · Sleep and Fajr (planned 11 Dec 2026; decisions 17–20 made by Usama 11 Dec)
- [x] SLP-1 Bedtime copy, reference line Q6 and Settings artboards (S)
- [x] SLP-2 Bedtime planner in Core (M)
- [x] SLP-3 Sleep settings in the store (S)
- [x] SLP-4 Schedule and post the bedtime notification (M)
- [x] SLP-5 Settings: bedtime switch, sleep target and wake time (M)
- [x] SLP-6 Fajr wake alarm with snooze (M)
- [ ] SLP-7 Emulator end to end, Samsung check and release (S)

### M12 · Location: Punjab city picker (planned 11 Dec 2026; decisions 21–23 made by Usama 11 Dec)
- [~] LOC-1 Punjab places file from GeoNames with Urdu names (M): built; Usama to check the Urdu names
- [x] LOC-2 Engine takes a Location instead of Okara constants (M)
- [x] LOC-3 Location history table, schema v3 (M)
- [x] LOC-4 City picker screen (M)
- [x] LOC-5 City in onboarding, Settings and the Today header (S)
- [x] LOC-6 Changing the city (M)
- [~] LOC-7 Docs, emulator and Samsung checks, release (S): Samsung check left

**Total: 83 tasks in 13 milestones.** DATA-5 was folded into UI-3 and WIRE-3.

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
- **Time-dependent device checks** use the UI-3 scenario switch (and, from WIRE-3, the debug clock) instead of waiting for real prayer times.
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

## M2 · UI contract and fake data

> Pure C# in Core. CORE-2 and CORE-11 move here because the screens need the domain types and the Urdu text.

### CORE-2 · Domain types, Okara constants and clock
- **Depends on:** SET-2
- **Scope:** `Prayer` enum (Fajr…Isha), `PrayerStatus` (Upcoming, Current, OnTime, Qaza, Missed, Excused), `Location.Okara` (30.81° N, 73.45° E), a fixed `+05:00` offset (Pakistan has no DST; don't rely on the phone's time zone), `IClock` with `SystemClock` and a test `FakeClock`.
- **Test:** Unit tests that `FakeClock` advances, and that converting a UTC instant gives Pakistan local time regardless of the test machine's zone.

### CORE-11 · Urdu formatting
- **Depends on:** CORE-2
- **Scope:** Countdown ("1 گھنٹہ 22 منٹ", "3 گھنٹے 20 منٹ", "45 منٹ" under an hour); 12-hour times without AM/PM ("5:12"); ranges ("5:12 – 6:38") wrapped in Unicode LTR isolates so digits don't reorder inside RTL text; date "ہفتہ، 28 نومبر" with Urdu day and month names; prayer and status names. Rounding: remaining time rounds **up** to the next minute so "0 منٹ" never shows (see Open decisions).
- **Test:** Theory over: 0:59:30 → "1 گھنٹہ", 1:00 → "1 گھنٹہ", 2:05 → "2 گھنٹے 5 منٹ", 0:45 → "45 منٹ", 0:00:20 → "1 منٹ"; 13:05 → "1:05"; all seven weekdays and twelve months.
- **Result (7 Dec):** `UrduFormat` in Core: `Countdown`, `Time`, `Range`, `Date`, `DayName`, `MonthName`, and `Name(Prayer)` / `Name(PrayerStatus)` with the artboards' chip labels (باقی، جاری، وقت پر، قضا، چھوٹ گئی، عذر). Digits are always Western whatever the culture. A countdown of zero shows "1 منٹ"; a negative one throws, since the boundary has passed. Fixed labels with no data in them ("ختم ہونے میں" and so on) belong in the app's string resources. A test guards against Arabic lookalike letters (ه، ي، ك). 63 new tests pass. Not yet seen on a device: that the LTR isolates in a range render invisibly in Nastaliq and keep "5:12 – 6:38" in order (check in TODAY-4).

### UI-1 · View-model contract and `IDayService`
- **Depends on:** CORE-2, CORE-11
- **Scope:** The screens' and widgets' only API, defined in Core from the PRD before any engine exists: `IDayService` (`GetToday()`, `GetDay(date)`, `GetProfile()`, `SaveProfile(...)`, `Record(prayer, answer?)`, `Undo(prayer)`, a `Changed` event) and immutable view models: `DayView` (header, date text, `Moment`, five `PrayerRow`s, `DayProgress`, `IsExcused`, `IsEditable`, `NextRefreshAt`) and `RecordResult` (`RecordedOnTime` / `NeedsOnTimeOrQazaAnswer` / `NotAllowed`). Think of it as the API contract a frontend team gets before the backend is built.
- **Test:** Compiles; a short doc comment on each type cites the PRD rule it represents; Usama reviews the contract once before UI work starts.
- **Result (7 Dec, contract approved by Usama):** `src/MeriNamaz/MeriNamaz.Core/Contract/`. `IDayService` (sync; `Record`, `Undo` and `SetExcused` act only on the current prayer day), `Profile` + `Gender` (`FirstDay` bounds the past-day arrows; names trimmed, 1–30 characters), `DayView` (`required init` properties plus derived `DateText`, `OnTimeCount`, `CurrentRow`, `CanGoForward`), `Moment` as a closed record hierarchy (`InWindow`, `Makrooh`, `Gap`, `AfterMidnight`), `PrayerRow` with a `RowAction` the service decides (None, Record, RecordLate, Undo), `DayProgress` + `ProgressNode`, `TimeWindow` (half-open), `RecordResult` (RecordedOnTime, RecordedQaza, NeedsOnTimeOrQazaAnswer, NotAllowed) and `LateAnswer`. Added beyond the scope: `SetExcused`, for the designed "ہٹائیں" button and the debug scenarios. View models carry data plus the Urdu text built from data; fixed labels stay in Android string resources. 14 small tests for the logic the types carry.

### UI-2 · Fake day service with named scenarios
- **Depends on:** UI-1
- **Scope:** `FakeDayService : IDayService` (in Core, so it's testable) with hand-written scenarios that cover every state the UI must draw: `asr-current`, `asr-makrooh`, `sunrise-makrooh`, `zawal-makrooh`, `gap`, `after-midnight` (Isha red), `isha-recorded`, `all-done`, `excused`, `week` (seven past days, mixed), `no-profile`, plus `male`/`female` profiles. Record/undo/profile changes apply in memory and raise `Changed`. Its countdown ticks from a fake clock so live refresh can be seen.
- **Test:** xUnit contract tests for `IDayService` (record inside window → on time; record missed → needs answer; undo → back to Current/Missed; `Changed` fires). The same tests run against the real service in DATA-3.
- **Result (7 Dec):** `FakeDayService` in `MeriNamaz.Core/Fake/`, with the 13 scenarios in `FakeDayService.ScenarioNames` (documented on the property). Every day uses the same hand-written Okara times (`FakeTimetable`, 28 Nov: Fajr 5:12, sunrise 6:38, Zuhr 11:58, Asr 2:45, Maghrib 5:03, Isha 6:29, Islamic midnight 11:07), so the artboards' sample texts come out exactly ("1 گھنٹہ 12 منٹ", "3 گھنٹے 20 منٹ", "9 منٹ"). Its clock is a new `ShiftedClock` (real time plus an offset): a scenario jumps it to 15:51 and it keeps ticking, and UI-3 and WIRE-3 can reuse it. `male`/`female` change only the profile; excused days only show for a woman (so `week` stores 24 Nov as excused but it shows only after `female`). Contract tests: `DayServiceContractTests` (23 tests) take their windows from the service's own rows, so DATA-3 only adds a subclass for the real service; plus 17 scenario tests. 136 tests pass.

### UI-3 · Debug scenario switch over adb
- **Depends on:** UI-2
- **Scope:** In Debug builds only (`#if DEBUG`), a receiver with a fixed name, `com.usamaaziz.merinamaz.DebugReceiver`, that accepts `--es scenario <name>` and `--es advance 10m` (move the fake clock), then refreshes the app and every widget. This is how every screen and widget is checked on the emulator without waiting for real prayer times.
- **Test:** `adb -s $S shell am broadcast -n com.usamaaziz.merinamaz/.DebugReceiver --es scenario after-midnight` switches the open app (once TODAY-1 exists) to Isha and the previous date. The Release merged manifest does not contain `DebugReceiver`.
- **Result (7 Dec, emulator):** `DebugReceiver` (`#if DEBUG`, fixed name, exported) applies `scenario` then `advance` to the fake and answers with a one-line summary that `am broadcast` prints, e.g. `after-midnight` → `2026-11-28 @ 2026-11-29 00:30 | AfterMidnight Isha, Fajr in 282m | … Isha=Missed* …`. Errors (unknown scenario, bad duration, no extras) come back the same way. `MainApplication` now exists as the composition root holding `IDayService` (the fake, starting on `asr-current`); TODAY-1 adds launch routing to it. A debug clock jump raises `Changed`, so open screens and widgets that listen to it redraw. Checked on the emulator with a throwaway copy installed as `com.usamaaziz.merinamaz.uitest`, so the SPK-2 build there was left alone; the open-app part of the check waits for TODAY-1. Release merged manifest: no `DebugReceiver`. Parsing and the summary are unit-tested in Core (`FakeDebugTests`).

---

## M3 · Today screen on fake data

> Until WIRE-3, "debug clock at X" and "seed week" in these tests mean the matching UI-3 scenario (`--es scenario ...`, `--es advance ...`).

### TODAY-1 · App shell and launch routing
- **Depends on:** UI-2, SET-4
- **Scope:** `MainApplication : Application` is the composition root (like `Program.cs` building the DI container) and registers `FakeDayService` for now. `MainActivity` becomes the Today activity (single activity is enough for v1: Today and Past day share one layout). Launch routing: no profile → onboarding placeholder; profile → Today.
- **Test:** With no profile, a placeholder screen shows; after `seed week`, relaunch opens Today. Rotating the phone or switching apps keeps state.
- **Result (7 Dec, emulator):** `MainApplication` (from UI-3) holds the fake. `MainActivity` (fixed name `com.usamaaziz.merinamaz.MainActivity`) is Today: it routes to `OnboardingActivity` (a placeholder until ONB-1) in a fresh task when there's no profile, and otherwise draws a skeleton (greeting, app name, date, empty hero and rows containers for TODAY-2 to TODAY-5). Both screens listen to `Changed` while visible, so `--es scenario week` on the placeholder opens Today straight away. Checked on a second emulator (`emulator-5562`, AVD `merinamaz_ui`, because 5560 was busy): no profile → placeholder; `week` → Today with "السلام علیکم، احمد" and "ہفتہ، 28 نومبر · آج"; Back from Today leaves the app; relaunch opens Today; rotating keeps everything (the state lives in the service, not the activity). Screenshots: `shots/TODAY-1-emulator-*.png`.

### TODAY-2 · Header and day bar
- **Depends on:** TODAY-1, CORE-11
- **Scope:** Greeting with name, app name, settings button hidden (phase 2). Day bar: previous arrow (wired in PAST-1), date "ہفتہ، 28 نومبر · آج", next arrow greyed.
- **Test:** Screenshot vs `Main.dc.html`; arrows point the right way in RTL; date matches the debug clock.
- **Result (7 Dec, emulator-5562):** Header: greeting (13 sp, muted) and app name (22 sp bold) on the right; the settings button is in the layout but `gone` until phase 2. Day bar: a white card with a 1 dp border and 14 dp corners; previous-day chevron on the right pointing right, next-day chevron on the left pointing left (explicit drawables, not auto-mirrored, since the layout is always RTL); arrows are ink when enabled and `outline` grey when not, driven by `CanGoBack`/`CanGoForward`. Date "ہفتہ، 28 نومبر · آج" from the debug clock. `includeFontPadding="false"` on these Nastaliq texts brings the day bar to 48 dp (artboard 48–50) with nothing clipped; the header is still taller than the artboard (88 vs about 65 dp) because Nastaliq's own line box is taller than the CSS line-height. Screenshots: `shots/TODAY-2-emulator-week.png` (previous active), `…-first-day.png` (both grey).

### TODAY-3 · Checkpoint track custom view
- **Depends on:** UI-1, SET-4
- **Scope:** A custom `View` subclass that draws the track in `OnDraw` (like overriding `OnPaint` in WinForms), from the `DayProgress` contract (UI-1): right-to-left, 36 px nodes, current 44 px with ring, fill to current, status icons. Reused by the hero and PAST-1; WID-8 reuses its drawing code to make a bitmap.
- **Test:** A debug gallery screen shows the five track scenarios from UI-2 (Asr current, gap, excused, after midnight, all done); screenshots match the artboards.
- **Result (7 Dec, emulator-5562):** `Views/CheckpointTrack.cs`: `CheckpointTrackPainter` draws onto any `Canvas` (so WID-2/WID-8 can paint a bitmap with the same code), and `CheckpointTrackView` (`com.usamaaziz.merinamaz.CheckpointTrackView`, usable in XML) wraps it with `Progress` and `ShowLabels`. Geometry and colours follow the Main artboard: 52 dp columns edge to edge with Fajr on the right, a 4 dp track filled from Fajr to `FillsTo`, 36 dp nodes with a 2 dp hero-coloured border, an upcoming node with a 45% white outline, and the current node at 44 dp with a 3 dp mint ring and a 5 dp halo (white with a teal dot while Current, or its status colour and icon once recorded or missed). The tick, clock and cross icons come from the artboard's SVG paths. Excused days are all grey with no icons and dimmer names. The view leaves 3 dp above and below for the halo, which overflows as a CSS box-shadow in the artboard. A Debug-only `TrackGalleryActivity` (`am start -n com.usamaaziz.merinamaz/.TrackGalleryActivity`) shows asr-current, gap, excused, after-midnight, all-done and isha-recorded, each with and without names: `shots/TODAY-3-emulator-gallery-1.png`, `-2.png`.

### TODAY-4 · Hero card
- **Depends on:** TODAY-3, UI-2
- **Scope:** "موجودہ نماز" / "اگلی نماز" / "مکروہ وقت" states, prayer name, range, countdown, makrooh badge, track.
- **Test:** With the debug clock at 10 times (one per Moment state, plus end-of-Asr badge and excused), screenshot each; text and colours match the PRD widget table.
- **Result (7 Dec, emulator-5562):** `Views/HeroCardView.cs` + `layout/view_hero.xml` (`com.usamaaziz.merinamaz.HeroCardView`, `Bind(DayView)`), placed on Today. In a window: "موجودہ نماز" (or "موجودہ وقت" on an excused day), the name at 28 sp, the range, and "ختم ہونے میں" plus the countdown; the amber "مکروہ وقت" badge sits beside the name in the last 15 minutes of Asr. Undrawn states (open decision 7) follow the same pattern: sunrise/zawal show "طلوعِ آفتاب"/"زوال" over "مکروہ وقت" with the period's range; the gap shows "اگلی نماز", ظہر and "شروع ہونے میں"; after midnight shows "وقت ختم", عشاء and "فجر شروع ہونے میں". Negative margins around the title and countdown pull Nastaliq's tall line boxes closer without clipping; the hero is still about 225 dp against the artboard's ~196. The track now insets 2 dp at each end so the current node's halo isn't cut. A Debug-only `HeroGalleryActivity` shows 11 states (Fajr, sunrise makrooh, gap, zawal makrooh, Zuhr, Asr, Asr + badge, Maghrib, Isha, after midnight, excused): `shots/TODAY-4-emulator-gallery-1…5.png`, plus Today itself in `asr-makrooh`: `shots/TODAY-4-emulator-today-asr-makrooh.png`. Live countdown refresh comes in TODAY-8.

### TODAY-5 · Prayer rows
- **Depends on:** UI-2, SET-4
- **Scope:** Five fixed rows (no RecyclerView needed for five items): status dot, name, range, and per status: Current → "نماز ادا کی" button; Missed → chip + outlined "ادا کر لی"; recorded → chip + "واپس"; Upcoming → "باقی" chip. Touch targets ≥ 44 px.
- **Test:** After `seed week`, set the clock to show each status at least once; screenshot vs the Design Spec's status table.
- **Result (7 Dec, emulator-5562):** `Views/PrayerRowView.cs` + `layout/view_prayer_row.xml`: status dot, name (17 sp bold) and range on the right; on the left the control `PrayerRow.Action` names: teal "نماز ادا کی" pill (44 dp), status chip + outlined "ادا کر لی" (40 dp), status chip + underlined "واپس" (44 dp touch target), or the chip alone. Row fill, border (2 dp on the current row), dot and chip colours come from each status set in `colors.xml`, drawn as shapes in code so one layout serves all six statuses; excused rows use the excused name colour and 58 dp height. "آج کی نمازیں" heads five fixed rows added in `MainActivity`. Taps raise `ActionTapped` (only for the action the row shows); TODAY-6/7 wire them. Screenshots for asr-current (on time, missed, current, upcoming), after-midnight (qaza, Isha missed and current), excused and all-done: `shots/TODAY-5-emulator-*.png`. Rows are about 80 dp tall against the artboard's 62 (Nastaliq line height again).

### TODAY-6 · Record a prayer
- **Depends on:** TODAY-5, UI-2
- **Scope:** Tap on Current → OnTime instantly. Tap "ادا کر لی" on Missed → dialog "وقت پر پڑھی یا قضا؟" → OnTime or Qaza. Saved via `IDayService` (in memory in the fake until WIRE-1); hero, rows and widgets refresh.
- **Test (on phone):** Inside Asr, tap → green, no dialog. Clock at 20:00, tap missed Zuhr → dialog → "قضا" → yellow. (Surviving a force-stop is checked in WIRE-4, once storage exists.) Upcoming rows do nothing.
- **Result (7 Dec, emulator-5562):** Row taps call `IDayService.Record(prayer)`; when it answers `NeedsOnTimeOrQazaAnswer` the screen shows `LatePrayerSheet` (a bottom-pinned platform `Dialog` over a 45% scrim, per the artboard: "{نماز} کب پڑھی؟", "{نماز} کا وقت {end} پر ختم ہو گیا تھا", "وقت پر پڑھی" / "قضا پڑھی" / "منسوخ") and records with the answer. `Changed` redraws hero and rows. The sheet reopens after rotation. Checked: asr-current, tap "نماز ادا کی" on Asr → green with "واپس", no sheet; `advance 4h9m` to 20:00, tap "ادا کر لی" on Zuhr → sheet → "قضا پڑھی" → yellow. Upcoming rows have no control. Font finding: the bundled bold Nastaliq leaves a wide gap inside "پڑھی" (between ڑ and ھی) while regular shapes it correctly, so the sheet title is regular weight for now. Screenshots: `shots/TODAY-6-emulator-*.png`. Surviving a force-stop waits for storage (WIRE-4).

### TODAY-7 · Undo
- **Depends on:** TODAY-6
- **Scope:** "واپس" removes the record. Current prayer → back to Current; earlier → back to Missed.
- **Test:** Both cases on the phone; persistence is checked in WIRE-4.
- **Result (7 Dec, emulator-5562):** "واپس" calls `IDayService.Undo(prayer)`; `Changed` redraws. In asr-current: record Asr, then "واپس" on Asr → back to Current with "نماز ادا کی"; "واپس" on Fajr → Missed with "ادا کر لی". Screenshots: `shots/TODAY-7-emulator-before-undo.png`, `…-after-undo.png`. Persistence waits for WIRE-4.

### TODAY-8 · Live refresh and rollover at Fajr
- **Depends on:** TODAY-4, UI-1
- **Scope:** While Today is visible, a UI-thread timer (`Handler.PostDelayed`, similar to a `DispatcherTimer`) refreshes at each minute and at the next boundary (the view model carries `NextRefreshAt`); refresh on `OnResume`; stop in `OnPause`.
- **Test:** Debug clock 30 s before sunset: countdown changes, then Asr turns Missed/green and Maghrib becomes current without reopening. Clock 30 s before Fajr: the day switches and the date changes.
- **Result (7 Dec, emulator-5562):** While Today is resumed, a main-looper `Handler` redraws at `WidgetRefresh.DelayAfter(day)` (the next whole minute or `NextRefreshAt`, whichever is first: the same rule as the widgets) plus 50 ms; every redraw (tick, `OnResume`, `Changed`) reschedules, and `OnPause` cancels. Checked: `asr-makrooh` + `advance 8m30s` (17:02:30), left open: 33 s later Asr is red and Maghrib current with "1 گھنٹہ 26 منٹ"; `after-midnight` + `advance 4h41m30s` (05:11:30): 33 s later the date is "اتوار، 29 نومبر · آج" with Fajr current. Screenshots: `shots/TODAY-8-emulator-*.png`. Known nit: with a boundary that isn't on a whole minute (the fake's Islamic midnight is 23:07:30) the countdown text can lag its rounding by up to 30 s; real times are whole minutes.

### TODAY-9 · Islamic midnight to Fajr
- **Depends on:** TODAY-6
- **Scope:** Between Islamic midnight and Fajr, Today shows the previous date and Isha. Unrecorded Isha shows red and is still recordable via the question.
- **Test:** Clock 00:30: previous date shown, Isha red, tap → question → green/yellow. Clock at Fajr: new day, yesterday's Isha no longer editable.
- **Result (7 Dec, emulator-5562):** No new code: the service keeps the previous prayer day until Fajr (UI-1/UI-2), and TODAY-4…8 draw it. `after-midnight` (00:30 on 29 Nov): day bar "ہفتہ، 28 نومبر · آج", hero "وقت ختم · عشاء" with "فجر شروع ہونے میں 4 گھنٹے 42 منٹ", Isha red and in focus; "ادا کر لی" → "عشاء کب پڑھی؟" → "وقت پر پڑھی" → green. `advance 4h42m` to 05:12: Today is 29 Nov with Fajr current and every other prayer upcoming, so 28 Nov's Isha can no longer be changed from Today (the service's contract tests also cover `GetDay` being read-only; PAST-1 shows it). Screenshots: `shots/TODAY-9-emulator-*.png`.

### TODAY-10 · Excused-day rendering
- **Depends on:** TODAY-5
- **Scope:** If the day is excused: grey rows, "عذر" chip, no buttons, grey track, footer line. No way to mark it in v1 (phase 2); set via a UI-3 scenario only. Never shown for a male profile.
- **Test:** `--es excused <today>` on a female seed → matches `ExcusedDay.dc.html`; on a male seed it has no effect.
- **Result (7 Dec, emulator-5562):** Grey rows with the "عذر" chip and no buttons, the grey track and the "موجودہ وقت" hero come from the statuses (TODAY-3…5); this adds the footer "آج کا دن عذر کے طور پر نشان زد ہے" with an outlined "ہٹائیں" (calls `SetExcused(false)`) and hides "آج کی نمازیں", as in `ExcusedDay.dc.html`. `DebugReceiver` gains `--es excused today|off|yyyy-MM-dd` (`FakeDayService.SetExcusedDay`, shown only for a woman's profile). Checked: `--es scenario asr-current --es excused today` (male) → normal Today; `--es scenario female` → the excused layout; "ہٹائیں" → back to Fajr green, Zuhr red, Asr current. Screenshots: `shots/TODAY-10-emulator-*.png`.

---

## M4 · Widgets on fake data

> Design gaps: sunrise/zawal makrooh states and the compact widgets' makrooh, gap and excused states aren't drawn. Each widget task derives them from the main widget's rules; screenshots go to Usama for a quick OK. The 'debug-clock states' in these tests are UI-3 scenarios until WIRE-3.

### WID-1 · Widget refresh scheduler
- **Depends on:** SPK-2, UI-2
- **Scope:** `WidgetScheduler`: one non-wakeup exact alarm at the next minute or at the view model's `NextRefreshAt`, whichever comes first (the fake supplies it now; the real boundary calculator arrives in WIRE-2); each firing updates every placed widget and reschedules. Reschedule on `BOOT_COMPLETED`, `TIME_SET`, `TIMEZONE_CHANGED`, `MY_PACKAGE_REPLACED`, and when the first widget is added; cancel when the last is removed.
- **Test (on phone):** `dumpsys alarm` shows exactly one pending alarm for the app; restart the phone → alarm present again without opening the app; change the phone time manually → widget corrects within a minute; screen off 10 min, then on → widget current within seconds.
- **Result (7 Dec, emulator):** `Widgets/WidgetScheduler.cs`: `RefreshAll` sends every placed widget (found with `GetInstalledProvidersForPackage`, so new widget classes need no list) the launcher's own update broadcast, then `ScheduleNext` books one `SetExact(Rtc)` at "real now + `WidgetRefresh.DelayAfter(view)`" (Core, unit-tested: next whole minute or `NextRefreshAt`, measured on the service's clock so debug clock shifts work). Triggers: the tick, `BOOT_COMPLETED`, `TIME_SET`, `TIMEZONE_CHANGED`, `MY_PACKAGE_REPLACED`, a widget kind's first add (`OnEnabled`) and last removal (`OnDisabled`), and every process start (a force-stop cancels alarms). Every widget derives from `AppWidget`. Checked: one pending alarm with `exactAllowReason=policy_permission`; a refresh each minute; `cmd alarm set-time` ±2.5 h and `set-timezone` rebook at once; `adb install -r` rebooks via `MY_PACKAGE_REPLACED`; removing one of two widgets keeps the alarm, removing the last cancels it; adding one books it. `BOOT_COMPLETED` was seen once (Android 15+ sends it when an app leaves the stopped state) but not after a real restart, which is left for the phone. Screen-off behaviour is SPK-2's.

### WID-2 · Main widget 4×2
- **Depends on:** SPK-1, WID-1, UI-2
- **Scope:** Provider with a fixed `Name`, layout per the Widget artboard using SPK-1's sizes; all states: in window, end-of-Asr badge, sunrise/zawal makrooh, gap, after midnight, excused. Nodes are ImageViews with tinted drawables.
- **Test:** Place it on the home screen; step the debug clock through every state; screenshot each and compare with `Widget.dc.html`; the excused state shows plain grey nodes with no label or icon.
- **Result (7 Dec, emulator):** `Widgets/MainWidget.cs` (provider `com.usamaaziz.merinamaz.MainWidget`). Because widget layouts can't use our font (SPK-1), the layout is just the teal card and one `ImageView`, and `MainWidgetRenderer` draws everything into one bitmap: the text with `WidgetText` (Nastaliq, sp sizes, RTL) and the track with Today's `CheckpointTrackPainter`, so the nodes aren't separate ImageViews as first planned. Lines use ink-sized boxes rather than the artboard's CSS line heights, which let عصر's tail run into the time range. If the drawing doesn't fit the size the launcher gives (Pixel: 275 × 189 dp, so scale 0.95 at 100% font size, 0.64 at 200%), it is scaled down as a whole. The top half's text per moment (`WidgetMoment`) matches Today's hero card, including the states the artboard doesn't draw: sunrise/zawal ("طلوعِ آفتاب"/"زوال", title "مکروہ وقت", the period, "ختم ہونے میں") and after midnight ("وقت ختم", عشاء, "فجر شروع ہونے میں"). Screen readers get one description of the whole widget. One 773 × 531 px bitmap is 1.65 MB per update, fine. The tap opens the app (WID-3 adds the focus), and `DayService.Changed` already redraws every widget (most of WID-4).

### WID-3 · Widget tap opens Today focused
- **Depends on:** WID-2, TODAY-5
- **Scope:** PendingIntent to Today with the current prayer as an extra; Today scrolls to and highlights that row. Works whether the app is running or not.
- **Test:** Kill the app (`am force-stop`), tap widget → Today opens with the current row highlighted; repeat while the app is open in the background.
- **Result (7 Dec, emulator):** `Widgets/WidgetLaunch.cs`: the tap's PendingIntent opens `MainActivity` (`NewTask | ClearTop | SingleTop`) with the prayer the widget is about (the window's prayer; Zuhr in the gap and at zawal; Isha after midnight; none at sunrise). Today reads it in `OnCreate` (not after a rotation) or `OnNewIntent`, prefers its own `CurrentRow` (the extra can be a minute old), scrolls the row to a third of the way down and fades it in from 35% once. Checked: the process killed in the background (`am kill`), tap → Today opens on Asr's row; app in the background on `after-midnight`, tap → Today scrolls to Isha at the bottom. **`am force-stop` can't pass:** a force-stop makes Android cancel the app's PendingIntents and alarms, so the widget ignores taps until the app is opened again (then the next tick repaints it within a minute). Worth noting if One UI's "Deep sleeping apps" does the same; that's with the phone checks.

### WID-4 · Push app changes to widgets
- **Depends on:** WID-2, TODAY-6
- **Scope:** After record, undo, profile or excused changes, update every placed instance of all five providers immediately.
- **Test:** Record in the app, press Home → widget already shows the new colour (no one-minute delay).
- **Result (7 Dec, emulator):** landed with WID-2: `MainApplication` subscribes `DayService.Changed` to `WidgetScheduler.RefreshAll`, which redraws every placed widget of every provider (found by asking the system, so WID-5…8 are covered with no list) and rebooks the refresh. Checked: on `asr-current`, tap "نماز ادا کی" on Asr, press Home → the widget's Asr node is already green; tap "واپس" → back to current (`docs/widgets/wid-4-record-undo.png`; logcat shows the "day changed" redraw within the tap). Excused on/off and scenario switches go through the same event (seen in WID-2's screenshots); profile changes will too once ONB-1 calls `SaveProfile`.

### WID-5 · Compact A: segmented bar 4×2
### WID-6 · Compact B: name pills 4×2
### WID-7 · Compact C: mini dots 4×1
- **Depends on:** WID-2 (shared binder code), SPK-1 for C
- **Scope:** Each a separate provider (fixed `Name`) and layout per `WidgetCompact.dc.html`, sharing one "bind from DayService view model" helper with WID-2. All states as in WID-2.
- **Test (each):** Place on the home screen; the same 6 debug-clock states as WID-2; screenshots; no Nastaliq clipping in C at 84 px tall at default and largest font size.
- **Result WID-5 (7 Dec, emulator):** `Widgets/SegmentWidget.cs` (`com.usamaaziz.merinamaz.SegmentWidget`, picker name "میری نماز · پٹی" until WID-9). Every widget now derives from `BitmapWidget` (one shared `widget_bitmap` layout, card colour swapped per widget, tap to Today) and the compact ones share `CompactParts`: status colours (current white, upcoming white 20%, excused grey), the title line, the caption-over-countdown block, and `Frame`, which centres the artboard-height design (140 dp here) in a taller widget or scales it down to fit. Derived where the artboard shows only Asr: the end-of-Asr "مکروہ وقت" badge takes the range's place; in the gap and after midnight the countdown keeps its caption; excused days are plain grey bars with lighter names.
- **Result WID-6 (7 Dec, emulator):** `Widgets/PillsWidget.cs` (`com.usamaaziz.merinamaz.PillsWidget`, "میری نماز · نام" until WID-9). Finished prayers are pills in their status colour with white names; the current one is white with a teal bold name and a 3 dp mint ring; upcoming ones are outlined at white 35%; an excused day is all grey. The countdown ends in "باقی" while a window or makrooh period is ending; in the gap and after midnight it gets its caption instead, smaller and muted ("شروع ہونے میں 3 گھنٹے 20 منٹ"), since "باقی" would read as time left. The end-of-Asr badge takes the range's place, as on A.
- **Result WID-7 (7 Dec, emulator):** `Widgets/DotsWidget.cs` (`com.usamaaziz.merinamaz.DotsWidget`, 4×1, "میری نماز · نقطے" until WID-9). The prayer with its range (or the end-of-Asr badge) below it on the right, the countdown under its caption on the left, and the dots in between: 12 dp in status colours, upcoming ones hero-coloured with a white-45% border, the current one 16 dp white with a 3 dp mint ring; the line fills white from Fajr to the current prayer (not on an excused day, which is all grey). The dots get at least 100 dp; on the Pixel's 275 dp-wide 4×1 that scales the drawing a little rather than squeezing them. Pixel gives the 4×1 86 dp of height (the artboard's 84); nothing clips at 100% or 200% font size, where the drawing scales down to fit (`docs/widgets/wid-7-font-200.png`).

### WID-8 · Compact D: square ring 2×2
- **Depends on:** WID-2, TODAY-3
- **Scope:** Ring arcs drawn to a `Bitmap` with the TODAY-3 drawing code and set via `SetImageViewBitmap`; keep the bitmap small (RemoteViews are sent across processes and have a size limit). Prayer name and countdown in the centre as text.
- **Test:** Same 6 states; the current arc is white; no crash after 30 minutes of updates (check logcat for `TransactionTooLargeException`).
- **Result (7 Dec, emulator):** `Widgets/RingWidget.cs` (`com.usamaaziz.merinamaz.RingWidget`, 2×2, "میری نماز · دائرہ" until WID-9). The arcs are the artboard's SVG geometry drawn with `Canvas.DrawArc` (r 64 in a 160 viewBox at 150 dp, 9-unit round caps, 62-unit arcs starting at −82°, −10°, 62°, 134°, 206°), coloured like the other compact widgets: current white, upcoming white 20%, excused all grey. TODAY-3's painter draws a straight track, so it isn't reused here. The prayer and countdown sit in the centre; each line shrinks to the hole's chord at its height (measured by ink, since Nastaliq swashes go past the advance), which matters for "مکروہ وقت". Derived: the current arc is amber in the last 15 minutes of Asr; in the gap and after midnight a small caption sits above the countdown. The bitmap is square (the design's size), about 0.5 MB on the emulator. 41 minutes of minute ticks with seven widgets placed (all five kinds plus spikes): no `TransactionTooLargeException`, no crash.

### WID-9 · Widget picker polish
- **Depends on:** WID-5 to WID-8
- **Scope:** Urdu names and descriptions in the widget picker, preview images/layouts, min/target sizes and resize rules for each; before onboarding, every widget shows "ایپ کھولیں" and opens the app.
- **Test:** The picker lists five widgets with previews; each lands at its intended size on One UI; `pm clear` the app → widgets show the placeholder.
- **Result (7 Dec, emulator):** The picker lists "میری نماز — 5 widgets", each with its Urdu name, size (4×2, 4×1, 2×2) and an Urdu description (`android:description`, Android 12+). The previews are PNGs in `drawable-nodpi` drawn by the real widgets on the asr-current sample, so they show Nastaliq; a preview layout would be inflated by the launcher and fall back to Naskh. Regenerate them with the Debug-only `WidgetDebugActivity --es previews 1` (it also pins widgets: `--es pin RingWidget`). Each widget can be resized smaller than its cells (the drawing scales). With no profile, every widget shows "میری نماز / ایپ کھولیں", and the tap opens the app, which starts onboarding. Every process start now redraws all widgets (`RefreshAll`, was `ScheduleNext`), which also repairs them after a force-stop or a data wipe. **`pm clear` limit:** clearing data also force-stops the app, so Android drops its alarms and tap targets and runs none of its code; the widgets keep their last picture until the app is opened, then show the placeholder (`shots/WID-9-emulator-pm-clear.png`). The SPK-1/SPK-2 spike code and resources are removed.


### WID-10 · 1×1 time-left ring
- **Depends on:** WID-9 (shared `BitmapWidget`, previews)
- **Design:** `designs/…/WidgetSmall.dc.html` drew three 1×1 options (E1 mini ring, E2 name + time + dots, E3 time-left ring) and three 2×1 options (F1–F3). Usama picked **E3** on 7 Dec and skipped the 2×1 for now.
- **Scope:** A sixth widget, 1×1: one ring that empties as the current window runs out, with the prayer name and a short countdown inside. It shows urgency, not the day's five prayers (the other widgets do that).
- **Test:** Place it on the emulator; every fake scenario at 100% and 200% font size, nothing clipped; the minute tick moves the countdown; the tap opens Today; the placeholder before onboarding; the picker preview shows Nastaliq.
- **Result (7 Dec, emulator-5572, Pixel launcher):** `Widgets/TimeLeftWidget.cs` (`com.usamaaziz.merinamaz.TimeLeftWidget`, "میری نماز · باقی وقت", 1×1). Core gains `Moment.FractionLeft` (the share of the running window or makrooh period left; null in the gap and after midnight) and `UrduFormat.ShortCountdown` ("1:12" from an hour up, "9 منٹ" under an hour, rounded up like `Countdown`), both unit-tested. The arc starts at twelve o'clock and runs anticlockwise, so its end moves clockwise to the top as time passes. States: white arc in a window; amber arc and countdown in the last 15 minutes of Asr; "مکروہ وقت" (shrunk to fit the hole) with an amber arc at sunrise and zawal; a grey arc on an excused day; in the gap an empty ring with Zuhr and a muted countdown to its start; after midnight an empty ring, عشاء in light red (`widget_title_missed`) if missed, and "وقت ختم" instead of a countdown. A 1×1 cell is not square (the Pixel gives about 60 × 92 dp), so the widget's own background is clear and the bitmap draws a square card with 20 dp corners on the cell's short side, scaled up or down to fill it; the "ایپ کھولیں" placeholder keeps the normal card (`PlaceholderBackground`). The text block is fitted to the ring's hole by ink: the title shrinks alone when it is too wide ("مکروہ وقت"), and both lines shrink together when the block is too tall (large font sizes). Checked: all nine scenarios at 100% and 200% (`docs/widgets/wid-10-states.png`), the countdown going from 1:12 to 1:11 on the minute tick, the tap opening Today, and the placeholder (`docs/widgets/wid-10-placeholder-tick.png`); the pin sheet shows the new preview. Not checked: One UI's cell size and corner clipping (Samsung pass).

---

## M5 · Onboarding and Past days on fake data

### ONB-1 · Onboarding
- **Depends on:** TODAY-1, UI-2
- **Scope:** Per `Onboarding.dc.html`: name field (trimmed, non-empty, sensible max length), مرد/عورت toggle with the "can't be changed" note, Okara/Karachi footer, "شروع کریں" enabled only when both are set. Saves the profile once, opens Today, and removes onboarding from the back stack.
- **Test:** `adb -s $S shell pm clear com.usamaaziz.merinamaz` → launch shows onboarding; Urdu keyboard input works; Back from Today exits the app instead of returning to onboarding; relaunch goes straight to Today (the fake keeps the profile in memory, so the relaunch check is repeated in WIRE-4).
- **Result (7 Dec, emulator-5562):** `OnboardingActivity` + `activity_onboarding.xml` per the artboard: logo tile (`ic_logo_track` vector), "خوش آمدید", name field (56 dp, trimmed, at most 30 characters via an input filter, RTL), مرد/عورت toggles (selected: teal border on the pale teal fill) with "یہ بعد میں تبدیل نہیں ہو سکتا", the Okara/Karachi footer and "شروع کریں" (grey until enabled). Nothing is pre-selected for gender (the artboard pre-selects مرد) because it can't be changed later. Saving calls `SaveProfile` and opens Today in a fresh task. `MainApplication` now starts the fake empty, like a fresh install (no profile, the real date and time on the fake timetable), instead of `asr-current`, so `pm clear` shows onboarding. Checked: `pm clear` → onboarding with "شروع کریں" disabled; name + مرد → enabled; tap → Today for 7 Dec; Back leaves the app; relaunch opens Today. Typing in Urdu can't be driven over adb (`input text` is ASCII only), so the Urdu keyboard check is left for the phone; a Latin name was used here. Screenshots: `shots/ONB-1-emulator-*.png`. The relaunch-after-process-death check is repeated in WIRE-4.

### ONB-2 · Suggest adding the widget
- **Depends on:** ONB-1, WID-2
- **Scope:** After setup, offer to pin the main widget with `AppWidgetManager.RequestPinAppWidget` (Android's "add to home screen" prompt).
- **Test:** After onboarding, the One UI pin dialog appears and adding it places the main widget; declining leaves Today working.
- **Result (7 Dec, emulator-5562, Pixel launcher):** Onboarding hands Today a `suggest_widget` extra; Today, once drawn, calls `AppWidgetManager.RequestPinAppWidget` for `MainWidget` (skipped if the launcher can't pin or a main widget is already placed; not repeated on rotation). Checked after a fresh install: the system "Add to home screen" sheet appears; "Add" places the main widget (`dumpsys appwidget` shows it on the launcher host); "Cancel" leaves Today working and the sheet doesn't return on rotation. The sheet's preview is the app icon until WID-9 adds widget previews. One UI's version of the dialog is for the Samsung pass. Screenshots: `shots/ONB-2-emulator-*.png`.

### ONB-3 · Show every widget in onboarding
- **Depends on:** ONB-2, WID-9, WID-10, NTF-7
- **Scope:** Asked by Usama on 12 Dec 2026. A third onboarding step, after the notification step, shows all six widgets with their previews, each with its own "لگائیں" button that opens Android's "Add to home screen" sheet. It replaces ONB-2's automatic sheet for the main widget on Today. Layout options: `docs/widgets/onb-3-design-options.png` (option A built).
- **Test (emulator):** fresh install → all six are shown; "Cancel" changes nothing; "Add to home screen" places the widget and its button becomes "لگا دیا"; "آگے بڑھیں" and Back both open Today; nothing clips at 200% font size.
- **Result (12 Dec, emulator-5560, Pixel launcher):** `WidgetStepActivity` + `activity_widget_step.xml`, with the picker's preview images (WID-9), so there is one set to maintain. "آگے بڑھیں" is fixed at the bottom. A widget that is already placed shows "لگا دیا" from the start (checked when the step gets the focus back from the sheet). A launcher that can't pin widgets skips the step. Landscape uses wider side margins (`values-land`), so previews stay near their real size. All six were added from this screen. One UI's version of the sheet is for the Samsung pass. Screenshots: `shots/ONB-3-emulator-*.png`.

### PAST-1 · Past day screen
- **Depends on:** TODAY-5, UI-2
- **Scope:** Previous/next arrows and swipe; lock banner "پچھلے دن صرف دیکھے جا سکتے ہیں"; hero becomes "دن کا خلاصہ" with "5 میں سے N وقت پر" and a full track; rows show chips only.
- **Test:** With the "week of history" scenario, go back 7 days and forward to today; counts match the seed; no record/undo buttons on past days; next arrow greyed on today.
- **Result (7 Dec, emulator-5562):** Today's screen shows a past day too (one activity, as planned): `_shownDate` (kept across rotation) picks `GetDay(date)` over `GetToday()`, and falls back to today if the date is today or out of range. The day bar's arrows and a horizontal fling move by one day (RTL: a finger moving left brings in the previous day, as the previous-day arrow on the right suggests); a widget tap always returns to today. A past day shows the lock banner "پچھلے دن صرف دیکھے جا سکتے ہیں", the hero as "دن کا خلاصہ" with "5 میں سے N وقت پر" over a full track, "نمازیں" (not "آج کی نمازیں") as the section title, and chips only. Checked with `week`: back 7 days, on-time counts 5, 4, 0, 1, 3, 3, 5 for 27…21 Nov match the seed; no record/undo control on any past day; the previous arrow is grey on 21 Nov; forward to today greys the next arrow; swipes move both ways. Screenshots: `shots/PAST-1-emulator-*.png`.

### PAST-2 · History bounds and excused past days
- **Depends on:** PAST-1, TODAY-10
- **Scope:** Can't go earlier than the onboarding date (proposal). Excused past days render grey.
- **Test:** The previous arrow is disabled on the first day; an excused day in the scenario shows grey with the عذر chip.
- **Result (7 Dec, emulator-5562):** The bound is the profile's `FirstDay` (open decision 6), enforced by the service (`CanGoBack`, `GetDay` throws before it) and shown by the greyed previous arrow (checked in PAST-1 on 21 Nov). An excused past day renders like an excused today minus the footer: grey rows with "عذر" chips, a grey track, and the summary reads "عذر" instead of "5 میں سے 0 وقت پر". Checked: `week` + `female`, back to 24 Nov → excused layout; `male` on the same day → normal day, "5 میں سے 1 وقت پر". Screenshots: `shots/PAST-2-emulator-*.png`.

---

## M6 · Core engine (backend)

> All pure C#, tested with xUnit on the Mac. CORE-7, CORE-8, CORE-10 and CORE-12 produce the UI-1 contract types, so the screens need no changes when they are wired in.

### CORE-1 · Decide: existing C# Adhan port or own port
- **Depends on:** SET-2
- **Scope:** Timeboxed (half a day). Look for maintained C# ports of Adhan; judge licence, last activity, `net10.0` compatibility, Karachi + Standard Asr support, test coverage. If none is good, port only the needed astronomy (sun declination, equation of time, hour angle) into Core.
- **Test:** Decision written into `CLAUDE.md` → Decisions with the reason. No code yet.
- **Result (7 Dec):** Own port, from adhan-js. Candidates checked on NuGet and GitHub: `Adhan` 0.9.0 (the only C# Adhan port: a single-release fork, Feb 2025, of davidpet86/adhan-csharp, last changed 2019; MIT; netstandard2.1; UTC `DateTime` API), `PrayerTimePlus` 0.3.0 (new, 159 downloads, one author), and several ports of praytimes.org (`PrayerTimes.Library`, `PrayTimes`, `PrayerTimesManager`), none actively maintained or tested against published timetables. adhan-js (MIT, v4.4.6, Aug 2026, commits this week) is the maintained reference and has shared test timetables. Decision and reasons in `CLAUDE.md` → Decisions. Noted for CORE-4: Karachi in Adhan adds 1 minute to Zuhr, and times round to the nearest minute.

### CORE-3 · Okara reference timetable fixtures
- **Depends on:** CORE-2
- **Scope:** Expected Fajr, sunrise, Zuhr, Asr (Standard), Maghrib, Isha for Okara on at least 14 dates: both solstices, both equinoxes, the 1st of every month, and 28 Nov (design sample). Source must use Karachi 18°/18° with Standard (not Hanafi) Asr; record the source in the fixture file. Store as CSV/JSON in the test project.
- **Test:** A test loads the fixture and asserts 14+ rows parse. Source and any known per-prayer offsets documented.
- **Result (7 Dec):** `MeriNamaz.Core.Tests/Fixtures/okara-timetable.csv`, 17 days of 2026 (the 1st of every month, both equinoxes, both solstices, 28 Nov) with Fajr, sunrise, Dhuhr, Asr, Maghrib, Isha and Islamic midnight, from the AlAdhan API with Karachi 18°/18° (method 1), Standard Asr (school 0) and midnight halfway from sunset to Fajr (midnightMode 1) at 30.81° N, 73.45° E, Asia/Karachi. AlAdhan is PrayTimes-based, so it's independent of the Adhan code CORE-4 ports. Expected differences, documented in the file: AlAdhan's Dhuhr is solar noon while Adhan's Karachi adds 1 minute; rounding may differ by a minute. `OkaraTimetable.Load()`/`.Rows` feed CORE-4's theories. Tests: the required dates are present, and each day's times run in order. For 28 Nov the real times are Fajr 5:19, sunrise 6:43, Dhuhr 11:54, Asr 2:46, Maghrib 5:04, Isha 6:29, midnight 11:12 (the fake's sample times are close but not equal).

### CORE-4 · Daily prayer-time calculation
- **Depends on:** CORE-1, CORE-2, CORE-3
- **Scope:** `PrayerTimeCalculator.For(DateOnly date) → DailyTimes` (Fajr, sunrise, solar noon/zawal, Zuhr start, Asr, sunset/Maghrib, Isha), as `DateTimeOffset` in +05:00.
- **Test:** Theory over every fixture row: each time within ±1 minute (±2 for Fajr/Isha if the source rounds differently; document it). Also: times strictly increase through the day for all 365 days of 2027.
- **Result (7 Dec):** `MeriNamaz.Core/Engine/`: `Astronomy.cs` (a port of adhan-js's solar coordinates, transit, corrected hour angle and Asr; MIT notice in `docs/licenses/`) and `PrayerTimeCalculator.For(date) → DailyTimes` (Fajr, sunrise, solar noon, Zuhr = noon + 1 min, Asr, Maghrib, Isha as +05:00 instants, rounded to the minute the way Adhan does). Against the 17 reference days: Fajr, sunrise, noon, Maghrib and Isha match AlAdhan exactly on every day; Asr differs by up to 2 minutes, seasonally. A direct solution of the shadow rule (sun altitude recomputed every 5 s) agrees with the port to within 35 s on six dates, so AlAdhan is the one that drifts, and the theory allows Asr ±2 (documented in the fixture). Also: all 365 days of 2027 run in order with sane twilight and day lengths, results are whole minutes on the right date, and the machine's time zone doesn't change them. 28 Nov 2026: Fajr 5:19, sunrise 6:43, Zuhr 11:55, Asr 2:45, Maghrib 5:04, Isha 6:29.

### CORE-5 · Islamic midnight and the prayer day
- **Depends on:** CORE-4
- **Scope:** Islamic midnight = sunset + (next day's Fajr − sunset) / 2. `PrayerDay` = Fajr(date) up to Fajr(date+1), identified by `date`. `PrayerDay.For(DateTimeOffset now)`.
- **Test:** 00:30 and 1 min before Fajr belong to the previous date's day; exactly at Fajr belongs to the new day; midnight value checked by hand for two fixture dates; 31 Dec → 1 Jan and 28 Feb → 1 Mar rollovers.
- **Result (7 Dec):** `Engine/PrayerDay.cs`: `PrayerDay(Date, Times, NextFajr, IslamicMidnight)` with `Start`/`End`/`Contains` (half-open, Fajr to next Fajr), `PrayerDay.For(DateOnly)` and `PrayerDay.For(DateTimeOffset)` (before that date's Fajr → the previous date). Islamic midnight = sunset + half the night to the next Fajr, rounded to the nearest minute with half a minute rounding up (Adhan's "middle of the night"). Tests: 00:30 and one tick before Fajr belong to the previous date, Fajr itself to the new one; 28 Nov (23:11:30 → 23:12) and 21 Jun (23:19) worked by hand; all 17 fixture days within a minute of AlAdhan's midnight; 31 Dec → 1 Jan, 28 Feb → 1 Mar and the 2028 leap day; consecutive days of 2027 tile with no gap.

### CORE-6 · Prayer windows, makrooh periods and the gap
- **Depends on:** CORE-5
- **Scope:** Windows: Fajr [dawn, sunrise), Zuhr [zawal, Asr), Asr [Asr, sunset), Maghrib [sunset, Isha), Isha [Isha, Islamic midnight). Makrooh (15 min each): sunrise [sunrise, +15), zawal [Zuhr − 15, Zuhr), end of Asr [sunset − 15, sunset). Gap: [sunrise + 15, Zuhr − 15). All intervals half-open `[start, end)`.
- **Test:** For three dates, every boundary checked at −1 s, 0 and +1 s; the windows plus gaps cover the whole prayer day with no overlap except end-of-Asr (Asr + makrooh flag).
- **Result (7 Dec):** `Engine/DayWindows.cs`: from a `PrayerDay`, the five prayer windows (indexer by `Prayer`), the sunrise, zawal and end-of-Asr makrooh periods (15 min each), the gap, and the after-midnight stretch, all half-open `TimeWindow`s; `Segments` lists the nine pieces in order (Fajr, sunrise makrooh, gap, zawal makrooh, Zuhr, Asr, Maghrib, Isha, after midnight) and `SegmentAt(instant)` finds one. Tests on 28 Nov 2026, 21 Jun 2027 and 20 Mar 2027: every boundary at −1 s, 0 and +1 s; the segments tile Fajr to next Fajr with no gap or overlap and none is empty; the end-of-Asr period is the only overlap (inside Asr); every day of 2027 has a gap over 3 hours.

### CORE-7 · "Moment" resolver
- **Depends on:** CORE-6
- **Scope:** `MomentResolver.Resolve(now) → Moment`, producing the UI-1 `Moment` contract, one of: `InWindow(prayer, range, endsIn, makroohBadge)`, `Makrooh(kind, endsIn)`, `Gap(next: Zuhr, range, startsIn)`, `AfterMidnight(Isha, prayerDay, fajrStartsIn?)`. Midnight-to-Fajr countdown follows the open question (default: show the Fajr countdown, behind one constant).
- **Test:** Table-driven theory with one row per state per boundary, e.g. "Asr at sunset − 16 min → InWindow, no badge", "sunset − 15 → InWindow + badge", "sunrise + 5 → Makrooh(sunrise, 10 min)", "00:30 → AfterMidnight, previous date".
- **Result (7 Dec):** `Engine/MomentResolver.cs`: `Resolve(now)` (and the static `Resolve(windows, now)`) maps the `DayWindows` segment at `now` to the UI-1 `Moment`: `InWindow` (with the badge in the end-of-Asr period), `Makrooh(Sunrise|Zawal)`, `Gap(Zuhr)`, `AfterMidnight` with the Fajr countdown behind the one constant `ShowFajrCountdownAfterMidnight` (the fake now reads the same constant). A 19-row theory on 28 Nov 2026 checks each state and countdown at every boundary (sunrise −1/0/+5/+15, Zuhr −16/−15/−1/0, sunset −16/−15/−1/0, midnight −1/0, next Fajr −1, …); 00:30 → `AfterMidnight` on 28 Nov's prayer day with "4 گھنٹے 49 منٹ" to Fajr at 5:19.

### CORE-8 · Prayer status evaluation
- **Depends on:** CORE-6
- **Scope:** `StatusEvaluator.Evaluate(prayer, record?, isExcused, now) → PrayerStatus`, following the PRD's status table.
- **Test:** Theory covering: before window → Upcoming; inside, no record → Current; record OnTime/Qaza → that; window over, no record → Missed; excused day → Excused for all five regardless of records.
- **Result (7 Dec):** `Engine/StatusEvaluator.cs`: `Evaluate(prayer, recorded?, isExcused, windows, now)`: excused → Excused for all five; a record (OnTime or Qaza only; anything else throws) wins; otherwise before/inside/after the window → Upcoming/Current/Missed, half-open. Theory covers every rule from the task, the window boundaries to the tick, and an unrecorded Isha after midnight → Missed.

### CORE-9 · Recording and undo policy
- **Depends on:** CORE-8
- **Scope:** `RecordingPolicy.OnTap(prayer, now) → RecordOnTime | AskOnTimeOrQaza | NotAllowed`, and what an undo returns to. Recording allowed only within the current prayer day (until the next Fajr); never for upcoming prayers; never on past days.
- **Test:** Tap inside window → RecordOnTime; tap Zuhr at 20:00 → Ask; tap Isha at 00:30 → Ask (still the previous day); tap yesterday's Zuhr after Fajr → NotAllowed; tap Maghrib before sunset → NotAllowed; undo of the current prayer → Current; undo of an earlier prayer → Missed.
- **Result (7 Dec):** `Engine/RecordingPolicy.cs`: `OnTap(prayer, recorded?, isExcused, windows, now)` → `RecordOnTime | AskOnTimeOrQaza | NotAllowed` (only on the current prayer day, i.e. `windows.Day.Contains(now)`; never upcoming, already recorded or excused); `CanUndo` (current prayer day, a record, not excused); `AfterUndo` → Current inside the window, Missed after; and `RowActionFor`, the UI-1 `RowAction` from the same rules, so DATA-3 can't drift from them. Every case from the task passes, plus Isha one tick before the next Fajr (still askable) and at it (not allowed), excused days, double records, and a past day with no row actions.

### CORE-10 · Day progress (checkpoint track) model
- **Depends on:** CORE-7, CORE-8
- **Scope:** Builds the UI-1 `DayProgress` contract: five nodes (status, isCurrent) + "fill up to" index, ordered Fajr→Isha (the UI draws it right-to-left).
- **Test:** Asr current, Fajr on time, Zuhr missed → fill to Asr; gap after sunrise → Fajr green, no fill beyond Fajr; excused → all Excused, no fill, no current; after midnight → Isha current/missed, track full.
- **Result (7 Dec):** `Engine/DayProgressBuilder.cs`: `Build(statuses, moment?, isExcused)` → the UI-1 `DayProgress`: excused → all Excused, none current, no fill; past day (no moment) → filled to Isha, none current; today → the current node is the prayer in its window, or Isha after midnight, and the fill reaches it, else stays at Fajr. All four cases from the task pass on real windows and moments (Isha both missed and recorded after midnight), plus a past day.

### CORE-12 · Next refresh boundary
- **Depends on:** CORE-6
- **Scope:** `BoundaryCalculator.Next(now) → DateTimeOffset` returns the next instant the widget state changes (any window or makrooh start/end, Islamic midnight, next Fajr). Feeds `NextRefreshAt` in the real DayService; WIRE-2 hooks it into the widget scheduler.
- **Test:** For a full simulated day stepped every minute, the resolver's `Moment` kind only changes at instants returned by `Next`.
- **Result (7 Dec):** `Engine/BoundaryCalculator.cs`: `Next(now)` is the first of the prayer day's boundaries strictly after `now` (every segment start, the end-of-Asr makrooh start, and the next Fajr). Test: stepping 28 Nov 2026 and 21 Jun 2027 minute by minute from Fajr to the next Fajr, the moment's shape (case, prayer, badge) and the prayer day change only at instants `Next` returned, and every returned instant is a real change (no wasted alarms). Plus spot checks and 00:30 → next Fajr.

---

## M7 · Data model and storage (backend)

> **Proposal (needs your OK):** put the SQLite store in a small 4th project, `MeriNamaz.Data` (`net10.0`, sqlite-net-pcl), so it can be tested by xUnit on the Mac like Core. Core keeps only the `IPrayerStore` interface. If you prefer the 3-project layout, the store lives in the app and is checked on the phone only.

### DATA-1 · Entities and store interface
- **Depends on:** CORE-2
- **Scope:** `Profile` (name, gender, createdAt), `PrayerRecord` (prayerDayDate, prayer, status OnTime/Qaza, prayedAt, recordedAt; unique on date + prayer), `ExcusedDay` (date). `IPrayerStore` interface in Core. No prayer times are stored.
- **Test:** Compiles; an in-memory `FakePrayerStore` in the test project passes the shared contract tests written in DATA-2.
- **Result (7 Dec):** `MeriNamaz.Core/Storage/IPrayerStore.cs`: `IPrayerStore` (profile get/save; records by prayer day or range, save-replaces on day + prayer, delete for undo; excused days get/set) and `PrayerRecord(PrayerDay, Prayer, Status, RecordedAt)`. The profile is the UI-1 `Profile` (its `FirstDay` is the onboarding date, standing in for createdAt). `prayedAt` is left out: the app never asks when the person prayed, only whether it was on time, so `RecordedAt` (the tap) is all there is to store. `PrayerStoreContractTests` (12 tests, written now so DATA-2 only adds a SQLite subclass) pass against the in-memory `FakePrayerStore`.

### DATA-2 · SQLite store with schema versioning
- **Depends on:** DATA-1
- **Scope:** sqlite-net-pcl implementation, `PRAGMA user_version` for migrations, `[Preserve]`/trimming-safe entity attributes (sqlite-net uses reflection, and Release uses `TrimMode=full`).
- **Test:** Contract tests run against both the fake and a temp-file SQLite DB: insert/update/undo (delete) a record; second insert for the same prayer replaces rather than duplicates; excused toggle; profile is written once; opening an old-version DB migrates it.
- **Result (7 Dec):** Usama OK'd the 4th project. `src/MeriNamaz/MeriNamaz.Data` (`net10.0`, `sqlite-net-pcl` 1.11.285 on SQLitePCLRaw 3.0.3, in the sln, referenced by the app and `MeriNamaz.Core.Tests`) holds `SqlitePrayerStore`: three tables (`profile` with a single row, `prayer_record` keyed on prayer day + prayer, `excused_day`), dates as `DateOnly.DayNumber`, instants as UTC ticks, plain SQL. Schema versions use `PRAGMA user_version` (like EF migrations without the tooling): each migration above the file's version runs once in a transaction; a file from a newer app is refused and left untouched. Tests: `SqlitePrayerStoreContractTests` runs DATA-1's 12 contract tests on a temp file, and `SqlitePrayerStoreTests` covers reopen/persistence, new file at the current version, a version-0 file migrating, no re-migration on reopen, a newer file refused, and the status CHECK constraint (344 tests pass). Trimming: sqlite-net marks `Query<T>`'s `T` with `[DynamicallyAccessedMembers(All)]`, so the row setters survive `TrimMode=full`; a trimmed `osx-arm64` publish of the store round-trips a profile and record (the app doesn't call the store until DATA-4, which checks it on the emulator in Release).

### DATA-3 · Day service
- **Depends on:** UI-1, DATA-1, CORE-7, CORE-9, CORE-10, CORE-11, CORE-12
- **Scope:** The real `DayService` in Core implements the UI-1 `IDayService` contract that the fake has implemented so far (uses `IClock` + `IPrayerStore` + the engine). Today and every widget read only from this, so they can never disagree.
- **Test:** The same `IDayService` contract tests that UI-2's fake passes now run against the real service too. Plus xUnit with `FakeClock` and `FakePrayerStore`: record → status changes; Ask flow with "قضا" → Qaza; undo → Current/Missed; clock advanced past Fajr → new day, old records untouched.
- **Result (7 Dec):** `MeriNamaz.Core/DayService.cs`: `DayService(IClock, IPrayerStore, PrayerTimeCalculator? = Okara)`. It keeps no state of its own (every call reads the store), so Today and the widgets can't disagree and a killed process loses nothing. It only assembles the engine: `DayWindows` for the day, `MomentResolver`, `StatusEvaluator`, `RecordingPolicy` (tap outcomes, `CanUndo`, `RowActionFor`), `DayProgressBuilder` and `BoundaryCalculator`. A lock makes Record/Undo/SetExcused's read-decide-write one step; `Changed` is raised after it. Same rules as the fake: nothing recordable before onboarding; excused days count for a woman's profile only; `FirstDay` is the onboarding prayer day (2 AM counts as the day before). Tests: UI-2's 23 contract tests run on it twice, over the in-memory store (`DayServiceContractTestsOnRealService`) and over a temp SQLite file (`DayServiceContractTestsOnSqlite`, as the app will run it), and `DayServiceTests` (11) checks real Okara times for 28 Nov, the record's tap time in the store, the qaza answer, undo, the Fajr rollover with old records untouched, 00:30 showing Isha and 28 Nov, a second service on the same store (process restart), past days from the store, excused-for-women-only and no `Changed` from reads or time passing. 405 tests pass. Not yet used by the app (WIRE-1 swaps it in).

### DATA-4 · Composition root and database lifecycle
- **Depends on:** DATA-2, TODAY-1
- **Scope:** Register the store in the existing `MainApplication` composition root (from TODAY-1), not yet used by the UI. DB file in the app-private files folder (`FilesDir`, like an app-private `%LocalAppData%`).
- **Test (on phone):** A record written via a temporary debug hook survives `adb -s $S shell am force-stop com.usamaaziz.merinamaz` and a phone restart. `adb -s $S shell run-as com.usamaaziz.merinamaz ls files` shows the DB (Debug builds only).
- **Result (7 Dec, own emulator `merinamaz_data` on emulator-5568):** `MainApplication.Store` (`IPrayerStore`) is a `SqlitePrayerStore` on `FilesDir/merinamaz.db`, opened (and migrated) lazily on first use; `MainApplication.DatabasePath` names the file. Not used by the UI yet (WIRE-1). Debug gains a read-only `--es store show` on `DebugReceiver` (schema version, profile, last 7 days' records and excused days). Checked with a throwaway write hook (not committed): profile + Fajr qaza + an excused day written, then the same `store show` output after `am force-stop` and after an emulator reboot; `run-as … ls files` lists `merinamaz.db` (16 KB, `-rw-------`). Release (`TrimMode=full`): a throwaway startup round trip logged the profile and record back intact, so sqlite-net's row setters and the native `libe_sqlite3.so` (arm64, 16 KB-aligned LOAD segments, `zipalign -P 16` passes) work on device. The emulator was enough; the phone wasn't touched.

---

## M8 · Wire the backend into the UI

### WIRE-1 · Swap the fake for the real day service
- **Depends on:** DATA-3, DATA-4, all of M3–M5
- **Scope:** `MainApplication` registers the real `DayService` with the system clock and SQLite store. `FakeDayService` stays available only behind the Debug scenario switch.
- **Test:** A fresh install on the emulator shows onboarding, then Today with today's real Okara times (checked against CORE-3's source); recording works and survives a force-stop.
- **Result (7 Dec, emulator-5562):** `MainApplication` registers `new DayService(SystemClock.Instance, store)`, with the SQLite store opened lazily on first use. Debug builds wrap it in `SwitchableDayService` (Core, tested), so `--es scenario <name>` puts the fake scenarios in front of the real engine and `--es scenario real` puts the engine back; `advance`/`excused` act on the fake only, with a clear error otherwise. Release registers the real service directly (no `DebugReceiver` in its manifest). Checked after a fresh install at 16:26 on 7 Dec: onboarding, then Today with Fajr 5:25–6:51, Zuhr 11:59–2:46, Asr 2:46–5:04, Maghrib 5:04–6:30, Isha 6:30–11:15, matching AlAdhan for that day (noon 11:58, +1 for Zuhr); Asr recorded on time and Zuhr as qaza, `am force-stop`, relaunch → both still there (`--es store show` shows them in SQLite). The "depends on all of M3–M5" doesn't include WID-9 in practice: the swap needs no widget work. Screenshots: `shots/WIRE-1-emulator-*.png`.

### WIRE-2 · Boundary alarms for widgets
- **Depends on:** WIRE-1, CORE-12, WID-1
- **Scope:** The widget scheduler now takes `NextRefreshAt` from the real engine, so state changes (window start/end, makrooh, midnight, Fajr) land on time rather than up to a minute late.
- **Test:** With the debug clock 30 s before sunset, the widget switches from Asr to Maghrib within a few seconds of sunset; `dumpsys alarm` still shows one pending alarm. Samsung check for One UI battery behaviour.
- **Result (7 Dec, emulator-5562):** No new code: since WIRE-1 the widget scheduler's `NextRefreshAt` comes from the real engine's `BoundaryCalculator`, and `WidgetRefresh.DelayAfter` already books "the next whole minute or the next boundary, whichever is first". Checked with the WIRE-3 debug clock on two placed main widgets: `--es now 2026-12-07T17:03:35+05:00` (25 s before the real sunset at 17:04) → Asr with the makrooh badge and "1 منٹ"; the log shows the next exact refresh booked for service time 17:04:00, and at 17:04:00 the tick redrew both widgets as Maghrib current, 5:04–6:30, "1 گھنٹہ 26 منٹ", with Asr turned red; `dumpsys alarm` shows exactly one pending alarm for the app before and after. Screenshots: `shots/WIRE-2-emulator-1703-asr-badge.png`, `…-1704-maghrib.png`. The Samsung check of One UI's battery behaviour stays with the phone pass (SPK-2, WID-1).

### WIRE-3 · Debug clock and seeding for the real engine
- **Depends on:** WIRE-1, UI-3
- **Scope:** Extend `DebugReceiver` (Debug builds only): `--es now 2026-12-07T16:50:00+05:00` → real engine runs on a fake clock from that instant (it keeps ticking); `--ez reset true` → real clock; `--es seed week` → profile and 7 days of history in SQLite; `--es excused <date>` toggles an excused day; `--es seed none` wipes data. (Replaces the old DATA-5.)
- **Test:** `--es now 2026-12-08T00:30:00+05:00` makes Today and widgets show Isha and the previous date from the real engine. Release manifest still has no `DebugReceiver`.
- **Result (7 Dec, emulator-5562):** Debug builds run the real `DayService` on `MainApplication.DebugClock`, a `ShiftedClock` over the phone's clock. `DebugReceiver` adds, each putting the real engine in front: `--es now <ISO>` (jump, keeps ticking), `--ez reset true`, `--es seed week|week-female` (`StoreSeeder`, Core, tested: profile from 7 days back, the fake `week`'s history dated back from the engine's prayer day, the 4th day excused), `--es seed none` (`SqlitePrayerStore.Wipe()`, tested), and `--es excused today|off|<date>` on SQLite (a date toggles); `SwitchableDayService.NotifyChanged()` redraws everything after a clock or store edit. Checked: `--es now 2026-12-08T00:30:00+05:00` → Today and the main widget show "وقت ختم · عشاء" 6:30–11:15 with "فجر شروع ہونے میں 4 گھنٹے 56 منٹ" and the date 7 Dec, from the real engine (`shots/WIRE-3-emulator-*-0030-real.png`); reset, seed week (`--es store show` lists 7 days and the excused 3 Dec), excused today/off, a bad `now` → a clear error, seed none → no profile. Release manifest: no `DebugReceiver`.

### WIRE-4 · End-to-end regression on the real engine
- **Depends on:** WIRE-2, WIRE-3
- **Scope:** Replay every UI-2 scenario with the real engine by setting the debug clock to a matching real time, and redo the checks that needed storage: recording and undo survive force-stop, onboarding is shown only once, past days come from SQLite.
- **Test:** Screenshots for every scenario match the fake-data screenshots taken in M3–M5 (differences only in the actual times); all persistence checks pass.
- **Result (7 Dec, emulator-5562, real engine + SQLite):** Every UI-2 scenario replayed on the real engine with the WIRE-3 debug clock on 7 Dec (Fajr 5:25, sunrise 6:51, Zuhr 11:59, Asr 2:46, Maghrib 5:04, Isha 6:30, midnight 11:15), after `--es seed week`, recording through the UI: sunrise makrooh 06:56, gap 08:39, zawal makrooh 11:51, asr-current 15:51 (Fajr on time, Zuhr missed), asr-makrooh 16:55 (badge, 9 min), after-midnight 00:30 on 8 Dec (Zuhr qaza, Asr/Maghrib on time, Isha red, "فجر شروع ہونے میں 4 گھنٹے 56 منٹ"), isha-recorded, all-done 21:00, excused (`seed week-female` + `excused today`), past days (6 Dec 5/5, 3 Dec male = 1 on time, 3 Dec female = excused with "عذر"), no-profile → onboarding. Each matches its fake-data screenshot apart from the actual times: `shots/WIRE-4/*.png`. Persistence: recording survives `am force-stop` (WIRE-1), and so does undo (Isha undone at 21:00, force-stop, relaunch: still unrecorded, `--es store show` agrees); onboarding is shown once (onboard, force-stop, relaunch twice → Today); past days come from SQLite (the seeded week). With WIRE-2, the widgets are checked on the real engine too.

---

## M9 · Release and family rollout

### REL-1 · Release build
- **Depends on:** WIRE-4
- **Scope:** Keystore kept outside the repo (losing it means family phones can't update without uninstalling and losing history), `ApplicationVersion`/`ApplicationDisplayVersion`, `TrimMode=full` verified with sqlite-net.
- **Test:** Release APK installs over a Debug-free phone and passes a smoke run (onboarding → record → widget).
- **Progress (7 Dec):** Release signs with `~/.merinamaz/release.keystore` (password file read through `file:`, so it never appears in logs) or falls back to the SDK debug key with a build warning; `MERINAMAZ_SIGNING_DIR` moves the folder. `scripts/keystore.sh create|status|verify` for Usama to make the key himself (never replaces an existing key; writes the password twice because apksigner reads key and store passwords as consecutive lines). Checked with a throwaway key in a temp folder (signer and fingerprint match), since deleted. Release now builds only the APK (`AndroidPackageFormat=apk`, no .aab); versionCode 1, versionName 1.0.0. Trimmed Release on the emulator: onboarding → record Asr → force-stop → reopen keeps the name and the record (`shots/REL-1-emulator-release-smoke.png`). `scripts/privacy-audit.sh` (REL-2) passes on this Release APK (only the two alarm permissions and boot-completed; not debuggable; no debug components). - **Result (7 Dec, Samsung):** Usama created the key (SHA-256 3A:80:BE:AC:…:B5:3C). The Release APK (versionCode 1, versionName 1.0.0, 10.8 MB) is signed by it (`keystore.sh verify` matches `status`) and passes `privacy-audit.sh`. With the Debug build uninstalled, it installed (package flags: not debuggable, no backup). Onboarding ("Usama", مرد), then the app's add-widget sheet (ONB-2) with the Nastaliq preview, then Add, then "نماز ادا کی" on Asr (in its makrooh minutes). The widget on One UI's home screen showed Asr green with the amber badge at once. After force-stop and reopen, the name and the record were still there.

### REL-2 · Privacy audit
- **Depends on:** REL-1
- **Scope:** Check the release APK, not the source.
- **Test:** `aapt2 dump permissions <apk>` lists no `INTERNET`; merged manifest has `allowBackup="false"`; no analytics/crash-reporting packages in the dependency graph; no DebugReceiver.
- **Result (7 Dec):** `scripts/privacy-audit.sh [apk]` checks a built APK (building Release first when no path is given) and exits non-zero on any failure: no `INTERNET`, no network-state or account permission, `allowBackup=false`, not debuggable, no `DebugReceiver`/gallery/spike components, no analytics or crash-reporting classes in the dex (Firebase, Crashlytics, App Center, Sentry, Play services), no HTTP client assembly. Release APK of main (7 Dec, before REL-1's signing): all PASS. Permissions are exactly `USE_EXACT_ALARM`, `SCHEDULE_EXACT_ALARM` (maxSdk 32) and `RECEIVE_BOOT_COMPLETED`. Components: `MainActivity`, `OnboardingActivity`, the five widget providers, `WidgetTickReceiver` and `WidgetSystemReceiver` (not exported), and Mono's runtime provider. NuGet graph (`dotnet list package --include-transitive`): only sqlite-net-pcl, SQLitePCLRaw and SourceGear.sqlite3 (plus the build-time linker); Core has none. The only network type in the dex is a `java.net.Socket` reference in Mono's Java glue, which can't open anything without `INTERNET`. A Debug APK fails four checks, as it should (INTERNET for the debugger, debuggable, DebugReceiver, HTTP). Re-run the script on REL-1's signed APK and before every family release.

### REL-3 · Full regression across a real prayer day
- **Depends on:** REL-1
- **Scope:** A written checklist run on the real clock from one Fajr to the next, plus reboot, manual time change, `adb install -r` upgrade (data kept), and One UI battery settings.
- **Test:** Every checklist item passes; results saved in `docs/test-runs/`.

### REL-4 · Install and update guide
- **Depends on:** REL-1
- **Scope:** Short guide (Urdu + English) for installing the APK on family phones (allow install from unknown sources, add widget, exclude from "Sleeping apps"), and how updates work (same signing key, install over the top).
- **Test:** A family member follows it without help on a second phone.

---

## M10 · Local notifications

> Planned 7 Dec 2026 after v1 (M0–M9). Two features: **(1) "ending soon"**: 20 minutes before a prayer's window ends, if that prayer isn't recorded; **(2) gentle reminders**: at most one a day, chosen by a small rules engine from the person's own history in SQLite. Everything is **local**: the app books `AlarmManager` alarms and posts with `NotificationManager`, like a Windows toast scheduled by the app itself. There is no server, no Firebase Cloud Messaging and no `INTERNET` permission, so nothing leaves the phone. Decisions 8–16 (below) hold the product choices; Usama made all of them on 7 Dec; NTF-1 still needs his check of the Quran/hadith lines and the artboards.

**How it fits the existing code**

- **Core stays pure:** NTF-2…NTF-5 are plain C# in `MeriNamaz.Core` (and `MeriNamaz.Data` for SQLite), tested with xUnit on the Mac with `FakeClock` and `FakePrayerStore`, like the engine. The app layer only books alarms, posts and listens.
- **The scheduler copies `WidgetScheduler` (WID-1):** one alarm booked for the next thing due, rebooked on `BOOT_COMPLETED`, `TIME_SET`, `TIMEZONE_CHANGED`, `MY_PACKAGE_REPLACED`, every process start, `DayService.Changed` (record, undo, excused) and after each firing. Two differences: it uses a **wakeup** alarm (`SetExactAndAllowWhileIdle(RtcWakeup)`), because a reminder that waits for the screen to turn on is useless, and its own `PendingIntent`, so it never replaces the widget tick. `USE_EXACT_ALARM` already covers it; at about seven alarms a day, Doze's limit of one "allow while idle" alarm per ~9 minutes per app never bites.
- **Window ends come from the engine:** `DayWindows` (CORE-6) gives Fajr → sunrise, Zuhr → Asr, Asr → sunset (and its makrooh tail), Maghrib → Isha, Isha → Islamic midnight. Statuses come from `StatusEvaluator` (CORE-8), so the notifications can't disagree with Today or the widgets.
- **The debug clock works:** like the widget tick, alarms are booked at "real now + delay measured on the service's clock", so `--es now …` (WIRE-3) drives every check without waiting for real prayer times.
- **Fonts:** a standard notification draws its text in the system's Urdu font (Naskh), not Nastaliq; the app can't change that without a custom layout, which loses the system look and accessibility. Accepted (open decision 16).

**Excused days and gender:** nothing is posted on an excused day (women only, as everywhere). Excused days in the history are skipped by the rules: they never count as missed and never break a streak. Before onboarding nothing is posted.

### NTF-1 · Settle the open decisions, the Urdu copy and the artboards
- **Depends on:** none
- **Scope:** Usama decides open decisions 8–16. Finalise the copy in `docs/notifications-copy.md` (drafted with this plan: every title, body, action, channel name and reference line), with every Quran/hadith line checked against its source by Usama or someone he trusts. Add `designs/…/Notifications.dc.html` with: the onboarding permission step, the Settings screen (NTF-11) and a mock of each notification as Android draws it.
- **Test:** Usama approves the copy and the artboards in the thread; the decisions table below records each answer with its date.

### NTF-2 · Notification settings and sent log
- **Depends on:** DATA-2
- **Scope:** In Core: `NotificationSettings` (ending soon on/off, gentle reminders on/off; both on by default; quiet hours 22:00–07:00 per decision 11; the 20-minute lead is a constant, not a setting) and `SentNotification(Kind, Key, PrayerDay, SentAt)`, the log the rules' caps and cooldowns read. A small `INotificationStore` interface beside `IPrayerStore` (settings get/save, log append, log by date range, prune older than 60 days). In `MeriNamaz.Data`: schema **version 2** adds `setting` (key/value) and `notification_log` tables through the existing `PRAGMA user_version` migration list (append only). Nothing new leaves the phone; the file is still app-private and not backed up.
- **Test:** Contract tests for `INotificationStore` run on an in-memory fake and on SQLite (like DATA-2); a version-1 file with a profile and records migrates to 2 with its data intact; reopening doesn't re-migrate; pruning keeps 60 days.

### NTF-3 · "Prayer ending soon" planner
- **Depends on:** CORE-6, CORE-8, NTF-2
- **Scope:** `EndingSoonPlanner.Plan(windows, records, isExcused, profile, settings, now) → IReadOnlyList<PlannedNotification>` (kind, prayer, prayer day, `FireAt`, `ExpiresAt`, a stable key). For each prayer of the current prayer day: `FireAt` = window end − 20 min; for Asr, 20 min before the makrooh tail starts (sunset − 35 min), per decision 8; `ExpiresAt` = window end. Nothing for a recorded prayer, an excused day, before onboarding, or with the setting off. `FireAt` already passed but more than 5 minutes left (a reboot or a late install) → fire now; under 5 minutes → skip. `ShouldPost(planned, records, isExcused, now)` re-checks at fire time, since a record may have come in since booking. Isha's end is Islamic midnight, so its reminder (about 22:55 in December) belongs to the prayer day that started at Fajr.
- **Test:** Theory on 28 Nov 2026 and 21 Jun 2027: five fire times exactly (Asr at sunset − 35); recorded prayers drop out; excused female day → none; male profile with an excused date → normal plan; no profile → none; 1 s before/at/after each `FireAt`; reboot 10 and 3 minutes before an end (fire now / skip); after Islamic midnight the plan is empty; at Fajr the new day's plan starts.

### NTF-4 · Gentle reminder rules engine
- **Depends on:** CORE-8, NTF-2
- **Scope:** A small rules engine in `MeriNamaz.Core/Reminders/`, like a list of validators each returning an optional result. `ReminderContext` (now, today's `DayWindows`, the last 14 prayer days' statuses from `StatusEvaluator`, excused days, profile, settings, sent log). `IReminderRule.Evaluate(ctx) → ReminderCandidate?` (rule id, key, priority, `DeliverAt`, data for the text). Four rules to start (decision 12):
  - **R1 Missed today, still recordable:** at the evening slot (Isha start + 30 min) if any of Fajr…Maghrib is Missed: they can still be prayed as qaza and recorded until Fajr. Not on two days in a row.
  - **R2 Often missed:** a prayer not on time on 3 or more of the last 7 counted days. Fajr: the evening before (evening slot), with the next morning's Fajr time. Others: their window start + 5 min. Each prayer at most once every 3 days.
  - **R3 Consistency (streak):** all five on time on N consecutive counted days, N = 2, 3, 7, 10, 14, 30 (Usama, 7 Dec), then every 30; at the next morning slot (08:00). Once per milestone. A message only: no streak screen (decision 12).
  - **R4 Nothing recorded lately:** no record at all on the last 2 prayer days, profile at least 3 days old; morning slot. At most once every 7 days, and silent after 2 unanswered, until the person records again.
  `ReminderPolicy` then applies the caps: gentle reminders off → none; **at most one per prayer day**; nothing in quiet hours (22:00–07:00) or between Islamic midnight and Fajr; nothing within 30 minutes of an "ending soon" notification; nothing on an excused day; per-rule cooldowns from the sent log; ties go R1 > R2 > R4 > R3. *(Built 7 Dec: the earliest deliverable reminder of the day wins and the priority breaks ties at the same instant; a clash with "ending soon" moves the reminder to 30 minutes after it; a slot missed while the phone was off still goes out until the rule's limit; R1 skips the onboarding day; R3 is once per milestone of each streak.)* `ReminderPlanner.Next(ctx) → PlannedNotification?` returns the one reminder to book next.
- **Test:** xUnit with seeded histories (`StoreSeeder`-style builders): each rule fires on its pattern and not on near-misses (2 of 7 → no R2); excused days are skipped (not missed, streak not broken); male profile ignores excused dates; cooldowns and the one-a-day cap over a simulated 14 days stepped by the minute (never two in one prayer day, never in quiet hours); priority when R1 and R2 both apply; nothing before onboarding or with the setting off.

### NTF-5 · Urdu notification text
- **Depends on:** NTF-1, NTF-3, NTF-4, CORE-11
- **Scope:** `NotificationText.For(PlannedNotification, …) → (Title, Body, ReferenceLine?)` building the approved copy from `docs/notifications-copy.md` with `UrduFormat` (names, times, countdowns, ranges in LTR isolates). Fixed labels that are not built from data (channel names, the action label) live in Android string resources, as for the screens. Reference lines come only from a fixed, approved list in code, each with its citation.
- **Test:** Exact strings for every kind and prayer (Asr's makrooh wording, Isha's end, R1 with one and with several prayers, R3 at 7 and 30); no Arabic lookalike letters (the CORE-11 guard); every reference line carries a citation.

### NTF-6 · Channels, small icon, permission and privacy audit
- **Depends on:** NTF-1
- **Scope:** Manifest: `POST_NOTIFICATIONS` (Android 13+ asks at runtime; below 13 notifications are on by default). `NotificationChannels.Ensure(context)` at process start creates two channels (a channel is like a per-category switch the user owns in system Settings): `prayer_ending` "نماز کا وقت ختم ہونے سے پہلے" at default importance (sound, no pop-up) and `gentle_reminders` "یاد دہانیاں" at low importance (silent), per decision 13. **A channel's importance can't be changed by the app once created**, so decide before this ships. Small icon `ic_notification`: a one-colour mihrab vector from `scripts/icon/build_icon.py`. `scripts/privacy-audit.sh` gains an **allow list**: the APK's permissions must be exactly `USE_EXACT_ALARM`, `SCHEDULE_EXACT_ALARM` (maxSdk 32), `RECEIVE_BOOT_COMPLETED` and `POST_NOTIFICATIONS`, and a new check fails on Firebase Messaging or C2DM classes.
- **Test (emulator):** `adb shell dumpsys notification | grep -A3 merinamaz` lists both channels with their importance; Settings → Apps → میری نماز → Notifications shows both Urdu names (screenshot); `privacy-audit.sh` passes on Release and fails when a test build adds one more permission.

### NTF-7 · Ask for the notification permission
- **Depends on:** NTF-1, NTF-6, ONB-1
- **Scope:** Decision 9. **New installs:** onboarding gets a second step after "شروع کریں": a short screen explaining the two features with "اجازت دیں" (shows Android's dialog) and "ابھی نہیں"; then Today and the ONB-2 widget sheet as now, so two system sheets never appear at once. Below Android 13 the step shows only the explanation and "ٹھیک ہے". No card for phones already on v1: nobody uses v1 (Usama, 7 Dec), so the onboarding step is the only ask. Someone who says "ابھی نہیں" turns notifications on later from the Settings row (NTF-11); after two denials Android stops showing its dialog, so that row opens the app's system notification page instead (`ACTION_APP_NOTIFICATION_SETTINGS`).
- **Test (emulator, API 36):** fresh install → onboarding step → allow → `dumpsys package com.usamaaziz.merinamaz | grep POST_NOTIFICATIONS` shows granted; again with "ابھی نہیں" → not granted and Today works; both go on to the ONB-2 widget offer. Screenshots of each. (No upgrade card, per decision 9; "two denials → system page" is the Settings row's job, tested in NTF-11.)

### NTF-8 · Notification scheduler and debug hooks
- **Depends on:** NTF-3, NTF-4, NTF-6, WID-1
- **Scope:** `Notifications/NotificationScheduler.cs`: `Sync(context, reason)` asks both planners for the earliest item due, books one `SetExactAndAllowWhileIdle(RtcWakeup)` alarm on its own `PendingIntent` (request code distinct from the widget tick) and cancels it when nothing is due or posting is off (permission denied, both switches off, channel blocked). The fired receiver (fixed `Name`, not exported) re-checks with `ShouldPost`, posts, writes the sent log and calls `Sync` again. Triggers: the same system receiver and process start as `WidgetScheduler`, plus `DayService.Changed`, which also **cancels a posted "ending soon" notification** whose prayer was just recorded (in the app, the widget or the notification). Debug-only `DebugReceiver` additions: `--es notify plan` prints today's plan and the next gentle reminder; `--es notify post:ending:<prayer>` or `post:gentle:<r1|r1x|r2|r2f|r3|r4>` posts one now with sample data (for copy review); `--es notify log` prints the sent log; `--es notify sync` books again.
- **Test (emulator):** `--es now` to sunset − 36 min on a seeded day with Asr unrecorded → Asr's notification posts within a minute of sunset − 35 (`adb shell dumpsys notification --noredact | grep -A5 merinamaz`); `dumpsys alarm` shows exactly one app wakeup alarm for notifications plus the widget's non-wakeup one; record Asr in the app → the notification is gone and `notify plan` drops it; `adb reboot` → the alarm is booked again without opening the app; screen off with the alarm due → it still posts on time (wakeup).

### NTF-9 · Post the "ending soon" notification
- **Depends on:** NTF-5, NTF-8, WID-3, TODAY-6
- **Scope:** The notification: channel `prayer_ending`, small icon, title and body from NTF-5, `BigTextStyle`, and `SetTimeoutAfter` so it removes itself when the window ends. Tap: opens Today focused on that prayer (reuses `WidgetLaunch`; the `PendingIntent` starts the activity directly, since Android 12+ blocks opening an activity from a receiver after a notification tap). Action **"نماز ادا کی"** (decision 10): a broadcast to `NotificationActionReceiver` (fixed name, not exported) that calls `DayService.Record(prayer)`, removes the notification (no confirmation message, Usama 7 Dec), and lets `Changed` refresh Today and the widgets. If the window ended in between (`NeedsOnTimeOrQazaAnswer`), it opens Today with the "وقت پر پڑھی یا قضا؟" sheet instead of guessing. *(Built 7 Dec: Android 12+ blocks opening an activity from a receiver after a notification button, so the notification is replaced by "… کب پڑھی؟" with "وقت پر پڑھی" and "قضا پڑھی" buttons, and tapping it opens Today with the sheet.)* One notification id per prayer, so a rebook replaces rather than stacks.
- **Test (emulator, en-GB like the Samsung):** screenshot of the shade with Asr's notification: Urdu text right-aligned, the time range in order (LTR isolates); tap → Today on Asr's row; "نماز ادا کی" → `--es store show` lists Asr on time, the widget turns green at once, the notification is gone; left alone, it disappears at sunset; the race case opens the sheet.

### NTF-10 · Gentle reminders end to end
- **Depends on:** NTF-8, NTF-9
- **Scope:** Post gentle reminders on `gentle_reminders` (tap opens Today; no action buttons). `StoreSeeder` gains histories for each rule (`--es seed fajr-misses|missed-today|streak-7|idle`), so each can be seen with the debug clock.
- **Test (emulator):** for each seed, `--es now` just before its slot → exactly one reminder posts at the slot with the approved text (screenshots); stepping the clock through the rest of the day posts no second gentle reminder; 22:30 and 03:00 post nothing; `seed week-female` + `excused today` → no notification of either kind all day; `male` with the same date → normal. `--es notify log` matches what was seen.

### NTF-11 · Settings screen with the two notification switches
- **Depends on:** NTF-2, NTF-7
- **Scope:** Decision 15. Brings forward part of the phase-2 Settings screen: the header settings button becomes visible and opens `SettingsActivity` (derives from `AppActivity`) with two switches, "نماز کا وقت ختم ہونے سے پہلے" and "یاد دہانیاں", stored with NTF-2, plus a permission row when notifications are blocked ("اجازت نہیں" → the system page). Turning a switch off cancels what was booked (`Sync`). Name editing stays in phase 2.
- **Test (emulator):** switch "ending soon" off → `notify plan` is empty and nothing posts at sunset − 35; on again → booked; the settings survive force-stop; revoke the permission → the row appears; screenshots vs the NTF-1 artboard.

### NTF-12 · Samsung check and notification release
- **Depends on:** NTF-9, NTF-10, NTF-11, REL-3 (the phone is busy with REL-3 until it finishes)
- **Scope:** Raise `ApplicationVersion` to 2 (`1.1.0`), Release build signed with Usama's key, `privacy-audit.sh`. On the Samsung (nobody uses v1, so a clean install with onboarding is fine): the onboarding step asks; One UI shows the Urdu notification right-aligned; an "ending soon" notification arrives on time with the screen off and the phone idle; "نماز ادا کی" records; the app isn't put in One UI's sleeping lists. Update REL-4's guide with the permission step.
- **Test:** each item passes; results in `docs/test-runs/`; records from before the update are still there.

---

## M11 · Sleep and Fajr

> Planned 11 Dec 2026 from Usama's request ("if you sleep now, you'll easily wake for Fajr"). Two features: **(1) a bedtime notification**, once each night, telling the person that sleeping now gives them their sleep target before Fajr; **(2) an optional Fajr wake alarm** at Fajr start + the wake offset. Both are **local**, like M10: the app books its own `AlarmManager` alarms and posts with `NotificationManager`; no server, no `INTERNET`. Decisions 17–20 (below) hold the product choices, made by Usama on 11 Dec.

**How it fits the existing code**

- **Core stays pure:** `BedtimePlanner` sits beside `EndingSoonPlanner` and `ReminderPlanner` in `MeriNamaz.Core`, with the clock injected, and is tested with xUnit on the Mac.
- **One scheduler:** the bedtime notification goes through M10's `NotificationScheduler` (NTF-8), which books one wakeup alarm for the earliest item due across all planners. The wake alarm is different: it uses `AlarmManager.SetAlarmClock`, the API Android's own clock app uses (the status bar shows an alarm icon and Doze never delays it), on its own `PendingIntent`.
- **Text is built at fire time:** whether Isha is recorded can change between booking and firing, so the body is chosen from the store when the alarm fires, as `ShouldPost` does in M10.
- **Excused days and onboarding:** as in M10, nothing is posted on an excused day (women only) or before onboarding. The wake alarm is silent on an excused day too (Usama, 11 Dec).

### SLP-1 · Bedtime copy, reference line Q6 and Settings artboards
- **Depends on:** none
- **Scope:** Settle the Urdu copy and add it to `docs/notifications-copy.md`: a new channel `bedtime` named "سونے کا وقت" at default importance (decision 17); bodies for three cases: Isha recorded, Isha not recorded (with the "نماز ادا کی" action), and a short night (decision 18, with the hours possible); the extra line used when a gentle reminder is folded in (decision 19); the wake alarm's title, snooze and dismiss labels and its channel. Reference line **Q6**: Sahih Bukhari 568 (disliking sleep before Isha), in the same مفہوم form as Q1–Q5 and shipped off (`Checked: false`) until Usama checks it like Q1–Q5. Add artboards for the new Settings rows (bedtime switch, sleep target with its hint, wake time, wake alarm switch) to `Notifications.dc.html`.
- **Test:** Usama approves the copy and the artboards in the thread; Q6 is checked against its source before it is turned on.
- **Status (11 Dec 2026):** Usama's answers: wake alarm **off** by default, snooze **5 minutes**, alarm **silent on excused days**. Copy in `docs/notifications-copy.md` §3–5 and Q6, artboards 6–8 in `Notifications.dc.html`, `ReferenceLines.Q6` in Core (`Checked: false`). Usama approved the copy, the artboards and the wake alarm stopping by itself after 10 minutes (PR 76, 11 Dec). Q6 ships off (`Checked: false`) until he checks it against its source.

### SLP-2 · Bedtime planner in Core
- **Depends on:** SLP-1
- **Scope:** `BedtimePlanner.Plan(windows, nextFajr, records, isExcused, profile, settings, sentLog, now) → PlannedNotification?`. **Bedtime = max(Isha start + 30 min, next Fajr + wake offset − sleep target − 15 min)** (the 15 minutes is time to fall asleep). If the second term is earlier than the first, it is a **short night** (decision 18): fire at Isha + 30 and report the hours possible (wake time − bedtime − 15 min). Decision 19 rules: bedtime **ignores quiet hours** (22:00–07:00); on nights bedtime is on, the **R2 Fajr nudge is skipped**; a gentle reminder due within 30 minutes **before** bedtime is **folded into the bedtime text** as one extra line and logged as that day's gentle reminder; bedtime does **not** count toward the one-a-day cap. Nothing with the switch off, on an excused day or before onboarding. A `ShouldPost` re-check at fire time.
- **Test:** xUnit across a year of Okara dates with an injected clock: bedtime is never before Isha + 30 and never after next Fajr; on 21 Jun (Isha about 8:50 PM, Fajr about 3:26 AM) it fires at Isha + 30 as a short night with about 6 h; in December it fires at the computed time with the full target; each sleep target (6–9 h) and wake offset (0–45 min); R2's Fajr nudge is dropped on bedtime nights and back when bedtime is off; a reminder 20 minutes before bedtime folds in and is logged, one 40 minutes before goes out on its own; bedtime plus a gentle reminder on the same day passes the cap check; excused female day and no profile → none.
- **Done (11 Dec 2026):** `Core/Notifications/BedtimePlanner.cs`: `Night` (the time, wake time, short night and sleep possible), `Plan` (once a prayer day, posted late for up to 30 minutes), `Fold` (a gentle reminder due 0–30 minutes before bedtime rides along as `BedtimeNight.Folded`) and `ShouldPost`; `RoundDownToHalfHour` for the text. New `NotificationKind.Bedtime = 2`, so the gentle cap ignores it. R2's Fajr nudge is skipped while the bedtime switch is on (the `fajr-misses` debug seed now needs bedtime off). `ReminderPlanner.StillDue` re-checks a folded reminder at bedtime, ignoring quiet hours. The planner takes the next Fajr from `DayWindows.Day.NextFajr` and doesn't need the records: the text is chosen at fire time (SLP-4).

### SLP-3 · Sleep settings in the store
- **Depends on:** none
- **Scope:** Add to `NotificationSettings` and the store, through the existing key/value `setting` table (NTF-2) and its migration list: **bedtime switch, on by default**; **sleep target, default 7 h** (choices 6, 6.5, 7, 7.5, 8, 9); **wake offset after Fajr start, default 15 min** (choices 0, 15, 30, 45); **wake alarm switch, off by default** (Usama, 11 Dec). Unknown or out-of-range stored values fall back to the default.
- **Test:** `INotificationStore` contract tests on the fake and SQLite: defaults on a fresh file; values round-trip; a file from before this change opens with the defaults and its data intact.
- **Done (11 Dec 2026):** `NotificationSettings` gains `Bedtime`, `SleepTargetMinutes`, `WakeOffsetMinutes` and `WakeAlarm`, with `Normalized()` for values that aren't a choice. SQLite stores them as `sleep.*` keys in the existing `setting` table, so the schema stays at **version 2** and LOC-3's version 3 is untouched. `SettingsActivity` now saves its two switches with `with`, so it keeps the sleep settings. `AllOff` counts bedtime; the wake alarm has its own alarm clock.

### SLP-4 · Schedule and post the bedtime notification
- **Depends on:** SLP-2, SLP-3
- **Scope:** Plug `BedtimePlanner` into `NotificationScheduler` (NTF-8) and post on the `bedtime` channel (created in `NotificationChannels.Ensure`). The text is built at fire time from the store (decision 18's three cases, plus the folded-in line). When Isha is unrecorded, add the **"نماز ادا کی"** action, reusing `NotificationActionReceiver` (NTF-9). Tap opens Today. Re-plan on reboot, time or time-zone change, settings change and, once M12 lands, a location change. Debug: `--es notify plan` lists tonight's bedtime; `--es notify post:bedtime:recorded|unrecorded|short` posts a sample.
- **Done (11 Dec 2026):** Core `NotificationPlan` gathers "ending soon", the next gentle reminder and bedtime, and folds a reminder due 0–30 minutes before bedtime into it (measured from when bedtime actually fires); `NotificationText.Bedtime` and `UrduFormat.SleepHours` build copy §3. The app posts on the new `bedtime` channel (id 300); "نماز ادا کی" records Isha and removes the bedtime notification, and a bedtime that says Isha isn't recorded is removed once it is. Debug: `--es notify post:bedtime:recorded|unrecorded|short|short-unrecorded|folded`, and `--es sleep bedtime=on|off,target=<min>,offset=<min>,alarm=on|off` (or `show`) sets the M11 settings without the Settings screen. Emulator (`merinamaz_slp`, emulator-5576): 11 Dec bedtime posted at 22:28 (Fajr 5:28 − 7 h); the button recorded Isha and removed it; 21 Jun 2027 posted at 21:20 as a short night (6 h) with R1 folded in, and both were logged; after `adb reboot` the alarm was booked again (`BOOT_COMPLETED`, `dumpsys alarm`). Screenshots `shots/SLP-4-*`.
- **Test (emulator):** `--es now` just before bedtime on a December day → one bedtime notification at the computed minute; with Isha unrecorded the action records it and the widget turns green; with a June date → short-night text at Isha + 30; a reminder due 20 minutes before bedtime appears only as the extra line; `--es notify log` matches; `adb reboot` → still booked; screenshots of each case.

### SLP-5 · Settings: bedtime switch, sleep target and wake time
- **Depends on:** SLP-3
- **Scope:** In `SettingsActivity` (NTF-11): the bedtime switch; sleep target as a choice list with the hint "بالغ 7+ گھنٹے، نوجوان 8–10، بچے 9–12" (wording settled in SLP-1); wake time as "فجر کے بعد" with 0, 15, 30 or 45 minutes; the wake alarm switch (SLP-6). Every change calls `Sync`. **No offer card on Today**: Settings is the only place.
- **Test (emulator):** change each setting → `--es notify plan` shows the new bedtime; settings survive force-stop; screenshots vs the SLP-1 artboard, RTL.
- **Done (11 Dec 2026):** a "نیند اور فجر" card in `SettingsActivity` under the notification switches: the bedtime switch with "آج رات: …", the sleep target and wake time as choice chips (`bg_chip`, built in code from `NotificationSettings.*Choices`), the wake time shown as "فجر کے 15 منٹ بعد · 5:43", and the wake alarm switch (saved now; the alarm itself is SLP-6). The sleep target greys out with bedtime off; every row greys out without notification permission. Emulator: 8 h → bedtime 21:28, 45 min → 21:58, bedtime off → none; values survive force-stop. Nastaliq's advance widths are narrower than its ink, so the value text has a minimum width. Screenshots `shots/SLP-5-*`.

### SLP-6 · Fajr wake alarm with snooze
- **Depends on:** SLP-3
- **Scope:** When the wake alarm switch is on: `AlarmManager.SetAlarmClock` at next Fajr start + wake offset, rebooked after each firing and on the same triggers as SLP-4. It rings on an alarm channel with sound (`AudioAttributes` usage alarm) and offers **snooze of 5 minutes** (Usama, 11 Dec; never past the end of Fajr's window) and dismiss. Silent on an excused day (Usama, 11 Dec), when Fajr is already recorded, before onboarding and with the switch off. Test whether **`USE_FULL_SCREEN_INTENT`** is granted to a sideloaded APK on Android 14+ (since 14 it is only pre-granted to calling and alarm apps, a Play Store rule; a sideloaded app may still get it). **Ask Usama before adding any new permission**; if it is added, `scripts/privacy-audit.sh`'s allow list grows by exactly that one. Without it, the alarm is a high-priority notification with sound.
- **Test (emulator, then Samsung):** the status bar shows the alarm icon and `dumpsys alarm` lists the alarm clock; it rings at the minute with the screen off and the phone idle; snooze rings again after the snooze length and never after the window ends; dismiss stops it; the switch off cancels it; the full-screen result is written down in `docs/test-runs/`.
- **Status (12 Dec 2026):** built and checked on the emulator (`docs/test-runs/2026-12-12-slp-6-wake-alarm.md`). Core `WakeAlarmPlanner` (next wake, silent days, 5-minute snooze inside Fajr's window, 10-minute ring); app `Notifications/WakeAlarm.cs` books it with `SetAlarmClock` from `NotificationScheduler.Sync` (so every replan trigger covers it), rings on the `wake_alarm` channel (high, alarm sound, `INSISTENT`, category alarm) and keeps a pending snooze in a private preferences file. `USE_FULL_SCREEN_INTENT` added with Usama's yes (12 Dec): a locked phone opens `WakeAlarmActivity` over the lock screen (clock, "فجر کا وقت ہو گیا ہے", snooze and dismiss), an unlocked one shows the pop-up; the page closes when the ringing stops. `scripts/privacy-audit.sh` allows exactly that one more permission. The Samsung check is in SLP-7. Debug: `--es notify wake` (next alarm clock), `--es notify ring` (ring now).

### SLP-7 · Emulator end to end, Samsung check and release
- **Depends on:** SLP-4, SLP-5, SLP-6
- **Scope:** A full night on the emulator with the debug clock: bedtime, folded reminder, wake alarm, snooze. Then on the Samsung: the bedtime notification and the wake alarm arrive on time with the screen off and the phone idle; One UI doesn't put the app in its sleeping lists. Raise `ApplicationVersion`, Release build with Usama's key, `privacy-audit.sh`, update REL-4's guide.
- **Test:** each item passes; results in `docs/test-runs/`.

---

## M12 · Location: Punjab city picker

> Planned 11 Dec 2026 from Usama's request to move away from the hard-coded Okara location. The person picks their city from a **fixed list of places in Punjab** shipped inside the app (decision 21): no GPS, no `ACCESS_COARSE_LOCATION`, no `INTERNET`, so nothing leaves the phone. GPS / "use my location" is descoped, and the rest of Pakistan and other countries are out of scope for now. People already using the app stay on Okara through the schema migration (decision 22). Today already has a `Location(Name, Latitude, Longitude)` record in Core with `Location.Okara` and `PrayerTimeCalculator.Okara`; M12 widens that record and stops reaching for the Okara constants.

### LOC-1 · Punjab places file from GeoNames with Urdu names
- **Depends on:** none
- **Scope:** A places file of about 80–120 places in Punjab (about 40 district headquarters plus large towns) taken from **GeoNames** (CC BY 4.0; add the credit to `docs/licenses/README.md`). Columns: id, English name, common spellings, **Urdu name (hand-written, checked by Usama)**, latitude, longitude, time zone id (`Asia/Karachi`), province (Punjab for now, kept for later). Embedded resource in `MeriNamaz.Core`, read with no dependencies (safe under `TrimMode=full`). The script that built it lives in `scripts/` so it can be rebuilt.
- **Test:** xUnit: the file parses; ids are unique; every place has an Urdu name and coordinates inside Punjab's bounding box; Okara's coordinates equal today's `Location.Okara`; no Arabic lookalike letters (the CORE-11 guard). Usama checks the Urdu names.
- **Result (11 Dec):** 110 places: the 41 district headquarters (including the 2022–24 ones: Murree, Talagang, Kot Addu, Wazirabad, Taunsa) and 69 large towns. `scripts/places/build_places.py` holds the hand-written table (id, GeoNames id, English name, extra spellings, Urdu name, pinned order) and takes the coordinates from GeoNames' `PK.zip` (downloaded once into `~/.cache/merinamaz/geonames`), checking each id is a populated place in Punjab (admin1 `04`); it writes `MeriNamaz.Core/Places/punjab-places.csv` (an `EmbeddedResource`), adding GeoNames' own spellings ("Shekhupura", "Harunabad") to the hand-written ones. Coordinates are rounded to 4 decimals (about 11 m); **Okara is set to 30.81, 73.45**, today's constants, so nobody's times move. `PlaceCatalog.All / Find(id) / Okara` reads it once (`Place` record; no reflection, trim-safe). Pinned on top of the picker: Okara, then Lahore, Faisalabad, Rawalpindi, Gujranwala, Multan, Sargodha, Sialkot, Bahawalpur, Sahiwal. Ids are slugs (`rahim-yar-khan`) and are stored in the history (LOC-3), so never rename one. My Urdu names agree with GeoNames' `ur` names where it has them, except where GeoNames is wrong (it gives Bahawalnagar as بہاولپور) or uses Arabic letters (پتوكى). Tests: `PlaceCatalogTests` (13). Credit in `docs/licenses/README.md`.

### LOC-2 · Engine takes a Location instead of Okara constants
- **Depends on:** none
- **Scope:** `Location` gains a time zone id and a calculation method (Karachi 18°/18°, Standard Asr, Zuhr + 1 min, as today); every caller of `PrayerTimeCalculator.Okara` or `Location.Okara` takes the location instead. Okara stays the default.
- **Test:** the Okara golden tests (CORE-3) pass unchanged; new timetable tests for **Lahore, Rawalpindi, Multan, Bahawalpur and Dera Ghazi Khan** against published timetables, within the same tolerance as Okara's.
- **Result (11 Dec):** `Location(Name, Latitude, Longitude, TimeZoneId, Method)`; the three-argument constructor fills in `Asia/Karachi` and `CalculationMethod.Karachi` (id `karachi`: 18°/18°, Asr shadow factor 1, Zuhr + 1 min), and `Location.Of(place)` turns a LOC-1 place into one. `PrayerTimeCalculator` reads the angles, shadow factor and Zuhr minutes from the location's method (the old class constants are gone) and refuses any zone but `Asia/Karachi`, since Core works in fixed Pakistan time (every Punjab place uses it). `PrayerTimeCalculator.Default` (Okara) is the fallback for `DayService`, `DayWindows`, `PrayerDay`, `MomentResolver`, `BoundaryCalculator` and `ReminderContext`; `PrayerTimeCalculator.Okara` stays as a name for tests. Reference timetables from AlAdhan for the five cities on the Okara fixture's 17 dates, coordinates from the places file (`scripts/places/fetch_timetables.py` → `Fixtures/<id>-timetable.csv`): every time within a minute (Asr two, Dhuhr vs solar noon, as Okara), Islamic midnight too. The Okara tests are unchanged and pass; Okara from the places file gives exactly v1's times. Tests: `CityTimetableTests` (176 cases).

### LOC-3 · Location history table, schema v3
- **Depends on:** LOC-2
- **Scope:** A `location_history` table: effective-from prayer day, place id, Urdu name, latitude, longitude, time zone id, method. Store methods: location for a prayer day (the latest row on or before it), current location, add a row. **Schema version 3** through the `PRAGMA user_version` migration list writes **one Okara row with today's exact constants**, effective from the onboarding date, so existing users see no change.
- **Test:** contract tests on the fake and SQLite; a version-2 file with records migrates to 3 with one Okara row from its onboarding date and its data intact; reopening doesn't re-migrate; lookup on, before and after a change date.
- **Result (11 Dec):** `ILocationStore` in `Core/Storage` (beside `IPrayerStore` and `INotificationStore`, implemented by `SqlitePrayerStore`): `GetLocation(prayerDay)` (the latest row on or before it; a day before the first row gets the first row; null only when empty), `GetCurrentLocation()`, `GetLocationHistory()` (oldest first), `AddLocation(entry)` (a second row for the same day replaces the first). `LocationEntry(EffectiveFrom, PlaceId, UrduName, Location)` with `Of(place, from)` and `Okara(from)`. Migration 3 creates `location_history` (`effective_from` day number as the key; place id, Urdu name, latitude, longitude, time zone, method id) and copies `profile.first_day` into one Okara row with the literal constants 30.81, 73.45, `Asia/Karachi`, `karachi`; a file with no profile gets no row, and an empty history means Okara until onboarding writes a row (LOC-5). `Wipe` clears it too. Debug `--es store show` lists the history; `MainApplication.LocationStore`. Tests: `LocationStoreContractTests` (fake and SQLite, 7 each) and `LocationMigrationTests` (7); NTF-2's migration tests now expect the current schema version. Emulator (emulator-5574): a v2 build with `--es seed week` (profile from 4 Dec), then this build installed over it: `db v3 … locations: 2026-12-04 okara 30.81,73.45`, records and excused day intact.

### LOC-4 · City picker screen
- **Depends on:** LOC-1
- **Scope:** A `CityPickerActivity` (derives from `AppActivity`, RTL): a search box and a list. Search matches Urdu, English and common spellings (for example "Sahiwal", "Sahiwaal", "ساہیوال"), ignoring case and diacritics. With an empty search, Okara and the big cities are on top, then the rest A–Z in Urdu. Returns the chosen place id.
- **Test (emulator):** search in Urdu and in English finds the same place; a common misspelling finds it; screenshots of the empty and filtered list.
- **Result (11 Dec):** Search and order live in Core (`Places/PlaceSearch.cs`, unit-tested): a query matches the Urdu name, English name or any spelling after folding both sides (lower case, no diacritics or harakat, no spaces or punctuation, Urdu letters for Arabic lookalikes, ہ for ھ since phone keyboards mix them up, and in Latin ee→i, oo→u and doubled letters as one: "Sahiwaal", "Saheewal", "Sāhīwāl" and "ساہیوال" all find Sahiwal). Names that start with the query come before names that only contain it. Empty search: the ten pinned places, then the rest A–Z by `UrduCollation` (the Urdu alphabet, since code points put ٹ, پ, ک, گ, ہ, ی out of place). `CityPickerActivity` (RTL, `AppActivity`): back, title "اپنا شہر چنیں", search box, a `ListView` of one-line cards (Urdu name at the start, English name in Inter at the end, a tick and teal fill on the current city), "کوئی شہر نہیں ملا" when nothing matches, footer "ابھی صرف پنجاب کے شہر". A tap returns `Result.Ok` with `place_id` (`CityPickerActivity.Pick` / `Picked` for callers); the keyboard's search key picks the first match; the list's end stays above the keyboard. Debug builds export it so `adb shell am start -n com.usamaaziz.merinamaz/.CityPickerActivity --es query ساہیوال [--es place_id okara]` opens it with a search typed (adb can't type Urdu). Tests: `PlaceSearchTests` (34 cases). Emulator (emulator-5574): `shots/LOC-4-emulator-{empty,urdu,misspelt,khan,none,keyboard}.png`.

### LOC-5 · City in onboarding, Settings and the Today header
- **Depends on:** LOC-3, LOC-4
- **Scope:** Onboarding gets a city step after name and gender (before the notification step). Settings gets a row "شہر: {name}" that opens the picker. The Today header shows the city name; **widgets don't** (decision 23).
- **Test (emulator):** fresh install → onboarding with the city step → Today shows the city and its times; the Settings row shows it; screenshots.
- **Result (11 Dec):** `IDayService` gains `GetLocation()` (the latest history row, or Okara with v1's constants when none) and `SetLocation(place)` (a row from the **current** prayer day, false and no `Changed` when it is already the city; works before onboarding). `DayView.PlaceName` is the shown day's own city. The real `DayService` now takes an `ILocationStore` (in-memory when not given; the app passes SQLite's) and calculates every prayer day at its own row's location, with a calculator cached per location; when the history is empty, the first change writes Okara from the onboarding day first, so past days stay Okara. `InMemoryLocationStore` moved into Core (tests, fake). `FakeDayService` keeps the city in memory and shows it, but its times stay the fixed timetable. Onboarding: the city is a field after name and gender on the same form (filled in as اوکاڑہ, tap → picker), with "نماز کے اوقات اسی شہر کے حساب سے ہوں گے"; the intro says "تین باتیں" now; "شروع کریں" calls `SetLocation` before `SaveProfile`, so the onboarding day is found at the chosen city's Fajr; the notification step still follows. The keyboard is closed before the picker opens. Settings: a "شہر" section above the notification switches with the row "شہر: {name}" (→ picker → `SetLocation`) and the note "شہر بدلنے سے آج سے نئے اوقات لگیں گے۔ پچھلے دنوں کا ریکارڈ نہیں بدلے گا۔". The footer "نماز کے اوقات: {city} · جامعہ علوم اسلامیہ کراچی" follows the city in both. Today: the city in muted text after "میری نماز" in the header; widgets unchanged (decision 23). The picker also takes a hardware Enter. Tests: 5 contract tests (fake, real, SQLite) and `DayServiceLocationTests` (7). Emulator (emulator-5574): fresh install → name, مرد, city → Lahore → Today shows لاہور and Lahore's times (Fajr 5:25–6:52, Zuhr 11:57); `store show` → `locations: 2026-12-11 lahore`; Settings shows "شہر: لاہور"; `shots/LOC-5-emulator-*.png`.

### LOC-6 · Changing the city
- **Depends on:** LOC-3
- **Scope:** A change applies **from the current prayer day** (a new history row). Afterwards: re-plan every alarm (widget tick and boundaries, "ending soon", gentle reminders, bedtime, wake alarm) and refresh every placed widget. Past days, gentle reminders and streaks use **each day's own location** from the history. **Recorded statuses are never recomputed.**
- **Test:** xUnit: a history spanning a change evaluates each day with its own location; a status recorded before the change keeps its value. Emulator: change Okara → Rawalpindi mid-day → Today, widgets and `--es notify plan` show Rawalpindi's times at once; Past days before the change still show Okara's.
- **Result (11 Dec):** The day service already calculates each day at its own city (LOC-5), and every change raises `Changed`, which redraws every placed widget and rebooks the widget tick and boundary alarm (`WidgetScheduler.RefreshAll`, from `GetToday()`) and the notification alarm (`NotificationScheduler.Sync`). What was still on Okara's constants was the code that plans from the stored data outside the day service: `NotificationScheduler` ("ending soon", gentle reminders and removing stale ones), `NotificationPoster`'s timeout and the Debug commands. They now use `MainApplication.Calculator`, the calculator at the current city's location (`PrayerTimeCalculator.For(location)`, cached and shared, `Default` for Okara; `DayService` uses the same cache). `ReminderContext` takes it, so R2's "tomorrow's Fajr" is the new city's too; past days and streaks read records, not times, so a change can't alter them. M11's bedtime notification plans through `NotificationPlan.Load`, which takes the same calculator, so bedtime moves with the city too; the wake alarm (SLP-6) must use `MainApplication.Calculator` and rebook in `Sync` (told to the SLP thread). Debug: `--es city <place id>` changes the city on the real engine, as Settings does. Tests: `LocationChangeTests` (4) besides LOC-5's. Emulator (emulator-5574, `--es seed week`, clock 13:00, main widget placed): before, Zuhr 12:00–2:47 and "ending soon" Zuhr 14:27, Asr 16:30, Maghrib 18:11; `--es city rawalpindi` → the widget at once 12:02–2:42 (1 گھنٹہ 42 منٹ), plan Zuhr 14:22, Asr 16:25, Maghrib 18:09; Today shows راولپنڈی and Fajr 5:33–7:02; 10 Dec in Past days still shows اوکاڑہ and 5:27–6:53, 12:00–2:46; the history is `2026-12-04 okara, 2026-12-11 rawalpindi` (the first change wrote Okara from the onboarding day). `shots/LOC-6-emulator-*.png`.

### LOC-7 · Docs, emulator and Samsung checks, release
- **Depends on:** LOC-5, LOC-6
- **Scope:** Update `README.md`, the PRD and `CLAUDE.md` ("Okara only" becomes "Punjab"). Emulator regression with two cities; Samsung check; raise `ApplicationVersion`, Release build, `privacy-audit.sh` (no new permission).
- **Test:** each item passes; results in `docs/test-runs/`.
- **Result (12 Dec):** `README.md` (city feature, places row, Onboarding screenshot and caption), the PRD (notes on Where, Scope, Onboarding and the prayer-time rules) and `CLAUDE.md` (intro and the M12 decision: what was built where) now say Punjab. `ApplicationVersion` 3, `ApplicationDisplayVersion` 1.2.0 (the next family APK, with M11's parts merged so far). Release build signed with Usama's key; `privacy-audit.sh` 9/9 with no new permission. Emulator: 1.1.0 → 1.2.0 upgrade keeps data and stays on Okara with the same times; a change to Multan on Release moves Today at once; Debug regression with Lahore, Rawalpindi and Dera Ghazi Khan. Details: `docs/test-runs/2026-12-12-loc-7-city-picker.md`. **Left: the Samsung check** (phone not connected).

---

## Open decisions

| # | Question | Default used in the plan |
| --- | --- | --- |
| 1 | Countdown between Islamic midnight and Fajr ("فجر شروع ہونے میں …" or none)? Open in `CLAUDE.md`. | Show the Fajr countdown, behind one constant (CORE-7). |
| 2 | Add a 4th project `MeriNamaz.Data` so storage is unit-tested on the Mac? | Proposed in M7; falls back to the store in the app. |
| 3 | Countdown rounding: round up (never "0 منٹ") or down? | Round up (CORE-11). |
| 4 | Dark mode in v1? PRD says colours must stay readable in both. | Light theme only for v1; dark is a follow-up. |
| 5 | Zuhr start: exactly solar noon, or noon + a small safety offset as many timetables do? | Decide from CORE-3's source during CORE-4. |
| 6 | Earliest past day: onboarding date? | Yes (PAST-2). |
| 7 | Undrawn widget states (sunrise/zawal makrooh, compact variants). | Derived from the main widget; screenshots for a quick OK. |
| 8 | M10: when is Asr's "ending soon" reminder? Its last 15 minutes are makrooh. | **Decided 7 Dec (Usama):** 20 minutes before the makrooh tail (sunset − 35 min), and the text names both times. The other four: 20 minutes before their window ends. |
| 9 | M10: where to ask for the notification permission? | **Decided 7 Dec (Usama): the onboarding step only.** No card on Today, since nobody uses v1; Settings (NTF-11) can turn it on later. |
| 10 | M10: a "نماز ادا کی" button on the "ending soon" notification? | **Decided 7 Dec (Usama):** yes; it records on time like the app's button. |
| 11 | M10: quiet hours? | **Decided 7 Dec (Usama):** gentle reminders: none from 22:00 to 07:00, nor between Islamic midnight and Fajr. "Ending soon" ignores quiet hours, since it follows prayer times (Isha's is about 22:55 in December, Fajr's about 6:30). |
| 12 | M10: which gentle reminder rules, and how often? Streaks are out of scope in v1. | **Decided 7 Dec (Usama):** R1–R4 (NTF-4), at most one a day, with cooldowns; streak milestones at 2, 3, 7, 10, 14 and 30 days (Usama, 7 Dec), then every 30. A streak may appear only as a reminder message ("مسلسل 7 دن…"), with no streak screen or stats. |
| 13 | M10: how loud? (fixed once a channel is created) | **Decided 7 Dec (Usama):** "Ending soon": default importance with the phone's default notification sound (no pop-up). Gentle reminders: low (silent, no sound). |
| 14 | M10: Quran and hadith lines in gentle reminders? | **Decided 7 Dec (Usama):** yes, one short line from a fixed list of five, shown as مفہوم with its reference, each checked by Usama or a scholar first (`docs/notifications-copy.md`). |
| 15 | M10: where are the on/off switches? | **Decided 7 Dec (Usama):** in the app: bring forward the notification part of the phase-2 Settings screen (NTF-11). Android's own per-channel switches work as well. |
| 16 | M10: notification font | **Decided 7 Dec (Usama):** the system's Urdu font (Naskh); Nastaliq isn't possible in a standard notification. |
| 17 | M11: bedtime reminder defaults? | **Decided 11 Dec (Usama):** on by default, on its own channel `bedtime` ("سونے کا وقت", default importance). Sleep target 7 h by default, adjustable (6, 6.5, 7, 7.5, 8, 9). Wake offset: Fajr start + 15 min by default (0, 15, 30, 45). |
| 18 | M11: what if the night is too short for the sleep target? | **Decided 11 Dec (Usama):** bedtime = max(Isha start + 30 min, next Fajr + wake offset − sleep target − 15 min). When the second term is earlier, it is a short night: fire at Isha + 30 and say how many hours are possible. |
| 19 | M11: bedtime vs quiet hours and gentle reminders? | **Decided 11 Dec (Usama):** bedtime ignores quiet hours (22:00–07:00); on nights bedtime is on, R2's Fajr nudge is skipped; a gentle reminder due within 30 min before bedtime is folded into the bedtime text as one extra line and logged as that day's reminder; bedtime doesn't count toward the one-a-day cap. |
| 20 | M11: a Fajr wake alarm? | **Decided 11 Dec (Usama):** yes, optional, at Fajr start + the wake offset with `SetAlarmClock` and snooze. **Off by default, 5-minute snooze, silent on excused days** (Usama, SLP-1, 11 Dec). `USE_FULL_SCREEN_INTENT` **added** (Usama, 12 Dec), used only by the wake alarm. |
| 21 | M12: how is the location chosen? | **Decided 11 Dec (Usama):** a fixed list of Punjab places (80–120, from GeoNames) shipped in the app. No GPS ("use my location" descoped, no `ACCESS_COARSE_LOCATION`), no `INTERNET`. The rest of Pakistan and other countries are out of scope for now. |
| 22 | M12: existing users and changes? | **Decided 11 Dec (Usama):** schema v3 writes one Okara row (today's constants) from the onboarding date, so existing users stay on Okara. A change applies from the current prayer day; past days use their own location; recorded statuses are never recomputed. |
| 23 | M12: where is the city shown? | **Decided 11 Dec (Usama):** in onboarding, a Settings row "شہر: …" and the Today header; not on widgets. |


---

## What can run in parallel

Tasks on the same line can run at the same time.

1. **Now:** SET-5, SPK-2, and **CORE-2 → CORE-11** in Core.
2. **SPK-1** (fonts are in) · **UI-1 → UI-2 → UI-3**.
3. **Frontend lanes after UI-2/UI-3**, side by side:
   - Today: TODAY-1 → TODAY-2, TODAY-3, TODAY-4, TODAY-5 → TODAY-6 → TODAY-7, TODAY-8, TODAY-9, TODAY-10.
   - Widgets: WID-1 → WID-2 → WID-5, WID-6, WID-7, WID-8 together; WID-3 after TODAY-5; WID-4 after TODAY-6.
   - Onboarding/Past: ONB-1 after TODAY-1; PAST-1 after TODAY-5.
4. **Backend can start any time after UI-1** without blocking the UI: CORE-1, CORE-3 → CORE-4 → CORE-5 → CORE-6 → (CORE-7, CORE-8, CORE-12) → (CORE-9, CORE-10); DATA-1 → DATA-2 alongside. If you want strictly frontend first, hold it until M5 is done.
5. **Wiring:** DATA-3, DATA-4 → WIRE-1 → WIRE-2, WIRE-3 → WIRE-4 → M9.
6. **Notifications (M10), after NTF-1:** Core lane NTF-2 → NTF-3, NTF-4 (together) → NTF-5; app lane NTF-6 → NTF-7, and NTF-8 once NTF-3/NTF-4 land → NTF-9 → NTF-10; NTF-11 after NTF-7; NTF-12 last, after REL-3 frees the Samsung. NTF-6, NTF-7 and NTF-9 all touch the manifest or `MainActivity`, so merge them one by one.
7. **Sleep and Fajr (M11):** SLP-1 and SLP-3 together → SLP-2 (after SLP-1) → SLP-4; SLP-5 and SLP-6 after SLP-3, alongside; SLP-7 last.
8. **Location (M12), can run beside M11:** LOC-1 and LOC-2 together → LOC-3 (after LOC-2), LOC-4 (after LOC-1) → LOC-5, LOC-6 → LOC-7. SLP-3 and LOC-3 both touch the store's migration list, and SLP-5 and LOC-5 both touch `SettingsActivity`, so merge each pair one by one.

**Practical limits:** device checks run one at a time on the emulator (and the Samsung for the One UI checks); tasks that edit `AndroidManifest.xml`, the csproj or `colors.xml` at the same time need merging one by one.
