using MeriNamaz.Core.Notifications;

namespace MeriNamaz.Core.Reminders;

/// <summary>The four gentle reminder rules (NTF-4, decision 12).</summary>
public enum ReminderRule
{
    /// <summary>R1: a prayer of today is missed but can still be prayed as qaza and recorded before Fajr.</summary>
    MissedToday = 1,

    /// <summary>R2: a prayer often not on time lately (3 or more of the last 7 counted days).</summary>
    OftenMissed = 2,

    /// <summary>R3: all five on time for N days in a row (a milestone).</summary>
    Streak = 3,

    /// <summary>R4: nothing recorded on the last 2 counted days.</summary>
    Idle = 4,
}

/// <summary>What the text of a gentle reminder is built from (NTF-5).</summary>
/// <param name="Rule">The rule that chose it.</param>
/// <param name="Prayers">R1: the missed prayers, in order. R2: the one prayer.</param>
/// <param name="Window">R2: the prayer's window (for Fajr, tomorrow's).</param>
/// <param name="StreakDays">R3: the milestone reached.</param>
public sealed record ReminderDetail(
    ReminderRule Rule,
    IReadOnlyList<Prayer> Prayers,
    TimeWindow? Window = null,
    int? StreakDays = null);

/// <summary>
/// What a rule proposes: a reminder and when. Like a validator's result in a pipeline;
/// <see cref="ReminderPlanner"/> applies the caps and picks at most one.
/// </summary>
/// <param name="Key">Stable key for the sent log and cooldowns, e.g. <c>r2:fajr</c>.</param>
/// <param name="DeliverAt">The slot it is meant for.</param>
/// <param name="LatestAt">If the slot was missed (phone off), it may still go out until this instant.</param>
/// <param name="ExpiresAt">When the posted notification removes itself.</param>
public sealed record ReminderCandidate(
    string Key,
    DateTimeOffset DeliverAt,
    DateTimeOffset LatestAt,
    DateTimeOffset ExpiresAt,
    ReminderDetail Detail)
{
    /// <summary>Ties at the same instant go R1 &gt; R2 &gt; R4 &gt; R3 (lower first).</summary>
    public int Priority => Detail.Rule switch
    {
        ReminderRule.MissedToday => 0,
        ReminderRule.OftenMissed => 1,
        ReminderRule.Idle => 2,
        _ => 3,
    };
}

/// <summary>One rule: looks at the context and proposes zero or more reminders.</summary>
public interface IReminderRule
{
    IEnumerable<ReminderCandidate> Evaluate(ReminderContext context);
}
