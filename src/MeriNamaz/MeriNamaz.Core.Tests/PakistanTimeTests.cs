namespace MeriNamaz.Core.Tests;

/// <summary>
/// These tests change the process's local time zone, so they must not run alongside others.
/// </summary>
[CollectionDefinition(nameof(LocalTimeZoneCollection), DisableParallelization = true)]
public class LocalTimeZoneCollection;

[Collection(nameof(LocalTimeZoneCollection))]
public class PakistanTimeTests
{
    [Fact]
    public void Offset_is_a_fixed_five_hours()
    {
        Assert.Equal(TimeSpan.FromHours(5), PakistanTime.Offset);
    }

    /// <summary>
    /// The same UTC instant must give the same Pakistan wall-clock time whatever zone the
    /// machine (or phone) is set to, including zones with daylight saving.
    /// </summary>
    [Theory]
    [InlineData("UTC")]
    [InlineData("Asia/Karachi")]
    [InlineData("America/New_York")]
    [InlineData("Europe/London")]
    [InlineData("Pacific/Kiritimati")]
    [InlineData("Pacific/Pago_Pago")]
    public void Converting_utc_gives_Pakistan_time_whatever_the_machine_zone(string machineZone)
    {
        using var _ = LocalZone.Set(machineZone);

        // 28 Nov 2026 00:12 UTC is 05:12 in Okara; 19:30 UTC is 00:30 the next day.
        var dawn = PakistanTime.ToLocal(new DateTimeOffset(2026, 11, 28, 0, 12, 0, TimeSpan.Zero));
        var lateNight = PakistanTime.ToLocal(new DateTimeOffset(2026, 11, 28, 19, 30, 0, TimeSpan.Zero));
        // Mid-June, when New York and London are on summer time.
        var summer = PakistanTime.ToLocal(new DateTimeOffset(2026, 6, 21, 7, 0, 0, TimeSpan.Zero));

        Assert.Equal(new DateTime(2026, 11, 28, 5, 12, 0), dawn.DateTime);
        Assert.Equal(new DateTime(2026, 11, 29, 0, 30, 0), lateNight.DateTime);
        Assert.Equal(new DateTime(2026, 6, 21, 12, 0, 0), summer.DateTime);
        Assert.All([dawn, lateNight, summer], t => Assert.Equal(PakistanTime.Offset, t.Offset));
    }

    [Theory]
    [InlineData("UTC")]
    [InlineData("America/New_York")]
    public void LocalNow_reads_the_clock_in_Pakistan_time(string machineZone)
    {
        using var _ = LocalZone.Set(machineZone);
        var clock = new FakeClock(new DateTimeOffset(2026, 11, 28, 10, 45, 0, TimeSpan.Zero));

        var now = clock.LocalNow();

        Assert.Equal(new DateTime(2026, 11, 28, 15, 45, 0), now.DateTime);
        Assert.Equal(PakistanTime.Offset, now.Offset);
    }

    [Fact]
    public void At_builds_a_Pakistan_wall_clock_instant()
    {
        using var _ = LocalZone.Set("America/New_York");

        var fajr = PakistanTime.At(new DateOnly(2026, 11, 28), new TimeOnly(5, 12));

        Assert.Equal(new DateTimeOffset(2026, 11, 28, 0, 12, 0, TimeSpan.Zero), fajr.ToUniversalTime());
        Assert.Equal(PakistanTime.Offset, fajr.Offset);
    }

    /// <summary>
    /// Switches <see cref="TimeZoneInfo.Local"/> for the duration of a test. On macOS and Linux,
    /// .NET reads the TZ variable when its cached local zone is cleared.
    /// </summary>
    private sealed class LocalZone : IDisposable
    {
        private readonly string? _previousTz = Environment.GetEnvironmentVariable("TZ");

        private LocalZone(string zone)
        {
            Environment.SetEnvironmentVariable("TZ", zone);
            TimeZoneInfo.ClearCachedData();
            // Guard: prove the machine zone really changed, so the test can't pass by accident.
            Assert.Equal(TimeZoneInfo.FindSystemTimeZoneById(zone).BaseUtcOffset, TimeZoneInfo.Local.BaseUtcOffset);
        }

        public static LocalZone Set(string zone) => new(zone);

        public void Dispose()
        {
            Environment.SetEnvironmentVariable("TZ", _previousTz);
            TimeZoneInfo.ClearCachedData();
        }
    }
}
