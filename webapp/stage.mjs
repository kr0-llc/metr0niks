#!/usr/bin/env node
// Stages a hosted WebGL build into webapp/public for Firebase Hosting (TDD-D53).
//   node webapp/stage.mjs [buildDir]    default: the live self-hosted release, ~/.local/share/metr0niks-web/deploy/current
// Copies the build, adds the account layer (shell/ -> public/account/), links it from index.html, and writes
// version.json ({ buildId, deployedAt }, served at /version by a rewrite), and decodes Brotli files (see below).
// public/ is generated: never edit it.
import fs from "node:fs";
import path from "node:path";
import os from "node:os";
import { fileURLToPath } from "node:url";
import zlib from "node:zlib";

const here = path.dirname(fileURLToPath(import.meta.url));
export const MARK = "<!-- hl-account -->";
export const TAGS = `${MARK}\n    <link rel="stylesheet" href="account/account.css">\n    <script src="account/intake.js"></script>\n    <script type="module" src="account/account.js"></script>\n`;

// Puts the account tags into the page once, before the first <script> so HlAccount exists before the loader runs.
export function injectAccount(html) {
  if (html.includes(MARK)) return html;
  const i = html.search(/<script[\s>]/i);
  if (i < 0) throw new Error("index.html has no <script>; is this a Unity WebGL page?");
  return html.slice(0, i) + TAGS + "    " + html.slice(i);
}

function copyDir(from, to) {
  fs.mkdirSync(to, { recursive: true });
  for (const e of fs.readdirSync(from, { withFileTypes: true })) {
    if (e.name.startsWith(".")) continue;
    const a = path.join(from, e.name), b = path.join(to, e.name);
    if (e.isDirectory()) copyDir(a, b); else fs.copyFileSync(a, b);
  }
}

export function stage(buildDir, outDir = path.join(here, "public")) {
  const real = fs.realpathSync(buildDir);
  if (!fs.existsSync(path.join(real, "index.html")) || !fs.existsSync(path.join(real, "Build")))
    throw new Error(`${real} is not a WebGL build (needs index.html and Build/)`);
  fs.rmSync(outDir, { recursive: true, force: true });
  copyDir(real, outDir);
  // A release folder also holds the previous release's Build files (hard links for old pages); keep only this build's.
  const own = path.join(real, ".own");
  if (fs.existsSync(own)) {
    const raw = fs.readFileSync(own, "utf8").trim();
    const list = raw.startsWith("[") ? JSON.parse(raw) : raw.split(/\r?\n/);
    const keep = new Set(list.map((s) => path.basename(String(s).trim())).filter(Boolean));
    if (keep.size) for (const f of fs.readdirSync(path.join(outDir, "Build"))) if (!keep.has(f)) fs.rmSync(path.join(outDir, "Build", f));
  }
  // Firebase Hosting drops or rewrites a custom Content-Encoding (it compresses responses itself), so a .br file
  // reaches the browser undecoded. Ship the decoded bytes under the same names; the CDN compresses them on the wire.
  for (const f of fs.readdirSync(path.join(outDir, "Build"))) {
    if (!f.endsWith(".br")) continue;
    const p = path.join(outDir, "Build", f);
    fs.writeFileSync(p, zlib.brotliDecompressSync(fs.readFileSync(p)));
  }
  copyDir(path.join(here, "shell"), path.join(outDir, "account"));
  const parentDir = path.dirname(real);
  for (const z of ["Metr0niks-Hardlight-win64.zip", "Metr0niks-Hardlight-mac.zip"]) {
    const srcZip = path.join(parentDir, z);
    if (fs.existsSync(srcZip)) {
      fs.mkdirSync(path.join(outDir, "downloads"), { recursive: true });
      fs.copyFileSync(srcZip, path.join(outDir, "downloads", z));
    }
  }
  const idx = path.join(outDir, "index.html");
  fs.writeFileSync(idx, injectAccount(fs.readFileSync(idx, "utf8")));
  let buildId = "unknown";
  try { buildId = fs.readFileSync(path.join(real, "build-id.txt"), "utf8").trim() || buildId; } catch {}
  fs.writeFileSync(path.join(outDir, "version.json"), JSON.stringify({ buildId, deployedAt: new Date().toISOString() }) + "\n");
  return { outDir, buildId };
}

if (process.argv[1] && fileURLToPath(import.meta.url) === path.resolve(process.argv[1])) {
  const src = process.argv[2] || path.join(os.homedir(), ".local/share/metr0niks-web/deploy/current");
  const r = stage(src);
  let mb = 0; for (const f of fs.readdirSync(path.join(r.outDir, "Build"))) mb += fs.statSync(path.join(r.outDir, "Build", f)).size;
  console.log(`Staged ${r.buildId} -> ${r.outDir} (Build ${Math.round(mb / 1e6)} MB). Deploy: cd webapp && npx firebase-tools deploy`);
}
