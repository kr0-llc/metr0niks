// Minimal Gemini REST client (no dependencies).
// Key: GEMINI_API_KEY if set; otherwise a placeholder that the cloud session's proxy
// replaces with the real key for generativelanguage.googleapis.com. Never commit a key.
const BASE = 'https://generativelanguage.googleapis.com/v1beta';
export const TEXT_MODEL = process.env.GEMINI_MODEL || 'gemini-3.8-flash';
export const IMAGE_MODEL = process.env.GEMINI_IMAGE_MODEL || 'gemini-2.5-flash-image';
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
