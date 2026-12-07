# Release builds: signing, versions, installing

How to make the APK that goes on family phones (REL-1). In .NET terms, the signing key is like a
code-signing certificate that is also the app's permanent identity: Android installs an update
over an existing app only if both are signed with the same key.

## The signing key

**Keep it forever, and back it up.** If the key is lost, the next version can't be installed over
the old one. The only way forward is uninstalling, which deletes that person's whole prayer history.

- The key is `~/.merinamaz/release.keystore` (PKCS12, alias `merinamaz`, RSA 4096, valid 100 years).
- Its password is in `~/.merinamaz/keystore.pass`, readable only by you. It's written twice, on two
  lines, because apksigner reads the keystore and key passwords as consecutive lines of one file.
- Neither is in the repo; `.gitignore` also blocks `*.keystore`, `*.jks` and `keystore.pass`.
- `MERINAMAZ_SIGNING_DIR` moves the folder, for example to an encrypted volume. If you set it, set it for Rider too.

Create it once, yourself (the script asks for the password and never prints it):

```bash
scripts/keystore.sh create
```

Then back up the whole `~/.merinamaz` folder, for example to an encrypted USB stick, or the
keystore file plus the password in your password manager.

```bash
scripts/keystore.sh status                # where the key is, and its SHA-256 fingerprint
scripts/keystore.sh verify <file.apk>     # which key signed an APK; must match status
```

## Building

```bash
scripts/run.sh Release      # build, install on the phone (or $S) and open it
```

Or use Rider's "run.sh: phone (Release)". The APK is
`src/MeriNamaz/MeriNamaz/bin/Release/net10.0-android/com.usamaaziz.merinamaz-Signed.apk`
(about 11 MB). It's an APK, not a Play Store bundle (`AndroidPackageFormat=apk`).

- With the key present, Release is signed with it (`AndroidKeyStore` in the csproj; the
  password comes from the file through `file:`, so it never appears in the build log).
- Without the key, Release is signed with the SDK's debug key and the build warns. That's
  fine for the emulator, but never give that APK to a family phone: it can't be updated by a
  properly signed one later without uninstalling.
- Switching one device between Debug and Release (or between keys) uninstalls the app first,
  which deletes its data and placed widgets.

## Versions

In `src/MeriNamaz/MeriNamaz/MeriNamaz.csproj`:

- `ApplicationVersion` is Android's `versionCode`, a whole number. **Raise it by one for every
  APK given out**, or phones refuse to install it over the old one ("App not installed").
- `ApplicationDisplayVersion` is the `versionName` people see under Settings → Apps (`1.0.0`).

## Trimming

Release uses `TrimMode=full`, which removes unused code, like a tree-shaker. sqlite-net reads
and writes the row classes by reflection, so they are kept with `[Preserve(AllMembers = true)]`
and sqlite-net's own `DynamicallyAccessedMembers` (DATA-2). Checked on the emulator on 7 Dec with
a Release build: onboarding, record Asr on time, force-stop, reopen, and the name and the record
are still there (`shots/REL-1-emulator-release-smoke.png`).

## Installing on a family phone

See the install guide (REL-4). In short: copy the APK to the phone and open it, allowing installs
from that app if Android asks. For an update, install the new APK over the old one. Never
uninstall first, because that deletes the history.
