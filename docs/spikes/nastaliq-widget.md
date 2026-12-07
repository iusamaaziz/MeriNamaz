# SPK-1 · Nastaliq in RemoteViews widgets

7 Dec 2026, on the emulator (`emulator-5560`, Android 16, Pixel launcher, 1080×2340 at 450 dpi). The One UI check on the Samsung is still to do (see the end).

## Result

**A widget layout can't use our bundled font.** `android:fontFamily="@font/urdu"` in a widget layout is silently ignored, and the launcher draws the text in the system Arabic font (Naskh). The launcher inflates our layout in its own process through a restricted context, and a restricted context can't load font resources. No warning is logged. `RemoteViews` has no setter for a typeface either, so there is no way to get Nastaliq into a widget `TextView`.

**What works: the app draws each piece of text to a bitmap in Nastaliq and the widget shows it in an `ImageView`.** Think of it as server-side rendering to an image: our process has the font, the launcher only receives pixels. With this, nothing clips at the default font size or at the largest (Android 16's 200%).

![TextView with @font (left) vs Nastaliq bitmaps (right), default font size](img/spk1-textview-vs-bitmap.png)

*Left: `TextView` with `@font/urdu`, which shows Naskh. Right: bitmaps. Both use the worst-case strings for each slot (tallest and deepest words), not one real state.*

![Font size 130% bitmaps; 200% TextView; 200% bitmaps](img/spk1-font-scale.png)

*Left: bitmaps at 130%. Middle: system-font `TextView` at 200%, where the countdown, the range and the checkpoint labels are cut off. Right: bitmaps at 200%, shrunk to fit.*

## How the bitmaps are made (the spike's `SpikeText`)

- The font is loaded in our process with `Resources.GetFont(Resource.Font.urdu_bold)` (API 26, so minSdk 26 still matters) and drawn with `Canvas.DrawText`.
- The string starts with U+200F (RLM) so the paragraph is right to left: "3 گھنٹے 20 منٹ" puts the 3 on the right. Time ranges stay wrapped in LTR isolates (U+2066…U+2069).
- **No clipping by construction:** the bitmap's height is the larger of a fixed box for the slot and the shaped text's ink (`Paint.GetTextBounds`), plus a small anti-aliasing margin. A word that is taller than the box makes a taller bitmap; it is never cut.
- **Steady baselines:** each slot has a minimum box in em above and below the baseline, taken from the tallest and deepest ink of every string that slot can show (measured with HarfBuzz on our font). So "فجر" and "عصر" give the same height and the layout doesn't jump between prayers.
- **Font size:** text sizes are in sp and go through `TypedValue.ApplyDimension(Sp)`, which follows the phone's font-size setting, non-linearly on Android 14+. Then the widget measures its own content against the size the launcher reports (`AppWidgetManager.GetAppWidgetOptions`: in portrait, `MinWidth` × `MaxHeight`) and scales all text down if it doesn't fit. The text grows with the font-size setting until the widget is full, then stops.
- **Time ranges use `@font/inter`**, not `@font/urdu`. Our merged font has Inter's digits but Nastaliq's space, which is very narrow, so "2:45 – 5:03" came out cramped.
- Each `ImageView` gets the text as its content description, for TalkBack.
- The node circles, track and badge pill stay as shape drawables in the layout. Only the text is a bitmap.

### Slot boxes (em above / below the baseline)

| Slot | Size | Weight | Box | Tallest / deepest string |
| --- | --- | --- | --- | --- |
| Top label ("موجودہ نماز", "اگلی نماز") | 12 | regular | 1.50 / 0.35 | اگلی نماز |
| Prayer name (widget title) | 24 (C: 20) | bold | 1.60 / 0.55 | فجر / ظہر |
| Makrooh badge | 12 | regular | 1.70 / 0.30 | مکروہ وقت |
| Time range (Inter) | 13 (C: 11) | regular | 0.95 / 0.25 | digits |
| "ختم ہونے میں" / "شروع ہونے میں" | 12 (C: 11) | regular | 1.45 / 0.65 | ختم ہونے میں |
| Countdown | 19 (C: 15) | bold | 2.05 / 0.15 | 3 گھنٹے 20 منٹ (گھنٹے is the tallest word we draw) |
| Checkpoint names | 12 | regular | 1.45 / 0.50 | فجر |

For comparison, the font's own line (hhea) is 1.904 / 0.596 em, and the bold face's glyph box reaches 1.98 / 1.52 em. A `TextView` would reserve 2.5–3.5 em per line; the boxes above need 1.9–2.2.

## Sizes the launcher gave

| Widget | Pixel launcher, portrait | Fit at 100% | Fit at 130% | Fit at 200% |
| --- | --- | --- | --- | --- |
| Main 4×2 | 275 × 189 dp | 1.00 | 0.85 | 0.61 |
| Compact C 4×1 | 275 × 86 dp | 1.00 | 0.83 | 0.61 |

At 100% the main widget's content just fills 189 dp, a little less than the design's 200. On a launcher with shorter cells, the text shrinks a little rather than clipping.

## Bitmap cost

One update of the main widget sends 418 KB of bitmaps (ARGB, 4 bytes a pixel), and compact C sends 192 KB; at 200% it's 528 KB and 239 KB. That is within RemoteViews' bitmap limit (about 1.5 × the screen's size in bytes, roughly 15 MB here) and fine once a minute. For WID-2, draw into `Alpha8` bitmaps (1 byte a pixel, a quarter of the size) and colour them with `RemoteViews.SetInt(id, "setColorFilter", color)`. That also lets one bitmap serve any colour.

## What this changes for the widget tasks

- **WID-2 to WID-8:** all widget text is drawn this way: an `ImageView` per text slot, filled by a shared text renderer. The layouts keep their structure in XML (RTL, padding, drawables). This is the same approach D's ring already needed.
- **WID-1:** a change of font size or display size doesn't send the widget an update, so the bitmaps would be stale until the next tick. The minute tick covers it; there's nothing extra to do.
- **CLAUDE.md** is updated: widgets draw Nastaliq to bitmaps, and minSdk 26 is needed for `Resources.GetFont` (and the pin-to-home-screen API) rather than for fonts in `RemoteViews`.

## On the Samsung (One UI), 7 Dec

![One UI: 100%; the TextView variant (Naskh); 200%](img/spk1-oneui.png)

*Left: the main widget and "Spike 4×1" at 100%. Middle: the spike switched to its `textview` variant shows Naskh, so One UI's launcher ignores `@font` too. Right: 200% font size; nothing clips, the 4×1 text scales to 0.82.*

- One UI gives a 4×1 widget **401 × 100 dp** (Pixel: 275 × 86) and the main 4×2 a 1127 × 635 px image. Both are roomier than the Pixel, so the drawing rarely needs to shrink.
- An Urdu name typed in onboarding shows correctly (checked by Usama).

## The spike code

Removed in WID-9; the widgets' `WidgetText` and `BitmapWidget` replaced it. Kept here for the record:


`src/MeriNamaz/MeriNamaz/Spike/` and the `spike_*` resources. Tapping a widget switches between the `textview` and `bitmap` layouts, and `adb shell am start -n com.usamaaziz.merinamaz/.SpikePinActivity --es which main|c` asks the launcher to add one. It is throwaway: remove it, apart from what WID-2 reuses, before M5.
