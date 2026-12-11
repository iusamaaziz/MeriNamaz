# Third-party licences

## Fonts (SIL Open Font License 1.1)

| Bundled file (`src/MeriNamaz/MeriNamaz/Resources/font/`) | Source | Licence |
| --- | --- | --- |
| `urdu_regular.ttf`, `urdu_bold.ttf` ("MeriNamaz Urdu") | Noto Nastaliq Urdu v4.000 (hinted TTF), with the digits 0–9, colon and en dash taken from Inter 4.1 | [NotoNastaliqUrdu-OFL.txt](NotoNastaliqUrdu-OFL.txt), [Inter-OFL.txt](Inter-OFL.txt) |
| `inter_regular.ttf`, `inter_bold.ttf` | Inter 4.1, subset to Basic Latin and a few signs | [Inter-OFL.txt](Inter-OFL.txt) |

Neither font declares a Reserved Font Name, so modified versions may be made. The merged font is renamed "MeriNamaz Urdu" so it can't be mistaken for the original Noto font. Each bundled font keeps its copyright and the OFL notice in its name table (IDs 0, 13 and 14), which is how the licence travels inside the APK.

To rebuild the fonts, see `scripts/fonts/build_fonts.py`.

## Adhan (prayer-time calculation)

`src/MeriNamaz/MeriNamaz.Core/Engine/Astronomy.cs` is a port of parts of adhan-js
(https://github.com/batoulapps/adhan-js) by Batoul Apps, under the MIT License: `Adhan-MIT.txt`.

## GeoNames (place coordinates)

The latitudes and longitudes in `src/MeriNamaz/MeriNamaz.Core/Places/punjab-places.csv` (the city
picker's Punjab places, LOC-1) come from GeoNames (https://www.geonames.org), licensed under the
Creative Commons Attribution 4.0 License (https://creativecommons.org/licenses/by/4.0/). The data is
provided "as is" without warranty. Changes: a hand-picked subset of populated places in Punjab,
coordinates rounded to four decimals, Okara set to the app's earlier 30.81° N, 73.45° E, and Urdu names
and extra spellings added by hand. Rebuild with `scripts/places/build_places.py`.
