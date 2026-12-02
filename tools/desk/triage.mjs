// Triage on the Project Desk: POST /api/triage/run takes the reports nobody has routed yet, asks Claude (`claude -p`, no
// tools: the reports are the whole input) for a triage in the shape of the earlier ones plus a JSON list of request groups,
// then writes feedback/human/web/<date>-triage-desk.md and <date>-groups.json, marks each report routed in routed.json,
// commits and pushes to main (the same retry as Submit). The coordinator still routes the groups to their threads.
import fs from 'node:fs';
import path from 'node:path';
import { feedbackIndex } from './feedback.mjs';
import { runClaude } from './ask.mjs';
import { gitIn } from './submit.mjs';

export const TRIAGE_RULES = `You triage player feedback for the Metr0niks project (a co-op mech game). Input: new reports from the game's feedback button. Each has an id, game (hardlight, hardlight-lab, sailout or foundrylab; older reports only have a surface, which stands in for the game), scene, kind (bug, look, level, mech, idea or n/a; the player's own tag, a hint and not the truth), platform, build, level, and the player's own words. Kr0 owns every decision; you never decide a rule, you flag it.
Write the triage as ONE JSON object and nothing else, with keys:
"summary": one sentence on the new reports.
"md": the triage as Markdown with these sections in this order: "## Blocker" (or "None."), "## Bugs" (a table: Item | Id | Player's words | Notes), "## UX" (same table), "## Rule asks (kr0 decides; flagged, not decided)" (bullets), "## Duplicates" (bullets, which ids are one theme). Quote the player's words exactly. Use the short id (last 8 characters) as Id.
"groups": a list of request groups for prioritization. Each: {"id": kebab-case slug, "title": a short phrase in the player's terms, "kind": one of "feature", "bug", "ux", "blocker", "rule", "performance", "content", "other", "reports": [the full report ids], "summary": one sentence}. Group the reports that are one theme together; a report can belong to one group only. Group within one game: never mix games in a group unless one fix serves both, and then say so in the summary. Give every group a "game" (the game its reports share) and, when they all share one, a "scene"; the owner thread is found from them. Use scene and platform to tell a real bug from a one-off (the same bug on several platforms is stronger). A report may carry the error lines of its session log: use them to name the likely cause in Notes (an exception's type and where it was thrown), and to join reports that hit the same exception; a report whose log shows no error is weaker evidence of a crash. Name the game in the md tables' Notes column.
Write kr0 and Metr0niks with a zero.`;

// Pulls the JSON object out of Claude's answer (it may wrap it in a code fence).
export function parseTriage(text) {
  const t = String(text || ''), a = t.indexOf('{'), b = t.lastIndexOf('}');
  if (a < 0 || b <= a) throw new Error('the triage answer had no JSON object');
  const j = JSON.parse(t.slice(a, b + 1));
  const groups = Array.isArray(j.groups) ? j.groups.filter(g => g && typeof g.id === 'string' && Array.isArray(g.reports)).map(g => ({
    id: String(g.id).toLowerCase().replace(/[^a-z0-9-]+/g, '-').replace(/^-|-$/g, '').slice(0, 60), title: String(g.title || g.id).slice(0, 120),
    kind: ['feature', 'bug', 'ux', 'blocker', 'rule', 'performance', 'content', 'other'].includes(g.kind) ? g.kind : 'other',
    game: String(g.game || '').slice(0, 40), scene: String(g.scene || '').slice(0, 80),
    reports: g.reports.map(String).filter(x => /^[0-9A-Za-z_-]{6,80}$/.test(x)), summary: String(g.summary || '').slice(0, 400) })) : [];
  let md = typeof j.md === 'string' ? j.md.trim() : '';
  if (!md) {   // Claude left the Markdown out: the groups carry the same information, so write the tables from them
    if (!groups.length) throw new Error('the triage answer had no "md" and no groups');
    const row = g => `| ${g.title} | ${g.kind} | ${g.game || ''}${g.scene ? ' · ' + g.scene : ''} | ${g.reports.map(r => r.slice(-8)).join(', ')} | ${g.summary} |`;
    md = ['## Groups (written from the request groups: the answer carried no Markdown)', '', "| Item | Kind | Game | Id | Notes |", '| --- | --- | --- | --- | --- |', ...groups.map(row)].join('\n');
  }
  return { summary: String(j.summary || ''), md, groups };
}

export function triagePrompt(reports) {
  const body = reports.map(r => `--- report ${r.id} | game ${r.game || r.surface || '?'} | scene ${r.scene || '?'} | kind ${r.kind || 'n/a'} | platform ${r.platform || '?'} | build ${r.build || '?'} | level ${r.level || '?'} | box ${r.box || 'none'}${r.logs ? ` | log ${r.logErrors || 0} error line(s)` : ''}\n${String(r.text || '').slice(0, 1200)}${r.logExcerpt ? '\nLog errors:\n' + r.logExcerpt.slice(0, 1500) : ''}`).join('\n\n');
  return `${TRIAGE_RULES}\n\n# New reports (${reports.length})\n\n${body}`;
}

export function createTriage({ root, run = (p, o) => runClaude(p, { ...o, tools: '' }), git = gitIn(root), now = () => new Date(), log = () => {}, pushRetries = 5 }) {
  let busy = false;
  const fn = async function triage() {
    if (busy) throw Object.assign(new Error('a triage is already running'), { status: 429 });
    const idx = feedbackIndex(root);
    const fresh = idx.reports.filter(r => !r.routed);
    if (!fresh.length) return { ok: true, count: 0, message: 'Nothing new to triage.' };
    busy = true;
    try {
      let out = null, lastErr = null;
      for (let attempt = 1; attempt <= 2 && !out; attempt++) {   // one retry: a malformed answer is usually a one-off
        const answer = await run(triagePrompt(fresh) + (attempt > 1 ? '\n\nYour last answer could not be read. Answer with the ONE JSON object only (keys summary, md, groups), no other text.' : ''), { cwd: root });
        try { out = parseTriage(answer.text); } catch (e) {
          lastErr = e; log(`desk: triage answer unreadable (try ${attempt}): ${e.message}`);
          try { fs.mkdirSync(path.join(root, '.cache/desk'), { recursive: true }); fs.writeFileSync(path.join(root, '.cache/desk/last-triage-answer.txt'), String(answer.text || '')); } catch (x) {}
        }
      }
      if (!out) throw lastErr;
      const day = now().toISOString().slice(0, 10), base = path.join(root, 'feedback/human/web'), name = `${day}-triage-desk`;
      const known = new Set(fresh.map(r => r.id));
      const groups = out.groups.map(g => ({ ...g, reports: g.reports.filter(id => known.has(id)) })).filter(g => g.reports.length);
      let file = `${name}.md`; for (let n = 2; fs.existsSync(path.join(base, file)); n++) file = `${name}-${n}.md`;
      const gfile = file.replace(/\.md$/, '-groups.json');
      fs.writeFileSync(path.join(base, file), `# Player feedback triage, ${day} (desk)\n\n${out.summary}\n\nRouting: the coordinator passes each group to its thread (feedback/human/web/${gfile}). Run by the Project Desk; kr0 can ask for a re-run.\n\n${out.md.trim()}\n`);
      fs.writeFileSync(path.join(base, gfile), JSON.stringify({ triage: file, at: now().toISOString(), summary: out.summary, groups }, null, 2) + '\n');
      const st = fs.existsSync(path.join(base, 'routed.json')) ? JSON.parse(fs.readFileSync(path.join(base, 'routed.json'), 'utf8')) : {};
      for (const r of fresh) st[r.id] = { triage: file, at: now().toISOString() };
      fs.writeFileSync(path.join(base, 'routed.json'), JSON.stringify(Object.fromEntries(Object.keys(st).sort().map(k => [k, st[k]])), null, 2) + '\n');
      const rel = [`feedback/human/web/${file}`, `feedback/human/web/${gfile}`, 'feedback/human/web/routed.json'];
      const br = await git(['rev-parse', '--abbrev-ref', 'HEAD']);
      if (br !== 'main') throw new Error(`the desk clone is on ${br}, not main`);
      await git(['fetch', '-q', 'origin', 'main']);
      await git(['merge', '--ff-only', '-q', 'origin/main']);
      await git(['add', '--', ...rel]);
      await git(['commit', '-q', '-m', `Feedback: triage ${fresh.length} web report(s) on the Project Desk`]);
      for (let attempt = 1; ; attempt++) {
        try { await git(['push', '-q', 'origin', 'HEAD:main']); break; }
        catch (e) { log(`desk: triage push try ${attempt} failed: ${e.message}`); if (attempt >= pushRetries) throw e; await git(['fetch', '-q', 'origin', 'main']); await git(['rebase', '-q', 'origin/main']); }
      }
      return { ok: true, count: fresh.length, groups: groups.length, file: `feedback/human/web/${file}`, commit: await git(['rev-parse', '--short', 'HEAD']) };
    } finally { busy = false; }
  };
  fn.busy = () => busy;
  return fn;
}

// Presort (POST /api/priorities/suggest): Claude Sonnet reads the request groups and suggests a tier and a rank for each.
// Suggestions are stored beside kr0's own tier (priorities.suggested), never in place of it.
export const PRESORT_RULES = `You presort player feedback request groups for kr0, who decides priority. Suggest for each group one tier: "now" (blocks play or a common, obvious problem), "next" (clearly worth doing soon), "later" (real but minor or niche), or "none" (out of scope or unclear). Then rank all groups 1..N, most important first. Weigh: how many players reported it (count), whether it blocks play, how clear the fix is. Give one short sentence "why" per group. Answer as ONE JSON object only: {"suggestions":[{"id": group id, "tier": "now|next|later|none", "rank": number, "why": "one sentence"}]}. Use every group id exactly once.`;

export function parseSuggestions(text, ids) {
  const t = String(text || ''), a = t.indexOf('{'), b = t.lastIndexOf('}');
  if (a < 0 || b <= a) throw new Error('the presort answer had no JSON object');
  const j = JSON.parse(t.slice(a, b + 1));
  if (!Array.isArray(j.suggestions)) throw new Error('the presort answer had no "suggestions"');
  const want = new Set(ids), out = [];
  for (const s of j.suggestions) {
    if (!s || !want.has(s.id)) continue;
    out.push({ id: s.id, tier: ['now', 'next', 'later', 'none'].includes(s.tier) ? s.tier : 'later', rank: Number.isFinite(+s.rank) ? +s.rank : 999, why: String(s.why || '').slice(0, 300) });
  }
  if (!out.length) throw new Error('the presort answer named no known group');
  return out;
}

export function createPresort({ root, store, run = (p, o) => runClaude(p, { ...o, tools: '' }), now = () => new Date(), log = () => {} }) {
  let busy = false;
  return async function presort() {
    if (busy) throw Object.assign(new Error('a presort is already running'), { status: 429 });
    const pri = store.list('priorities').docs;
    // Groups kr0 already sent need no suggestion: presorting only the open ones keeps the prompt small and the answer readable.
    const groups = feedbackIndex(root).groups.filter(g => !((pri[g.id] || {}).sent));
    if (!groups.length) return { ok: true, count: 0, message: 'No open request groups to presort.' };
    busy = true;
    try {
      const body = groups.map(g => `- id ${g.id} | kind ${g.kind} | ${g.count} reports | ${g.title} | ${g.summary || ''}`).join('\n');
      let sug = null, lastErr = null;
      for (let attempt = 1; attempt <= 2 && !sug; attempt++) {   // one retry: a malformed answer is usually a one-off
        const answer = await run(`${PRESORT_RULES}\n\n# Groups (${groups.length})\n\n${body}` + (attempt > 1 ? '\n\nYour last answer could not be read. Answer with the ONE JSON object only, no other text.' : ''), { cwd: root });
        try { sug = parseSuggestions(answer.text, groups.map(g => g.id)); } catch (e) {
          lastErr = e; log(`desk: presort answer unreadable (try ${attempt}): ${e.message}`);
          try { fs.mkdirSync(path.join(root, '.cache/desk'), { recursive: true }); fs.writeFileSync(path.join(root, '.cache/desk/last-presort-answer.txt'), String(answer.text || '')); } catch (x) {}
        }
      }
      if (!sug) throw lastErr;
      const at = now().toISOString();
      for (const s of sug) store.update('priorities', s.id, { suggested: { tier: s.tier, rank: s.rank, why: s.why, at, by: 'Claude Sonnet' } });
      return { ok: true, count: sug.length, at };
    } finally { busy = false; }
  };
}
