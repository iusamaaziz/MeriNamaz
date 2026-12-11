<div align="center">

<img src="docs/screenshots/app-icon.png" alt="Meri Namaz app icon" width="120">

# میری نماز · Meri Namaz

**A private, Urdu-first Android app for keeping track of your five daily prayers.**

</div>

Meri Namaz ("my prayer") lets each member of a family track their own five daily *fard* prayers on their own phone. It shows which prayer's time it is right now, how many minutes are left, and how the day is going, both in the app and in home-screen widgets. Everything is in Urdu, laid out right to left and set in Nastaliq.

It is deliberately small and private: one person per phone, prayer times for the person's own city in Punjab, Pakistan (picked from a list of 110 places shipped in the app, with no GPS), installed directly as an APK, and **no data ever leaves the phone**. The app does not even ask for the Internet permission.

<p align="center">
  <img src="docs/screenshots/today.png" alt="Today screen" width="220">
  &nbsp;
  <img src="docs/screenshots/home-screen-widgets.png" alt="Widgets on the home screen" width="220">
  &nbsp;
  <img src="docs/screenshots/late-prayer-question.png" alt="Asking whether a late prayer was on time or qaza" width="220">
</p>

## Features

- **Today at a glance.** A hero card shows the current prayer, its time window and a countdown ("ختم ہونے میں 1 گھنٹہ 12 منٹ"), with the day's five prayers as checkpoints underneath.
- **One-tap recording with automatic status.** Tap "نماز ادا کی" while a prayer's window is open and it's marked on time. A prayer whose window has passed turns red ("چھوٹ گئی") and can still be recorded until the next Fajr; the app asks whether it was prayed on time or as *qaza*. Every record can be undone.
- **Prayer-time rules that match the local timetable.** Times are calculated on the phone with the Karachi method (Fajr and Isha at 18°) and Standard Asr. The prayer day runs from Fajr to Fajr, and Isha ends at Islamic midnight; between midnight and Fajr the app keeps showing Isha so it can still be recorded.
- **Your city, without GPS.** Pick your city at setup from 110 places in Punjab, searching in Urdu or English ("Sahiwal", "Sahiwaal" or "ساہیوال"). Change it later in Settings: new times apply from the current prayer day, and past days keep the times they had.
- **Makrooh times.** Sunrise, zawal and the last 15 minutes of Asr are shown as "مکروہ وقت" with their own countdown.
- **Five home-screen widgets.** A main 4×2 widget plus four compact layouts (segmented bar, name pills, a 4×1 dots strip and a 2×2 ring). They update every minute and at every prayer-window boundary, with no app open.
- **Past days.** Browse earlier days and see how each prayer went (view only).
- **Gentle local notifications.** An "ending soon" alert 20 minutes before an unrecorded prayer's window closes, with a "نماز ادا کی" button that records it from the notification shade, and at most one gentle reminder a day, chosen from your own history. No reminders come between 10 PM and 7 AM, and both kinds can be switched off in Settings.
- **Private by design.** No Internet permission, no analytics, no backup (`allowBackup="false"`) and no accounts. Prayer history lives in a SQLite database inside the app's private storage.

## Screenshots

### The app

| Onboarding | Today | Late prayer | After midnight |
| :---: | :---: | :---: | :---: |
| <img src="docs/screenshots/onboarding.png" alt="Onboarding" width="190"> | <img src="docs/screenshots/today.png" alt="Today" width="190"> | <img src="docs/screenshots/late-prayer-question.png" alt="On time or qaza question" width="190"> | <img src="docs/screenshots/after-midnight.png" alt="Isha after midnight" width="190"> |
| Name and gender (asked once) and city | Current prayer, countdown, today's five | "ظہر کب پڑھی؟" On time or qaza | Isha is still shown, and still recordable, until Fajr |

| Day complete | Past days | Notification | Settings |
| :---: | :---: | :---: | :---: |
| <img src="docs/screenshots/day-complete.png" alt="All five prayers recorded" width="190"> | <img src="docs/screenshots/past-day.png" alt="Past day" width="190"> | <img src="docs/screenshots/notification.png" alt="Ending soon notification" width="190"> | <img src="docs/screenshots/settings.png" alt="Settings" width="190"> |
| All five recorded: green on time, amber qaza | A day's summary and each prayer's status | "Ending soon", recordable from the shade | Two switches for the local notifications |

### Widgets

Every widget is redrawn each minute. Below are the same nine moments of the day (current prayer, Asr with the makrooh badge, sunrise, zawal, the gap before Zuhr, Isha after midnight, all done, and so on) in three of the five layouts.

**Main widget (4×2)**

<img src="docs/screenshots/widget-main-states.png" alt="Main widget in nine states" width="760">

**Compact: segmented bar (4×2)** and **ring (2×2)**

<p>
  <img src="docs/screenshots/widget-bar-states.png" alt="Segmented bar widget in nine states" width="500">
  &nbsp;
  <img src="docs/screenshots/widget-ring-states.png" alt="Ring widget in nine states" width="250">
</p>

## How it's built

| Area | Choice |
| --- | --- |
| Platform | Android 8.0+ (minSdk 26), tested up to Android 16 |
| Language and SDK | C# on **.NET for Android** (`net10.0-android`), with native XML views (not MAUI) |
| IDE | JetBrains Rider (everything also runs from the terminal) |
| Layout | Right to left throughout (`supportsRtl`), one light theme |
| Fonts | Noto Nastaliq Urdu for text, with Inter's digits merged in (both SIL OFL) |
| Widgets | `AppWidgetProvider` + `RemoteViews`. Launchers ignore custom fonts in widgets, so all widget text is drawn in Nastaliq to bitmaps |
| Refresh | `AlarmManager`: a non-wakeup tick every minute plus alarms at each prayer-window boundary (`USE_EXACT_ALARM`) |
| Prayer times | A small port of the open-source [adhan-js](https://github.com/batoulapps/adhan-js) algorithm (MIT), with no NuGet dependency |
| Places | 110 Punjab towns and cities with coordinates from [GeoNames](https://www.geonames.org) (CC BY 4.0) and hand-written Urdu names, shipped inside the app |
| Storage | SQLite through [sqlite-net-pcl](https://github.com/praeclarum/sqlite-net) |
| Notifications | Local only: the app's own alarms and `NotificationManager`, no server and no push |
| Tests | xUnit v3 on Microsoft.Testing.Platform, checking the engine against published timetables for Okara and five other Punjab cities, and edge cases |

The only permissions the release APK asks for are exact alarms, starting again after a reboot, and posting its own notifications. `scripts/privacy-audit.sh` checks a built APK for exactly that before it is given out.

## Project structure

```
.
├── src/MeriNamaz/                  Rider solution (MeriNamaz.sln)
│   ├── MeriNamaz.Core/             Pure net10.0 library, no Android references
│   │   ├── Engine/                 Prayer times, prayer day (Fajr to Fajr), statuses, recording rules
│   │   ├── Contract/               IDayService and the view models the UI binds to
│   │   ├── Notifications/          "Ending soon" planning and notification text
│   │   ├── Reminders/              Rules engine for the daily gentle reminder
│   │   └── Fake/                   Named fake-data scenarios for UI work and debugging
│   ├── MeriNamaz.Core.Tests/       xUnit tests for the engine and reminder rules
│   ├── MeriNamaz.Data/             SQLite store (sqlite-net-pcl)
│   └── MeriNamaz/                  The Android app
│       ├── *Activity.cs            Onboarding, Today, Settings
│       ├── Views/                  Custom views: hero card, prayer rows, checkpoint track
│       ├── Widgets/                The five widgets, bitmap text and the refresh scheduler
│       ├── Notifications/          Channels, alarms, posting and the "نماز ادا کی" action
│       └── Resources/              Layouts, colours, fonts, adaptive icon
├── docs/                           Product requirements, design spec, task plan, release notes, licences
├── designs/                        HTML design artboards for every screen and widget
├── scripts/                        Build, run, emulator, privacy audit, font and icon tooling
└── shots/                          Emulator screenshots taken while each task was checked
```

`MeriNamaz.Core` takes the clock as an input and has no Android dependencies, so the whole prayer-day logic is unit tested on a normal .NET runtime. The app talks to it only through `IDayService`, which let the screens be built first against fake data and the real engine swapped in afterwards.

## Building and running

### Requirements

- .NET 10 SDK with the Android workload (`dotnet workload install android`)
- JDK 17 (for example Microsoft OpenJDK 17)
- Android SDK with platform 36 and build-tools 36
- JetBrains Rider, if you want the IDE run configurations (optional)

### Build and test

```bash
# Build the app
dotnet build src/MeriNamaz/MeriNamaz/MeriNamaz.csproj -f net10.0-android

# Run the engine tests
dotnet test --project src/MeriNamaz/MeriNamaz.Core.Tests
```

### Run on a device or emulator

```bash
# Build, install, launch and follow the app's log (Debug by default)
scripts/run.sh [Debug|Release]

# Or use a headless emulator (Android 16, Pakistan time zone)
scripts/emu.sh setup      # once
scripts/emu.sh start
scripts/emu.sh install
scripts/emu.sh launch
```

Rider has matching run configurations in `src/MeriNamaz/.run/`.

### Release APK

Release builds are signed with a key kept outside the repository; see [docs/release.md](docs/release.md) for creating the key, versioning and the APK's location. Without that key, a Release build falls back to the SDK debug key and warns.

To install, copy the APK to the phone and open it, allowing installs from that app when Android asks. To update, install the new APK over the old one. Don't uninstall first: that deletes the prayer history.

## Scope

Meri Namaz is intentionally narrow. It does **not** do GPS or other cities, azan or a notification at the start of every prayer, Jumu'ah, sunnah or witr, statistics or streak screens, Hijri dates, cloud backup or family sync.

Planned next: editing your name in Settings, and a way for women to mark a day as excused (عذر). The data model and screens already handle excused days; only the button to mark one is missing.

## Acknowledgements

- Prayer-time astronomy ported from [adhan-js](https://github.com/batoulapps/adhan-js) by Batoul Apps (MIT).
- [Noto Nastaliq Urdu](https://fonts.google.com/noto/specimen/Noto+Nastaliq+Urdu) and [Inter](https://rsms.me/inter/) fonts (SIL Open Font License 1.1).

Licence texts are in [docs/licenses](docs/licenses).
