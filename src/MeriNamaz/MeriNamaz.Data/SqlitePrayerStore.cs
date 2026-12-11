using System.Globalization;
using MeriNamaz.Core;
using MeriNamaz.Core.Notifications;
using MeriNamaz.Core.Places;
using MeriNamaz.Core.Storage;
using SQLite;

namespace MeriNamaz.Data;

/// <summary>
/// The person's data in one SQLite file in the app's private storage (DATA-2), behind
/// <see cref="IPrayerStore"/>, <see cref="INotificationStore"/> and <see cref="ILocationStore"/>. Plain SQL over a few tables; dates are stored as day numbers and
/// instants as UTC ticks, so nothing depends on the phone's time zone or culture.
/// <para>
/// Schema versions use <c>PRAGMA user_version</c>, like EF Core migrations without the tooling: on
/// open, each migration above the file's version runs once, in a transaction, and bumps the
/// version. A file from a newer app version is refused rather than touched.
/// </para>
/// </summary>
public sealed class SqlitePrayerStore : IPrayerStore, INotificationStore, ILocationStore, IDisposable
{
    /// <summary>The schema version this build writes.</summary>
    public const int SchemaVersion = 3;

    /// <summary>Migration N takes the file from version N−1 to N. Never edit one that has shipped; add a new one.</summary>
    private static readonly string[][] Migrations =
    [
        // 1: the first schema.
        [
            """
            CREATE TABLE profile (
                id         INTEGER PRIMARY KEY CHECK (id = 1),  -- one person per phone
                name       TEXT    NOT NULL,
                gender     INTEGER NOT NULL,                    -- Core.Gender
                first_day  INTEGER NOT NULL                     -- DateOnly.DayNumber
            )
            """,
            """
            CREATE TABLE prayer_record (
                prayer_day     INTEGER NOT NULL,                -- DateOnly.DayNumber of the prayer day
                prayer         INTEGER NOT NULL,                -- Core.Prayer
                status         INTEGER NOT NULL CHECK (status IN (2, 3)),  -- OnTime, Qaza
                recorded_at    INTEGER NOT NULL,                -- UTC ticks
                PRIMARY KEY (prayer_day, prayer)
            ) WITHOUT ROWID
            """,
            """
            CREATE TABLE excused_day (
                prayer_day INTEGER PRIMARY KEY                  -- DateOnly.DayNumber
            ) WITHOUT ROWID
            """,
        ],
        // 2: notification switches and the sent log (NTF-2, M10).
        [
            """
            CREATE TABLE setting (
                key    TEXT PRIMARY KEY,                        -- e.g. notify.ending_soon
                value  TEXT NOT NULL
            ) WITHOUT ROWID
            """,
            """
            CREATE TABLE notification_log (
                kind        INTEGER NOT NULL,                   -- Core.Notifications.NotificationKind
                key         TEXT    NOT NULL,                   -- the planner's stable key, e.g. ending:asr
                prayer_day  INTEGER NOT NULL,                   -- DateOnly.DayNumber of the prayer day
                sent_at     INTEGER NOT NULL                    -- UTC ticks
            )
            """,
            "CREATE INDEX notification_log_day ON notification_log (prayer_day)",
        ],
        // 3: the location history (LOC-3, M12). People who onboarded before M12 used Okara, so they get
        // one Okara row from their onboarding date with v1's exact constants (decision 22): their prayer
        // times don't move. A file with no profile yet gets no row; onboarding writes the first one.
        [
            """
            CREATE TABLE location_history (
                effective_from  INTEGER PRIMARY KEY,            -- DateOnly.DayNumber of the first prayer day
                place_id        TEXT    NOT NULL,               -- Core.Places.Place.Id, e.g. okara
                name_ur         TEXT    NOT NULL,               -- the name shown in the app
                latitude        REAL    NOT NULL,               -- degrees north
                longitude       REAL    NOT NULL,               -- degrees east
                timezone        TEXT    NOT NULL,               -- IANA id, Asia/Karachi
                method          TEXT    NOT NULL                -- Core.CalculationMethod.Id, karachi
            ) WITHOUT ROWID
            """,
            """
            INSERT INTO location_history (effective_from, place_id, name_ur, latitude, longitude, timezone, method)
            SELECT first_day, 'okara', 'اوکاڑہ', 30.81, 73.45, 'Asia/Karachi', 'karachi' FROM profile WHERE id = 1
            """,
        ],
    ];

    private const string EndingSoonKey = "notify.ending_soon";
    private const string GentleKey = "notify.gentle";
    private const string BedtimeKey = "sleep.bedtime";            // M11 (SLP-3): keys in the same table, no schema change
    private const string SleepTargetKey = "sleep.target_minutes";
    private const string WakeOffsetKey = "sleep.wake_offset_minutes";
    private const string WakeAlarmKey = "sleep.wake_alarm";

    private readonly SQLiteConnection _db;
    private readonly Lock _gate = new();

    /// <summary>Opens (creating if needed) the database at <paramref name="path"/> and brings its schema up to date.</summary>
    /// <exception cref="InvalidOperationException">The file was written by a newer version of the app.</exception>
    public SqlitePrayerStore(string path) : this(path, SchemaVersion)
    {
    }

    /// <summary>Opens the file and migrates it only up to <paramref name="targetVersion"/>: for tests that build an old-version file.</summary>
    internal SqlitePrayerStore(string path, int targetVersion)
    {
        _db = new SQLiteConnection(path, SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.FullMutex);
        Migrate(targetVersion);
    }

    /// <summary>The database file's schema version.</summary>
    public int FileVersion
    {
        get
        {
            lock (_gate)
                return _db.ExecuteScalar<int>("PRAGMA user_version");
        }
    }

    private void Migrate(int targetVersion)
    {
        var version = _db.ExecuteScalar<int>("PRAGMA user_version");
        if (version > SchemaVersion)
        {
            _db.Dispose();
            throw new InvalidOperationException(
                $"The database is schema version {version}, newer than this app's {SchemaVersion}. Install the newer app.");
        }

        for (var next = version + 1; next <= targetVersion; next++)
        {
            var statements = Migrations[next - 1];
            _db.RunInTransaction(() =>
            {
                foreach (var sql in statements)
                    _db.Execute(sql);
                _db.Execute($"PRAGMA user_version = {next}");
            });
        }
    }

    public Profile? GetProfile()
    {
        lock (_gate)
        {
            var row = _db.Query<ProfileRow>("SELECT name AS Name, gender AS Gender, first_day AS FirstDay FROM profile WHERE id = 1")
                .FirstOrDefault();
            return row is null ? null : new Profile(row.Name, (Gender)row.Gender, DateOnly.FromDayNumber(row.FirstDay));
        }
    }

    public void SaveProfile(Profile profile)
    {
        lock (_gate)
        {
            _db.Execute(
                "INSERT INTO profile (id, name, gender, first_day) VALUES (1, ?, ?, ?) " +
                "ON CONFLICT (id) DO UPDATE SET name = excluded.name, gender = excluded.gender, first_day = excluded.first_day",
                profile.Name, (int)profile.Gender, profile.FirstDay.DayNumber);
        }
    }

    public IReadOnlyList<PrayerRecord> GetRecords(DateOnly prayerDay) => GetRecords(prayerDay, prayerDay);

    public IReadOnlyList<PrayerRecord> GetRecords(DateOnly from, DateOnly to)
    {
        lock (_gate)
        {
            return _db.Query<RecordRow>(
                    "SELECT prayer_day AS PrayerDay, prayer AS Prayer, status AS Status, recorded_at AS RecordedAt " +
                    "FROM prayer_record WHERE prayer_day BETWEEN ? AND ? ORDER BY prayer_day, prayer",
                    from.DayNumber, to.DayNumber)
                .Select(r => new PrayerRecord(
                    DateOnly.FromDayNumber(r.PrayerDay),
                    (Prayer)r.Prayer,
                    (PrayerStatus)r.Status,
                    new DateTimeOffset(r.RecordedAt, TimeSpan.Zero)))
                .ToList();
        }
    }

    public void SaveRecord(PrayerRecord record)
    {
        record.Validated();
        lock (_gate)
        {
            _db.Execute(
                "INSERT OR REPLACE INTO prayer_record (prayer_day, prayer, status, recorded_at) VALUES (?, ?, ?, ?)",
                record.PrayerDay.DayNumber, (int)record.Prayer, (int)record.Status, record.RecordedAt.UtcTicks);
        }
    }

    public bool DeleteRecord(DateOnly prayerDay, Prayer prayer)
    {
        lock (_gate)
            return _db.Execute("DELETE FROM prayer_record WHERE prayer_day = ? AND prayer = ?", prayerDay.DayNumber, (int)prayer) > 0;
    }

    public bool IsExcused(DateOnly prayerDay)
    {
        lock (_gate)
            return _db.ExecuteScalar<int>("SELECT COUNT(*) FROM excused_day WHERE prayer_day = ?", prayerDay.DayNumber) > 0;
    }

    public bool SetExcused(DateOnly prayerDay, bool excused)
    {
        lock (_gate)
        {
            return excused
                ? _db.Execute("INSERT OR IGNORE INTO excused_day (prayer_day) VALUES (?)", prayerDay.DayNumber) > 0
                : _db.Execute("DELETE FROM excused_day WHERE prayer_day = ?", prayerDay.DayNumber) > 0;
        }
    }

    public NotificationSettings GetNotificationSettings()
    {
        lock (_gate)
        {
            var values = _db.Query<SettingRow>("SELECT key AS Key, value AS Value FROM setting")
                .ToDictionary(r => r.Key, r => r.Value);
            var defaults = NotificationSettings.Default;
            return new NotificationSettings(
                Flag(values, EndingSoonKey, defaults.EndingSoon),
                Flag(values, GentleKey, defaults.GentleReminders),
                Flag(values, BedtimeKey, defaults.Bedtime),
                Minutes(values, SleepTargetKey, defaults.SleepTargetMinutes),
                Minutes(values, WakeOffsetKey, defaults.WakeOffsetMinutes),
                Flag(values, WakeAlarmKey, defaults.WakeAlarm)).Normalized();
        }
    }

    public void SaveNotificationSettings(NotificationSettings settings)
    {
        lock (_gate)
        {
            _db.RunInTransaction(() =>
            {
                const string upsert = "INSERT INTO setting (key, value) VALUES (?, ?) ON CONFLICT (key) DO UPDATE SET value = excluded.value";
                _db.Execute(upsert, EndingSoonKey, settings.EndingSoon ? "1" : "0");
                _db.Execute(upsert, GentleKey, settings.GentleReminders ? "1" : "0");
                _db.Execute(upsert, BedtimeKey, settings.Bedtime ? "1" : "0");
                _db.Execute(upsert, SleepTargetKey, settings.SleepTargetMinutes.ToString(CultureInfo.InvariantCulture));
                _db.Execute(upsert, WakeOffsetKey, settings.WakeOffsetMinutes.ToString(CultureInfo.InvariantCulture));
                _db.Execute(upsert, WakeAlarmKey, settings.WakeAlarm ? "1" : "0");
            });
        }
    }

    /// <summary>A stored switch: "1" or "0"; anything else, or nothing, is the default.</summary>
    private static bool Flag(Dictionary<string, string> values, string key, bool fallback) =>
        values.TryGetValue(key, out var v) && v is "1" or "0" ? v == "1" : fallback;

    /// <summary>A stored whole number of minutes; anything unreadable, or nothing, is the default.</summary>
    private static int Minutes(Dictionary<string, string> values, string key, int fallback) =>
        values.TryGetValue(key, out var v) && int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : fallback;

    public void AppendSent(SentNotification sent)
    {
        lock (_gate)
        {
            _db.Execute(
                "INSERT INTO notification_log (kind, key, prayer_day, sent_at) VALUES (?, ?, ?, ?)",
                (int)sent.Kind, sent.Key, sent.PrayerDay.DayNumber, sent.SentAt.UtcTicks);
        }
    }

    public IReadOnlyList<SentNotification> GetSent(DateOnly from, DateOnly to)
    {
        lock (_gate)
        {
            return _db.Query<SentRow>(
                    "SELECT kind AS Kind, key AS Key, prayer_day AS PrayerDay, sent_at AS SentAt FROM notification_log " +
                    "WHERE prayer_day BETWEEN ? AND ? ORDER BY sent_at, rowid",
                    from.DayNumber, to.DayNumber)
                .Select(r => new SentNotification(
                    (NotificationKind)r.Kind, r.Key, DateOnly.FromDayNumber(r.PrayerDay), new DateTimeOffset(r.SentAt, TimeSpan.Zero)))
                .ToList();
        }
    }

    public int PruneSent(DateOnly keepFrom)
    {
        lock (_gate)
            return _db.Execute("DELETE FROM notification_log WHERE prayer_day < ?", keepFrom.DayNumber);
    }

    private const string LocationColumns =
        "effective_from AS EffectiveFrom, place_id AS PlaceId, name_ur AS NameUr, latitude AS Latitude, " +
        "longitude AS Longitude, timezone AS TimeZone, method AS Method";

    public LocationEntry? GetLocation(DateOnly prayerDay)
    {
        lock (_gate)
        {
            var row = _db.Query<LocationRow>(
                    $"SELECT {LocationColumns} FROM location_history WHERE effective_from <= ? ORDER BY effective_from DESC LIMIT 1",
                    prayerDay.DayNumber).FirstOrDefault()
                ?? _db.Query<LocationRow>($"SELECT {LocationColumns} FROM location_history ORDER BY effective_from LIMIT 1").FirstOrDefault();
            return row?.ToEntry();
        }
    }

    public LocationEntry? GetCurrentLocation()
    {
        lock (_gate)
        {
            return _db.Query<LocationRow>($"SELECT {LocationColumns} FROM location_history ORDER BY effective_from DESC LIMIT 1")
                .FirstOrDefault()?.ToEntry();
        }
    }

    public IReadOnlyList<LocationEntry> GetLocationHistory()
    {
        lock (_gate)
        {
            return _db.Query<LocationRow>($"SELECT {LocationColumns} FROM location_history ORDER BY effective_from")
                .Select(r => r.ToEntry())
                .ToList();
        }
    }

    public void AddLocation(LocationEntry entry)
    {
        var location = entry.Location;
        lock (_gate)
        {
            _db.Execute(
                "INSERT OR REPLACE INTO location_history (effective_from, place_id, name_ur, latitude, longitude, timezone, method) " +
                "VALUES (?, ?, ?, ?, ?, ?, ?)",
                entry.EffectiveFrom.DayNumber, entry.PlaceId, entry.UrduName, location.Latitude, location.Longitude,
                location.TimeZoneId, location.Method.Id);
        }
    }

    /// <summary>
    /// Deletes the profile, every record, every excused day, the notification switches, the sent
    /// log and the location history, keeping the schema: like a fresh
    /// install, without closing the file. For the Debug-only <c>--es seed none</c> (WIRE-3).
    /// </summary>
    public void Wipe()
    {
        lock (_gate)
        {
            _db.RunInTransaction(() =>
            {
                _db.Execute("DELETE FROM prayer_record");
                _db.Execute("DELETE FROM excused_day");
                _db.Execute("DELETE FROM profile");
                _db.Execute("DELETE FROM setting");
                _db.Execute("DELETE FROM notification_log");
                _db.Execute("DELETE FROM location_history");
            });
        }
    }

    public void Dispose()
    {
        lock (_gate)
            _db.Dispose();
    }

    // Row shapes for sqlite-net's Query<T>, which fills properties by column name using reflection.
    // Trimming (TrimMode=full in Release) keeps their setters because sqlite-net marks Query<T>'s T with
    // [DynamicallyAccessedMembers(All)], like a [DynamicDependency] on every row type it is called with;
    // checked with a trimmed publish of the store (DATA-2). [Preserve] is sqlite-net's own extra marker.

    [Preserve(AllMembers = true)]
    private sealed class ProfileRow
    {
        public string Name { get; set; } = "";
        public int Gender { get; set; }
        public int FirstDay { get; set; }
    }

    [Preserve(AllMembers = true)]
    private sealed class RecordRow
    {
        public int PrayerDay { get; set; }
        public int Prayer { get; set; }
        public int Status { get; set; }
        public long RecordedAt { get; set; }
    }

    [Preserve(AllMembers = true)]
    private sealed class SettingRow
    {
        public string Key { get; set; } = "";
        public string Value { get; set; } = "";
    }

    [Preserve(AllMembers = true)]
    private sealed class LocationRow
    {
        public int EffectiveFrom { get; set; }
        public string PlaceId { get; set; } = "";
        public string NameUr { get; set; } = "";
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public string TimeZone { get; set; } = "";
        public string Method { get; set; } = "";

        // The English name is only a label for logs: the places file's, or the id for a place it no
        // longer has. An unknown method id (from a newer build) falls back to Karachi, the only one.
        public LocationEntry ToEntry() => new(
            DateOnly.FromDayNumber(EffectiveFrom),
            PlaceId,
            NameUr,
            new Location(
                PlaceCatalog.Find(PlaceId)?.EnglishName ?? PlaceId,
                Latitude,
                Longitude,
                TimeZone,
                CalculationMethod.Find(Method) ?? CalculationMethod.Karachi));
    }

    [Preserve(AllMembers = true)]
    private sealed class SentRow
    {
        public int Kind { get; set; }
        public string Key { get; set; } = "";
        public int PrayerDay { get; set; }
        public long SentAt { get; set; }
    }
}
