// A "brain" is what an agent thinks with. Every agent calls brain.think(role, input) and gets JSON back.
//   claude  - Anthropic Messages API (ANTHROPIC_API_KEY), role prompt from agents/<role>.md
//   gemini  - Gemini generateContent through the repo's client (GEMINI_API_KEY or the cloud proxy)
//   offline - deterministic rules, no network: the crew still runs end to end on any machine
// If a model call fails, that one call falls back to the offline brain and the run log says so.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import * as offline from './offline.mjs';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const rolePrompt = (role) =>
  fs.readFileSync(path.join(HERE, '..', 'agents', `${role}.md`), 'utf8');

// Pulls the first JSON object out of a model reply (models sometimes wrap it in a code fence).
export function parseJson(text) {
  const s = String(text || ''),
    i = s.indexOf('{'),
    j = s.lastIndexOf('}');
  if (i < 0 || j <= i) throw new Error('reply had no JSON object');
  return JSON.parse(s.slice(i, j + 1));
}

export function claudeBrain({
  model = process.env.CREW_MODEL || 'claude-sonnet-5-5',
  fetchImpl = fetch,
  key = process.env.ANTHROPIC_API_KEY,
} = {}) {
  return {
    name: `claude ${model}`,
    async think(role, input) {
      const res = await fetchImpl('https://api.anthropic.com/v1/messages', {
        method: 'POST',
        headers: {
          'x-api-key': key || 'missing',
          'anthropic-version': '2023-06-01',
          'content-type': 'application/json',
        },
        body: JSON.stringify({
          model,
          max_tokens: 4000,
          system:
            rolePrompt(role) +
            '\n\nReply with one JSON object and nothing else.',
          messages: [{ role: 'user', content: JSON.stringify(input) }],
        }),
      });
      const body = await res.json();
      if (!res.ok)
        throw new Error(
          `Claude ${res.status}: ${body.error?.message || 'error'}`,
        );
      return parseJson(
        (body.content || [])
          .filter((b) => b.type === 'text')
          .map((b) => b.text)
          .join(''),
      );
    },
  };
}

export async function geminiBrain({
  model = process.env.GEMINI_MODEL || 'gemini-2.5-pro',
} = {}) {
  const { generate, textOf } = await import('../../../tools/gemini/client.mjs');
  return {
    name: `gemini ${model}`,
    async think(role, input) {
      const r = await generate(model, {
        systemInstruction: { parts: [{ text: rolePrompt(role) }] },
        contents: [{ role: 'user', parts: [{ text: JSON.stringify(input) }] }],
        generationConfig: {
          temperature: 0.8,
          responseMimeType: 'application/json',
        },
      });
      return parseJson(textOf(r));
    },
  };
}

export const offlineBrain = {
  name: 'offline rules',
  think: async (role, input) => offline[role.replace(/-/g, '_')](input),
};

export async function pickBrain(name = 'auto') {
  if (name === 'auto')
    name = process.env.ANTHROPIC_API_KEY
      ? 'claude'
      : process.env.GEMINI_API_KEY
        ? 'gemini'
        : 'offline';
  if (name === 'claude') return claudeBrain();
  if (name === 'gemini') return geminiBrain();
  if (name === 'offline') return offlineBrain;
  throw new Error(`unknown brain ${name} (claude, gemini, offline, auto)`);
}
