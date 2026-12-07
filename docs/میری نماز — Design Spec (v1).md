# میری نماز — Design Spec (v1)

Nov 28, 2026 · @Usama

## Overview

The [design canvas](https://claude.ai/artifact/Hssioj6hfqvcNBQ38e4b5i) holds six artboards: four phone screens, the widget in four states, and four compact widget options. This spec describes them as they stand today.

| Artboard | Size (px) | Interactive |
| --- | --- | --- |
| Onboarding | 390 × 844 | Yes: name field, gender toggle, start button |
| Today | 390 × 844 | Yes: record, late-prayer question, undo |
| Past day | 390 × 844 | No |
| Excused day (women) | 390 × 844 | No |
| Widget states | 380 × 200 widget, on an 880 × 640 board | Tapping opens Today |
| Compact widget options | 880 × 440 board | Tapping opens Today |

All times shown are samples for Okara on 28 Nov. The app calculates the real times.

## Visual language

A deep teal card carries the current prayer, the checkpoint track, and the widget. Everything else sits on a light grey-green ground.

| Role | Colour | Used for |
| --- | --- | --- |
| Ground | #F3F5F4 | Screen background |
| Card | #FFFFFF, border #DDE3E1 | Rows, day bar, secondary buttons |
| Ink | #16211E | Main text |
| Muted | #5B6763 | Secondary text and times |
| Hero and widget | #0E4F45 | Current-prayer card, widget background |
| Primary action | #0F6B5C | "نماز ادا کی" and "شروع کریں" buttons |
| Current ring | #7FD8B8 | Ring around the current checkpoint |
| Makrooh badge | #F2C230, text #3A2E00 | Widget makrooh state |

**Status colours**

| Status | Checkpoint | Row fill / border | Chip fill / text | Icon |
| --- | --- | --- | --- | --- |
| On time (وقت پر) | #2E9E6A | #EEF8F2 / #CBE9D7 | #D5EFE0 / #1E6E47 | Check |
| Qaza (قضا) | #D9A400 | #FDF6DE / #F1DE9C | #F8E7A8 / #6E5300 | Clock |
| Missed (چھوٹ گئی) | #E0625C | #FDF0EF / #F3CBC8 | #F9D6D3 / #A1322E | Cross |
| Current (جاری) | White, 44 px, 3 px #7FD8B8 ring | White / 2 px #0F6B5C | None, shows a button | Teal dot |
| Upcoming (باقی) | Card colour, white outline at 45% | White / #DDE3E1 | #EEF1F0 / #5B6763 | None |
| Excused (عذر) | #8A9692 | #EEF0EF / #DCE0DE | #E0E4E2 / #4E5A56 | None |

**Type and shape**

- Urdu text: Noto Nastaliq Urdu, line height 1.8–2.1 because Nastaliq is tall.
- Digits: Inter, kept left-to-right inside Urdu text.
- Sizes: current prayer 28 px (widget 24), app title 22, row names 17, body 13–15, labels 12.
- Corners: widget 28 px, hero 24, rows 16, chips 12. Touch targets are at least 44 px.
- Layout is right to left throughout. Fajr is the rightmost checkpoint.

## Screens

All four screens share one header, one day bar and one teal hero card, so the app feels like a single page that changes by day.

### Onboarding

- Logo: five checkpoints on a teal tile.
- Heading "خوش آمدید" and the line "شروع کرنے کے لیے صرف دو باتیں بتائیں".
- Name field "آپ کا نام", placeholder "نام لکھیں".
- Gender: two toggle buttons, مرد and عورت, with the note "یہ بعد میں تبدیل نہیں ہو سکتا".
- Footer: "نماز کے اوقات: اوکاڑہ · جامعہ علوم اسلامیہ کراچی" above a full-width "شروع کریں" button, which opens Today.

### Today

- Header: greeting with the person's name, the app name, and a settings button.
- Day bar: the previous-day arrow opens Past day. The date reads "ہفتہ، 28 نومبر · آج" and the next-day arrow is greyed out.
- Hero card: "موجودہ نماز", prayer name, time range, the "ختم ہونے میں" countdown, and the five-checkpoint track filled up to the current prayer.
- "آج کی نمازیں": five rows, each with a status dot, name and time range.
  - Current row: teal "نماز ادا کی" button.
  - Missed row: status chip and an outlined "ادا کر لی" button.
  - Recorded rows: status chip and a "واپس" (undo) link.
  - Upcoming rows: "باقی" chip.

### Past day

- Same header. Both arrows in the day bar are active.
- Lock banner: "پچھلے دن صرف دیکھے جا سکتے ہیں".
- The hero becomes "دن کا خلاصہ" with "5 میں سے 3 وقت پر" and a fully filled track.
- Rows show status chips only, with no buttons.

### Excused day (women)

- Today's layout, shown for a woman's profile.
- The hero keeps the times and countdown. All five checkpoints are plain grey with no icons.
- Rows are grey with a "عذر" chip and no record buttons.
- Footer line "آج کا دن عذر کے طور پر نشان زد ہے" with a "ہٹائیں" button.

## Recording flow

&#91;embedded content: recording flow on Today · 2 entry points, 1 question\]

A tap inside the window records on time straight away. «واپس» undoes a mark: the current prayer goes back to current, an earlier one back to missed.

## Widget

The widget is a 380 × 200 px teal card (#0E4F45, 28 px corners) and tapping anywhere opens Today. The top half shows the prayer and countdown; the bottom half shows the five-checkpoint track.

| State | Top line | Countdown | Checkpoints |
| --- | --- | --- | --- |
| Inside a window (Asr) | "موجودہ نماز" · عصر · 2:45 – 5:03 | "ختم ہونے میں 1 گھنٹہ 12 منٹ" | Fajr green, Zuhr red, Asr current, rest upcoming; track filled to Asr |
| Makrooh, last 15 min of Asr | As above, plus an amber "مکروہ وقت" badge | "ختم ہونے میں 9 منٹ" | As above |
| Gap after sunrise | "اگلی نماز" · ظہر · 11:58 – 2:45 | "شروع ہونے میں 3 گھنٹے 20 منٹ" | Fajr green, rest upcoming; track not filled |
| Excused day | "موجودہ وقت" · عصر · 2:45 – 5:03 | "ختم ہونے میں 1 گھنٹہ 12 منٹ" | All grey, no icons, no label; track not filled |

Checkpoints are 36 px circles; the current one is 44 px with a ring. Names sit under each checkpoint at 12 px.

## Compact widget options

Four smaller layouts replace the 36 px circles. None is chosen yet. Each shows the same moment: Fajr on time, Zuhr missed, Asr current.

| Option | Size | Progress shown as | Layout |
| --- | --- | --- | --- |
| A · Segmented bar | 4×2, 140 px tall | Five 8 px bars with names underneath; the current bar is 10 px with a ring | Prayer name and range on one line, countdown opposite |
| B · Name pills | 4×2, 128 px tall | Five 30 px pills with the name inside; the current pill is white with a ring; upcoming pills are outlined | Countdown on one line, ending "باقی" |
| C · Mini dots | 4×1, 84 px tall | Five 12 px dots on a thin line; the current dot is 16 px; no names | Prayer, dots and countdown in a single row |
| D · Square ring | 2×2, 170 px | Five arcs around a ring; the current arc is white | Prayer name and countdown in the centre; no time range |

## Placeholders and gaps

These parts of the design are samples or not drawn yet.

- Prayer times are samples for Okara on 28 Nov.
- The names احمد and عائشہ are examples.
- Settings: only the button exists; there is no screen.
- How a woman marks a day as excused isn't drawn. Only the marked day and its "ہٹائیں" button are.
- The sunrise and zawal makrooh widget states aren't drawn.
- The compact widget options show only the Asr state. Makrooh, gap and excused versions aren't drawn.
