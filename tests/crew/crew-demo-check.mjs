// npm test: the Assignment #3 crew (submissions/assignment-3-agent-crew) runs end to end without crashing,
// with the offline brain, a mocked Claude brain and a brain that fails every call.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import {
  runCrew,
  MAX_WORDS,
} from '../../submissions/assignment-3-agent-crew/crew.mjs';
import {
  claudeBrain,
  offlineBrain,
  parseJson,
} from '../../submissions/assignment-3-agent-crew/lib/brains.mjs';
import { validateReport } from './report-check.mjs';

const ROOT = path.resolve(
  path.dirname(fileURLToPath(import.meta.url)),
  '../..',
);
const DIR = path.join(ROOT, 'submissions/assignment-3-agent-crew');
const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'crew-'));
let n = 0;
const t = async (name, fn) => {
  await fn();
  n++;
};

const run = (brief, brain, sub) =>
  runCrew({
    briefPath: path.join(DIR, 'briefs', brief),
    brain,
    outDir: path.join(tmp, sub),
    quiet: true,
    date: '2026-11-02',
  });

for (const brief of ['salvage-items.yaml', 'security-barks.yaml']) {
  await t(`offline crew publishes ${brief}`, async () => {
    const r = await run(brief, offlineBrain, brief);
    assert.ok(
      r.ok,
      `verifier stopped: ${r.check.findings.map((f) => f.title).join('; ')}`,
    );
    assert.equal(r.lines.length, r.brief.count);
    for (const l of r.lines) {
      assert.ok(l.text.split(/\s+/).length <= MAX_WORDS[r.brief.kind], l.text);
      assert.ok(l.grounded_in.length, `${l.id} has no grounding`);
    }
    assert.deepEqual(validateReport(r.report), []);
    for (const f of [
      'plan.json',
      'narrative-check.json',
      'narrative-check.md',
      'run-log.md',
      `${r.brief.request_id}.yaml`,
    ])
      assert.ok(fs.existsSync(path.join(r.outDir, f)), f);
    // All four agents spoke on the board.
    for (const a of ['architect', 'lore-writer', 'narrative-check', 'verifier'])
      assert.ok(
        r.log.some((m) => m.from === a),
        a,
      );
  });
}

await t(
  'the item brief needs a revision round (the loop is real)',
  async () => {
    const r = await run('salvage-items.yaml', offlineBrain, 'loop');
    assert.ok(r.rounds > 1);
    assert.ok(
      r.log.some(
        (m) => m.from === 'narrative-check' && /block|concerns/.test(m.what),
      ),
    );
  },
);

await t('a mocked Claude brain drives the same pipeline', async () => {
  const replies = {
    architect: (input) => ({
      lines: [
        {
          target: 'enemy.tick-drone',
          grounding: ['enemy.tick-drone', 'term.scrap', 'enemy.made-up'],
          angle: 'the fuse',
        },
      ],
      notes: 'one line',
    }),
    'lore-writer': () => ({
      lines: [
        {
          id: 'x',
          text: 'Fuse cap off a Tick drone. Still warm. Banked as Scrap only if you get out.',
          grounded_in: ['enemy.tick-drone', 'term.scrap', 'faction.crew'],
        },
      ],
    }),
    'narrative-check': () => ({ findings: [] }),
  };
  const calls = [];
  const fetchImpl = async (url, req) => {
    const body = JSON.parse(req.body),
      role = /^# Architect/.test(body.system)
        ? 'architect'
        : /^# Lore writer/.test(body.system)
          ? 'lore-writer'
          : 'narrative-check';
    calls.push(role);
    const json = replies[role](JSON.parse(body.messages[0].content));
    return {
      ok: true,
      json: async () => ({
        content: [
          { type: 'text', text: '```json\n' + JSON.stringify(json) + '\n```' },
        ],
      }),
    };
  };
  const r = await run(
    'salvage-items.yaml',
    claudeBrain({ fetchImpl, key: 'test' }),
    'claude',
  );
  assert.deepEqual(calls, ['architect', 'lore-writer', 'narrative-check']);
  assert.ok(r.ok);
  assert.equal(r.lines[0].id, 'item.salvage-items.1');
  assert.deepEqual(r.lines[0].grounded_in, ['enemy.tick-drone', 'term.scrap']); // ids outside the plan are dropped
  assert.deepEqual(r.plan.lines[0].grounding, ['enemy.tick-drone', 'term.scrap']); // made-up ids never reach the writer
});

await t(
  'a brain that fails every call falls back to offline and still finishes',
  async () => {
    const broken = {
      name: 'broken',
      think: async () => {
        throw new Error('401 invalid key');
      },
    };
    const r = await run('security-barks.yaml', broken, 'broken');
    assert.ok(r.ok);
    assert.ok(r.log.some((m) => /offline brain used/.test(m.what)));
  },
);

await t(
  'a brief saved with CRLF line endings (Windows checkout) still runs',
  async () => {
    const crlf = path.join(tmp, 'crlf.yaml');
    fs.writeFileSync(
      crlf,
      fs
        .readFileSync(path.join(DIR, 'briefs', 'security-barks.yaml'), 'utf8')
        .replace(/\r?\n/g, '\r\n'),
    );
    const r = await runCrew({
      briefPath: crlf,
      brain: offlineBrain,
      outDir: path.join(tmp, 'crlf'),
      quiet: true,
      date: '2026-11-02',
    });
    assert.ok(r.ok);
    assert.equal(r.brief.request_id, '2026-11-02-security-barks');
  },
);

await t('parseJson reads fenced replies and rejects prose', async () => {
  assert.deepEqual(parseJson('ok:\n```json\n{"a":1}\n```'), { a: 1 });
  assert.throws(() => parseJson('no json here'));
});

fs.rmSync(tmp, { recursive: true, force: true });
console.log(`crew-demo-check: ${n} checks pass`);
