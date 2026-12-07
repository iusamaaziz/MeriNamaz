using Android.Views;

namespace MeriNamaz;

/// <summary>
/// Base class for every screen. It does the two things the theme (Resources/values/styles.xml)
/// can't do from XML:
/// <list type="bullet">
/// <item>Lays the whole window out right to left, so every view inherits RTL whatever the phone's language.</item>
/// <item>Draws edge to edge behind the transparent status and navigation bars, then pads the content by
/// the bars' size so nothing sits under them. Android 15+ forces edge to edge for apps that target
/// API 35+; doing it on every version makes older phones look the same.</item>
/// </list>
/// </summary>
public abstract class AppActivity : Activity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        var window = Window!;
        window.DecorView.LayoutDirection = LayoutDirection.Rtl;
        DrawBehindSystemBars(window);

        // android.R.id.content is the FrameLayout that SetContentView fills. Padding it keeps every
        // screen clear of the bars, while the ground colour (the window background) shows behind them.
        var content = window.DecorView.FindViewById(Android.Resource.Id.Content)!;
        content.SetOnApplyWindowInsetsListener(new PadForSystemBars());
    }

    private static void DrawBehindSystemBars(Window window)
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            // On Android 15+ (API 35) this is already forced, and the call is deprecated.
            if (!OperatingSystem.IsAndroidVersionAtLeast(35))
                window.SetDecorFitsSystemWindows(false);

            // The theme asks for dark bar icons too, but set them here as well: on Android 11 the
            // theme's flags can be lost once the window stops fitting the system bars.
            const int lightBars = (int)(WindowInsetsControllerAppearance.LightStatusBars
                                        | WindowInsetsControllerAppearance.LightNavigationBars);
            window.InsetsController?.SetSystemBarsAppearance(lightBars, lightBars);
        }
        else
        {
            // Android 8–10: the older "system UI visibility" flags. OR them in, so the light-icon
            // flags the theme already set stay on.
            var flags = SystemUiFlags.LayoutStable | SystemUiFlags.LayoutFullscreen | SystemUiFlags.LayoutHideNavigation;
            window.DecorView.SystemUiFlags |= flags;
        }
    }

    /// <summary>Applies the system bars' (and any camera cutout's) size as the view's padding.</summary>
    private sealed class PadForSystemBars : Java.Lang.Object, View.IOnApplyWindowInsetsListener
    {
        public WindowInsets OnApplyWindowInsets(View view, WindowInsets insets)
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(30))
            {
                var bars = insets.GetInsets(WindowInsets.Type.SystemBars() | WindowInsets.Type.DisplayCutout());
                view.SetPadding(bars.Left, bars.Top, bars.Right, bars.Bottom);
            }
            else
            {
                int left = insets.SystemWindowInsetLeft, top = insets.SystemWindowInsetTop;
                int right = insets.SystemWindowInsetRight, bottom = insets.SystemWindowInsetBottom;
                if (OperatingSystem.IsAndroidVersionAtLeast(28) && insets.DisplayCutout is { } cutout)
                {
                    left = Math.Max(left, cutout.SafeInsetLeft);
                    top = Math.Max(top, cutout.SafeInsetTop);
                    right = Math.Max(right, cutout.SafeInsetRight);
                    bottom = Math.Max(bottom, cutout.SafeInsetBottom);
                }

                view.SetPadding(left, top, right, bottom);
            }

            return insets;
        }
    }
}
