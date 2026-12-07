// Ported from adhan-js (https://github.com/batoulapps/adhan-js, src/Astronomical.ts,
// SolarCoordinates.ts, SolarTime.ts), MIT License, Copyright (c) 2016 Batoul Apps.
// See docs/licenses/Adhan-MIT.txt. Only what Okara needs is ported: no high-latitude rules,
// no elevation, no polar-circle resolution. Equations are from Jean Meeus, "Astronomical
// Algorithms" (page numbers in the comments).

namespace MeriNamaz.Core.Engine;

/// <summary>Angle and interpolation helpers (adhan-js MathUtils.ts, Astronomical.ts).</summary>
internal static class Astro
{
    public static double Rad(double degrees) => degrees * Math.PI / 180.0;

    public static double Deg(double radians) => radians * 180.0 / Math.PI;

    public static double NormalizeToScale(double value, double max) => value - max * Math.Floor(value / max);

    public static double Unwind(double angle) => NormalizeToScale(angle, 360.0);

    public static double QuadrantShift(double angle) =>
        angle is >= -180 and <= 180 ? angle : angle - 360 * Math.Floor(angle / 360 + 0.5); // JS Math.round

    /// <summary>The Julian Day for a Gregorian date (page 60).</summary>
    public static double JulianDay(int year, int month, int day, double hours = 0)
    {
        var y = month > 2 ? year : year - 1;
        var m = month > 2 ? month : month + 12;
        var d = day + hours / 24;
        var a = (int)Math.Truncate(y / 100.0);
        var b = (int)Math.Truncate(2 - a + Math.Truncate(a / 4.0));
        var i0 = Math.Truncate(365.25 * (y + 4716));
        var i1 = Math.Truncate(30.6001 * (m + 1));
        return i0 + i1 + d + b - 1524.5;
    }

    /// <summary>Julian centuries since J2000.0 (page 163).</summary>
    public static double JulianCentury(double julianDay) => (julianDay - 2451545.0) / 36525;

    /// <summary>Interpolation from three equidistant values (page 24).</summary>
    public static double Interpolate(double y2, double y1, double y3, double n)
    {
        var a = y2 - y1;
        var b = y3 - y2;
        var c = b - a;
        return y2 + n / 2 * (a + b + n * c);
    }

    /// <summary><see cref="Interpolate"/> for angles that may wrap past 360°.</summary>
    public static double InterpolateAngles(double y2, double y1, double y3, double n)
    {
        var a = Unwind(y2 - y1);
        var b = Unwind(y3 - y2);
        var c = b - a;
        return y2 + n / 2 * (a + b + n * c);
    }

    /// <summary>Altitude of a body, in degrees (page 93).</summary>
    public static double Altitude(double latitude, double declination, double localHourAngle) =>
        Deg(Math.Asin(Math.Sin(Rad(latitude)) * Math.Sin(Rad(declination))
                      + Math.Cos(Rad(latitude)) * Math.Cos(Rad(declination)) * Math.Cos(Rad(localHourAngle))));

    /// <summary>Rough transit as a fraction of the UTC day, moved onto the local date by the UTC offset.</summary>
    public static double ExpectedTransit(double longitude, double utcOffsetHours)
    {
        var fromLongitude = NormalizeToScale((12.0 - longitude / 15.0) / 24.0, 1);
        return fromLongitude - Math.Floor(fromLongitude + utcOffsetHours / 24);
    }

    /// <summary>Approximate transit as a fraction of the day (page 102).</summary>
    public static double ApproximateTransit(double longitude, double siderealTime, double rightAscension, double utcOffsetHours)
    {
        var lw = -longitude;
        var m0 = NormalizeToScale((rightAscension + lw - siderealTime) / 360, 1);
        var expected = ExpectedTransit(longitude, utcOffsetHours);
        if (m0 - expected > 0.5)
            return m0 - 1.0;
        if (expected - m0 > 0.5)
            return m0 + 1.0;
        return m0;
    }

    /// <summary>Corrected transit, in hours of the UT day (page 102).</summary>
    public static double CorrectedTransit(double m0, double longitude, double siderealTime,
        double ra, double raPrevious, double raNext)
    {
        var lw = -longitude;
        var theta = Unwind(siderealTime + 360.985647 * m0);
        var a = Unwind(InterpolateAngles(ra, raPrevious, raNext, m0));
        var h = QuadrantShift(theta - lw - a);
        var dm = h / -360;
        return (m0 + dm) * 24;
    }

    /// <summary>
    /// The time, in hours of the UT day, when the sun reaches <paramref name="angle"/> before or
    /// after transit (pages 102–104), solved by Newton's method kept inside a bracket, as adhan-js
    /// does. NaN if the sun never reaches that altitude.
    /// </summary>
    public static double CorrectedHourAngle(double m0, double angle, double latitude, double longitude, bool afterTransit,
        double siderealTime, double ra, double raPrevious, double raNext,
        double decl, double declPrevious, double declNext)
    {
        var lw = -longitude;

        (double H, double Delta, double HourAngle) AltitudeAt(double m)
        {
            var theta = Unwind(siderealTime + 360.985647 * m);
            var a = Unwind(InterpolateAngles(ra, raPrevious, raNext, m));
            var delta = Interpolate(decl, declPrevious, declNext, m);
            var hourAngle = theta - lw - a;
            return (Altitude(latitude, delta, hourAngle), delta, hourAngle);
        }

        var transit = CorrectedTransit(m0, longitude, siderealTime, ra, raPrevious, raNext) / 24;
        var lowerCulmination = CorrectedTransit(afterTransit ? transit + 0.5 : transit - 0.5,
            longitude + 180, siderealTime, ra, raPrevious, raNext) / 24;
        if (!(AltitudeAt(transit).H > angle) || !(AltitudeAt(lowerCulmination).H < angle))
            return double.NaN;

        var lo = Math.Min(transit, lowerCulmination);
        var hi = Math.Max(transit, lowerCulmination);

        var cosH0 = (Math.Sin(Rad(angle)) - Math.Sin(Rad(latitude)) * Math.Sin(Rad(decl)))
                    / (Math.Cos(Rad(latitude)) * Math.Cos(Rad(decl)));
        var h0 = Deg(Math.Acos(cosH0));
        var m = afterTransit ? m0 + h0 / 360 : m0 - h0 / 360;
        if (!(m > lo && m < hi))
            m = (lo + hi) / 2;

        var dm = hi - lo;
        var previousDm = dm;
        for (var i = 0; i < 100; i++)
        {
            var (h, delta, hourAngle) = AltitudeAt(m);
            var f = h - angle;
            if (f == 0)
                break;
            if (f > 0 == afterTransit)
                lo = m;
            else
                hi = m;

            var slope = -360 * Math.Cos(Rad(delta)) * Math.Cos(Rad(latitude)) * Math.Sin(Rad(hourAngle));
            var newtonLeavesBracket = ((m - hi) * slope - f) * ((m - lo) * slope - f) >= 0;
            var newtonTooSlow = Math.Abs(2 * f) > Math.Abs(previousDm * slope);
            previousDm = dm;
            if (newtonLeavesBracket || newtonTooSlow)
            {
                dm = (hi - lo) / 2;
                m = lo + dm;
            }
            else
            {
                dm = -f / slope;
                m += dm;
            }

            if (Math.Abs(dm) < 1e-9)
                break;
        }

        return m * 24;
    }
}

/// <summary>The sun's position at 0h UT of a Julian Day (adhan-js SolarCoordinates.ts, pages 88, 144–165).</summary>
internal readonly struct SolarCoordinates
{
    public SolarCoordinates(double julianDay)
    {
        var t = Astro.JulianCentury(julianDay);

        var l0 = Astro.Unwind(280.4664567 + 36000.76983 * t + 0.0003032 * t * t);          // mean solar longitude
        var lp = Astro.Unwind(218.3165 + 481267.8813 * t);                                   // mean lunar longitude
        var omega = Astro.Unwind(125.04452 - 1934.136261 * t + 0.0020708 * t * t + t * t * t / 450000); // lunar node
        var mean = Astro.Unwind(357.52911 + 35999.05029 * t - 0.0001537 * t * t);           // mean anomaly
        var mRad = Astro.Rad(mean);
        var center = (1.914602 - 0.004817 * t - 0.000014 * t * t) * Math.Sin(mRad)
                     + (0.019993 - 0.000101 * t) * Math.Sin(2 * mRad)
                     + 0.000289 * Math.Sin(3 * mRad);
        var apparentLongitude = Astro.Unwind(l0 + center - 0.00569 - 0.00478 * Math.Sin(Astro.Rad(125.04 - 1934.136 * t)));
        var lambda = Astro.Rad(apparentLongitude);

        var jd = t * 36525 + 2451545.0;
        var theta0 = Astro.Unwind(280.46061837 + 360.98564736629 * (jd - 2451545) + 0.000387933 * t * t - t * t * t / 38710000);

        var dPsi = -17.2 / 3600 * Math.Sin(Astro.Rad(omega)) - 1.32 / 3600 * Math.Sin(2 * Astro.Rad(l0))
                   - 0.23 / 3600 * Math.Sin(2 * Astro.Rad(lp)) + 0.21 / 3600 * Math.Sin(2 * Astro.Rad(omega));
        var dEpsilon = 9.2 / 3600 * Math.Cos(Astro.Rad(omega)) + 0.57 / 3600 * Math.Cos(2 * Astro.Rad(l0))
                       + 0.1 / 3600 * Math.Cos(2 * Astro.Rad(lp)) - 0.09 / 3600 * Math.Cos(2 * Astro.Rad(omega));
        var epsilon0 = 23.439291 - 0.013004167 * t - 0.0000001639 * t * t + 0.0000005036 * t * t * t;
        var epsilonApparent = Astro.Rad(epsilon0 + 0.00256 * Math.Cos(Astro.Rad(125.04 - 1934.136 * t)));

        Declination = Astro.Deg(Math.Asin(Math.Sin(epsilonApparent) * Math.Sin(lambda)));
        RightAscension = Astro.Unwind(Astro.Deg(Math.Atan2(Math.Cos(epsilonApparent) * Math.Sin(lambda), Math.Cos(lambda))));
        ApparentSiderealTime = theta0 + dPsi * 3600 * Math.Cos(Astro.Rad(epsilon0 + dEpsilon)) / 3600;
    }

    /// <summary>Degrees.</summary>
    public double Declination { get; }

    /// <summary>Degrees.</summary>
    public double RightAscension { get; }

    /// <summary>Degrees.</summary>
    public double ApparentSiderealTime { get; }
}

/// <summary>
/// The sun's transit, rising, setting and any altitude for one calendar day at one place, in hours
/// from 0h UT of that date (adhan-js SolarTime.ts). Can be negative or above 24.
/// </summary>
internal sealed class SolarTime
{
    /// <summary>Standard altitude at apparent sunrise and sunset: refraction plus semidiameter (page 101).</summary>
    private const double RiseSetAltitude = -50.0 / 60.0;

    private readonly double _latitude, _longitude, _approxTransit;
    private readonly SolarCoordinates _solar, _previous, _next;

    public SolarTime(DateOnly date, double latitude, double longitude, double utcOffsetHours)
    {
        _latitude = latitude;
        _longitude = longitude;
        var jd = Astro.JulianDay(date.Year, date.Month, date.Day);
        _solar = new SolarCoordinates(jd);
        _previous = new SolarCoordinates(jd - 1);
        _next = new SolarCoordinates(jd + 1);

        _approxTransit = Astro.ApproximateTransit(longitude, _solar.ApparentSiderealTime, _solar.RightAscension, utcOffsetHours);
        Transit = Astro.CorrectedTransit(_approxTransit, longitude, _solar.ApparentSiderealTime,
            _solar.RightAscension, _previous.RightAscension, _next.RightAscension);
        Sunrise = HourAngle(RiseSetAltitude, afterTransit: false);
        Sunset = HourAngle(RiseSetAltitude, afterTransit: true);
    }

    /// <summary>Solar noon (zawal).</summary>
    public double Transit { get; }

    public double Sunrise { get; }

    public double Sunset { get; }

    /// <summary>When the sun is at <paramref name="angle"/> degrees altitude, before or after noon.</summary>
    public double HourAngle(double angle, bool afterTransit) =>
        Astro.CorrectedHourAngle(_approxTransit, angle, _latitude, _longitude, afterTransit,
            _solar.ApparentSiderealTime, _solar.RightAscension, _previous.RightAscension, _next.RightAscension,
            _solar.Declination, _previous.Declination, _next.Declination);

    /// <summary>
    /// Asr: when an object's shadow is <paramref name="shadowLength"/> times its length plus its noon
    /// shadow (1 for Standard Asr). NaN if the sun never gets that low before setting.
    /// </summary>
    public double Afternoon(double shadowLength)
    {
        // The noon shadow uses the declination at transit, not at 0h UT.
        var noonDeclination = Astro.Interpolate(_solar.Declination, _previous.Declination, _next.Declination, Transit / 24);
        var tangent = Math.Abs(_latitude - noonDeclination);
        var inverse = shadowLength + Math.Tan(Astro.Rad(tangent));
        var angle = Astro.Deg(Math.Atan(1.0 / inverse));

        const double solarAngularDiameter = 32.0 / 60.0;
        if (angle <= solarAngularDiameter / 2)
            return double.NaN;
        if (Astro.Altitude(_latitude, noonDeclination, 0) < angle)
            return double.NaN;

        var result = HourAngle(angle, afterTransit: true);
        return result <= Transit ? double.NaN : result;
    }
}
