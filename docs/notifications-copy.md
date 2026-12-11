# میری نماز — Notification copy (DRAFT for review, 7 Dec 2026)

Draft Urdu text for M10 (`docs/TASKS.md`, NTF-1). Nothing here is final until Usama approves it; NTF-5 builds exactly what this file says. `{…}` is filled in by the app: prayer names, times like `5:04` and countdowns like `20 منٹ` come from `UrduFormat`, as on Today.

**Tone rules.** Speak to "آپ", never blame. Say "درج نہیں ہوئی" (not recorded), not "آپ نے نہیں پڑھی" (you didn't pray): the app only knows what was recorded. No counts of misses in the text. The verbs agree with نماز (feminine), so the same text works for men and women.

## Channels (Android Settings → Apps → میری نماز → Notifications)

| Channel id | Name | Description | Importance (decision 13) |
| --- | --- | --- | --- |
| `prayer_ending` | نماز کا وقت ختم ہونے سے پہلے | جب کسی نماز کا وقت ختم ہونے میں 20 منٹ رہ جائیں اور وہ ابھی درج نہ ہو۔ | Default: the phone's default notification sound, no pop-up (decided 7 Dec) |
| `gentle_reminders` | یاد دہانیاں | آپ کے ریکارڈ کو دیکھ کر کبھی کبھار ایک یاد دہانی، دن میں ایک سے زیادہ نہیں۔ | Low: silent (decided 7 Dec) |
| `bedtime` (M11) | سونے کا وقت | رات کو ایک بار: کب سوئیں کہ فجر سے پہلے نیند پوری ہو جائے۔ | Default: the phone's default notification sound, no pop-up (decision 17) |
| `wake_alarm` (M11) | فجر کا الارم | فجر کے لیے جگانے کا الارم، اگر ترتیبات میں آن ہو۔ | High: pops up, alarm sound (`AudioAttributes` usage alarm) that repeats until snooze or dismiss (SLP-6) |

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

## 3 · Bedtime (M11, decisions 17–19; SLP-1 draft, 11 Dec 2026)

Once a night, on the `bedtime` channel, at **bedtime = max(Isha start + 30 min, next Fajr + wake offset − sleep target − 15 min)**. The text is chosen when it fires, from what is recorded then.

| Case | Title | Body |
| --- | --- | --- |
| A · Isha recorded | سونے کا وقت | ابھی سو جائیں تو فجر سے پہلے {7 گھنٹے} کی نیند ہو جائے گی۔ فجر کا وقت {5:22} سے ہے۔ |
| B · Isha not recorded | سونے کا وقت | عشاء ابھی درج نہیں ہوئی۔ عشاء پڑھ کر سو جائیں تو فجر سے پہلے {7 گھنٹے} کی نیند ہو جائے گی۔ فجر کا وقت {5:22} سے ہے۔ |
| C · Short night, Isha recorded | سونے کا وقت | آج رات فجر سے پہلے نیند کے لیے تقریباً {6 گھنٹے} ہیں، اس لیے جلدی سو جائیں۔ فجر کا وقت {3:27} سے ہے۔ |
| C · Short night, Isha not recorded | سونے کا وقت | عشاء ابھی درج نہیں ہوئی۔ آج رات فجر سے پہلے نیند کے لیے تقریباً {6 گھنٹے} ہیں، اس لیے عشاء پڑھ کر جلدی سو جائیں۔ فجر کا وقت {3:27} سے ہے۔ |

- **Hours** (`UrduFormat`): whole hours as "{7} گھنٹے", half hours as "ساڑھے {6} گھنٹے". In A and B it is the sleep target itself. In C it is wake time − bedtime − 15 min, **rounded down to the half hour** (21 Jun in Okara with the defaults: 9:20 PM to 3:42 AM, less 15 min = 6 h 7 min → "6 گھنٹے").
- **Action** in B and in C without Isha: **نماز ادا کی**, which records Isha, as in "ending soon" (NTF-9). No action in A or C with Isha recorded.
- **Tap:** opens Today.
- **Folded-in gentle reminder** (decision 19): when a gentle reminder is due within 30 minutes before bedtime (in practice R1, which comes at Isha + 30), it is not posted on its own; one extra line goes under the body, and the sent log records it as that day's gentle reminder:
  - R1, one prayer: آج کی {ظہر} درج نہیں ہوئی، فجر سے پہلے قضا پڑھ کر درج کی جا سکتی ہے۔
  - R1, several: آج کی {2} نمازیں درج نہیں ہوئیں، فجر سے پہلے قضا پڑھ کر درج کی جا سکتی ہیں۔
  - R2 for Isha (only on a short night): no extra line, since case B or C already says Isha isn't recorded; still logged.
  - R2 for Fajr never folds in: it is skipped on bedtime nights. R3 and R4 come at 08:00, so they never fold in.
- **Reference line:** Q6 (below), under every case, once checked. A folded-in reminder's own reference line is dropped.

## 4 · Fajr wake alarm (M11, decision 20; Usama's SLP-1 answers, 11 Dec 2026)

Optional, **off by default** (Usama, 11 Dec). At **next Fajr start + wake offset**, with `AlarmManager.SetAlarmClock`, on the `wake_alarm` channel.

| Title | Body | Actions |
| --- | --- | --- |
| فجر کا وقت ہو گیا ہے | فجر کا وقت {6:46} تک ہے۔ اٹھ کر فجر پڑھ لیں۔ | {5 منٹ} بعد · بند کریں |

- **Snooze: 5 minutes** (Usama, 11 Dec). The snooze button shows only while the next ring would still be before Fajr's window ends (sunrise); after that only "بند کریں" shows.
- **Ringing:** the alarm sound repeats until snooze, dismiss or a tap (which opens Today and stops it). It stops by itself after 10 minutes, as the phone's clock app does, and is not snoozed automatically (suggested; change in SLP-6 if Usama prefers).
- **Silent** (not booked, or cancelled when it fires): on an **excused day** (Usama, 11 Dec; the day the Fajr belongs to, women only), when Fajr is already recorded, before onboarding, or with the switch off.
- Full screen over the lock screen needs `USE_FULL_SCREEN_INTENT`, which is only added with Usama's yes (SLP-6). Without it, the alarm is a high-priority notification with sound.

## 5 · Settings: sleep and Fajr (SLP-5)

Under a new heading **نیند اور فجر**, below the notification switches:

| Row | Label | Second line / choices |
| --- | --- | --- |
| Bedtime switch (on by default) | سونے کا وقت | رات کو ایک بار بتائے کہ کب سوئیں کہ فجر سے پہلے نیند پوری ہو۔ آج رات: {10:22} |
| Sleep target (default 7) | نیند کا ہدف | Choices 6 · 6½ · 7 · 7½ · 8 · 9 گھنٹے. Hint: بالغ 7+ گھنٹے، نوجوان 8–10، بچے 9–12 |
| Wake time (default 15) | اٹھنے کا وقت | Choices فوراً · 15 منٹ · 30 منٹ · 45 منٹ (after Fajr starts). Second line: فجر کے {15} منٹ بعد · {5:37}, or فجر شروع ہوتے ہی · {5:22} for 0 |
| Wake alarm switch (off by default) | فجر کا الارم | اٹھنے کے وقت پر الارم، {5} منٹ بعد دوبارہ بجانے کے ساتھ۔ |

- When the bedtime switch is off, "آج رات" is left out and the sleep target row is greyed out (it only drives bedtime). The wake time row stays active, since the wake alarm uses it too.
- The hint follows the common sleep guidance for adults, teenagers (13–18) and children (6–12); it advises, it doesn't limit the choices.

## Reference lines (decision 14) — CHECK EACH BEFORE APPROVAL

**In the app (NTF-5):** each line is `ReferenceLines.Q1…Q6` in `MeriNamaz.Core/Notifications/NotificationText.cs` with `Checked: false`, so reminders go out **without** the line until Usama checks it; then set that line's `Checked` to `true` (a test lists any that are on). The source's number is shown in Western digits, as `(صحیح بخاری 6464)`.

Shown under the body as a second line, in plain Urdu meaning (مفہوم), not a word-for-word translation. Hadith numbers follow sunnah.com's numbering. **Usama, or someone he trusts, should check every line against its source before it ships**; drop any that isn't right.

| Id | Text (مفہوم) | Source |
| --- | --- | --- |
| Q1 | جو نماز بھول جائے یا سوتا رہ جائے، تو جب یاد آئے پڑھ لے۔ | صحیح مسلم 684 ([sunnah.com/muslim:684c](https://sunnah.com/muslim:684c)) |
| Q2 | جس نے فجر کی نماز پڑھی وہ اللہ کی حفاظت میں ہے۔ | صحیح مسلم 657 (check: some translations add "with the congregation"; if so, use Q3 or Q5 instead) |
| Q3 | اللہ کو سب سے زیادہ پسند عمل نماز کو اس کے وقت پر پڑھنا ہے۔ | صحیح بخاری 527 ([sunnah.com/bukhari:527](https://sunnah.com/bukhari:527)) |
| Q4 | اللہ کو وہ عمل سب سے زیادہ پسند ہے جو ہمیشہ کیا جائے، چاہے تھوڑا ہو۔ | صحیح بخاری 6464 ([sunnah.com/bukhari:6464](https://sunnah.com/bukhari:6464)) |
| Q5 | بے شک نماز مومنوں پر مقررہ وقتوں میں فرض ہے۔ | سورۃ النساء 4:103 |
| Q6 (M11, bedtime) | رسول اللہ ﷺ عشاء سے پہلے سونے اور عشاء کے بعد باتیں کرنے کو ناپسند فرماتے تھے۔ | صحیح بخاری 568 ([sunnah.com/bukhari:568](https://sunnah.com/bukhari:568), narrated by Abu Barzah; chapter: what is disliked about sleeping before Isha) |

## Permission ask (NTF-7)

| Where | Text |
| --- | --- |
| Onboarding step title | یاد دہانیاں |
| Onboarding step body | جب کسی نماز کا وقت ختم ہونے میں 20 منٹ رہ جائیں اور وہ درج نہ ہو، تو ایپ آپ کو بتا دے گی۔ کبھی کبھار ایک اور یاد دہانی بھی آ سکتی ہے۔ سب کچھ اسی فون پر رہتا ہے۔ |
| Buttons | اجازت دیں · ابھی نہیں (below Android 13: ٹھیک ہے) |
| Settings row when blocked | اطلاعات کی اجازت نہیں · Button: اجازت دیں |
