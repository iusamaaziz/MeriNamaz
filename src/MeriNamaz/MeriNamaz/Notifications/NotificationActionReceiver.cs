using Android.Content;
using Android.Util;
using MeriNamaz.Core;

namespace MeriNamaz.Notifications;

/// <summary>
/// The "نماز ادا کی" button on an "ending soon" notification (NTF-9, decision 10). It records the
/// prayer like the app's own button and removes the notification, with no confirmation (Usama,
/// 7 Dec); <c>DayService.Changed</c> then redraws Today and the widgets.
/// <para>
/// If the window ended between posting and the tap, the service can't know whether the prayer was
/// on time, so nothing is guessed: the notification is replaced by the question "… کب پڑھی؟" with
/// the two answers as buttons, and a tap on it opens Today with the same question. (Android 12+
/// doesn't let a receiver open an activity after a notification button, so the question has to
/// come to the notification.)
/// </para>
/// </summary>
[BroadcastReceiver(Name = "com.usamaaziz.merinamaz.NotificationActionReceiver", Exported = false)]
public sealed class NotificationActionReceiver : BroadcastReceiver
{
    public const string ActionRecord = "com.usamaaziz.merinamaz.action.RECORD";
    public const string ActionAnswer = "com.usamaaziz.merinamaz.action.ANSWER";
    public const string ExtraPrayer = "prayer";
    public const string ExtraAnswer = "answer";
    public const string ExtraFromBedtime = "from_bedtime";

    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent is null) return;
        var value = intent.GetIntExtra(ExtraPrayer, -1);
        if (!Enum.IsDefined(typeof(Prayer), value)) return;
        var prayer = (Prayer)value;

        LateAnswer? answer = intent.Action == ActionAnswer ? (LateAnswer)intent.GetIntExtra(ExtraAnswer, 0) : null;
        var result = MainApplication.DayService.Record(prayer, answer);
        Log.Info(NotificationScheduler.Tag, $"notification button {intent.Action} {prayer}: {result}");

        if (result == RecordResult.NeedsOnTimeOrQazaAnswer)
            NotificationPoster.PostLateQuestion(context, prayer);
        else
            NotificationPoster.CancelEndingSoon(context, prayer); // recorded, or no longer possible
        if (prayer == Prayer.Isha && result != RecordResult.NeedsOnTimeOrQazaAnswer)
            NotificationPoster.CancelBedtime(context); // its "Isha not recorded" no longer holds; time to sleep (M11)
    }

    /// <summary>The broadcast a notification button sends; one per prayer and button, so each keeps its extras.</summary>
    public static PendingIntent Intent(Context context, string action, Prayer prayer, LateAnswer? answer = null, bool fromBedtime = false)
    {
        var intent = new Intent(context, typeof(NotificationActionReceiver))
            .SetAction(action)
            .PutExtra(ExtraPrayer, (int)prayer)
            .PutExtra(ExtraFromBedtime, fromBedtime);
        if (answer is { } a)
            intent.PutExtra(ExtraAnswer, (int)a);
        var code = 2000 + (int)prayer * 10 + (answer is { } b ? 1 + (int)b : 0) + (fromBedtime ? 500 : 0);
        return PendingIntent.GetBroadcast(context, code, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;
    }
}
