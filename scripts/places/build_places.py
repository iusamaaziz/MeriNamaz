#!/usr/bin/env python3
"""Builds the Punjab places file (LOC-1) that the app ships inside MeriNamaz.Core.

Coordinates come from GeoNames (https://www.geonames.org, CC BY 4.0): the Pakistan
dump PK.zip. Everything else (which places, the Urdu names, the extra spellings and
the pinned order) is the hand-written table below; the Urdu names are checked by Usama.

    python3 scripts/places/build_places.py            # downloads PK.zip into a cache once
    python3 scripts/places/build_places.py --pk PK.txt # or use an extracted dump

Writes src/MeriNamaz/MeriNamaz.Core/Places/punjab-places.csv. Run it only on a
developer machine: the app itself never touches the network.
"""
import argparse
import csv
import io
import os
import sys
import urllib.request
import zipfile

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "src", "MeriNamaz", "MeriNamaz.Core", "Places", "punjab-places.csv")
PK_URL = "https://download.geonames.org/export/dump/PK.zip"
CACHE = os.path.join(os.path.expanduser("~"), ".cache", "merinamaz", "geonames")

PUNJAB_ADMIN1 = "04"
TIME_ZONE = "Asia/Karachi"
PROVINCE = "Punjab"

# Okara keeps the exact constants the app has used since v1 (Location.Okara), so people
# already on Okara see the same prayer times to the minute. GeoNames has 30.81029, 73.45155.
OVERRIDES = {"okara": (30.81, 73.45)}

# (id, GeoNames id, English name, extra spellings, Urdu name, pinned order or 0)
# Pinned places sit on top of the picker's empty list in this order; the rest follow A–Z in Urdu.
PLACES = [
    # The 41 district headquarters.
    ("okara", 1168718, "Okara", "Okarra|Okaara", "اوکاڑہ", 1),
    ("lahore", 1172451, "Lahore", "Lahor|Lhr", "لاہور", 2),
    ("faisalabad", 1179400, "Faisalabad", "Faisalabaad|Lyallpur|Faislabad|Fsd", "فیصل آباد", 3),
    ("rawalpindi", 1166993, "Rawalpindi", "Pindi|Rawalpindy|Rwp", "راولپنڈی", 4),
    ("gujranwala", 1177662, "Gujranwala", "Gujranwalla|Gujrawala|Grw", "گوجرانوالہ", 5),
    ("multan", 1169825, "Multan", "Multaan|Mltn", "ملتان", 6),
    ("sargodha", 1166000, "Sargodha", "Sargoda|Srgodha", "سرگودھا", 7),
    ("sialkot", 1164909, "Sialkot", "Sialkote|Syalkot", "سیالکوٹ", 8),
    ("bahawalpur", 1183880, "Bahawalpur", "Bhawalpur|Bahawalpoor", "بہاولپور", 9),
    ("sahiwal", 1166548, "Sahiwal", "Sahiwaal|Saheewal|Montgomery", "ساہیوال", 10),
    ("sheikhupura", 1165221, "Sheikhupura", "Shekhupura|Sheikhopura|Shaikhupura", "شیخوپورہ", 0),
    ("gujrat", 1177654, "Gujrat", "Gujraat", "گجرات", 0),
    ("rahim-yar-khan", 1167460, "Rahim Yar Khan", "Rahimyar Khan|RY Khan|Rahim Yaar Khan", "رحیم یار خان", 0),
    ("kasur", 1174625, "Kasur", "Qasur|Kasoor|Qasoor", "قصور", 0),
    ("dera-ghazi-khan", 1180289, "Dera Ghazi Khan", "DG Khan|D.G. Khan|Dera Ghazi", "ڈیرہ غازی خان", 0),
    ("jhang", 1175892, "Jhang", "Jhung", "جھنگ", 0),
    ("hafizabad", 1177384, "Hafizabad", "Hafizabaad|Hafiz Abad", "حافظ آباد", 0),
    ("chiniot", 1181096, "Chiniot", "Chinot|Chiniote", "چنیوٹ", 0),
    ("bahawalnagar", 1183883, "Bahawalnagar", "Bhawalnagar|Bahawal Nagar", "بہاولنگر", 0),
    ("muzaffargarh", 1169605, "Muzaffargarh", "Muzafargarh|Muzaffar Garh", "مظفر گڑھ", 0),
    ("jhelum", 1175864, "Jhelum", "Jehlum|Jhelam", "جہلم", 0),
    ("layyah", 1172035, "Layyah", "Leiah|Leia|Layya", "لیہ", 0),
    ("lodhran", 1171965, "Lodhran", "Lodhraan|Lodran", "لودھراں", 0),
    ("attock", 1184249, "Attock", "Atock|Campbellpur", "اٹک", 0),
    ("bhakkar", 1182815, "Bhakkar", "Bhakar|Bakkar", "بھکر", 0),
    ("narowal", 1169278, "Narowal", "Narowaal|Narrowal", "نارووال", 0),
    ("nankana-sahib", 1169372, "Nankana Sahib", "Nankana|Nankana Saheb", "ننکانہ صاحب", 0),
    ("mandi-bahauddin", 1171123, "Mandi Bahauddin", "Mandi Bahaudin|Mandi Baha ud Din|MB Din", "منڈی بہاؤالدین", 0),
    ("mianwali", 1170425, "Mianwali", "Mianwaali|Mianwalli", "میانوالی", 0),
    ("pakpattan", 1168555, "Pakpattan", "Pakpatan|Pak Pattan", "پاکپتن", 0),
    ("toba-tek-singh", 1163272, "Toba Tek Singh", "TT Singh|Toba", "ٹوبہ ٹیک سنگھ", 0),
    ("vehari", 1162813, "Vehari", "Vihari|Wehari", "وہاڑی", 0),
    ("chakwal", 1181636, "Chakwal", "Chakwaal", "چکوال", 0),
    ("khanewal", 1174220, "Khanewal", "Khanewaal|Khaniwal", "خانیوال", 0),
    ("rajanpur", 1167380, "Rajanpur", "Rajan Pur", "راجن پور", 0),
    ("jauharabad", 1176022, "Jauharabad", "Johrabad|Joharabad", "جوہر آباد", 0),
    ("murree", 1169684, "Murree", "Muree|Mari", "مری", 0),
    ("talagang", 1164069, "Talagang", "Tala Gang|Tallagang", "تلہ گنگ", 0),
    ("kot-addu", 1173378, "Kot Addu", "Kot Adu|Kotaddu", "کوٹ ادو", 0),
    ("wazirabad", 1162456, "Wazirabad", "Wazirabaad|Wazir Abad", "وزیر آباد", 0),
    ("taunsa", 1163724, "Taunsa", "Taunsa Sharif|Tonsa", "تونسہ", 0),
    # Large towns.
    ("khushab", 1173687, "Khushab", "Khoshab|Khushaab", "خوشاب", 0),
    ("kamoke", 1175088, "Kamoke", "Kamoki|Kamonke", "کامونکی", 0),
    ("muridke", 1169692, "Muridke", "Mureedke|Muridkay", "مریدکے", 0),
    ("sadiqabad", 1166652, "Sadiqabad", "Saddiqabad|Sadiq Abad", "صادق آباد", 0),
    ("burewala", 1182092, "Burewala", "Burewaala|Boorewala|Bureywala", "بورے والا", 0),
    ("gojra", 1178231, "Gojra", "Gojrah", "گوجرہ", 0),
    ("ahmadpur-east", 1184845, "Ahmadpur East", "Ahmedpur East|Ahmadpur Sharqia|Ahmedpur", "احمد پور شرقیہ", 0),
    ("hasilpur", 1177042, "Hasilpur", "Hasil Pur", "حاصل پور", 0),
    ("kamalia", 1175156, "Kamalia", "Kamaliya", "کمالیہ", 0),
    ("jampur", 1176241, "Jampur", "Jam Pur", "جام پور", 0),
    ("jaranwala", 1176106, "Jaranwala", "Jarranwala|Jaranwalla", "جڑانوالہ", 0),
    ("chishtian", 1181073, "Chishtian", "Chishtiyan|Chishtian Mandi", "چشتیاں", 0),
    ("haroonabad", 1177073, "Haroonabad", "Harunabad|Haroon Abad", "ہارون آباد", 0),
    ("khanpur", 1174167, "Khanpur", "Khan Pur", "خان پور", 0),
    ("mian-channu", 1170486, "Mian Channu", "Mian Channun|Mian Chunnu|Mianchannu", "میاں چنوں", 0),
    ("daska", 1180436, "Daska", "Daskah", "ڈسکہ", 0),
    ("shakargarh", 1165388, "Shakargarh", "Shakar Garh", "شکر گڑھ", 0),
    ("mailsi", 1171502, "Mailsi", "Melsi", "میلسی", 0),
    ("shujabad", 1164970, "Shujabad", "Shujaabad|Shuja Abad", "شجاع آباد", 0),
    ("jalalpur-pirwala", 1176358, "Jalalpur Pirwala", "Jalalpur Peerwala", "جلال پور پیروالا", 0),
    ("pattoki", 1168226, "Pattoki", "Patoki|Pattoky", "پتوکی", 0),
    ("chichawatni", 1181163, "Chichawatni", "Chichawatani|Chicha Watni", "چیچہ وطنی", 0),
    ("kharian", 1174042, "Kharian", "Kharian Cantt|Khariyan", "کھاریاں", 0),
    ("pasrur", 1168307, "Pasrur", "Pasroor", "پسرور", 0),
    ("dipalpur", 1179760, "Dipalpur", "Depalpur|Deepalpur", "دیپالپور", 0),
    ("renala-khurd", 1166933, "Renala Khurd", "Renala", "رینالہ خورد", 0),
    ("kabirwala", 1175560, "Kabirwala", "Kabeerwala", "کبیر والا", 0),
    ("arifwala", 1184370, "Arifwala", "Arifwalla|Arif Wala", "عارف والا", 0),
    ("chunian", 1180942, "Chunian", "Chuniyan|Chunia", "چونیاں", 0),
    ("pindi-bhattian", 1168021, "Pindi Bhattian", "Pindi Bhatian", "پنڈی بھٹیاں", 0),
    ("wah-cantt", 11785389, "Wah Cantt", "Wah|Wah Cantonment", "واہ کینٹ", 0),
    ("taxila", 11785970, "Taxila", "Texila", "ٹیکسلا", 0),
    ("hasan-abdal", 1177063, "Hasan Abdal", "Hassan Abdal", "حسن ابدال", 0),
    ("hujra-shah-muqim", 1176800, "Hujra Shah Muqim", "Hujra|Hujra Shah Muqeem", "حجرہ شاہ مقیم", 0),
    ("bhalwal", 1182787, "Bhalwal", "Bhalwaal", "بھلوال", 0),
    ("gujar-khan", 1177682, "Gujar Khan", "Gujjar Khan|Gujarkhan", "گوجر خان", 0),
    ("lala-musa", 1172318, "Lala Musa", "Lalamusa", "لالہ موسیٰ", 0),
    ("sambrial", 1166265, "Sambrial", "Sambriyal", "سمبڑیال", 0),
    ("jalalpur-jattan", 1176368, "Jalalpur Jattan", "Jalalpur Jatan", "جلال پور جٹاں", 0),
    ("fort-abbas", 1179223, "Fort Abbas", "Fortabbas", "فورٹ عباس", 0),
    ("yazman", 1162316, "Yazman", "Yazman Mandi", "یزمان", 0),
    ("minchinabad", 1170398, "Minchinabad", "Minchanabad", "منچن آباد", 0),
    ("kot-radha-kishan", 1172915, "Kot Radha Kishan", "Kot Radha Kishen|KRK", "کوٹ رادھا کشن", 0),
    ("raiwind", 1167398, "Raiwind", "Raiwand|Rai Wind", "رائے ونڈ", 0),
    ("sangla-hill", 1166146, "Sangla Hill", "Sangla", "سانگلہ ہل", 0),
    ("phalia", 1168166, "Phalia", "Phaliya", "پھالیہ", 0),
    ("samundri", 1166234, "Samundri", "Sammundri|Samundari", "سمندری", 0),
    ("tandlianwala", 1163968, "Tandlianwala", "Tandlianwalla|Tandliyanwala", "تاندلیانوالہ", 0),
    ("shorkot", 1164988, "Shorkot", "Shor Kot", "شور کوٹ", 0),
    ("kahror-pakka", 1175446, "Kahror Pakka", "Kehror Pakka|Kahror Pacca", "کہروڑ پکا", 0),
    ("jahanian", 1176445, "Jahanian", "Jahaniyan", "جہانیاں", 0),
    ("pir-mahal", 1167873, "Pir Mahal", "Peer Mahal", "پیر محل", 0),
    ("pind-dadan-khan", 1168036, "Pind Dadan Khan", "PD Khan|Pind Dadankhan", "پنڈ دادن خان", 0),
    ("sarai-alamgir", 1166073, "Sarai Alamgir", "Sarai Alamgeer", "سرائے عالمگیر", 0),
    ("dinga", 1179790, "Dinga", "Dingah", "ڈنگہ", 0),
    ("kot-momin", 1172964, "Kot Momin", "Kot Moman|Kotmomin", "کوٹ مومن", 0),
    ("sillanwali", 1164825, "Sillanwali", "Sillanwala|Silanwali", "سلانوالی", 0),
    ("fateh-jang", 1179331, "Fateh Jang", "Fatehjang|Fatah Jang", "فتح جنگ", 0),
    ("pindi-gheb", 1168015, "Pindi Gheb", "Pindigheb", "پنڈی گھیب", 0),
    ("kahuta", 1175436, "Kahuta", "Kahoota", "کہوٹہ", 0),
    ("darya-khan", 1180454, "Darya Khan", "Daria Khan", "دریا خان", 0),
    ("kalur-kot", 1175180, "Kalur Kot", "Kalurkot|Kallur Kot", "کلور کوٹ", 0),
    ("liaquatpur", 1172020, "Liaquatpur", "Liaqatpur|Liaquat Pur", "لیاقت پور", 0),
    ("alipur", 1184655, "Alipur", "Ali Pur", "علی پور", 0),
    ("chak-jhumra", 1175748, "Chak Jhumra", "Chak Jhamra", "چک جھمرہ", 0),
    ("mamu-kanjan", 1171198, "Mamu Kanjan", "Mamun Kanjan|Mamoon Kanjan", "ماموں کانجن", 0),
    ("bhera", 1182665, "Bhera", "Bheera", "بھیرہ", 0),
    ("choa-saidan-shah", 1181053, "Choa Saidan Shah", "Choa Saidanshah", "چوآ سیدن شاہ", 0),
    ("karor-lal-esan", 1174720, "Karor Lal Esan", "Karor|Karor Lal Eesan|Kror Lal Esan", "کروڑ لعل عیسن", 0),
]


def load_pk(path):
    if path:
        with open(path, encoding="utf-8") as f:
            return f.read()
    os.makedirs(CACHE, exist_ok=True)
    zip_path = os.path.join(CACHE, "PK.zip")
    if not os.path.exists(zip_path):
        print(f"Downloading {PK_URL} ...", file=sys.stderr)
        urllib.request.urlretrieve(PK_URL, zip_path)
    with zipfile.ZipFile(zip_path) as z:
        return z.read("PK.txt").decode("utf-8")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--pk", help="an extracted GeoNames PK.txt instead of downloading PK.zip")
    args = parser.parse_args()

    rows = {}
    for line in load_pk(args.pk).splitlines():
        f = line.split("\t")
        rows[int(f[0])] = f

    out = io.StringIO()
    out.write("# Punjab places for the city picker (LOC-1). Generated by scripts/places/build_places.py; edit the script, not this file.\n")
    out.write("# Coordinates: GeoNames (https://www.geonames.org), CC BY 4.0. Urdu names and spellings: hand-written, checked by Usama.\n")
    out.write("# spellings are |-separated; pinned > 0 puts a place on top of the picker's empty list, in that order.\n")
    writer = csv.writer(out, lineterminator="\n")
    writer.writerow(["id", "geonameid", "name_en", "spellings", "name_ur", "latitude", "longitude", "timezone", "province", "pinned"])

    seen = set()
    for pid, gid, en, spellings, ur, pinned in PLACES:
        if pid in seen:
            sys.exit(f"duplicate id {pid}")
        seen.add(pid)
        f = rows.get(gid)
        if f is None:
            sys.exit(f"{pid}: GeoNames id {gid} not in PK.txt")
        if f[6] != "P" or f[10] != PUNJAB_ADMIN1:
            sys.exit(f"{pid}: GeoNames {gid} ({f[1]}) is not a populated place in Punjab")
        lat, lon = OVERRIDES.get(pid, (round(float(f[4]), 4), round(float(f[5]), 4)))
        # The GeoNames spellings (name and ASCII name) join the hand-written ones.
        extra = [s for s in spellings.split("|") if s]
        for s in (f[1], f[2]):
            if s and s != en and s not in extra:
                extra.append(s)
        writer.writerow([pid, gid, en, "|".join(extra), ur, f"{lat:g}", f"{lon:g}", TIME_ZONE, PROVINCE, pinned])

    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        f.write(out.getvalue())
    print(f"Wrote {len(PLACES)} places to {os.path.relpath(OUT, ROOT)}")


if __name__ == "__main__":
    main()
