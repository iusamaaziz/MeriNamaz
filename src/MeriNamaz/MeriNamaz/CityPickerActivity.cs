using Android.Content;
using Android.Text;
using Android.Views;
using Android.Views.InputMethods;
using Android.Widget;
using MeriNamaz.Core.Places;

namespace MeriNamaz;

/// <summary>
/// The city picker (LOC-4): a search box over the Punjab places (<see cref="PlaceCatalog"/>). Search
/// and order come from <see cref="PlaceSearch"/> in Core. Start it with
/// <c>StartActivityForResult</c> (<see cref="Pick"/>); a tap on a city finishes with
/// <see cref="Result.Ok"/> and the place id in <see cref="ExtraPlaceId"/>, like a modal dialog that
/// returns a value. Back returns <see cref="Result.Canceled"/>.
/// </summary>
#if DEBUG
// Exported in Debug only, so `adb shell am start -n com.usamaaziz.merinamaz/.CityPickerActivity
// --es query ساہیوال` can open it with a search typed in (adb can't type Urdu).
[Activity(Name = "com.usamaaziz.merinamaz.CityPickerActivity", Label = "@string/city_picker_title", Exported = true,
    WindowSoftInputMode = SoftInput.AdjustResize | SoftInput.StateHidden)]
#else
[Activity(Name = "com.usamaaziz.merinamaz.CityPickerActivity", Label = "@string/city_picker_title",
    WindowSoftInputMode = SoftInput.AdjustResize | SoftInput.StateHidden)]
#endif
public class CityPickerActivity : AppActivity
{
    /// <summary>Out: the chosen place's id. In (optional): the current one, shown with a tick.</summary>
    public const string ExtraPlaceId = "place_id";

    /// <summary>In (Debug): a search to type into the box.</summary>
    public const string ExtraQuery = "query";

    private EditText _search = null!;
    private ListView _list = null!;
    private View _empty = null!;
    private CityAdapter _adapter = null!;

    /// <summary>Opens the picker from <paramref name="activity"/>; the answer arrives in its <c>OnActivityResult</c>.</summary>
    public static void Pick(Activity activity, int requestCode, string? currentPlaceId)
    {
        var intent = new Intent(activity, typeof(CityPickerActivity));
        if (currentPlaceId is not null)
            intent.PutExtra(ExtraPlaceId, currentPlaceId);
        activity.StartActivityForResult(intent, requestCode);
    }

    /// <summary>The place a picker result carries, or null when the picker was cancelled.</summary>
    public static Place? Picked(Result resultCode, Intent? data) =>
        resultCode == Result.Ok && data?.GetStringExtra(ExtraPlaceId) is { } id ? PlaceCatalog.Find(id) : null;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        SetContentView(Resource.Layout.activity_city_picker);

        _search = FindViewById<EditText>(Resource.Id.city_search)!;
        _list = FindViewById<ListView>(Resource.Id.city_list)!;
        _empty = FindViewById(Resource.Id.city_empty)!;
        _adapter = new CityAdapter(this, Intent?.GetStringExtra(ExtraPlaceId));
        _list.Adapter = _adapter;

        FindViewById(Resource.Id.back_button)!.Click += (_, _) => Finish();
        _list.ItemClick += (_, e) => Choose(_adapter[e.Position]);
        _search.TextChanged += (_, _) => Filter();
        _search.EditorAction += (_, e) =>
        {
            // The keyboard's search key picks the first match, so "lahore ⏎" is enough.
            // A hardware Enter arrives as ImeNull with its key event (down, then up): act on the down only.
            var search = e.ActionId == ImeAction.Search
                         || (e.Event?.KeyCode == Keycode.Enter && e.Event.Action == KeyEventActions.Down);
            e.Handled = search || e.Event?.KeyCode == Keycode.Enter;
            if (search && _adapter.Count > 0) Choose(_adapter[0]);
        };

        // Keep the list's end above the keyboard: AppActivity pads for the system bars only.
        FindViewById(Resource.Id.city_root)!.SetOnApplyWindowInsetsListener(new PadForKeyboard());

        if (Intent?.GetStringExtra(ExtraQuery) is { Length: > 0 } query)
            _search.Text = query;
        Filter();
    }

    private void Filter()
    {
        _adapter.Show(PlaceSearch.Search(_search.Text));
        var none = _adapter.Count == 0;
        _list.Visibility = none ? ViewStates.Gone : ViewStates.Visible;
        _empty.Visibility = none ? ViewStates.Visible : ViewStates.Gone;
        _list.SetSelection(0);
    }

    private void Choose(Place place)
    {
        var data = new Intent();
        data.PutExtra(ExtraPlaceId, place.Id);
        SetResult(Result.Ok, data);
        Finish();
    }

    /// <summary>The list's rows: the Urdu name, the English one under it, and a tick on the current city.</summary>
    private sealed class CityAdapter(Context context, string? currentId) : BaseAdapter<Place>
    {
        private readonly LayoutInflater _inflater = LayoutInflater.From(context)!;
        private IReadOnlyList<Place> _places = [];

        public void Show(IReadOnlyList<Place> places)
        {
            _places = places;
            NotifyDataSetChanged();
        }

        public override Place this[int position] => _places[position];

        public override int Count => _places.Count;

        public override long GetItemId(int position) => _places[position].GeoNameId;

        public override bool HasStableIds => true;

        public override View GetView(int position, View? convertView, ViewGroup? parent)
        {
            var view = convertView ?? _inflater.Inflate(Resource.Layout.item_city, parent, false)!;
            var place = _places[position];
            var current = place.Id == currentId;

            view.FindViewById<TextView>(Resource.Id.city_name)!.Text = place.UrduName;
            view.FindViewById<TextView>(Resource.Id.city_name_en)!.Text = place.EnglishName;
            view.FindViewById(Resource.Id.city_check)!.Visibility = current ? ViewStates.Visible : ViewStates.Invisible;
            view.Activated = current;
            return view;
        }
    }

    /// <summary>Pads the bottom by the keyboard's height while it is open (Android 11+; older versions resize the window).</summary>
    private sealed class PadForKeyboard : Java.Lang.Object, View.IOnApplyWindowInsetsListener
    {
        private int _basePadding = -1;

        public WindowInsets OnApplyWindowInsets(View view, WindowInsets insets)
        {
            if (_basePadding < 0)
                _basePadding = view.PaddingBottom;
            if (OperatingSystem.IsAndroidVersionAtLeast(30))
            {
                var ime = insets.GetInsets(WindowInsets.Type.Ime()).Bottom;
                var bars = insets.GetInsets(WindowInsets.Type.SystemBars()).Bottom;
                view.SetPadding(view.PaddingLeft, view.PaddingTop, view.PaddingRight, _basePadding + Math.Max(0, ime - bars));
            }
            return insets;
        }
    }
}
