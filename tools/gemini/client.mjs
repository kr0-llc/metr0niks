// Minimal Gemini REST client (no dependencies).
// Key: GEMINI_API_KEY if set; otherwise a placeholder that the cloud session's proxy
// replaces with the real key for generativelanguage.googleapis.com. Never commit a key.
import '../env.mjs';
import { spawnSync } from 'node:child_process';
// Node's fetch ignores HTTPS_PROXY unless NODE_USE_ENV_PROXY=1 (needed in the cloud sandbox,
// where the proxy injects the key). Re-run the command once with it set; no effect elsewhere.
if ((process.env.HTTPS_PROXY || process.env.https_proxy) && !process.env.NODE_USE_ENV_PROXY && process.argv[1]) {
  const r = spawnSync(process.execPath, process.argv.slice(1), { stdio: 'inherit', env: { ...process.env, NODE_USE_ENV_PROXY: '1', NODE_NO_WARNINGS: '1' } });
  process.exit(r.status ?? 1);
}
const BASE = 'https://generativelanguage.googleapis.com/v1beta';
// Model per job (checked against the live model list 2026-11-06). Env vars override.
//   lore   : best writing for lore co-writing (lore:cowrite)      gemini-3.1-pro-preview
//   fast   : cheap drafts, critic passes, checks                   gemini-3.8-flash
//   image  : concept drafts (art:gemini)                           gemini-3.1-flash-image
//   imagePro: hero/final concept art, text-in-image, 4K refs        gemini-3-pro-image  (--model)
export const MODELS = {
  lore: process.env.GEMINI_LORE_MODEL || 'gemini-3.1-pro-preview',
  fast: process.env.GEMINI_FAST_MODEL || 'gemini-3.8-flash',
  image: process.env.GEMINI_IMAGE_MODEL || 'gemini-3.1-flash-image',
  imagePro: process.env.GEMINI_IMAGE_PRO_MODEL || 'gemini-3-pro-image',
};
export const TEXT_MODEL = process.env.GEMINI_MODEL || MODELS.lore;
export const IMAGE_MODEL = MODELS.image;
const key = () => process.env.GEMINI_API_KEY || 'proxy-injected';

async function call(path, body) {
  const res = await fetch(`${BASE}/${path}`, {
    method: body ? 'POST' : 'GET',
    headers: { 'x-goog-api-key': key(), 'content-type': 'application/json' },
    body: body ? JSON.stringify(body) : undefined,
  });
  const text = await res.text();
  let json; try { json = JSON.parse(text); } catch { throw new Error(`Gemini ${res.status}: ${text.slice(0, 300)}`); }
  if (!res.ok) throw new Error(`Gemini ${res.status}: ${json.error?.message || text.slice(0, 300)}`);
  return json;
}

export async function listModels() {
  const out = []; let pageToken = '';
  do {
    const j = await call(`models?pageSize=200${pageToken ? `&pageToken=${pageToken}` : ''}`);
    out.push(...(j.models || [])); pageToken = j.nextPageToken || '';
  } while (pageToken);
  return out;
}

export async function generate(model, request) {
  return call(`models/${model}:generateContent`, request);
}

export const textOf = r => (r.candidates?.[0]?.content?.parts || []).map(p => p.text || '').join('');
export const imagesOf = r => (r.candidates?.[0]?.content?.parts || []).filter(p => p.inlineData).map(p => p.inlineData);
