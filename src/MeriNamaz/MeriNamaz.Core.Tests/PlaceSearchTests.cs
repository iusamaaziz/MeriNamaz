using MeriNamaz.Core.Places;

namespace MeriNamaz.Core.Tests;

/// <summary>LOC-4: the city picker's search and order.</summary>
public class PlaceSearchTests
{
    private static string[] Ids(IEnumerable<Place> places) => places.Select(p => p.Id).ToArray();

    [Theory]
    [InlineData("Sahiwal")]
    [InlineData("sahiwal")]
    [InlineData("SAHIWAL")]
    [InlineData("Sahiwaal")]
    [InlineData("Saheewal")]
    [InlineData("ساہیوال")]
    [InlineData("ساھیوال")] // ھ typed for ہ, a common slip on phone keyboards
    [InlineData("Sāhīwāl")]
    [InlineData("  sahi ")]
    public void Finds_Sahiwal_in_Urdu_English_and_common_spellings(string query)
    {
        var results = PlaceSearch.Search(query);
        Assert.Contains("sahiwal", Ids(results));
    }

    [Theory]
    [InlineData("Okara", "اوکاڑہ")]
    [InlineData("lahore", "لاہور")]
    [InlineData("Pindi", "راولپنڈی")]
    [InlineData("DG Khan", "ڈیرہ غازی خان")]
    [InlineData("d.g. khan", "ڈیرہ غازی خان")]
    [InlineData("Lyallpur", "فیصل آباد")]
    [InlineData("Shekhupura", "شیخوپورہ")]
    [InlineData("Rahim Yar", "رحیم یار خان")]
    [InlineData("Muree", "مری")]
    public void English_and_Urdu_queries_find_the_same_place(string english, string urdu)
    {
        var fromEnglish = PlaceSearch.Search(english);
        var fromUrdu = PlaceSearch.Search(urdu);

        Assert.NotEmpty(fromEnglish);
        Assert.Equal(fromUrdu[0], fromEnglish[0]);
        Assert.Equal(urdu, fromEnglish[0].UrduName);
    }

    [Fact]
    public void Arabic_lookalike_letters_still_match()
    {
        // "مری" typed with Arabic yeh, "سیالکوٹ" with Arabic kaf.
        Assert.Contains("murree", Ids(PlaceSearch.Search("مري")));
        Assert.Contains("sialkot", Ids(PlaceSearch.Search("سیالكوٹ")));
    }

    [Fact]
    public void Urdu_diacritics_are_ignored()
    {
        Assert.Equal("multan", PlaceSearch.Search("مُلتان")[0].Id);
    }

    [Fact]
    public void Prefix_matches_come_before_contains_matches()
    {
        // Places whose name starts with "Khan" come before ones that only contain it, even pinned ones.
        var khan = Ids(PlaceSearch.Search("khan"));
        Assert.True(Array.IndexOf(khan, "khanewal") < Array.IndexOf(khan, "rahim-yar-khan"));
        Assert.True(Array.IndexOf(khan, "khanpur") < Array.IndexOf(khan, "dera-ghazi-khan"));
        var bah = Ids(PlaceSearch.Search("bah"));
        Assert.Equal(["bahawalpur", "bahawalnagar"], bah.Take(2)); // pinned first, then A–Z
    }

    [Fact]
    public void Empty_query_lists_pinned_then_the_rest_A_to_Z_in_Urdu()
    {
        var all = PlaceSearch.Search("");

        Assert.Equal(PlaceCatalog.All.Count, all.Count);
        Assert.Equal(
            ["okara", "lahore", "faisalabad", "rawalpindi", "gujranwala", "multan", "sargodha", "sialkot", "bahawalpur", "sahiwal"],
            Ids(all.Take(10)));

        var rest = all.Skip(10).Select(p => p.UrduName).ToList();
        Assert.Equal(rest.OrderBy(n => n, UrduCollation.Instance), rest);
        Assert.StartsWith("ا", rest[0]); // Attock (اٹک) or Ahmadpur East (احمد پور شرقیہ)
        Assert.Equal("یزمان", rest[^1]);
    }

    [Fact]
    public void Whitespace_only_query_is_the_empty_list()
    {
        Assert.Equal(PlaceSearch.Search(""), PlaceSearch.Search("   "));
    }

    [Fact]
    public void Nothing_matches_an_unknown_city()
    {
        Assert.Empty(PlaceSearch.Search("Karachi"));
        Assert.Empty(PlaceSearch.Search("کراچی"));
    }

    [Theory]
    [InlineData("پتوکی", "ٹوبہ ٹیک سنگھ")]   // پ before ٹ (code points put ٹ first)
    [InlineData("ٹیکسلا", "جام پور")]         // ٹ before ج
    [InlineData("کامونکی", "گجرات")]         // ک before گ
    [InlineData("خان پور", "خانیوال")]        // a space before any letter
    [InlineData("ہارون آباد", "یزمان")]       // ہ before ی
    public void Urdu_order_follows_the_alphabet(string first, string second)
    {
        Assert.True(UrduCollation.Instance.Compare(first, second) < 0, $"{first} should come before {second}");
        Assert.True(UrduCollation.Instance.Compare(second, first) > 0);
    }

    [Theory]
    [InlineData("Sahiwaal", "sahiwal")]
    [InlineData("D.G. Khan", "dgkhan")]
    [InlineData("Boorewala", "burewala")]
    [InlineData("مُلتان", "ملتان")]
    [InlineData("لالہ موسیٰ", "لالہموسی")]
    public void Fold_normalises_names(string input, string expected)
    {
        Assert.Equal(expected, PlaceSearch.Fold(input));
    }
}
