using MeriNamaz.Core.Places;

namespace MeriNamaz.Core.Tests;

/// <summary>LOC-1: the Punjab places file shipped inside Core.</summary>
public class PlaceCatalogTests
{
    // Punjab's extent with a little margin: Rajanpur's south tip is about 27.7° N, Attock's north
    // about 34.0° N; Dera Ghazi Khan's west edge about 69.3° E, Narowal's east about 75.4° E.
    private const double MinLatitude = 27.6, MaxLatitude = 34.1, MinLongitude = 69.2, MaxLongitude = 75.5;

    [Fact]
    public void File_parses_with_80_to_120_places()
    {
        Assert.InRange(PlaceCatalog.All.Count, 80, 120);
    }

    [Fact]
    public void Ids_and_geonames_ids_are_unique()
    {
        Assert.Equal(PlaceCatalog.All.Count, PlaceCatalog.All.Select(p => p.Id).Distinct().Count());
        Assert.Equal(PlaceCatalog.All.Count, PlaceCatalog.All.Select(p => p.GeoNameId).Distinct().Count());
        Assert.All(PlaceCatalog.All, p => Assert.Matches("^[a-z]+(-[a-z]+)*$", p.Id));
    }

    [Fact]
    public void Every_place_has_names_and_coordinates_inside_Punjab()
    {
        Assert.All(PlaceCatalog.All, p =>
        {
            Assert.False(string.IsNullOrWhiteSpace(p.EnglishName), p.Id);
            Assert.False(string.IsNullOrWhiteSpace(p.UrduName), p.Id);
            Assert.InRange(p.Latitude, MinLatitude, MaxLatitude);
            Assert.InRange(p.Longitude, MinLongitude, MaxLongitude);
            Assert.Equal("Asia/Karachi", p.TimeZoneId);
            Assert.Equal("Punjab", p.Province);
        });
    }

    [Fact]
    public void Urdu_names_are_Urdu_letters_only()
    {
        Assert.All(PlaceCatalog.All, p =>
            Assert.All(p.UrduName, c => Assert.True(
                c == ' ' || (c >= '؀' && c <= 'ۿ'),
                $"{p.Id}: '{c}' (U+{(int)c:X4}) in {p.UrduName}")));
    }

    /// <summary>No Arabic lookalike letters (ه, ي, ى, ك), as in CORE-11's guard.</summary>
    [Fact]
    public void Urdu_names_use_Urdu_letters_not_Arabic_lookalikes()
    {
        char[] arabicOnly = ['ه', 'ي', 'ى', 'ك'];
        Assert.All(PlaceCatalog.All, p => Assert.True(
            p.UrduName.IndexOfAny(arabicOnly) < 0, $"{p.Id}: {p.UrduName}"));
    }

    [Fact]
    public void Urdu_names_are_unique()
    {
        Assert.Equal(PlaceCatalog.All.Count, PlaceCatalog.All.Select(p => p.UrduName).Distinct().Count());
    }

    [Fact]
    public void Okara_has_exactly_the_coordinates_v1_used()
    {
        var okara = PlaceCatalog.Okara;
        Assert.Equal("okara", okara.Id);
        Assert.Equal("اوکاڑہ", okara.UrduName);
        Assert.Equal(Location.Okara.Latitude, okara.Latitude);
        Assert.Equal(Location.Okara.Longitude, okara.Longitude);
    }

    [Fact]
    public void Pinned_places_come_first_with_Okara_on_top()
    {
        var pinned = PlaceCatalog.All.Where(p => p.Pinned > 0).ToList();
        Assert.Equal("okara", pinned[0].Id);
        Assert.Equal(Enumerable.Range(1, pinned.Count), pinned.Select(p => p.Pinned));
        Assert.Equal(pinned, PlaceCatalog.All.Take(pinned.Count));
    }

    [Theory]
    [InlineData("lahore", "لاہور")]
    [InlineData("sahiwal", "ساہیوال")]
    [InlineData("rahim-yar-khan", "رحیم یار خان")]
    [InlineData("dera-ghazi-khan", "ڈیرہ غازی خان")]
    public void Finds_a_place_by_id(string id, string urdu)
    {
        Assert.Equal(urdu, PlaceCatalog.Find(id)?.UrduName);
    }

    [Fact]
    public void Unknown_id_is_null()
    {
        Assert.Null(PlaceCatalog.Find("karachi"));
    }

    [Fact]
    public void Spellings_include_common_misspellings()
    {
        Assert.Contains("Sahiwaal", PlaceCatalog.Find("sahiwal")!.Spellings);
        Assert.Contains("Shekhupura", PlaceCatalog.Find("sheikhupura")!.Spellings);
    }

    [Fact]
    public void A_malformed_row_is_refused()
    {
        const string csv = "id,geonameid,name_en,spellings,name_ur,latitude,longitude,timezone,province,pinned\nokara,1,Okara\n";
        Assert.Throws<FormatException>(() => PlaceCatalog.ParseCsv(csv));
    }

    [Fact]
    public void A_duplicate_id_is_refused()
    {
        const string csv = "id,geonameid,name_en,spellings,name_ur,latitude,longitude,timezone,province,pinned\n"
            + "okara,1,Okara,,اوکاڑہ,30.81,73.45,Asia/Karachi,Punjab,1\n"
            + "okara,2,Okara,,اوکاڑہ,30.81,73.45,Asia/Karachi,Punjab,0\n";
        Assert.Throws<FormatException>(() => PlaceCatalog.ParseCsv(csv));
    }
}
