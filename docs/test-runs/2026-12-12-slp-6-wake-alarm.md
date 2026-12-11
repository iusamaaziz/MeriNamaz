# SLP-6 · Fajr wake alarm on the emulator (12 Dec 2026)

Emulator `merinamaz_slp` (emulator-5576): Android 16 (API 36), Google APIs, arm64, Debug build, installed with `adb install` (sideloaded, as the family APK is). The debug clock (`--es now`) stood in for the morning; the alarm is booked as "real now + delay", like the app's other alarms.

| Check | Result |
| --- | --- |
| Wake alarm switch on (`--es sleep alarm=on`) at 05:40:30 | Booked for 05:43 (Fajr 05:28 + 15) with `SetAlarmClock`; `dumpsys alarm` lists `WAKE_RING` with `exactAllowReason=policy_permission`; the status bar shows the alarm icon |
| Screen off (`KEYCODE_SLEEP`), `deviceidle force-idle` (the emulator stopped at INACTIVE) | Rang at the minute: channel `wake_alarm`, importance high, `INSISTENT`, category alarm, two buttons |
| After ringing | Next one booked for tomorrow 05:44 |
| "5 منٹ بعد" | Stopped; rang again 5 min later; a replan in between (`--es notify sync`) kept the snooze |
| "بند کریں" | Stopped; tomorrow's alarm booked; no snooze left |
| 10-minute stop | `SetTimeoutAfter(10 min)` on the notification (not waited out on the emulator) |
| Snooze cut-off near sunrise | Unit-tested (`WakeAlarmPlannerTests`): no snooze when the next ring would be at or after Fajr's end |
| Silent days | Unit-tested: a woman's excused day, Fajr already recorded, switch off, no profile; a silent day books the next one |

## USE_FULL_SCREEN_INTENT (not added)

A throwaway build with `<uses-permission android:name="android.permission.USE_FULL_SCREEN_INTENT" />` (not committed), installed with adb on Android 16: `dumpsys package` showed **`granted=true`** at install, with no prompt. So on this emulator a sideloaded APK would get the full-screen alarm (over the lock screen, like the clock app). The permission is **not** in the app: adding it needs Usama's yes (decision 20), and then `scripts/privacy-audit.sh`'s allow list grows by exactly that one. The Samsung (One UI, Android 16) still has to be checked in SLP-7.

Without it, the alarm pops up as a high-priority notification and rings with the alarm sound; on a locked screen it shows in the lock-screen notifications and rings, but doesn't take over the screen.
