# SPK-2 · Per-minute non-wakeup alarm

7 Dec 2026, on the emulator (`emulator-5560`, Android 16, plugged in). The Samsung run (One UI's battery manager, "Sleeping apps", real CPU sleep) is still to do; see the end.

## Result

The widget's minute refresh works as planned on stock Android: **one non-wakeup exact alarm (`SetExact(AlarmType.Rtc, …)`), rebooked by the receiver each time it fires.** `USE_EXACT_ALARM` is granted at install with no prompt. With the screen on, ticks arrive on the minute; with the screen off, Android holds them back; and the moment the screen turns on, the overdue tick fires.

In .NET terms: `AlarmManager` is the OS's timer service, like a scheduled job that lives outside our process. When it fires it delivers our `PendingIntent` (a pre-authorised message) to a `BroadcastReceiver`, starting the process if it isn't running. "Rtc" means wall-clock time and *non-wakeup*: an asleep phone isn't woken for it, so the countdown costs no battery.

## What was checked

**Permission.** `dumpsys package com.usamaaziz.merinamaz` shows `android.permission.USE_EXACT_ALARM: granted=true` straight after install, with no prompt and nothing in Settings. The manifest also declares `SCHEDULE_EXACT_ALARM` with `maxSdkVersion="32"`, because `USE_EXACT_ALARM` only exists from Android 13; Android 12 and 12L grant `SCHEDULE_EXACT_ALARM` by default. Android 8–11 need no permission.

**One exact alarm.** `dumpsys alarm` lists a single pending `RTC` alarm for `.SpikeTickReceiver` with `window=0` and `exactAllowReason=policy_permission`, so it really is exact. Rebooking replaces it (same request code with `FLAG_UPDATE_CURRENT`), and `Cancel` removes it.

**Timing**, from `adb logcat -s MeriNamaz.Tick` (Pakistan time):

| Phase | Ticks | Lateness |
| --- | --- | --- |
| Screen on, 14:28–14:33 | 5, one each minute (14:29 … 14:33) | 0.0–0.1 s |
| Screen off, 14:33–14:43 | 3 (14:37, 14:41, 14:42:33) instead of 10 | 180 s, 180 s, 33 s |
| Screen on at 14:43:15 | the overdue 14:43 tick fired at 14:43:15.27 | under 0.1 s after the screen came on |
| Screen on after that | 14:44 on time | 0.1 s |

The screen-off ticks are Android's own throttling (`delay_nonwakeup_alarms_while_screen_off=true` in `dumpsys alarm`): while the screen is off, non-wakeup alarms are held back and delivered in batches a few minutes apart. On the emulator the CPU never sleeps, so a few still get through; on a phone whose CPU is asleep, expect fewer or none. Either way, the widget isn't visible with the screen off, so a held-back tick costs nothing.

## What this means for WID-1

- Use exactly this: one `SetExact(AlarmType.Rtc, nextMinuteOrBoundary, pendingIntent)`, rebooked from the receiver. No wakeup alarms, no `setRepeating`, no foreground service.
- **No screen-on listener is needed.** The overdue alarm fires as soon as the screen turns on, which gives "catch up within seconds" for free. That's lucky, because `ACTION_SCREEN_ON` can't be received by a manifest receiver anyway.
- Keep the `CanScheduleExactAlarms()` check and fall back to an inexact `Set` if it ever returns false (it shouldn't with `USE_EXACT_ALARM`).
- Doze (deep idle after a long time unplugged and still) defers non-wakeup alarms further. That doesn't matter while the screen is off, and the screen-on catch-up above still applies. Not tested here: the emulator was plugged in.

## On the Samsung (One UI), 7 Dec

Checked with WID-1's `WidgetScheduler` (the same alarm, booked for the placed widgets) rather than the spike ticker:

- `USE_EXACT_ALARM: granted=true` and `RECEIVE_BOOT_COMPLETED: granted=true` straight after install; `dumpsys alarm` shows one RTC alarm with `window=0`, `exactAllowReason=policy_permission`.
- Screen on: a refresh every minute, on the minute (16:03:01, 16:04:00, 16:05:00, 16:06:00).
- Screen off from 16:06:09: held back to 16:08:10 and 16:12:01 (no wakeups).
- Unlocked at 16:14:11.68: the overdue refresh ran at 16:14:11.98, 0.3 s later. Again at 16:15:24.18 → 16:15:24.39.
- میری نماز is not in Settings → Battery → Background usage limits → "Sleeping apps" or "Deep sleeping apps" (checked by Usama).
- After a restart, without opening the app: at 16:20:40 the process started for `BOOT_COMPLETED` and the placed widgets, and the next refresh was booked (16:21:00), held back while the screen stayed off.
- Not checked: hours of disuse (One UI can move unused apps to "Sleeping apps" after a few days); watch for it in REL-3.

## The spike code

Removed in WID-9; WID-1's `WidgetScheduler` replaced it. Kept here for the record:


`src/MeriNamaz/MeriNamaz/Spike/SpikeTicker.cs` (`SpikeTickReceiver`, and `SpikeTickActivity` to start and stop it from adb). It is throwaway: WID-1's `WidgetScheduler` replaces it. The two permissions in `AndroidManifest.xml` stay.
