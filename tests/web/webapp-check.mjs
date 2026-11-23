// Checks the Firebase web app folder (TDD-D53): hosting headers for Brotli, rules that keep saves owner-only,
// guest mode while the config is a placeholder, and the staging step that links the account layer once.
import fs from "node:fs";
import path from "node:path";
import os from "node:os";
import assert from "node:assert/strict";
import zlib from "node:zlib";
import { fileURLToPath } from "node:url";
import { injectAccount, stage, MARK } from "../../webapp/stage.mjs";

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "../..");
const app = path.join(root, "webapp");
let n = 0; const ok = () => { n++; };

const fj = JSON.parse(fs.readFileSync(path.join(app, "firebase.json"), "utf8"));
const hdr = (src) => (fj.hosting.headers.find((h) => h.source === src) || { headers: [] }).headers;
assert.equal(fj.hosting.public, "public"); ok();
assert.ok(!fj.hosting.headers.some((x) => x.headers.some((h) => h.key === "Content-Encoding")), "Firebase rewrites Content-Encoding: stage decodes instead"); ok();
assert.ok(hdr("**/*.wasm.br").some((h) => h.value === "application/wasm"), "wasm needs its content type"); ok();
assert.ok(fj.hosting.rewrites.some((r) => r.source === "/version" && r.destination === "/version.json"), "/version is served"); ok();
assert.equal(fj.firestore.rules, "firestore.rules"); ok();

const rules = fs.readFileSync(path.join(app, "firestore.rules"), "utf8");
assert.match(rules, /match \/users\/\{uid\}\/saves\/\{slot\}/); ok();
assert.match(rules, /request\.auth\.uid == uid/, "saves are owner-only"); ok();
assert.match(rules, /match \/\{document=\*\*\}\s*\{\s*allow read, write: if false;/, "everything else is closed"); ok();
assert.match(rules, /json\.size\(\) <= 900000/, "save size cap"); ok();

const acct = fs.readFileSync(path.join(app, "shell/account.js"), "utf8");
assert.match(acct, /if \(!configured\(\)\) \{ render\(\); return; \}/, "no config means guest only, no Firebase call"); ok();
assert.match(acct, /window\.HlAccount = HlAccount/); ok();
for (const k of ["state", "loadSave", "writeSave", "signIn", "signOut"]) { assert.match(acct, new RegExp(`\\b${k}\\b`)); ok(); }

const page = "<html><body><header class=\"top\"></header>\n    <script>var a=1;</script></body></html>";
const once = injectAccount(page);
assert.ok(once.indexOf(MARK) < once.indexOf("<script>var"), "account tags come before the loader"); ok();
assert.equal(injectAccount(once), once, "injecting twice changes nothing"); ok();
assert.throws(() => injectAccount("<html></html>")); ok();

// stage(): a fake release with an .own list keeps only its own Build files
const tmp = fs.mkdtempSync(path.join(os.tmpdir(), "hl-webapp-"));
const rel = path.join(tmp, "rel"), out = path.join(tmp, "out");
fs.mkdirSync(path.join(rel, "Build"), { recursive: true });
fs.writeFileSync(path.join(rel, "index.html"), page);
fs.writeFileSync(path.join(rel, "build-id.txt"), "2026-11-23.abc1234\n");
fs.writeFileSync(path.join(rel, "Build", "new.data.br"), zlib.brotliCompressSync(Buffer.from("hello data")));
fs.writeFileSync(path.join(rel, "Build", "old.data.br"), "y");
fs.writeFileSync(path.join(rel, ".own"), JSON.stringify(["new.data.br"]));
const r = stage(rel, out);
assert.equal(r.buildId, "2026-11-23.abc1234"); ok();
assert.deepEqual(fs.readdirSync(path.join(out, "Build")), ["new.data.br"]); ok();
assert.equal(fs.readFileSync(path.join(out, "Build", "new.data.br"), "utf8"), "hello data", "Brotli files are decoded"); ok();
assert.ok(fs.existsSync(path.join(out, "account", "account.js"))); ok();
assert.ok(!fs.existsSync(path.join(out, ".own"))); ok();
assert.equal(JSON.parse(fs.readFileSync(path.join(out, "version.json"), "utf8")).buildId, "2026-11-23.abc1234"); ok();
fs.rmSync(tmp, { recursive: true, force: true });
console.log(`webapp-check: ${n} checks passed`);
