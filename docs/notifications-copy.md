# میری نماز — Notification copy (DRAFT for review, 7 Dec 2026)

Draft Urdu text for M10 (`docs/TASKS.md`, NTF-1). Nothing here is final until Usama approves it; NTF-5 builds exactly what this file says. `{…}` is filled in by the app: prayer names, times like `5:04` and countdowns like `20 منٹ` come from `UrduFormat`, as on Today.

**Tone rules.** Speak to "آپ", never blame. Say "درج نہیں ہوئی" (not recorded), not "آپ نے نہیں پڑھی" (you didn't pray): the app only knows what was recorded. No counts of misses in the text. The verbs agree with نماز (feminine), so the same text works for men and women.

## Channels (Android Settings → Apps → میری نماز → Notifications)

| Channel id | Name | Description | Importance (decision 13) |
| --- | --- | --- | --- |
| `prayer_ending` | نماز کا وقت ختم ہونے سے پہلے | جب کسی نماز کا وقت ختم ہونے میں 20 منٹ رہ جائیں اور وہ ابھی درج نہ ہو۔ | Default: the phone's default notification sound, no pop-up (decided 7 Dec) |
| `gentle_reminders` | یاد دہانیاں | آپ کے ریکارڈ کو دیکھ کر کبھی کبھار ایک یاد دہانی، دن میں ایک سے زیادہ نہیں۔ | Low: silent (decided 7 Dec) |

## 1 · Ending soon (20 minutes before the window ends)

| When | Title | Body |
| --- | --- | --- |
| Fajr, Zuhr, Maghrib, Isha | {نماز} کا وقت {20 منٹ} میں ختم ہو رہا ہے | {نماز} ابھی درج نہیں ہوئی۔ وقت {6:51} تک ہے۔ |
| Asr (decision 8: 20 min before makrooh) | عصر کا مکروہ وقت {20 منٹ} میں شروع ہو رہا ہے | عصر ابھی درج نہیں ہوئی۔ مکروہ وقت {4:49} سے، اور عصر کا وقت {5:04} تک ہے۔ |

- Action button: **نماز ادا کی** (the same words as the app's button). Tapping it records the prayer and the notification simply goes away; no confirmation (Usama, 7 Dec).
- Tap: opens Today on that prayer.
- {20 منٹ} is normally exactly 20; it is less when the phone was off and the notification fires late.

## 2 · Gentle reminders (at most one a day)

| Rule | When | Title | Body | Reference line |
| --- | --- | --- | --- | --- |
| R1 Missed today, still recordable | Isha start + 30 min | One: آج کی {ظہر} درج نہیں ہوئی · Several: آج کی {2} نمازیں درج نہیں ہوئیں | اگر رہ گئی ہوں تو فجر سے پہلے قضا پڑھ کر یہاں درج کی جا سکتی ہیں۔ | Q1 |
| R2 Fajr often missed | The evening before, Isha start + 30 min | کل کی فجر | کل فجر کا وقت {5:25} سے {6:51} تک ہے۔ اللہ آسانی فرمائے۔ | Q2 |
| R2 Another prayer often missed | Its window start + 5 min | {ظہر} کا وقت شروع ہو گیا ہے | {ظہر} کا وقت {2:46} تک ہے۔ | Q3 |
| R3 Consistency (2, 3, 7, 10, 14, 30 days, then every 30) | 08:00 the next morning | ماشاءاللہ | مسلسل {7} دن پانچوں نمازیں وقت پر۔ اللہ قبول فرمائے۔ | Q4 |
| R4 Nothing recorded for 2 days | 08:00 | {نام}، السلام علیکم | کچھ دنوں سے کوئی نماز درج نہیں ہوئی۔ آج کی نمازیں درج کرتے رہیں تو حساب رکھنا آسان رہے گا۔ | Q5 |

## Reference lines (decision 14) — CHECK EACH BEFORE APPROVAL

**In the app (NTF-5):** each line is `ReferenceLines.Q1…Q5` in `MeriNamaz.Core/Notifications/NotificationText.cs` with `Checked: false`, so reminders go out **without** the line until Usama checks it; then set that line's `Checked` to `true` (a test lists any that are on). The source's number is shown in Western digits, as `(صحیح بخاری 6464)`.

Shown under the body as a second line, in plain Urdu meaning (مفہوم), not a word-for-word translation. Hadith numbers follow sunnah.com's numbering. **Usama, or someone he trusts, should check every line against its source before it ships**; drop any that isn't right.

| Id | Text (مفہوم) | Source |
| --- | --- | --- |
| Q1 | جو نماز بھول جائے یا سوتا رہ جائے، تو جب یاد آئے پڑھ لے۔ | صحیح مسلم 684 ([sunnah.com/muslim:684c](https://sunnah.com/muslim:684c)) |
| Q2 | جس نے فجر کی نماز پڑھی وہ اللہ کی حفاظت میں ہے۔ | صحیح مسلم 657 (check: some translations add "with the congregation"; if so, use Q3 or Q5 instead) |
| Q3 | اللہ کو سب سے زیادہ پسند عمل نماز کو اس کے وقت پر پڑھنا ہے۔ | صحیح بخاری 527 ([sunnah.com/bukhari:527](https://sunnah.com/bukhari:527)) |
| Q4 | اللہ کو وہ عمل سب سے زیادہ پسند ہے جو ہمیشہ کیا جائے، چاہے تھوڑا ہو۔ | صحیح بخاری 6464 ([sunnah.com/bukhari:6464](https://sunnah.com/bukhari:6464)) |
| Q5 | بے شک نماز مومنوں پر مقررہ وقتوں میں فرض ہے۔ | سورۃ النساء 4:103 |

## Permission ask (NTF-7)

| Where | Text |
| --- | --- |
| Onboarding step title | یاد دہانیاں |
| Onboarding step body | جب کسی نماز کا وقت ختم ہونے میں 20 منٹ رہ جائیں اور وہ درج نہ ہو، تو ایپ آپ کو بتا دے گی۔ کبھی کبھار ایک اور یاد دہانی بھی آ سکتی ہے۔ سب کچھ اسی فون پر رہتا ہے۔ |
| Buttons | اجازت دیں · ابھی نہیں (below Android 13: ٹھیک ہے) |
| Settings row when blocked | اطلاعات کی اجازت نہیں · Button: اجازت دیں |
