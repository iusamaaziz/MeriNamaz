namespace MeriNamaz.Core.Tests;

/// <summary>
/// The UI-1 contract is mostly data. These cover the little logic it carries; the behaviour of
/// <see cref="IDayService"/> itself is tested by the shared contract tests in UI-2.
/// </summary>
public class ContractTypeTests
{
    private static readonly DateOnly Day = new(2026, 11, 28);
    private static DateTimeOffset At(int hour, int minute) => PakistanTime.At(Day, new TimeOnly(hour, minute));

    [Fact]
    public void TimeWindow_is_half_open()
    {
        var asr = new TimeWindow(At(14, 45), At(17, 3));

        Assert.False(asr.Contains(At(14, 45).AddTicks(-1)));
        Assert.True(asr.Contains(At(14, 45)));
        Assert.True(asr.Contains(At(17, 3).AddTicks(-1)));
        Assert.False(asr.Contains(At(17, 3)));
    }

    [Fact]
    public void TimeWindow_refuses_to_end_before_it_starts()
    {
        Assert.Throws<ArgumentException>(() => new TimeWindow(At(17, 3), At(14, 45)));
    }

    [Fact]
    public void TimeWindow_text_is_the_isolated_range()
    {
        Assert.Equal("⁦2:45 – 5:03⁩", new TimeWindow(At(14, 45), At(17, 3)).Text);
    }

    [Theory]
    [InlineData("احمد", true, "احمد")]
    [InlineData("  عائشہ \n", true, "عائشہ")]
    [InlineData("", false, "")]
    [InlineData("   ", false, "")]
    [InlineData(null, false, "")]
    public void Profile_names_are_trimmed_and_must_not_be_empty(string? typed, bool ok, string expected)
    {
        Assert.Equal(ok, Profile.TryNormalizeName(typed, out var name));
        Assert.Equal(expected, name);
    }

    [Fact]
    public void Profile_names_have_a_maximum_length()
    {
        Assert.True(Profile.TryNormalizeName(new string('ا', Profile.MaxNameLength), out _));
        Assert.False(Profile.TryNormalizeName(new string('ا', Profile.MaxNameLength + 1), out _));
    }

    [Theory]
    [InlineData(Prayer.Fajr, 0f)]
    [InlineData(Prayer.Asr, 0.5f)]
    [InlineData(Prayer.Isha, 1f)]
    public void Progress_fill_runs_from_Fajr_to_Isha(Prayer fillsTo, float fraction)
    {
        Assert.Equal(fraction, new DayProgress([], fillsTo).FillFraction);
    }

    [Fact]
    public void Moment_countdown_text_uses_the_Urdu_format()
    {
        var asr = new TimeWindow(At(14, 45), At(17, 3));

        Assert.Equal("1 گھنٹہ 12 منٹ", new Moment.InWindow(Prayer.Asr, asr, TimeSpan.FromMinutes(72), false).CountdownText);
        Assert.Equal("9 منٹ", new Moment.InWindow(Prayer.Asr, asr, TimeSpan.FromMinutes(9), true).CountdownText);
        Assert.Equal("3 گھنٹے 20 منٹ", new Moment.Gap(Prayer.Zuhr, asr, TimeSpan.FromMinutes(200)).CountdownText);
        Assert.Null(new Moment.AfterMidnight(asr, null).CountdownText);
    }

    [Fact]
    public void Moment_fraction_left_is_the_share_of_the_running_window_or_period()
    {
        var asr = new TimeWindow(At(14, 45), At(17, 3));      // 138 minutes
        var sunrise = new TimeWindow(At(6, 51), At(7, 6));    // 15 minutes

        Assert.Equal(72.0 / 138, new Moment.InWindow(Prayer.Asr, asr, TimeSpan.FromMinutes(72), false).FractionLeft!.Value, 6);
        Assert.Equal(1.0, new Moment.InWindow(Prayer.Asr, asr, TimeSpan.FromMinutes(138), false).FractionLeft);
        Assert.Equal(0.0, new Moment.InWindow(Prayer.Asr, asr, TimeSpan.Zero, true).FractionLeft);
        Assert.Equal(1.0, new Moment.InWindow(Prayer.Asr, asr, TimeSpan.FromMinutes(500), false).FractionLeft);
        Assert.Equal(5.0 / 15, new Moment.Makrooh(MakroohKind.Sunrise, sunrise, TimeSpan.FromMinutes(5)).FractionLeft!.Value, 6);
        Assert.Null(new Moment.Gap(Prayer.Zuhr, asr, TimeSpan.FromMinutes(200)).FractionLeft);
        Assert.Null(new Moment.AfterMidnight(asr, TimeSpan.FromHours(4)).FractionLeft);
    }

    [Fact]
    public void DayView_derives_its_texts_from_the_data()
    {
        PrayerStatus[] statuses = [PrayerStatus.OnTime, PrayerStatus.Missed, PrayerStatus.OnTime, PrayerStatus.Qaza, PrayerStatus.OnTime];
        var rows = Enum.GetValues<Prayer>()
            .Select(p => new PrayerRow(p, new TimeWindow(At(5, 0), At(6, 0)), statuses[(int)p], p == Prayer.Maghrib, RowAction.None))
            .ToList();
        var view = new DayView
        {
            AsOf = At(19, 0),
            Date = Day,
            Name = "احمد",
            IsToday = false,
            IsEditable = false,
            IsExcused = false,
            CanGoBack = true,
            Moment = null,
            Rows = rows,
            Progress = new DayProgress([], Prayer.Isha),
            NextRefreshAt = null,
        };

        Assert.Equal("ہفتہ، 28 نومبر", view.DateText);
        Assert.Equal(3, view.OnTimeCount);
        Assert.Equal(Prayer.Maghrib, view.CurrentRow?.Prayer);
        Assert.True(view.CanGoForward);
        Assert.Equal("چھوٹ گئی", rows[1].StatusText);
        Assert.Equal("ظہر", rows[1].Name);
    }
}
