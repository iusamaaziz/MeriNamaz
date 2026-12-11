# میری نماز — انسٹال اور اپڈیٹ کرنے کا طریقہ / Install and update guide

> **Draft (REL-4).** Not yet tried on a family phone. It becomes final after REL-1's phone smoke
> run, once a family member has followed it without help on a second phone. Menu names are
> from a Samsung with One UI in English; other phones and the Urdu system language word them
> differently.

---

## اردو

### پہلی بار انسٹال کرنا

1. اسامہ سے `meri-namaz.apk` فائل لیں (واٹس ایپ یا یو ایس بی سے)۔
2. فون پر فائل کھولیں۔ اگر فون پوچھے کہ "اس جگہ سے ایپ انسٹال کرنے کی اجازت دیں؟" تو **Settings** دبائیں، **Allow from this source** آن کریں اور واپس آ جائیں۔
3. **Install** دبائیں۔ اگر Google Play Protect خبردار کرے تو **More details** اور پھر **Install anyway** دبائیں۔ یہ ایپ انٹرنیٹ استعمال نہیں کرتی اور آپ کا کوئی ڈیٹا فون سے باہر نہیں جاتا۔
4. ایپ کھولیں، اپنا نام لکھیں اور **مرد** یا **عورت** چنیں، پھر **شروع کریں** دبائیں۔ جنس بعد میں تبدیل نہیں ہو سکتی۔

### ہوم اسکرین پر ویجیٹ لگانا

1. ہوم اسکرین پر خالی جگہ کو دبا کر رکھیں۔
2. **Widgets** دبائیں اور **میری نماز** ڈھونڈیں۔
3. جو ویجیٹ پسند ہو اسے دبا کر رکھیں اور ہوم اسکرین پر چھوڑ دیں (یا **Add** دبائیں)۔ بڑا ویجیٹ "میری نماز" ہے؛ چھوٹے والے "· پٹی"، "· نام"، "· نقطے" اور "· دائرہ" ہیں۔
4. ویجیٹ کو چھونے سے ایپ کھل جاتی ہے اور موجودہ نماز سامنے آ جاتی ہے۔

### ویجیٹ کو ہر منٹ اپڈیٹ ہوتے رہنے دیں (سام سنگ)

سام سنگ کچھ ایپس کو "سلا" دیتا ہے، جس سے ویجیٹ رک سکتا ہے۔

1. **Settings → Battery → Background usage limits** کھولیں۔
2. **Never sleeping apps** میں **میری نماز** شامل کریں۔
3. یہ بھی دیکھ لیں کہ **Sleeping apps** اور **Deep sleeping apps** میں میری نماز نہ ہو۔

### نیا ورژن (اپڈیٹ)

1. اسامہ سے نئی `apk` فائل لیں اور اسے کھولیں۔
2. **Update** (یا **Install**) دبائیں۔ آپ کا نام، ریکارڈ اور ویجیٹ ویسے ہی رہیں گے۔
3. **پرانی ایپ کو کبھی ان انسٹال نہ کریں۔** ان انسٹال کرنے سے آپ کی تمام نمازوں کا ریکارڈ مٹ جاتا ہے۔

### اگر مسئلہ ہو

- **"App not installed"**: ایپ ان انسٹال نہ کریں، اسامہ کو بتائیں۔ اس کا مطلب عموماً یہ ہے کہ فائل پرانا ورژن ہے۔
- **ویجیٹ پر "ایپ کھولیں" لکھا ہے**: ایپ کھولیں اور نام لکھیں۔
- **ویجیٹ کا وقت پرانا لگ رہا ہے**: ایک بار ایپ کھول لیں؛ ویجیٹ فوراً ٹھیک ہو جائے گا۔ پھر اوپر والے "سلا دینے" کے مراحل دیکھیں۔

---

## English

### First install

1. Get the `meri-namaz.apk` file from Usama (WhatsApp or USB).
2. Open the file on the phone. If the phone asks whether to allow installing apps from this source, tap **Settings**, turn on **Allow from this source**, and go back.
3. Tap **Install**. If Google Play Protect warns, tap **More details**, then **Install anyway**. The app has no internet access, and nothing leaves the phone.
4. Open the app, type your name, pick **مرد** (man) or **عورت** (woman), and tap **شروع کریں** (start). The gender can't be changed later.

### Add the widget to the home screen

1. Touch and hold an empty spot on the home screen.
2. Tap **Widgets** and find **میری نماز**.
3. Touch and hold the one you want and drop it on the home screen (or tap **Add**). The large one is "میری نماز". The smaller ones are "· پٹی" (bars), "· نام" (names), "· نقطے" (dots, one row) and "· دائرہ" (ring).
4. Tapping the widget opens the app on the current prayer.

### Keep the widget updating every minute (Samsung)

Samsung puts some apps to sleep, which can stop the widget.

1. Open **Settings → Battery → Background usage limits**.
2. Add **میری نماز** to **Never sleeping apps**.
3. Check that it isn't under **Sleeping apps** or **Deep sleeping apps**.

### A new version (update)

1. Get the new `apk` file from Usama and open it.
2. Tap **Update** (or **Install**). Your name, records and widgets stay as they are.
3. **Never uninstall the old app first.** Uninstalling deletes your whole prayer history.

### If something goes wrong

- **"App not installed"**: don't uninstall; tell Usama. It usually means the file is an older version.
- **The widget says "ایپ کھولیں"**: open the app and enter your name.
- **The widget's time looks stale**: open the app once, and the widget catches up straight away. Then check the sleep settings above.

---

## For Usama (sending an update)

- Raise `ApplicationVersion` in the csproj, build with `scripts/run.sh Release` (signed with
  `~/.merinamaz/release.keystore`; see `docs/release.md`) and run `scripts/privacy-audit.sh`.
- Check the signer before sending: `scripts/keystore.sh verify <apk>` must show the same SHA-256 as
  `scripts/keystore.sh status`.
- Rename the APK to `meri-namaz-<version>.apk` so people can tell versions apart.
