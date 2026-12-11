using System.Globalization;
using System.Text;

namespace MeriNamaz.Core.Places;

/// <summary>
/// The city picker's search and ordering (LOC-4), kept in Core so it is unit-tested. A query matches
/// a place's Urdu name, English name or any of its spellings, ignoring case, diacritics, spaces and
/// punctuation, Arabic lookalike letters, and doubled or long vowels in Latin ("Sahiwaal",
/// "Saheewal" and "ساہیوال" all find Sahiwal), and ہ typed for ھ or the other way round.
/// </summary>
public static class PlaceSearch
{
    /// <summary>
    /// With an empty query: the pinned places in their order (Okara and the big cities), then the rest
    /// A–Z in Urdu. Otherwise the matching places: those where a name starts with the query first, then
    /// those that only contain it, each group in the same order as the empty list.
    /// </summary>
    public static IReadOnlyList<Place> Search(string? query, IReadOnlyList<Place>? places = null)
    {
        places ??= PlaceCatalog.All;
        var ordered = places
            .OrderBy(p => p.Pinned > 0 ? 0 : 1)
            .ThenBy(p => p.Pinned)
            .ThenBy(p => p.UrduName, UrduCollation.Instance)
            .ToList();

        var key = Fold(query ?? "");
        if (key.Length == 0)
            return ordered;

        var starts = new List<Place>();
        var contains = new List<Place>();
        foreach (var place in ordered)
        {
            var keys = Keys(place);
            if (keys.Any(k => k.StartsWith(key, StringComparison.Ordinal)))
                starts.Add(place);
            else if (keys.Any(k => k.Contains(key, StringComparison.Ordinal)))
                contains.Add(place);
        }
        return [.. starts, .. contains];
    }

    private static IEnumerable<string> Keys(Place place) =>
        new[] { place.UrduName, place.EnglishName }.Concat(place.Spellings).Select(Fold);

    /// <summary>
    /// The search key of a name or query: lower case, no diacritics, no spaces or punctuation, Urdu
    /// letters for their Arabic lookalikes, ہ for ھ, and in Latin "ee" as "i", "oo" as "u" and any doubled
    /// letter as one.
    /// </summary>
    public static string Fold(string text)
    {
        var decomposed = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var raw in decomposed)
        {
            var c = char.ToLowerInvariant(raw);
            var category = CharUnicodeInfo.GetUnicodeCategory(c);
            if (category is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark)
                continue; // Latin accents, Urdu zer/zabar/pesh, superscript alef, hamza above
            if (!char.IsLetterOrDigit(c))
                continue; // spaces, hyphens, dots, apostrophes
            sb.Append(c switch
            {
                'ي' or 'ى' or 'ې' => 'ی',
                'ك' => 'ک',
                'ه' or 'ة' or 'ۃ' or 'ۂ' or 'ھ' => 'ہ', // phone keyboards mix up ہ and ھ
                'أ' or 'إ' or 'آ' or 'ٱ' => 'ا',
                _ => c,
            });
        }

        var latin = sb.ToString().Replace("ee", "i", StringComparison.Ordinal).Replace("oo", "u", StringComparison.Ordinal);
        var folded = new StringBuilder(latin.Length);
        foreach (var c in latin)
        {
            if (folded.Length > 0 && folded[^1] == c && c < 0x80)
                continue; // "Sahiwaal" → "sahiwal", "Muree" → "mure"
            folded.Append(c);
        }
        return folded.ToString();
    }
}

/// <summary>
/// Urdu alphabetical order (ا ب پ ت ٹ … ہ ھ ء ی ے), which Unicode code points don't follow: ٹ, پ,
/// چ, ڈ, ڑ, ک, گ, ہ and ی sit far from their places. Letters outside the alphabet sort after it by
/// code point; a space sorts before any letter, so "خان پور" comes before "خانیوال".
/// </summary>
public sealed class UrduCollation : IComparer<string>
{
    public static readonly UrduCollation Instance = new();

    private const string Alphabet = "آاأبپتٹثجچحخدڈذرڑزژسشصضطظعغفقکگلمنںوؤہۂھءیئے";

    public int Compare(string? x, string? y)
    {
        if (ReferenceEquals(x, y)) return 0;
        if (x is null) return -1;
        if (y is null) return 1;

        for (var i = 0; i < Math.Min(x.Length, y.Length); i++)
        {
            var diff = Rank(x[i]) - Rank(y[i]);
            if (diff != 0) return diff;
        }
        return x.Length - y.Length;
    }

    private static int Rank(char c)
    {
        if (c == ' ') return -1;
        var index = Alphabet.IndexOf(c);
        return index >= 0 ? index : Alphabet.Length + c;
    }
}
