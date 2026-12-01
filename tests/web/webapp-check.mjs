// Checks the Firebase web app folder (TDD-D53): hosting headers for Brotli, rules that keep saves owner-only,
// guest mode while the config is a placeholder, and the staging step that links the account layer once.
import fs from "node:fs";
import path from "node:path";
import os from "node:os";
import assert from "node:assert/strict";
import zlib from "node:zlib";
import { fileURLToPath } from "node:url";
import { injectAccount, stage, MARK } from "../../webapp/stage.mjs";
import { parseDoc, apply } from "../../tools/web/firebase-pull.mjs";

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
assert.match(rules, /match \/intake\/\{id\}[\s\S]*allow read, update, delete: if false;/, "intake is create-only"); ok();
assert.match(rules, /route == '\/api\/event' && request\.resource\.data\.body\.size\(\) <= 4096/, "event size cap"); ok();

const acct = fs.readFileSync(path.join(app, "shell/account.js"), "utf8");
assert.match(acct, /if \(!configured\(\)\) \{ setSink\(\(item\) => item\.done\(false\)\); render\(\); return; \}/, "no config means guest only, no Firebase call, reports fail fast"); ok();
assert.match(acct, /window\.HlAccount = HlAccount/); ok();
// kr0 2026-12-01: every web visitor is warned the browser build is much slower and pointed at itch for the download
assert.match(acct, /const ITCH_URL = "https:\/\/kr0nies\.itch\.io\/metr0niks"/); ok();
assert.match(acct, /greatly reduced performance/); ok();
assert.ok(!/if \(!fb \|\| st\.mode === "google"\) return;/.test(acct), "the warning is shown to signed-in and guest-only visitors too"); ok();
// kr0 2026-12-01: warning first (I'M OK WITH LESS), then the sign-in card, and only then the game loads; nothing is remembered between loads
assert.match(acct, /I'M OK WITH LESS/); ok();
assert.ok(!/sessionStorage/.test(acct), "every load walks the warning and the sign-in choice again"); ok();
assert.match(acct, /if \(gate\) gate\.open\(\)/, "the gate opens only after the choice"); ok();
assert.match(acct, /Promise\.race\(\[HlAccount\.ready, new Promise\(\(r\) => setTimeout\(r, 5000\)\)\]\)/, "a slow Firebase SDK never holds the sign-in card back"); ok();
const gateJs = fs.readFileSync(path.join(app, "shell/gate.js"), "utf8");
assert.match(gateJs, /window\.HlGate = gate/); ok();
assert.match(gateJs, /if \(!gate\.claimed\)/, "a page without a working account layer still loads"); ok();
const tpl = fs.readFileSync(path.join(root, "unity/Assets/WebGLTemplates/Metr0niks/index.html"), "utf8");
assert.match(tpl, /else if \(window\.HlGate\) window\.HlGate\.then\(start\);/, "the template waits for the gate"); ok();
assert.ok(!/href="downloads\//.test(acct), "no links to download files the web app does not host"); ok();
for (const k of ["state", "loadSave", "writeSave", "signIn", "signOut"]) { assert.match(acct, new RegExp(`\\b${k}\\b`)); ok(); }

const page = "<html><body><header class=\"top\"></header>\n    <script>var a=1;</script></body></html>";
const once = injectAccount(page);
assert.ok(once.indexOf(MARK) < once.indexOf("<script>var"), "account tags come before the loader"); ok();
assert.ok(once.indexOf("account/intake.js") < once.indexOf("<script>var"), "the intake catches posts before the page's scripts run"); ok();
assert.ok(once.indexOf("account/gate.js") < once.indexOf("<script>var"), "the gate exists before the template's loader runs"); ok();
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
// firebase:pull: Firestore REST documents -> the self-hosted data layout
const doc = (route, body, t) => ({ name: "projects/p/databases/(default)/documents/intake/" + t, fields: { route: { stringValue: route }, body: { stringValue: body }, received: { timestampValue: t } } });
assert.equal(parseDoc(doc("/api/nope", "{}", "2026-11-23T04:00:00Z")), null, "unknown routes are ignored"); ok();
const recs = [
  doc("/api/event", JSON.stringify({ event: "page_view", sid: "s1", surface: "firebase" }), "2026-11-23T04:00:00Z"),
  doc("/api/raid", JSON.stringify({ build: "2026-11-23.abc", tracks: [] }), "2026-11-23T04:00:01Z"),
  doc("/api/feedback", JSON.stringify({ text: "hi", surface: "firebase" }), "2026-11-23T04:00:02Z"),
  doc("/api/event", "not json", "2026-11-23T04:00:03Z")
].map(parseDoc);
const data = path.join(tmp, "data");
const res = apply(data, recs, {});
assert.equal(res.n, 3); assert.equal(res.skipped, 1); ok();
assert.equal(res.cursor.received, "2026-11-23T04:00:03.000Z", "the cursor moves past skipped records too"); ok();
assert.match(fs.readFileSync(path.join(data, "events", "2026-11-23.ndjson"), "utf8"), /"surface":"firebase"/); ok();
assert.equal(fs.readdirSync(path.join(data, "raids", "2026-11-23.abc")).length, 1); ok();
const fbDir = fs.readdirSync(path.join(data, "feedback"))[0];
assert.equal(JSON.parse(fs.readFileSync(path.join(data, "feedback", fbDir, "report.json"), "utf8")).status, "new", "feedback:pull will pick it up"); ok();
fs.rmSync(tmp, { recursive: true, force: true });
console.log(`webapp-check: ${n} checks passed`);
