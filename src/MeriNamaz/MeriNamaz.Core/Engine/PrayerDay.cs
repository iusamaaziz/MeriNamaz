namespace MeriNamaz.Core.Engine;

/// <summary>
/// A prayer day (PRD, "Prayer day"): from Fajr on <see cref="Date"/> up to, but not including,
/// Fajr on the next date. It is named by the date its Fajr falls on, so 00:30 on 29 Nov belongs to
/// 28 Nov's prayer day, whose Isha can still be recorded until the next Fajr.
/// </summary>
/// <param name="Date">The date this prayer day starts on.</param>
/// <param name="Times">That date's prayer times.</param>
/// <param name="NextFajr">The next date's Fajr: where this prayer day ends and the next begins.</param>
/// <param name="IslamicMidnight">Halfway from sunset to the next Fajr, rounded to the minute: where Isha's window ends.</param>
public sealed record PrayerDay(DateOnly Date, DailyTimes Times, DateTimeOffset NextFajr, DateTimeOffset IslamicMidnight)
{
    /// <summary>When this prayer day starts: Fajr on <see cref="Date"/>.</summary>
    public DateTimeOffset Start => Times.Fajr;

    /// <summary>When it ends (exclusive): the next Fajr.</summary>
    public DateTimeOffset End => NextFajr;

    /// <summary>True from Fajr up to, but not including, the next Fajr.</summary>
    public bool Contains(DateTimeOffset instant) => instant >= Start && instant < End;

    /// <summary>The prayer day of a date, with <see cref="PrayerTimeCalculator.Default"/> (Okara) unless another is given.</summary>
    public static PrayerDay For(DateOnly date, PrayerTimeCalculator? calculator = null)
    {
        calculator ??= PrayerTimeCalculator.Default;
        var times = calculator.For(date);
        var nextFajr = calculator.For(date.AddDays(1)).Fajr;

        // Adhan's "middle of the night": sunset plus half the night, rounded to the nearest minute
        // (half a minute rounds up). Both ends are whole minutes, so only an odd night needs rounding.
        var halfNight = TimeSpan.FromSeconds((nextFajr - times.Maghrib).TotalSeconds / 2);
        var midnight = times.Maghrib + halfNight;
        var wholeMinutes = Math.Floor(midnight.ToUnixTimeSeconds() / 60.0 + 0.5);

        return new PrayerDay(date, times, nextFajr,
            PakistanTime.ToLocal(DateTimeOffset.FromUnixTimeSeconds((long)wholeMinutes * 60)));
    }

    /// <summary>
    /// The prayer day an instant falls in: the Pakistan calendar date, or the day before when the
    /// instant is before that date's Fajr (midnight to Fajr still belongs to yesterday's prayer day).
    /// </summary>
    public static PrayerDay For(DateTimeOffset instant, PrayerTimeCalculator? calculator = null)
    {
        var local = DateOnly.FromDateTime(PakistanTime.ToLocal(instant).DateTime);
        var day = For(local, calculator);
        return instant >= day.Start ? day : For(local.AddDays(-1), calculator);
    }
}
