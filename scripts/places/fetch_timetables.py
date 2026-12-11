#!/usr/bin/env python3
"""Fetches the reference timetables that LOC-2's city tests check the engine against.

For each city id given (default: the five LOC-2 names), reads its coordinates from the places
file (LOC-1) and asks the AlAdhan API for the same dates as the Okara fixture (CORE-3), with the
same settings: Karachi method (18/18), Standard Asr, midnight halfway from sunset to Fajr.
Writes src/MeriNamaz/MeriNamaz.Core.Tests/Fixtures/<id>-timetable.csv. Developer machine only;
the app never touches the network.

    python3 scripts/places/fetch_timetables.py [id ...]
"""
import csv
import datetime
import json
import os
import sys
import time
import urllib.request

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
PLACES = os.path.join(ROOT, "src", "MeriNamaz", "MeriNamaz.Core", "Places", "punjab-places.csv")
FIXTURES = os.path.join(ROOT, "src", "MeriNamaz", "MeriNamaz.Core.Tests", "Fixtures")
DEFAULT = ["lahore", "rawalpindi", "multan", "bahawalpur", "dera-ghazi-khan"]
API = ("https://api.aladhan.com/v1/timings/{date}?latitude={lat}&longitude={lon}"
       "&method=1&school=0&midnightMode=1&timezonestring=Asia/Karachi")


def places():
    with open(PLACES, encoding="utf-8") as f:
        rows = csv.DictReader(line for line in f if not line.startswith("#"))
        return {r["id"]: r for r in rows}


def okara_dates():
    with open(os.path.join(FIXTURES, "okara-timetable.csv"), encoding="utf-8") as f:
        return [line.split(",")[0] for line in f if line[:1].isdigit()]


def main():
    ids = sys.argv[1:] or DEFAULT
    all_places = places()
    dates = okara_dates()
    today = datetime.date.today().strftime("%-d %b %Y")
    for pid in ids:
        p = all_places[pid]
        out = [
            f"# {p['name_en']} prayer timetable fixtures for LOC-2 (TASKS.md). Built by scripts/places/fetch_timetables.py.",
            f"# Source: AlAdhan prayer times API (https://aladhan.com/prayer-times-api), fetched {today} with",
            f"#   latitude={p['latitude']} longitude={p['longitude']} timezonestring=Asia/Karachi (the places file, LOC-1)",
            "#   method=1 (Karachi: Fajr 18 deg, Isha 18 deg), school=0 (Standard Asr), midnightMode=1",
            "# The same dates and the same known differences as okara-timetable.csv (see its header).",
            "date,fajr,sunrise,dhuhr,asr,maghrib,isha,midnight",
        ]
        for d in dates:
            y, m, day = d.split("-")
            url = API.format(date=f"{day}-{m}-{y}", lat=p["latitude"], lon=p["longitude"])
            req = urllib.request.Request(url, headers={"User-Agent": "timetable-fixture-script"})
            with urllib.request.urlopen(req) as r:
                t = json.load(r)["data"]["timings"]
            out.append(",".join([d, t["Fajr"], t["Sunrise"], t["Dhuhr"], t["Asr"], t["Maghrib"], t["Isha"], t["Midnight"]]))
            time.sleep(0.2)
        path = os.path.join(FIXTURES, f"{pid}-timetable.csv")
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write("\n".join(out) + "\n")
        print(f"Wrote {os.path.relpath(path, ROOT)} ({len(dates)} days)")


if __name__ == "__main__":
    main()
