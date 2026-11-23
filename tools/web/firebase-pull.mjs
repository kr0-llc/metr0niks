#!/usr/bin/env node
// Pulls what players sent from the Firebase web app (Firestore collection `intake`, TDD-D53) into the local data folder,
// through the same store() as the self-hosted server, so the dashboard and feedback:pull see Firebase players too
// (surface "firebase"). Reads with kr0's firebase-tools login (npx firebase-tools login); nothing is deleted in Firestore.
//   npm run firebase:pull [-- --dry-run]       data folder: HL_WEB_DATA or ~/.local/share/metr0niks-web
// The cursor (last `received` time and document name) is kept in <data>/firebase-pull.json.
import fs from 'node:fs'; import path from 'node:path'; import os from 'node:os';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { store } from './serve.mjs';

const PROJECT = process.env.HL_FIREBASE_PROJECT || 'metr0niks';
const ROUTES = new Set(['/api/event', '/api/raid', '/api/feedback']);

// firebase-tools' own OAuth client (public, shipped in its npm package); read from the installed package when it is there.
async function oauthClient() {
  if (process.env.FIREBASE_CLIENT_ID && process.env.FIREBASE_CLIENT_SECRET) return { id: process.env.FIREBASE_CLIENT_ID, secret: process.env.FIREBASE_CLIENT_SECRET };
  const npx = path.join(os.homedir(), '.npm', '_npx');
  for (const d of fs.existsSync(npx) ? fs.readdirSync(npx) : []) {
    const api = path.join(npx, d, 'node_modules', 'firebase-tools', 'lib', 'api.js');
    if (!fs.existsSync(api)) continue;
    const m = (await import(pathToFileURL(api).href)).default || {};
    if (typeof m.clientId === 'function') return { id: m.clientId(), secret: m.clientSecret() };
  }
  throw new Error('firebase-tools not found: run `npx firebase-tools login` once');
}

export async function accessToken() {
  const cfg = path.join(os.homedir(), '.config', 'configstore', 'firebase-tools.json');
  const t = JSON.parse(fs.readFileSync(cfg, 'utf8')).tokens || {};
  if (t.access_token && t.expires_at && t.expires_at > Date.now() + 60000) return t.access_token;
  if (!t.refresh_token) throw new Error('not logged in: run `npx firebase-tools login`');
  const c = await oauthClient();
  const r = await fetch('https://oauth2.googleapis.com/token', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
    body: new URLSearchParams({ grant_type: 'refresh_token', refresh_token: t.refresh_token, client_id: c.id, client_secret: c.secret }) });
  if (!r.ok) throw new Error('token refresh failed: ' + r.status + ' ' + (await r.text()).slice(0, 200));
  return (await r.json()).access_token;
}

// One Firestore REST document -> { name, route, body, received (Date) } or null when it is not an intake record.
export function parseDoc(d) {
  const f = (d && d.fields) || {};
  const route = f.route && f.route.stringValue, body = f.body && f.body.stringValue, rec = f.received && f.received.timestampValue;
  if (!ROUTES.has(route) || typeof body !== 'string' || !rec) return null;
  return { name: d.name, route, body, received: new Date(rec) };
}

// Writes records through store(); returns how many were stored and the new cursor. Bad bodies are skipped, not fatal.
export function apply(data, records, cursor = {}) {
  let n = 0, skipped = 0; const next = { ...cursor };
  for (const r of records) {
    try { store(data, r.route, JSON.parse(r.body), r.received); n++; } catch { skipped++; }
    next.received = r.received.toISOString(); next.name = r.name;
  }
  return { n, skipped, cursor: next };
}

async function query(token, cursor) {
  const q = { from: [{ collectionId: 'intake' }], orderBy: [{ field: { fieldPath: 'received' } }, { field: { fieldPath: '__name__' } }], limit: 300 };
  if (cursor.received && cursor.name) q.startAt = { values: [{ timestampValue: cursor.received }, { referenceValue: cursor.name }], before: false };
  const r = await fetch(`https://firestore.googleapis.com/v1/projects/${PROJECT}/databases/(default)/documents:runQuery`, {
    method: 'POST', headers: { Authorization: 'Bearer ' + token, 'Content-Type': 'application/json' }, body: JSON.stringify({ structuredQuery: q }) });
  if (!r.ok) throw new Error('Firestore query failed: ' + r.status + ' ' + (await r.text()).slice(0, 300));
  return (await r.json()).filter((x) => x.document).map((x) => parseDoc(x.document)).filter(Boolean);
}

async function main() {
  const dry = process.argv.includes('--dry-run');
  const data = path.resolve(process.env.HL_WEB_DATA || path.join(os.homedir(), '.local', 'share', 'metr0niks-web'));
  const curFile = path.join(data, 'firebase-pull.json');
  let cursor = {}; try { cursor = JSON.parse(fs.readFileSync(curFile, 'utf8')); } catch {}
  const token = await accessToken();
  let total = 0, skipped = 0, counts = {};
  for (;;) {
    const recs = await query(token, cursor);
    if (!recs.length) break;
    for (const r of recs) counts[r.route] = (counts[r.route] || 0) + 1;
    if (dry) { total += recs.length; break; }
    const res = apply(data, recs, cursor);
    total += res.n; skipped += res.skipped; cursor = res.cursor;
    fs.mkdirSync(data, { recursive: true }); fs.writeFileSync(curFile, JSON.stringify(cursor, null, 2) + '\n');
    if (recs.length < 300) break;
  }
  console.log(`firebase:pull ${dry ? '(dry run) ' : ''}${total} new from ${PROJECT}` + (Object.keys(counts).length ? ' ' + JSON.stringify(counts) : '') + (skipped ? `, ${skipped} skipped` : '') + ` -> ${data}`);
}

if (process.argv[1] && fileURLToPath(import.meta.url) === path.resolve(process.argv[1])) main().catch((e) => { console.error('firebase:pull: ' + e.message); process.exit(1); });
