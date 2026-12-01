// The Board view: BOARD.md as data for the desk, and two runs kr0 starts with a button, in the style of Analyze feedback
// (steps, a summary, state in the desk store: collection pulse, doc board; none of it in git).
//   triage    read only: what is finished, stale, blocked on kr0, duplicated or over a page, plus the stale remote branches
//   cleanup   the weekly housekeeping routine's steps, run here: (1) refresh BOARD.md (Refreshed line, finished rows to Done, stale
//             rows fixed, overflow archived to archive/board-<date>.md with an INDEX.md row); (2) gdd-keeper in trim then lint mode
//             and docs mode; then `npm test` must pass and the commits are pushed to main, never anything beyond the board and the
//             docs below (a run that touches any other file is reverted and fails); the stale-branch delete command is given, not run.
//   It never deploys, uploads, applies kr0's marks (the weekly routine does that), accepts a decision or changes a rule.
import fs from 'node:fs';
import path from 'node:path';
import { spawn } from 'node:child_process';
import { runClaude } from './ask.mjs';
import { gitIn } from './submit.mjs';

export const BOARD_ALLOWED = [/^BOARD\.md$/, /^archive\/[^/]+\.md$/, /^INDEX\.md$/, /^design\/(gdd|backlog|tdd)\.md$/, /^decisions\/[a-z-]+\.md$/, /^feedback\/synthetic\/gdd-keeper\/[^/]+$/, /^tuning-runs\/README\.md$/];
const clip = (s, n) => { s = String(s || '').replace(/\s+/g, ' ').trim(); return s.length > n ? s.slice(0, n - 1) + '…' : s; };
const cells = l => l.trim().replace(/^\|/, '').replace(/\|$/, '').split('|').map(c => c.trim());

export function parseBoard(md) {
  const lines = String(md).split('\n');
  const refreshed = (lines.find(l => /^Refreshed /.test(l)) || '').slice(0, 400);
  const secs = []; let cur = null, plan = null, inPlans = false;
  lines.forEach((l, i) => {
    const h2 = l.match(/^## (.+)$/), h3 = l.match(/^### (.+)$/);
    if (h2) { cur = { title: h2[1].trim(), start: i, lines: 0, rows: [] }; secs.push(cur); plan = null; inPlans = /^Plans\b/.test(h2[1]); return; }
    if (h3 && inPlans) { plan = { title: h3[1].trim(), start: i, lines: 0 }; cur.plans = (cur.plans || []); cur.plans.push(plan); }
    if (cur) cur.lines++;
    if (plan) plan.lines++;
    if (cur && !inPlans) {
      if (l.startsWith('|') && !/^\|?\s*:?-{2,}/.test(l.trim())) { const c = cells(l); if (!/^(task|item|id|#|what|issue)$/i.test(c[0])) cur.rows.push({ item: clip(c[0], 200), who: clip(c[1], 80), notes: clip(c.slice(2).join(' · '), 360) }); }
      else if (/^(- |\d+\. )/.test(l)) cur.rows.push({ item: clip(l.replace(/^(- |\d+\. )/, ''), 360), who: '', notes: '' });
    }
  });
  const plans = (secs.find(s => /^Plans\b/.test(s.title)) || {}).plans || [];
  return { refreshed, lines: lines.length, kb: Math.round(Buffer.byteLength(md) / 1024), sections: secs.map(s => ({ title: s.title, lines: s.lines, rows: s.rows.length })),
    next: (secs.find(s => /^Next for the crew/.test(s.title)) || { rows: [] }).rows, inFlight: (secs.find(s => /^In flight/.test(s.title)) || { rows: [] }).rows,
    openForKr0: (secs.find(s => /^Open for kr0/.test(s.title)) || { rows: [] }).rows, issues: (secs.find(s => /^Known issues/.test(s.title)) || { rows: [] }).rows.length,
    decisions: (secs.find(s => /^Last 5 decisions/.test(s.title)) || { rows: [] }).rows,
    plans: plans.map(p => ({ title: clip(p.title, 160), lines: p.lines, built: /\b(built|on main|landed|done)\b/i.test(p.title) })) };
}
export const boardIndex = root => { const f = path.join(root, 'BOARD.md'); return fs.existsSync(f) ? parseBoard(fs.readFileSync(f, 'utf8')) : null; };

const runNpmTest = root => new Promise(resolve => { const p = spawn('npm', ['test'], { cwd: root, env: { ...process.env, CI: '1' } }); let out = ''; p.stdout.on('data', d => { out += d; }); p.stderr.on('data', d => { out += d; }); const t = setTimeout(() => p.kill('SIGTERM'), 15 * 60e3); p.on('close', code => { clearTimeout(t); resolve({ ok: code === 0, tail: out.split('\n').filter(Boolean).slice(-6).join('\n') }); }); p.on('error', e => resolve({ ok: false, tail: e.message })); });

export function createBoardRuns({ root, store, git = gitIn(root), run = (p, o) => runClaude(p, o), runTests = () => runNpmTest(root), now = () => new Date(), log = () => {}, model = process.env.DESK_BOARD_MODEL || 'sonnet', minAgeDays = 2 }) {
  let busy = false;
  const read = () => store.get('pulse', 'board') || { state: 'idle' };
  const save = st => store.set('pulse', 'board', st);
  const day = () => now().toISOString().slice(0, 10);

  async function facts() {
    const br = await git(['rev-parse', '--abbrev-ref', 'HEAD']); if (br !== 'main') throw new Error(`the desk clone is on ${br}, not main`);
    await git(['fetch', '-q', 'origin', 'main']); await git(['merge', '--ff-only', '-q', 'origin/main']);
    const sha = await git(['rev-parse', '--short', 'HEAD']);
    let protocol = ''; try { protocol = (fs.readFileSync(path.join(root, 'unity/Assets/Hardlight/Net/HlBuild.cs'), 'utf8').match(/Protocol\s*=\s*(\d+)/) || [])[1] || ''; } catch (e) {}
    const board = fs.readFileSync(path.join(root, 'BOARD.md'), 'utf8');
    // Stale remote branches: merged into main, or no commit for 14 days and not named on the board; never one with a commit in the last 2 days (a live thread's branch) and never backup/ (kr0's rule).
    let stale = [];
    try {
      const merged = new Set((await git(['branch', '-r', '--merged', 'origin/main'])).split('\n').map(s => s.trim().replace(/^origin\//, '')).filter(Boolean));
      const rows = (await git(['for-each-ref', '--format=%(refname:short) %(committerdate:unix)', 'refs/remotes/origin'])).split('\n').filter(Boolean).map(l => { const [n, t] = l.split(' '); return { name: n.replace(/^origin\//, ''), age: Math.max(0, (now().getTime() / 1000 - +t) / 86400) }; });
      stale = rows.filter(r => !['main', 'HEAD', 'origin'].includes(r.name) && !r.name.startsWith('backup/') && !r.name.includes('->') && r.age >= minAgeDays && (merged.has(r.name) || (r.age > 14 && !board.includes(r.name)))).map(r => ({ name: r.name, why: merged.has(r.name) ? 'merged into main' : `no commits for ${Math.floor(r.age)} days, not on the board` }));
    } catch (e) { log('desk: stale branch scan failed:', e.message); }
    return { sha, protocol, date: day(), lines: board.split('\n').length, stale, delete: stale.length ? 'git push origin --delete ' + stale.map(s => s.name).join(' ') : '' };
  }
  // git() trims its output, which eats the leading space of the first porcelain line, so each line is parsed by pattern; -uall lists files inside new folders.
  const changed = async () => (await git(['status', '--porcelain', '-uall'])).split('\n').filter(Boolean).map(l => { const m = l.match(/^([ MADRCU?!]{1,2})\s+(.*)$/); return { st: m ? m[1].trim() || 'M' : '??', file: (m ? m[2] : l).replace(/^"|"$/g, '') }; });
  async function guard(step) {   // every changed path must be on the allow list, or the run is reverted and fails
    const ch = await changed(), bad = ch.filter(c => !BOARD_ALLOWED.some(re => re.test(c.file)));
    if (bad.length) {
      for (const c of ch) { if (c.st === '??' || c.st === 'A') { try { fs.rmSync(path.join(root, c.file), { recursive: true, force: true }); } catch (e) {} } else await git(['checkout', '-q', '--', c.file]).catch(() => {}); }
      throw new Error(`${step} touched files outside the board and docs (${bad.slice(0, 3).map(b => b.file).join(', ')}); everything it changed was reverted`);
    }
    return ch;
  }
  async function commit(msg) { if (!(await changed()).length) return null; await git(['add', '-A']); await git(['commit', '-q', '-m', msg]); return git(['rev-parse', '--short', 'HEAD']); }

  const TRIAGE_RULES = `You triage kr0's BOARD.md for the Metr0niks project. Read BOARD.md (and CLAUDE.md) in this repository, read-only. Facts the desk computed are below. Find, with the row or plan named: "finished" (built or landed work still sitting in Next, In flight or Plans, to move to Done or archive), "stale" (a row naming a branch, protocol number or parked work that is gone or changed), "waiting-on-kr0" (a call only kr0 can make, from Open for kr0 or a plan), "duplicate" (the same thing twice), "overlong" (a Plans section that is finished and should go to archive/). Do not change anything. Answer as ONE JSON object only: {"summary": "3 to 5 sentences for kr0, plain, what the board needs", "findings": [{"type": "finished|stale|waiting-on-kr0|duplicate|overlong", "where": "section or plan title", "what": "one sentence", "action": "what the clean-up would do"}]}. At most 25 findings, most useful first. Write kr0 and Metr0niks with a zero.`;
  const BOARD_RULES = (f) => `Weekly Metr0niks housekeeping, step 1 (the Project Desk runs it for kr0). You are in the repository root; edit files directly; do not run git (the desk commits). Read CLAUDE.md and BOARD.md first. Then: rewrite BOARD.md's "Refreshed" line (date ${f.date}, main ${f.sha}, protocol ${f.protocol || 'from unity/Assets/Hardlight/Net/HlBuild.cs'}); move finished rows to Done; fix rows that name stale branches, protocol numbers or parked work; and move anything that pushes BOARD.md over one page, finished plans first, word for word, into a NEW file archive/board-${f.date}.md (keep the header style of the older archive/board-*.md files), leaving a one-line link in BOARD.md, with an INDEX.md row for the new archive file. Edit ONLY BOARD.md, archive/board-${f.date}.md and INDEX.md. Never change a rule or accept a decision. Finish with 4 to 8 lines for kr0: what moved, what you archived, how long BOARD.md is now.`;
  const DOCS_RULES = (f) => `Weekly Metr0niks housekeeping, step 2 (the Project Desk runs it for kr0). Read .claude/agents/gdd-keeper.md and follow it exactly: run gdd-keeper in trim mode then lint mode, then docs mode on the rules docs. Keep the 10 newest rows per decision log (moving older rows to archive/), fold Accepted rows into the GDD/TDD, drop stale In progress and Planned tags, and write feedback/synthetic/gdd-keeper/${f.date}-trim-lint.md. Never change a rule kr0 has not accepted and never mark a decision Accepted. You may edit only: design/gdd.md, design/backlog.md, design/tdd.md, decisions/*.md, archive/*.md, INDEX.md, tuning-runs/README.md, feedback/synthetic/gdd-keeper/*. Do not run git. Finish with 4 to 8 lines for kr0: what you folded, trimmed and linted, and any open call for kr0.`;

  function parseJson(text) { const a = text.indexOf('{'), b = text.lastIndexOf('}'); if (a < 0 || b <= a) throw new Error('the answer had no JSON object'); return JSON.parse(text.slice(a, b + 1)); }

  async function go(kind, st) {
    const mark = (name, patch) => { const s = st.steps.find(x => x.name === name); Object.assign(s, patch); st.step = name; save(st); };
    const timed = async (name, fn) => { const t0 = Date.now(); mark(name, { state: 'running' }); try { const d = await fn(); mark(name, { state: d && d.skipped ? 'skipped' : 'done', detail: (d && d.text) || '', ms: Date.now() - t0 }); return d; } catch (e) { mark(name, { state: 'failed', detail: clip(e.message, 220), ms: Date.now() - t0 }); throw e; } };
    let f = null;
    try {
      await timed('facts', async () => { f = await facts(); st.facts = { sha: f.sha, protocol: f.protocol, lines: f.lines, stale: f.stale.length }; return { text: `main ${f.sha}, ${f.lines} lines, ${f.stale.length} stale branches` }; });
      if (kind === 'triage') {
        await timed('analyze', async () => {
          const board = fs.readFileSync(path.join(root, 'BOARD.md'), 'utf8');
          const a = await run(`${TRIAGE_RULES}\n\nFacts: main ${f.sha}, protocol ${f.protocol}, BOARD.md ${f.lines} lines, ${parseBoard(board).plans.length} plans.\n\nBOARD.md follows.\n\n${board.slice(0, 150000)}`, { cwd: root, model, tools: 'Read,Grep,Glob', maxTurns: 6, timeoutMs: 600e3 });
          const j = parseJson(a.text); st.findings = (Array.isArray(j.findings) ? j.findings : []).slice(0, 25).map(x => ({ type: String(x.type || 'other'), where: clip(x.where, 160), what: clip(x.what, 300), action: clip(x.action, 300) })); st.summary = String(j.summary || '');
          return { text: `${st.findings.length} findings` };
        });
      } else {
        const t1 = await timed('board', async () => { const a = await run(BOARD_RULES(f), { cwd: root, model, tools: 'Read,Grep,Glob,Edit,Write', maxTurns: 60, timeoutMs: 20 * 60e3 }); await guard('the board step'); const c = await commit(`Board: refresh, move finished rows, archive overflow (Project Desk run ${f.date})`); st.boardNote = String(a.text || '').trim(); return c ? { text: `committed ${c}` } : { skipped: true, text: 'nothing to change' }; });
        await timed('docs', async () => { const a = await run(DOCS_RULES(f), { cwd: root, model, tools: 'Read,Grep,Glob,Edit,Write', maxTurns: 60, timeoutMs: 25 * 60e3 }); await guard('the docs step'); const c = await commit(`Docs: gdd-keeper trim and lint (Project Desk run ${f.date})`); st.docsNote = String(a.text || '').trim(); return c ? { text: `committed ${c}` } : { skipped: true, text: 'nothing to change' }; });
        await timed('verify', async () => {
          if ((await git(['rev-list', '--count', 'origin/main..HEAD'])) === '0') return { skipped: true, text: 'no changes, no test run' };
          const r = await runTests(); if (!r.ok) { await git(['reset', '-q', '--hard', 'origin/main']); throw new Error('npm test failed, so nothing was pushed and the run was dropped: ' + clip(r.tail, 160)); } return { text: 'npm test passed' };
        });
        await timed('push', async () => {
          if ((await git(['rev-list', '--count', 'origin/main..HEAD'])) === '0') return { skipped: true, text: 'nothing to push' };
          for (let a = 1; ; a++) { try { await git(['push', '-q', 'origin', 'HEAD:main']); break; } catch (e) { if (a >= 5) throw e; await git(['fetch', '-q', 'origin', 'main']); await git(['rebase', '-q', 'origin/main']); } }
          return { text: `pushed ${await git(['rev-parse', '--short', 'HEAD'])}` };
        });
        const after = fs.readFileSync(path.join(root, 'BOARD.md'), 'utf8').split('\n').length;
        st.summary = [`**Board:** ${f.lines} lines to ${after}.`, st.boardNote ? clip(st.boardNote, 900) : '', `**Docs:** ${st.docsNote ? clip(st.docsNote, 900) : 'nothing to change'}`].filter(Boolean).join('\n\n');
      }
      st.branches = { stale: f.stale, delete: f.delete };
      st.state = 'done'; st.finishedAt = now().toISOString();
    } catch (e) { st.state = 'failed'; st.error = clip(e.message, 400); st.finishedAt = now().toISOString(); log('desk: board run failed:', e.message); }
    finally { busy = false; save(st); }
  }
  return {
    state: read, busy: () => busy,
    start(kind) {
      if (!['triage', 'cleanup'].includes(kind)) throw Object.assign(new Error('kind is triage or cleanup'), { status: 400 });
      if (busy) return { ...read(), already: true };
      busy = true;
      const names = kind === 'triage' ? ['facts', 'analyze'] : ['facts', 'board', 'docs', 'verify', 'push'];
      const st = { kind, state: 'running', startedAt: now().toISOString(), steps: names.map(name => ({ name, state: 'pending' })), step: 'facts' };
      save(st); go(kind, st); return st;
    },
  };
}
