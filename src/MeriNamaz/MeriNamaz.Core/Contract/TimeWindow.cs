namespace MeriNamaz.Core;

/// <summary>
/// A half-open span of time <c>[Start, End)</c>: a prayer window, a makrooh period, and so on.
/// All boundaries in the app are half-open (TASKS.md CORE-6), so at exactly <see cref="End"/> the
/// next state has begun.
/// </summary>
public readonly record struct TimeWindow
{
    public TimeWindow(DateTimeOffset start, DateTimeOffset end)
    {
        if (end < start)
            throw new ArgumentException($"A window cannot end ({end:O}) before it starts ({start:O}).", nameof(end));
        Start = start;
        End = end;
    }

    public DateTimeOffset Start { get; }
    public DateTimeOffset End { get; }

    /// <summary>True from <see cref="Start"/> up to, but not including, <see cref="End"/>.</summary>
    public bool Contains(DateTimeOffset instant) => instant >= Start && instant < End;

    /// <summary>"5:12 – 6:38" in Pakistan time, wrapped in an LTR isolate for RTL text (<see cref="UrduFormat.Range(DateTimeOffset, DateTimeOffset)"/>).</summary>
    public string Text => UrduFormat.Range(Start, End);
}
