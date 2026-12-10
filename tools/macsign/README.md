# Mac signing and notarization

Signs the Mac app with kr0's Developer ID, notarizes it with Apple and staples the ticket, all on kr0-linux with
[rcodesign](https://gregoryszorc.com/docs/apple-codesign/main/) (no Mac, no Xcode). A notarized, stapled app opens on a
Mac with a double-click: no "damaged" or "unidentified developer" prompt, Apple Silicon and Intel (the build is universal).

## One-time setup (kr0)

Needs an Apple Developer Program membership that Apple has finished approving (Account Holder role).

1. `bash tools/macsign/macsign.sh install`: rcodesign 0.29.0 to `~/.local/bin`, sha256 checked.
2. `bash tools/macsign/macsign.sh csr`: makes the private key and a CSR in `~/.config/metr0niks-macsign/` (mode 700).
   The key never leaves kr0-linux.
3. On [developer.apple.com, Certificates, +](https://developer.apple.com/account/resources/certificates/add):
   **Developer ID Application**, profile **G2 Sub-CA**, upload `developer-id.csr.pem`, download the `.cer` and save it as
   `~/.config/metr0niks-macsign/developer-id.cer`.
4. On [App Store Connect, Users and Access, Integrations, Team Keys](https://appstoreconnect.apple.com/access/integrations/api):
   generate a key with the **Developer** role, note its Key ID and the Issuer ID above the table, download
   `AuthKey_<KEYID>.p8` (Apple allows one download) into the same folder, then
   `bash tools/macsign/macsign.sh apikey <ISSUER_ID> <KEY_ID> ~/.config/metr0niks-macsign/AuthKey_<KEYID>.p8`.
5. `bash tools/macsign/macsign.sh status` says `Ready to sign.`

Nothing secret goes in git or chat. The Key ID, Issuer ID and Team ID are not secrets; the `.p8` and the private key are.
Back both up in a password manager: a lost private key means revoking and re-issuing the certificate.

## Every Mac release

`bash tools/playtest/build.sh --only mac --sign` builds, signs (hardened runtime, `entitlements.plist`), notarizes, staples
and zips. `--push USER/GAME:mac-hardlight` refuses a Mac push without `--sign` (`HL_MAC_UNSIGNED=1` overrides). butler pushes
the folder with the `.app`, which keeps exec bits, symlinks and the stapled ticket; never hand-zip the app.
`bash tools/macsign/macsign.sh sign PATH/Metr0niks.app` signs an existing build; `--no-notarize` signs only (a quick check).

The script sets the bundle id to `com.kr0.metr0niks` (`MACSIGN_BUNDLE_ID` overrides) before signing, since Unity's project
still carries its template id. `entitlements.plist` holds the hardened runtime exceptions a Unity Mono player needs (JIT,
unsigned executable memory, library validation off). Keep XML comments out of that file (Apple's
advice). LAN co-op needs no entitlement: the app is not sandboxed. Unity's own dylibs carry entitlements with a stray `"`
after `</plist>`, which stops rcodesign (`UnexpectedXmlCharactersExpectedElement`); the script blanks that byte first. If notarization fails, rcodesign prints the submission id;
`rcodesign notary-log --api-key-file ~/.config/metr0niks-macsign/asc-key.json <id>` shows Apple's reasons.

Check on a Mac after the first signed push: download from itch in a browser, double-click, no prompt. Then drop the Mac
workaround steps from `tools/playtest/TESTERS-HARDLIGHT.md`.
