using MeriNamaz.Core;
using MeriNamaz.Core.Storage;
using SQLite;

namespace MeriNamaz.Data;

/// <summary>
/// The person's data in one SQLite file in the app's private storage (DATA-2), behind
/// <see cref="IPrayerStore"/>. Plain SQL over three tables; dates are stored as day numbers and
/// instants as UTC ticks, so nothing depends on the phone's time zone or culture.
/// <para>
/// Schema versions use <c>PRAGMA user_version</c>, like EF Core migrations without the tooling: on
/// open, each migration above the file's version runs once, in a transaction, and bumps the
/// version. A file from a newer app version is refused rather than touched.
/// </para>
/// </summary>
public sealed class SqlitePrayerStore : IPrayerStore, IDisposable
{
    /// <summary>The schema version this build writes.</summary>
    public const int SchemaVersion = 1;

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
    ];

    private readonly SQLiteConnection _db;
    private readonly Lock _gate = new();

    /// <summary>Opens (creating if needed) the database at <paramref name="path"/> and brings its schema up to date.</summary>
    /// <exception cref="InvalidOperationException">The file was written by a newer version of the app.</exception>
    public SqlitePrayerStore(string path)
    {
        _db = new SQLiteConnection(path, SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.FullMutex);
        Migrate();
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

    private void Migrate()
    {
        var version = _db.ExecuteScalar<int>("PRAGMA user_version");
        if (version > SchemaVersion)
        {
            _db.Dispose();
            throw new InvalidOperationException(
                $"The database is schema version {version}, newer than this app's {SchemaVersion}. Install the newer app.");
        }

        for (var next = version + 1; next <= SchemaVersion; next++)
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

    /// <summary>
    /// Deletes the profile, every record and every excused day, keeping the schema: like a fresh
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
}
