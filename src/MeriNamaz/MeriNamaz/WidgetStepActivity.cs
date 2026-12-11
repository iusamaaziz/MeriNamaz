using Android.Appwidget;
using Android.Content;
using Android.Views;
using Android.Widget;
using MeriNamaz.Widgets;

namespace MeriNamaz;

/// <summary>
/// Onboarding step 3 (ONB-3, replacing ONB-2's offer of the main widget only): shows all six
/// widgets, each with a "لگائیں" button that asks the launcher to add it. Android shows its own
/// "Add to home screen" sheet for each one; a placed widget's button turns into "لگا دیا".
/// "آگے بڑھیں" (or Back) opens Today, whether or not anything was added.
/// <para>
/// The previews are the widget picker's images (WID-9), drawn by the real widgets, so there is one
/// set to keep up to date.
/// </para>
/// </summary>
[Activity(Label = "@string/app_name")]
public class WidgetStepActivity : AppActivity
{
    private sealed record Item(Type Provider, int Name, string Size, int Description, int Preview, int SmallPreviewSize = 0);

    private static readonly Item[] Items =
    [
        new(typeof(MainWidget), Resource.String.widget_step_main, "4×2", Resource.String.widget_main_description, Resource.Drawable.widget_preview_main),
        new(typeof(SegmentWidget), Resource.String.widget_step_segment, "4×2", Resource.String.widget_segment_description, Resource.Drawable.widget_preview_segment),
        new(typeof(PillsWidget), Resource.String.widget_step_pills, "4×2", Resource.String.widget_pills_description, Resource.Drawable.widget_preview_pills),
        new(typeof(DotsWidget), Resource.String.widget_step_dots, "4×1", Resource.String.widget_dots_description, Resource.Drawable.widget_preview_dots),
        new(typeof(RingWidget), Resource.String.widget_step_ring, "2×2", Resource.String.widget_ring_description, Resource.Drawable.widget_preview_ring, Resource.Dimension.widget_step_preview_ring),
        new(typeof(TimeLeftWidget), Resource.String.widget_step_time_left, "1×1", Resource.String.widget_time_left_description, Resource.Drawable.widget_preview_time_left, Resource.Dimension.widget_step_preview_time_left),
    ];

    private readonly List<(Item Item, Button Add)> _buttons = [];
    private bool _done;

    /// <summary>Whether this launcher lets an app offer its widgets; if not, onboarding skips this step.</summary>
    public static bool CanPin(Context context) =>
        AppWidgetManager.GetInstance(context) is { IsRequestPinAppWidgetSupported: true };

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        SetContentView(Resource.Layout.activity_widget_step);

        var wide = FindViewById<LinearLayout>(Resource.Id.wide_widgets)!;
        var small = FindViewById<LinearLayout>(Resource.Id.small_widgets)!;
        foreach (var item in Items)
            AddCard(item, item.SmallPreviewSize == 0 ? wide : small);

        FindViewById(Resource.Id.continue_button)!.Click += (_, _) => OpenToday();

        // Back goes on to Today, like step 2 (see NotificationStepActivity for the two ways Back arrives).
        if (OperatingSystem.IsAndroidVersionAtLeast(33))
            OnBackInvokedDispatcher.RegisterOnBackInvokedCallback(0, new BackCallback(OpenToday));
    }

    private void AddCard(Item item, LinearLayout parent)
    {
        var isSmall = item.SmallPreviewSize != 0;
        var card = LayoutInflater.Inflate(isSmall ? Resource.Layout.item_widget_small : Resource.Layout.item_widget_wide, parent, false)!;

        var preview = card.FindViewById<ImageView>(Resource.Id.widget_preview)!;
        preview.SetImageResource(item.Preview);
        preview.ContentDescription = GetString(item.Description);
        if (isSmall)
        {
            var size = Resources!.GetDimensionPixelSize(item.SmallPreviewSize);
            preview.LayoutParameters!.Width = size;
            preview.LayoutParameters.Height = size;
            if (parent.ChildCount > 0)
                ((ViewGroup.MarginLayoutParams)card.LayoutParameters!).MarginStart = Resources.GetDimensionPixelSize(Resource.Dimension.card_gap);
        }

        card.FindViewById<TextView>(Resource.Id.widget_name)!.SetText(item.Name);
        card.FindViewById<TextView>(Resource.Id.widget_size)!.Text = item.Size;

        var add = card.FindViewById<Button>(Resource.Id.add_button)!;
        add.Click += (_, _) => AppWidgetManager.GetInstance(this)!.RequestPinAppWidget(ProviderOf(item), null, null);
        _buttons.Add((item, add));
        parent.AddView(card);
    }

    private ComponentName ProviderOf(Item item) => new(this, Java.Lang.Class.FromType(item.Provider));

    /// <summary>
    /// The launcher's sheet covers this screen, so getting the focus back is the moment to see what
    /// was added. This also runs on first show, when a widget may already be on the home screen.
    /// </summary>
    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        if (hasFocus)
            ShowAdded();
    }

    private void ShowAdded()
    {
        var manager = AppWidgetManager.GetInstance(this)!;
        foreach (var (item, add) in _buttons)
        {
            var added = manager.GetAppWidgetIds(ProviderOf(item))?.Length > 0;
            add.Enabled = !added;
            add.SetText(added ? Resource.String.widget_step_added : Resource.String.widget_step_add);
            add.ContentDescription = $"{add.Text}، {GetString(item.Name)}"; // six buttons that otherwise read the same
        }
    }

#pragma warning disable CS0672, CA1422 // OnBackPressed is obsolete from API 33, where the callback above is used
    public override void OnBackPressed() => OpenToday();
#pragma warning restore CS0672, CA1422

    private void OpenToday()
    {
        if (_done)
            return;
        _done = true;
        StartActivity(new Intent(this, typeof(MainActivity)).AddFlags(ActivityFlags.NewTask | ActivityFlags.ClearTask));
        Finish();
    }

    private sealed class BackCallback(Action onBack) : Java.Lang.Object, Android.Window.IOnBackInvokedCallback
    {
        public void OnBackInvoked() => onBack();
    }
}
