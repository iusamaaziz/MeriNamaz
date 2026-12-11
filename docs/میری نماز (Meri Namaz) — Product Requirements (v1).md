# میری نماز (Meri Namaz) — Product Requirements (v1)

Nov 28, 2026 · @Usama

## Overview

An Android app where each family member tracks their own five daily fard prayers. A home-screen widget shows the current prayer window, the minutes left, and the day's progress as checkpoints.

- **Who:** each family member installs it on their own phone. One person per install.
- **Where:** Okara, Pakistan only in v1. Since M12 (Dec 2026) the person picks their city from a fixed list of places in Punjab, Okara by default; see `CLAUDE.md` → Location. The APK is installed directly on family phones, not through the Play Store.
- **Principles:** data never leaves the phone. Urdu first. Recording a prayer takes one tap after opening the app from the widget.

## Scope

v1 covers the five fard prayers, the widget, and one-tap recording with automatic colouring. Everything else waits for a later version.

**In v1**

- Setup: name and gender only
- Prayer times for Okara: Karachi method, Standard Asr (since M12: for the chosen Punjab city)
- Home-screen widget: current window, minute countdown, makrooh state, 5-checkpoint progress bar
- Today screen: one-tap recording, automatic on-time / qaza / missed colours
- Past days: view only. Recording is limited to the current prayer day
- Excused day (women only): mark a whole day, shown discreetly in grey
- Urdu Nastaliq interface, English digits, right-to-left layout

**Out of scope for now**

- GPS or other cities (M12 later added a fixed list of Punjab cities; GPS and the rest of Pakistan stay out)
- Notifications and azan
- Jumu'ah in place of Zuhr on Fridays
- Witr and sunnah prayers
- Stats, streaks, qaza backlog count
- Hijri date
- Backup or export
- Family view or syncing between phones

## Onboarding

Setup appears once, on first launch, and asks two things.

1. **Name (نام):** a text field, shown in the app's header.
2. **Gender (مرد / عورت):** decides whether the excused-day option exists. It can't be changed after setup.

Location is fixed to Okara, so setup asks for no permissions. (Since M12 setup also asks for the city, picked from a list shipped in the app: still no location permission.) After setup the app opens straight to Today and suggests adding the widget.

## Prayer time rules

The phone calculates times for Okara (about 30.81° N, 73.45° E, Pakistan time UTC+5; since M12, for the chosen Punjab city, each day at the city it had) using the University of Islamic Sciences, Karachi method: Fajr and Isha at 18° below the horizon, and Standard Asr (shadow equal to the object's length).

| Prayer | Window starts | Window ends | Makrooh period on widget |
| --- | --- | --- | --- |
| Fajr | True dawn (18°) | Sunrise | — |
| Zuhr | After zawal (solar noon) | Asr starts | — |
| Asr | Shadow = 1× length (Standard) | Sunset | Last 15 min before sunset. Still counts as on-time Asr. |
| Maghrib | Sunset | Isha starts | — |
| Isha | Twilight ends (18°) | Islamic midnight (halfway from sunset to Fajr) | — |

**Forbidden (makrooh) periods**, all 15 minutes:

- Sunrise: the first 15 minutes after sunrise
- Zawal: the 15 minutes before Zuhr starts
- Sunset: the last 15 minutes of Asr

**Gap:** from the end of the sunrise period until zawal there is no fard prayer, so the widget counts down to Zuhr instead.

**Prayer day:** a day runs from Fajr to the next Fajr, not midnight to midnight. Isha prayed after Islamic midnight counts as qaza for the evening before, and the progress bar resets at Fajr.

## Prayer statuses and colours

Status depends on when the person prayed, not when they tapped. Missed prayers turn red on their own once the window ends.

| Status | When it applies | Colour |
| --- | --- | --- |
| Upcoming | Window has not started | Neutral outline |
| Current | Inside the window, not yet recorded | Highlighted outline |
| On time | Recorded inside the window, or recorded later as "وقت پر" | Soft green |
| Qaza | Recorded after the window as "قضا" | Soft yellow |
| Missed | Window ended with nothing recorded | Soft red |
| Excused | Whole day marked excused (women only) | Grey |

**Recording rules**

- Tap inside the window: marked on time at once, no question.
- Tap after the window: the app asks "وقت پر پڑھی یا قضا؟"
- A red prayer can be recorded later the same prayer day, until the next Fajr. It turns yellow, or green if they answer on time. After that it stays red.
- A recorded prayer can be undone, to fix a mis-tap.
- Exact colour values are a design task. They must stay readable in light and dark mode.

## Home-screen widget

One widget, about 4×2 cells. Tapping anywhere opens the app on Today with the current prayer focused.

&#91;embedded content: widget mock-up · illustrative times\]

The track fills from Fajr on the right up to the current prayer. Each finished node shows its status colour.

**Top half: what's happening now**

| Moment | Widget shows |
| --- | --- |
| Inside a prayer window | Prayer name, window range (5:12 – 6:38), "ختم ہونے میں 1 گھنٹہ 22 منٹ" |
| Last 15 min of Asr | Asr as above, plus a "مکروہ وقت" badge |
| Sunrise or zawal period | "مکروہ وقت" and the minutes until it ends |
| Gap before zawal | "اگلی نماز: ظہر" and "شروع ہونے میں 3 گھنٹے 20 منٹ" |

The countdown changes every minute. Under one hour it shows minutes only ("45 منٹ").

**Bottom half: the day's checkpoints**

- Five nodes on a track, running right to left: Fajr on the right, Isha on the left.
- The track fills up to the current prayer, like levels on a mission map.
- Each node takes its status colour. The current node is larger and highlighted.
- On an excused day all five nodes are plain grey, with no label or icon. It looks like an inactive day, so nothing gives it away on the home screen.

## App screens

The app has three screens. Today is the one people use every day.

1. **Today (main screen)**
   - Header: the person's name and the date.
   - Five prayer rows, top to bottom, each with its name, time range and status colour.
   - Opened from the widget, it scrolls to and highlights the current prayer.
   - Tap a row to record it (rules under Prayer statuses).
2. **Past days**
   - Arrows or a swipe move to earlier days. Same list, same colours.
   - View only in v1. Nothing can be recorded or changed on past days.
3. **Settings**
   - Edit name.

**Excused day (women only):** a quiet option in the day's menu, labelled neutrally (عذر). It turns the whole day grey and can be removed. Men never see it.

## Language and typography

The whole interface is in Urdu, laid out right to left.

- **Font:** Noto Nastaliq Urdu, the Urdu font iPhones use. It's free to bundle (SIL Open Font License).
- **Digits:** English (0–9) for times and counts, set in a plain sans font so they stay legible beside Nastaliq.
- **Line height:** Nastaliq is tall. The widget and list rows need extra vertical room so letters aren't clipped.
- **Time format:** 12-hour (5:12).

## Data and privacy

Everything stays in a local database on the phone. There's no account, and the app doesn't request internet access.

- **Stored:** name, gender, one record per prayer per day (status and time recorded), and excused days.
- **Not stored:** prayer times. They're calculated on the phone each day.
- **Risk:** uninstalling the app or losing the phone deletes the history. Backup is out of scope, and Android's automatic Google backup is turned off so nothing leaves the phone.

## Technical notes

Suggested stack, for the build phase. None of this changes what users see.

- **App:** Kotlin, Jetpack Compose. **Widget:** Jetpack Glance.
- **Prayer times:** the open-source Adhan library, which supports the Karachi method and Standard Asr.
- **Storage:** Room (SQLite).
- **Widget updates:** a scheduled update at each window boundary, plus a refresh every minute for the countdown.
  - On Android 12 and later, exact timing needs the "Alarms & reminders" permission. Without it, a boundary may show a minute or two late.
  - While the screen is off Android pauses updates. The widget catches up as soon as the screen turns on, which is the only time it's seen.
- **Minimum Android version:** 8.0 suggested.

## Decisions

All open questions were answered on 28 Nov 2026. Nothing blocks the design phase.

| Question | Decision |
| --- | --- |
| When Isha ends | Islamic midnight |
| Distribution | APK installed directly |
| Spec item 2 | A typo, nothing missing |
| Time format | 12-hour |
| Gender after setup | Fixed |
| Android Google backup | Off, data stays on the phone |
| Editing past days | Current prayer day only, for now |
| App name | میری نماز |
