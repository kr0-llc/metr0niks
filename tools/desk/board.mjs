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
  // The goal: the first paragraph under ## Goal (the Release screen's headline).
  const gi = lines.findIndex(l => /^## Goal\b/.test(l)); let goal = '';
  if (gi >= 0) { const para = []; for (let i = gi + 1; i < lines.length && !/^## /.test(lines[i]); i++) { if (lines[i].trim()) para.push(lines[i].trim()); else if (para.length) break; } goal = clip(para.join(' '), 700); }
  return { refreshed, goal, lines: lines.length, kb: Math.round(Buffer.byteLength(md) / 1024), sections: secs.map(s => ({ title: s.title, lines: s.lines, rows: s.rows.length })),
    next: (secs.find(s => /^Next for the crew/.test(s.title)) || { rows: [] }).rows, inFlight: (secs.find(s => /^In flight/.test(s.title)) || { rows: [] }).rows,
    openForKr0: (secs.find(s => /^Open for kr0/.test(s.title)) || { rows: [] }).rows, issues: (secs.find(s => /^Known issues/.test(s.title)) || { rows: [] }).rows.length,
    decisions: (secs.find(s => /^Last 5 decisions/.test(s.title)) || { rows: [] }).rows,
    plans: plans.map(p => ({ title: clip(p.title, 160), lines: p.lines, built: /\b(built|on main|landed|done)\b/i.test(p.title) })) };
}
export const boardIndex = root => { const f = path.join(root, 'BOARD.md'); return fs.existsSync(f) ? parseBoard(fs.readFileSync(f, 'utf8')) : null; };


// The ### sections of the Plans section: title and the line range [start, end).
export function planSections(lines) {
  const ps = []; let inPlans = false, cur = null;
  lines.forEach((l, i) => {
    const h2 = l.match(/^## (.+)$/), h3 = l.match(/^### (.+)$/);
    if (h2) { if (cur) { cur.end = i; ps.push(cur); cur = null; } inPlans = /^Plans\b/.test(h2[1]); return; }
    if (inPlans && h3) { if (cur) { cur.end = i; ps.push(cur); } cur = { title: h3[1].trim(), start: i, end: lines.length }; }
  });
  if (cur) ps.push(cur);
  return ps;
}
// Moves the named plans, word for word, to archive/board-<date>.md; leaves a one-line heading with the link in their place;
// rewrites the Refreshed line (date, main, protocol); adds the INDEX.md row. Pure file work, no Claude.
export function archivePlans(root, titles, f) {
  const bf = path.join(root, 'BOARD.md'), lines = fs.readFileSync(bf, 'utf8').split('\n'), before = lines.length;
  const take = planSections(lines).filter(p => titles.includes(p.title));
  const arc = `archive/board-${f.date}.md`; const moved = [];
  let out = lines.slice();
  for (const p of [...take].sort((a, b) => b.start - a.start)) {
    moved.unshift(lines.slice(p.start, p.end).join('\n').replace(/\n+$/, ''));
    const short = p.title.replace(/\s*[:(].*$/, '').trim().slice(0, 90) || p.title.slice(0, 90);
    out.splice(p.start, p.end - p.start, `### ${short} (archived: [${arc}](${arc}))`, '');
  }
  const ri = out.findIndex(l => /^Refreshed /.test(l));
  if (ri >= 0) out[ri] = /^Refreshed \d{4}-\d{2}-\d{2} \(main [0-9a-f]+(, protocol \d+)?\)/.test(out[ri])
    ? out[ri].replace(/^Refreshed \d{4}-\d{2}-\d{2} \(main [0-9a-f]+(, protocol \d+)?\)/, `Refreshed ${f.date} (main ${f.sha}${f.protocol ? ', protocol ' + f.protocol : ''})`) : out[ri].replace(/^Refreshed \d{4}-\d{2}-\d{2}/, `Refreshed ${f.date}`);
  fs.writeFileSync(bf, out.join('\n'));
  if (moved.length) {
    const af = path.join(root, arc), head = `# Metr0niks board, plans archived ${f.date}\n\nFinished plans moved off BOARD.md by the Project Desk clean-up (main ${f.sha}), word for word. Links inside are relative to the repo root.\n\n`;
    fs.mkdirSync(path.dirname(af), { recursive: true });
    fs.writeFileSync(af, (fs.existsSync(af) ? fs.readFileSync(af, 'utf8') + '\n' : head) + moved.join('\n\n') + '\n');
    const xf = path.join(root, 'INDEX.md');
    if (fs.existsSync(xf) && !fs.readFileSync(xf, 'utf8').includes(`(${arc})`)) {
      const xl = fs.readFileSync(xf, 'utf8').split('\n'); let at = -1; xl.forEach((l, i) => { if (/^\| \[archive\/board-/.test(l)) at = i; });
      const row = `| [${arc}](${arc}) | Metr0niks board, ${moved.length} finished plan(s) archived ${f.date} by the Project Desk clean-up (main ${f.sha}) |`;
      if (at >= 0) xl.splice(at + 1, 0, row); else xl.push(row);
      fs.writeFileSync(xf, xl.join('\n'));
    }
  }
  return { moved: moved.length, before, after: out.length, file: moved.length ? arc : '' };
}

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
      throw Object.assign(new Error(`${step} touched files outside the board and docs (${bad.slice(0, 3).map(b => b.file).join(', ')}); everything it changed was reverted`), { fatal: true });
    }
    return ch;
  }
  async function restore() {   // drop uncommitted work of a step that failed (the desk clone never holds edits of its own)
    for (const c of await changed()) { if (c.st === '??' || c.st === 'A') { try { fs.rmSync(path.join(root, c.file), { recursive: true, force: true }); } catch (e) {} } else await git(['checkout', '-q', '--', c.file]).catch(() => {}); }
  }
  async function commit(msg) { if (!(await changed()).length) return null; await git(['add', '-A']); await git(['commit', '-q', '-m', msg]); return git(['rev-parse', '--short', 'HEAD']); }

  const TRIAGE_RULES = `You triage kr0's BOARD.md for the Metr0niks project. Read BOARD.md (and CLAUDE.md) in this repository, read-only. Facts the desk computed are below. Find, with the row or plan named: "finished" (built or landed work still sitting in Next, In flight or Plans, to move to Done or archive), "stale" (a row naming a branch, protocol number or parked work that is gone or changed), "waiting-on-kr0" (a call only kr0 can make, from Open for kr0 or a plan), "duplicate" (the same thing twice), "overlong" (a Plans section that is finished and should go to archive/). Do not change anything. Answer as ONE JSON object only: {"summary": "3 to 5 sentences for kr0, plain, what the board needs", "findings": [{"type": "finished|stale|waiting-on-kr0|duplicate|overlong", "where": "section or plan title", "what": "one sentence", "action": "what the clean-up would do"}]}. At most 25 findings, most useful first. Write kr0 and Metr0niks with a zero.`;
  const PLANS_RULES = `You decide which Plans in kr0's BOARD.md are finished and can move to the archive. Below, each plan under "## Plans" has its heading, its line count and its first lines. A plan is finished when its own text says it is built, landed or on main and nothing is still open in it for kr0 or for a thread; never pick a plan that still holds an open question, a claim on files or a branch in flight, parked work waiting on a Unity compile, or a decision waiting for kr0. Answer as ONE JSON object only: {"archive": ["exact heading text of each finished plan"], "why": "one sentence"}. Copy each heading exactly as given. If none is finished, answer {"archive": []}.`;
  const ROWS_RULES = (f) => `Weekly Metr0niks housekeeping, the board rows (the Project Desk runs it for kr0). You are in the repository root; edit BOARD.md directly; do not run git (the desk commits). Read CLAUDE.md and BOARD.md first. The desk already refreshed the Refreshed line and moved the finished plans to the archive: do not touch the Plans section or the Refreshed line. Do only this: move finished rows (in Next for the crew and In flight, built and landed with nothing open for kr0) to the board's Done list, word for word, and fix rows that name stale branches, protocol numbers (main is protocol ${f.protocol || 'see unity/Assets/Hardlight/Net/HlBuild.cs'}) or parked work that is gone. Edit ONLY BOARD.md. Never change a rule or accept a decision. Finish with 3 to 6 lines for kr0: what you moved or fixed.`;
  const DOCS_RULES = (f) => `Weekly Metr0niks housekeeping, the docs (the Project Desk runs it for kr0). Read .claude/agents/gdd-keeper.md and follow it exactly: run gdd-keeper in trim mode then lint mode, then docs mode on the rules docs. Keep the 10 newest rows per decision log (moving older rows to archive/), fold Accepted rows into the GDD/TDD, drop stale In progress and Planned tags, and write feedback/synthetic/gdd-keeper/${f.date}-trim-lint.md. Never change a rule kr0 has not accepted and never mark a decision Accepted. You may edit only: design/gdd.md, design/backlog.md, design/tdd.md, decisions/*.md, archive/*.md, INDEX.md, tuning-runs/README.md, feedback/synthetic/gdd-keeper/*. Do not run git. Finish with 3 to 6 lines for kr0: what you folded, trimmed and linted, and any open call for kr0.`;

  function parseJson(text) { const a = text.indexOf('{'), b = text.lastIndexOf('}'); if (a < 0 || b <= a) throw new Error('the answer had no JSON object' + (text.trim() ? ': ' + clip(text, 140) : ' (it was empty)')); return JSON.parse(text.slice(a, b + 1)); }
  // A judgment step that must answer in JSON: one retry with a stricter ask when the first answer was prose or empty (first live clean-up, 2026-12-01 21:38, failed on that).
  async function runJson(prompt, opts) {
    let a = await run(prompt, opts);
    try { return parseJson(a.text); } catch (e) {
      log('desk: board answer was not JSON, asking again:', e.message);
      a = await run(prompt + '\n\nYour last answer was not a JSON object. Reply with the JSON object only: no text before or after it, no code fence.', opts);
      return parseJson(a.text);
    }
  }

  async function go(kind, st) {
    const mark = (name, patch) => { const s = st.steps.find(x => x.name === name); Object.assign(s, patch); st.step = name; save(st); };
    const timed = async (name, fn) => { const t0 = Date.now(); mark(name, { state: 'running', startedAt: now().toISOString() }); try { const d = await fn(); mark(name, { state: d && d.skipped ? 'skipped' : 'done', detail: (d && d.text) || '', ms: Date.now() - t0 }); return d; } catch (e) { mark(name, { state: 'failed', detail: clip(e.message, 220), ms: Date.now() - t0 }); throw e; } };
    let f = null;
    try {
      await timed('facts', async () => { f = await facts(); st.facts = { sha: f.sha, protocol: f.protocol, lines: f.lines, stale: f.stale.length }; return { text: `main ${f.sha}, ${f.lines} lines, ${f.stale.length} stale branches` }; });
      if (kind === 'triage') {
        await timed('analyze', async () => {
          const board = fs.readFileSync(path.join(root, 'BOARD.md'), 'utf8');
          const j = await runJson(`${TRIAGE_RULES}\n\nFacts: main ${f.sha}, protocol ${f.protocol}, BOARD.md ${f.lines} lines, ${parseBoard(board).plans.length} plans.\n\nBOARD.md follows.\n\n${board.slice(0, 150000)}`, { cwd: root, model, tools: 'Read,Grep,Glob', maxTurns: 6, timeoutMs: 600e3 });
          st.findings = (Array.isArray(j.findings) ? j.findings : []).slice(0, 25).map(x => ({ type: String(x.type || 'other'), where: clip(x.where, 160), what: clip(x.what, 300), action: clip(x.action, 300) })); st.summary = String(j.summary || '');
          return { text: `${st.findings.length} findings` };
        });
      } else {
        // Plans: Claude picks the finished ones (judgment); the move itself is code, word for word.
        await timed('plans', async () => {
          const board = fs.readFileSync(path.join(root, 'BOARD.md'), 'utf8'), bi = parseBoard(board);
          const lines = board.split('\n'); const ps = planSections(lines);
          const desc = ps.map(p => `### ${p.title} [${p.end - p.start} lines]\n` + lines.slice(p.start + 1, p.end).filter(l => l.trim()).slice(0, 4).map(l => '  ' + clip(l, 220)).join('\n')).join('\n\n');
          const j = await runJson(`${PLANS_RULES}\n\n# Plans (${ps.length})\n\n${desc}`, { cwd: root, model, tools: '', maxTurns: 3, timeoutMs: 6 * 60e3 });
          const known = new Set(ps.map(p => p.title));
          st.archiveTitles = (Array.isArray(j.archive) ? j.archive : []).map(String).filter(t => known.has(t));
          return { text: `${st.archiveTitles.length} of ${ps.length} plans finished` };
        });
        await timed('archive', async () => {
          const r = archivePlans(root, st.archiveTitles || [], f); const c = await commit(`Board: archive ${r.moved} finished plan(s), refresh (Project Desk run ${f.date})`);
          st.archived = r; return c ? { text: `${r.moved} plans archived, lines ${r.before} to ${r.after}, committed ${c}` } : { skipped: true, text: 'nothing to change' };
        });
        // The next two are judgment edits by Claude. A timeout or error costs only that step: its half-done edits are dropped and the run goes on.
        const soft = async (name, rules, msg, timeoutMs, note) => timed(name, async () => {
          const iv = setInterval(async () => { try { const ch = await changed(); st.live = ch.length ? `${name}: Claude has changed ${ch.map(c => c.file).slice(0, 4).join(', ')}${ch.length > 4 ? ' and ' + (ch.length - 4) + ' more' : ''}` : `${name}: Claude is reading`; save(st); } catch (e) {} }, 15000); iv.unref?.();
          try { const a = await run(rules(f), { cwd: root, model, tools: 'Read,Grep,Glob,Edit,Write', maxTurns: 60, timeoutMs }); await guard(name === 'rows' ? 'the rows step' : 'the docs step'); const c = await commit(msg); st[note] = String(a.text || '').trim(); return c ? { text: `committed ${c}` } : { skipped: true, text: 'nothing to change' }; }
          catch (e) { if (e.fatal) throw e; await restore(); st[note] = ''; st.softFailed = [...(st.softFailed || []), `${name}: ${clip(e.message, 160)}`]; return { skipped: true, text: `skipped, ${clip(e.message, 120)}` }; }
          finally { clearInterval(iv); st.live = ''; }
        });
        await soft('rows', ROWS_RULES, `Board: move finished rows to Done, fix stale rows (Project Desk run ${f.date})`, 12 * 60e3, 'rowsNote');
        await soft('docs', DOCS_RULES, `Docs: gdd-keeper trim and lint (Project Desk run ${f.date})`, 25 * 60e3, 'docsNote');
        await timed('verify', async () => {
          if ((await git(['rev-list', '--count', 'origin/main..HEAD'])) === '0') return { skipped: true, text: 'no changes, no test run' };
          const r = await runTests(); if (!r.ok) { throw new Error('npm test failed, so nothing was pushed and the run was dropped: ' + clip(r.tail, 160)); } return { text: 'npm test passed' };
        });
        await timed('push', async () => {
          if ((await git(['rev-list', '--count', 'origin/main..HEAD'])) === '0') return { skipped: true, text: 'nothing to push' };
          for (let a = 1; ; a++) { try { await git(['push', '-q', 'origin', 'HEAD:main']); break; } catch (e) { if (a >= 5) throw e; await git(['fetch', '-q', 'origin', 'main']); await git(['rebase', '-q', 'origin/main']); } }
          return { text: `pushed ${await git(['rev-parse', '--short', 'HEAD'])}` };
        });
        const after = fs.readFileSync(path.join(root, 'BOARD.md'), 'utf8').split('\n').length;
        st.summary = [`**Board:** ${f.lines} lines to ${after}.${st.archived && st.archived.moved ? ` ${st.archived.moved} finished plans moved word for word to \`archive/board-${f.date}.md\`.` : ' No plan was finished enough to archive.'}`, st.rowsNote ? clip(st.rowsNote, 900) : '', `**Docs:** ${st.docsNote ? clip(st.docsNote, 900) : 'nothing to change'}`, (st.softFailed || []).length ? `**Skipped:** ${st.softFailed.join('; ')}` : ''].filter(Boolean).join('\n\n');
      }
      st.branches = { stale: f.stale, delete: f.delete };
      st.state = 'done'; st.finishedAt = now().toISOString();
    } catch (e) {
      // Clean the clone first, then say failed: the store may hand out this very object, so a reader must not see "failed" while the reset still runs.
      log('desk: board run failed:', e.message);
      try { await restore(); if (kind === 'cleanup') await git(['reset', '-q', '--hard', 'origin/main']); } catch (x) { log('desk: board restore failed:', x.message); }
      st.state = 'failed'; st.error = clip(e.message, 400); st.finishedAt = now().toISOString();
    }
    finally { busy = false; save(st); }
  }
  return {
    state: read, busy: () => busy,
    start(kind) {
      if (!['triage', 'cleanup'].includes(kind)) throw Object.assign(new Error('kind is triage or cleanup'), { status: 400 });
      if (busy) return { ...read(), already: true };
      busy = true;
      const names = kind === 'triage' ? ['facts', 'analyze'] : ['facts', 'plans', 'archive', 'rows', 'docs', 'verify', 'push'];
      const st = { kind, state: 'running', startedAt: now().toISOString(), steps: names.map(name => ({ name, state: 'pending' })), step: 'facts' };
      save(st); go(kind, st); return st;
    },
  };
}
