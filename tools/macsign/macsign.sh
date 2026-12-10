#!/usr/bin/env bash
# Sign, notarize and staple the Metr0niks Mac app on kr0-linux, no Mac needed (rcodesign, tools/macsign/README.md).
#   bash tools/macsign/macsign.sh install            # download rcodesign 0.29.0 to ~/.local/bin (checks its sha256)
#   bash tools/macsign/macsign.sh csr                # make the private key and the CSR to upload to Apple (once)
#   bash tools/macsign/macsign.sh apikey ISSUER KEYID AuthKey_KEYID.p8   # encode the App Store Connect API key (once)
#   bash tools/macsign/macsign.sh status             # what is in place and what is still missing
#   bash tools/macsign/macsign.sh sign PATH/Metr0niks.app [--no-notarize]   # sign (hardened runtime + entitlements), notarize, staple, verify
# Secrets live in $MACSIGN_DIR (default ~/.config/metr0niks-macsign, mode 700), never in the repo:
#   developer-id.key.pem (private key, made here, never leaves this machine), developer-id.cer (from Apple),
#   asc-key.json (encoded API key), AuthKey_*.p8 (Apple's download; may be deleted once encoded).
set -euo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
dir="${MACSIGN_DIR:-$HOME/.config/metr0niks-macsign}"
ver=0.29.0
bundle_id="${MACSIGN_BUNDLE_ID:-com.kr0.metr0niks}"
RC="${RCODESIGN:-$(command -v rcodesign || echo "$HOME/.local/bin/rcodesign")}"
key="$dir/developer-id.key.pem"; csr="$dir/developer-id.csr.pem"; cer="$dir/developer-id.cer"; api="$dir/asc-key.json"
die() { echo "macsign: $*" >&2; exit 1; }
need_rc() { [ -x "$RC" ] || die "rcodesign not found; run: bash tools/macsign/macsign.sh install"; }
secure_dir() { mkdir -p "$dir"; chmod 700 "$dir"; }
case "$(cd "$dir" 2>/dev/null && git rev-parse --is-inside-work-tree 2>/dev/null || echo no)" in true) die "$dir is inside a git checkout; keep signing secrets outside the repo";; esac

cmd="${1:-status}"; shift || true
case "$cmd" in
  install)
    arch="$(uname -m)"; case "$arch" in x86_64|aarch64) ;; *) die "no rcodesign build for $arch";; esac
    name="apple-codesign-$ver-$arch-unknown-linux-musl"
    url="https://github.com/indygreg/apple-platform-rs/releases/download/apple-codesign%2F$ver/$name.tar.gz"
    tmp="$(mktemp -d)"; trap 'rm -rf "$tmp"' EXIT
    curl -fsSL -o "$tmp/r.tgz" "$url"; curl -fsSL -o "$tmp/r.sha256" "$url.sha256"
    echo "$(cut -d' ' -f1 "$tmp/r.sha256")  $tmp/r.tgz" | sha256sum -c - >/dev/null || die "sha256 mismatch on $name"
    tar -xzf "$tmp/r.tgz" -C "$tmp"; mkdir -p "$HOME/.local/bin"
    install -m 755 "$(find "$tmp" -type f -name rcodesign | head -1)" "$HOME/.local/bin/rcodesign"
    "$HOME/.local/bin/rcodesign" --version ;;

  csr)
    need_rc; secure_dir
    [ -f "$key" ] && die "$key already exists; delete it only if Apple never issued a certificate for it"
    ( umask 077; openssl genrsa -out "$key" 2048 2>/dev/null )
    "$RC" generate-certificate-signing-request --pem-file "$key" --csr-pem-file "$csr"
    echo "CSR: $csr"
    echo "Upload it at https://developer.apple.com/account/resources/certificates/add -> Developer ID Application -> G2 Sub-CA,"
    echo "download the .cer and save it as $cer" ;;

  apikey)
    [ $# = 3 ] || die "usage: apikey ISSUER_ID KEY_ID path/to/AuthKey_KEYID.p8"
    need_rc; secure_dir
    ( umask 077; "$RC" encode-app-store-connect-api-key -o "$api" "$1" "$2" "$3" )
    chmod 600 "$api"; echo "API key encoded to $api. You can now delete $3 (Apple lets you download it only once; keep a backup in your password manager)." ;;

  status)
    ok=1
    [ -x "$RC" ] && echo "ok   rcodesign: $("$RC" --version 2>/dev/null | head -1)" || { echo "MISS rcodesign (macsign.sh install)"; ok=0; }
    [ -f "$key" ] && echo "ok   private key" || { echo "MISS private key (macsign.sh csr)"; ok=0; }
    if [ -f "$cer" ]; then echo "ok   certificate: $(openssl x509 -inform DER -in "$cer" -noout -subject -enddate 2>/dev/null | tr '\n' ' ')"
    else echo "MISS certificate $cer (Developer ID Application .cer from Apple)"; ok=0; fi
    [ -f "$api" ] && echo "ok   App Store Connect API key" || { echo "MISS API key (macsign.sh apikey ISSUER KEYID AuthKey.p8)"; ok=0; }
    [ "$ok" = 1 ] && echo "Ready to sign." || exit 1 ;;

  sign)
    app="${1:-}"; [ -d "$app" ] && [ -d "$app/Contents/MacOS" ] || die "usage: sign PATH/Metr0niks.app [--no-notarize]"
    notarize=1; [ "${2:-}" = --no-notarize ] && notarize=0
    need_rc; [ -f "$key" ] && [ -f "$cer" ] || die "key or certificate missing; run: bash tools/macsign/macsign.sh status"
    [ "$notarize" = 0 ] || [ -f "$api" ] || die "API key missing; run: bash tools/macsign/macsign.sh status"
    # Unity writes its template bundle id; give the app its own (PlayerPrefs on Mac live under it).
    plist="$app/Contents/Info.plist"
    python3 -I - "$plist" "$bundle_id" <<'PY'
import plistlib, sys
p, bid = sys.argv[1], sys.argv[2]
with open(p, 'rb') as f: d = plistlib.load(f)
d['CFBundleIdentifier'] = bid
with open(p, 'wb') as f: plistlib.dump(d, f)
PY
    chmod +x "$app"/Contents/MacOS/*
    # Unity's dylibs (6000.6.5f1) embed entitlements that end in </plist>" ; rcodesign keeps them when it re-signs and stops on the
    # stray quote (UnexpectedXmlCharactersExpectedElement). Blank it, same length; the old signature is replaced anyway.
    python3 -I - "$app/Contents" <<'PY'
import os, sys
bad, good = b'</plist>"\n', b'</plist>\n\n'
for root, _, files in os.walk(sys.argv[1]):
    for f in files:
        if not f.endswith('.dylib'): continue
        p = os.path.join(root, f)
        with open(p, 'rb') as h: b = h.read()
        if bad in b:
            with open(p, 'r+b') as h: h.write(b.replace(bad, good))
            print(f'Fixed the entitlements Unity embedded in {f}')
PY
    # rcodesign wants PEM: the key, plus the certificate converted from Apple's DER .cer
    tmp="$(mktemp -d)"; trap 'rm -rf "$tmp"' EXIT; chmod 700 "$tmp"
    openssl x509 -inform DER -in "$cer" -out "$tmp/cert.pem"
    help="$("$RC" sign --help)"
    entflag=--entitlements-xml-file; grep -q -- "$entflag" <<<"$help" || entflag=--entitlements-xml-path
    pemflag=--pem-file; grep -q -- "$pemflag" <<<"$help" || pemflag=--pem-source
    notflag=(); grep -q -- --for-notarization <<<"$help" && notflag=(--for-notarization)
    echo "Signing $app as $bundle_id (hardened runtime, Mono entitlements)"
    "$RC" sign "$pemflag" "$key" "$pemflag" "$tmp/cert.pem" "${notflag[@]}" \
      --code-signature-flags runtime "$entflag" "$here/entitlements.plist" "$app"
    # `rcodesign verify` takes no bundles (and calls itself buggy): check every Mach-O carries our certificate and none is still ad hoc.
    "$RC" print-signature-info "$app" >"$tmp/info.txt"
    grep -q 'Developer ID Application' "$tmp/info.txt" || die "no Developer ID signature found after signing"
    ! grep -qi 'adhoc' "$tmp/info.txt" || die "an ad hoc signature is left in $app"
    echo "Signed: $(grep -c '^- path: .*\(dylib\|bundle\|MacOS/\)' "$tmp/info.txt") Mach-O entries, no ad hoc signature left"
    if [ "$notarize" = 1 ]; then
      echo "Notarizing (Apple usually answers in minutes; a new account's first submissions can take hours)..."
      "$RC" notary-submit --api-key-file "$api" --max-wait-seconds "${MACSIGN_WAIT:-7200}" --staple "$app" \
        || die "not notarized. If Apple was still working, do not upload again: rcodesign notary-wait --api-key-file $api <submission id>, then rcodesign staple $app"
      echo "Notarized and stapled: $app"
    fi ;;

  *) sed -n 2,11p "$0"; exit 2 ;;
esac
