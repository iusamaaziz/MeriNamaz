using Android.Content;
using Android.Text;
using Android.Views.InputMethods;
using Android.Widget;
using MeriNamaz.Core;
using MeriNamaz.Core.Places;

namespace MeriNamaz;

/// <summary>
/// First-launch setup (PRD, "Onboarding"; Onboarding artboard): the person's name and gender,
/// asked once, and their city (LOC-5), filled in as Okara and changed through the city picker. "شروع کریں" is enabled only when the trimmed name is valid
/// (<see cref="Profile.TryNormalizeName"/>) and a gender is picked; nothing is pre-selected,
/// because gender can't be changed later. Saving opens step 2, the notification permission
/// (<see cref="NotificationStepActivity"/>, NTF-7), in a fresh task, so Back never returns here;
/// that step then opens Today.
/// </summary>
[Activity(Label = "@string/app_name", WindowSoftInputMode = Android.Views.SoftInput.AdjustResize)]
public class OnboardingActivity : AppActivity
{
    private const string GenderKey = "gender";
    private const string PlaceKey = "place";
    private const int PickCityCode = 21;

    private static IDayService Days => MainApplication.DayService;

    private EditText _name = null!;
    private Button _male = null!, _female = null!, _start = null!;
    private Gender? _gender;
    private Place _place = PlaceCatalog.Okara;
    private bool _justOnboarded;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        SetContentView(Resource.Layout.activity_onboarding);

        _name = FindViewById<EditText>(Resource.Id.name_field)!;
        _male = FindViewById<Button>(Resource.Id.gender_male)!;
        _female = FindViewById<Button>(Resource.Id.gender_female)!;
        _start = FindViewById<Button>(Resource.Id.start_button)!;

        _name.SetFilters([new InputFilterLengthFilter(Profile.MaxNameLength)]);
        _name.TextChanged += (_, _) => UpdateStart();
        _name.EditorAction += (_, e) =>
        {
            // "Done" on the keyboard just closes it; the person still picks a gender.
            e.Handled = e.ActionId == ImeAction.Done;
            if (e.Handled)
                ((InputMethodManager)GetSystemService(InputMethodService)!).HideSoftInputFromWindow(_name.WindowToken, 0);
        };
        _male.Click += (_, _) => Pick(Gender.Male);
        _female.Click += (_, _) => Pick(Gender.Female);
        _start.Click += (_, _) => Start();
        FindViewById(Resource.Id.city_row)!.Click += (_, _) =>
        {
            // Close the name's keyboard first, or Android reopens it when the picker returns.
            ((InputMethodManager)GetSystemService(InputMethodService)!).HideSoftInputFromWindow(_name.WindowToken, 0);
            _name.ClearFocus();
            CityPickerActivity.Pick(this, PickCityCode, _place.Id);
        };

        // The typed name survives rotation by itself (the field has an id); the toggle needs help.
        if (savedInstanceState?.ContainsKey(GenderKey) == true)
            _gender = (Gender)savedInstanceState.GetInt(GenderKey);
        if (savedInstanceState?.GetString(PlaceKey) is { } placeId && PlaceCatalog.Find(placeId) is { } saved)
            _place = saved;
        Pick(_gender);
        ShowCity();
    }

    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (requestCode == PickCityCode && CityPickerActivity.Picked(resultCode, data) is { } place)
        {
            _place = place;
            ShowCity();
        }
    }

    private void ShowCity()
    {
        FindViewById<TextView>(Resource.Id.city_value)!.Text = _place.UrduName;
        FindViewById<TextView>(Resource.Id.footer)!.Text = GetString(Resource.String.onboarding_footer, new Java.Lang.String(_place.UrduName));
    }

    protected override void OnSaveInstanceState(Bundle outState)
    {
        base.OnSaveInstanceState(outState);
        if (_gender is { } gender)
            outState.PutInt(GenderKey, (int)gender);
        outState.PutString(PlaceKey, _place.Id);
    }

    protected override void OnResume()
    {
        base.OnResume();
        Days.Changed += OnDaysChanged;
        OpenTodayIfOnboarded();
    }

    protected override void OnPause()
    {
        Days.Changed -= OnDaysChanged;
        base.OnPause();
    }

    private void Pick(Gender? gender)
    {
        _gender = gender;
        _male.Selected = gender == Gender.Male;
        _female.Selected = gender == Gender.Female;
        UpdateStart();
    }

    private void UpdateStart() =>
        _start.Enabled = _gender is not null && Profile.TryNormalizeName(_name.Text, out _);

    private void Start()
    {
        if (_gender is not { } gender || !Profile.TryNormalizeName(_name.Text, out var name))
            return;

        _start.Enabled = false; // one save, even on a double tap
        _justOnboarded = true;
        Days.SetLocation(_place);       // first, so the onboarding day is found at this city's Fajr
        Days.SaveProfile(name, gender); // raises Changed, which opens Today
        OpenTodayIfOnboarded();
    }

    private void OnDaysChanged(object? sender, EventArgs e) => RunOnUiThread(OpenTodayIfOnboarded);

    /// <summary>Opens Today in a fresh task as soon as a profile exists (also when set from the debug switch).</summary>
    private void OpenTodayIfOnboarded()
    {
        if (IsFinishing || Days.GetProfile() is null)
            return;

        // Just onboarded: step 2 asks for notifications, then opens Today with the widget offer.
        // A profile set some other way (the debug switch) goes straight to Today.
        var next = _justOnboarded
            ? new Intent(this, typeof(NotificationStepActivity))
            : new Intent(this, typeof(MainActivity));
        StartActivity(next.AddFlags(ActivityFlags.NewTask | ActivityFlags.ClearTask));
        Finish();
    }
}
