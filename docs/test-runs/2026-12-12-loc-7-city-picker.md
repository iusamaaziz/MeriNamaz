# LOC-7 · City picker (M12) release checks

12 Dec 2026, about 00:30 PKT. Emulator `emulator-5574` (AVD `merinamaz_loc`, Android 16, Pixel launcher).
Version 1.2.0 (`ApplicationVersion` 3), built from branch `loc-7` (LOC-1…6 plus M11's SLP-1…4 from main).

| # | Check | Result |
| --- | --- | --- |
| 1 | `dotnet test` (Core, Data, engine, places, search, location history) | PASS: all tests green |
| 2 | `scripts/privacy-audit.sh` on the signed Release APK | PASS 9/9. Permissions are exactly `USE_EXACT_ALARM`, `SCHEDULE_EXACT_ALARM` (max SDK 32), `RECEIVE_BOOT_COMPLETED`, `POST_NOTIFICATIONS`: no `INTERNET`, no location permission. `CityPickerActivity` is not exported in Release. |
| 3 | Upgrade 1.1.0 → 1.2.0 (Release, same key): onboarded on 1.1.0 as "Usama", Fajr recorded as qaza, then 1.2.0 installed over it | PASS: profile and record kept, schema migrated to v3 with one Okara row, Today shows "اوکاڑہ" with the same times as 1.1.0 (Fajr 5:28–6:53, Isha 6:31–11:17). `shots/LOC-7-emulator-release-upgraded-okara.png` |
| 4 | Second city on Release: Settings → "شہر: اوکاڑہ" → search "multan" → ملتان | PASS: Settings shows "شہر: ملتان"; Today shows ملتان and Multan's times at once (Fajr 5:35–7:00, Isha 6:40–11:25); the qaza Fajr record is unchanged. `shots/LOC-7-emulator-release-{settings,today}-multan.png` |
| 5 | Debug regression, two cities (LOC-5, LOC-6): fresh onboarding with Lahore; Okara → Rawalpindi mid-day with the main widget placed; Okara → Dera Ghazi Khan for the notification plan | PASS: Today, widget, "ending soon", gentle reminder and bedtime times moved with the city; 10 Dec in Past days kept Okara's times. `shots/LOC-5-*`, `shots/LOC-6-*` |
| 6 | Samsung SM-S711B (Android 16, One UI), 12 Dec ~00:30 PKT, as a separate Debug copy (`com.usamaaziz.merinamaz.loccheck`, uninstalled afterwards) so Usama's own app and data were not touched | PASS: the picker draws right on One UI (Nastaliq names, tick and teal fill on Okara, footer; `shots/LOC-7-samsung-picker.png`); an Urdu search finds Sahiwal; `--es city multan` → the notification plan moves to Multan's times (Zuhr 14:36, Asr 16:39, bedtime 22:35) and a past day still shows اوکاڑہ (`shots/LOC-7-samsung-past-day-okara.png`). Not done on the phone: pinning a widget (One UI didn't show the pin sheet from adb); widget refresh after a change is checked on the emulator. The in-place upgrade of Usama's own app to 1.2.0 was done separately (by the bedtime thread, 00:27): it now shows اوکاڑہ with his data kept. |
