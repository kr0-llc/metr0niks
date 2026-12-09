// The desk's Feedback view: every kind of feedback in the repo, indexed read-only.
//   reports  feedback/human/web/<id>/report.md + shot.jpg (shot.png before 2026-12-07) + logs.txt (the session log, kr0 2026-12-01): what players (and kr0) send from the game's feedback button, web
//            and desktop. kr0-linux pushes them from Firebase and the local server every 15 minutes (tools/web/feedback-push.sh),
//            so a new report is on the desk within about 16 minutes. `routed` comes from feedback/human/web/routed.json.
//   triage   feedback/human/web/*-triage.md (the crew's grouping of the reports) and feedback/triage.json (the summary)
//   notes    kr0's own notes: feedback/human/*.md (the desk marks files are listed apart) and feedback/human/lab
//   crew     feedback/agent (playtest logs) and feedback/synthetic (reviewer and specialist reports), newest first
import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
const shotOf = dir => ['shot.jpg', 'shot.png'].find(f => fs.existsSync(path.join(dir, f))) || null;   // JPEG since 2026-12-07, PNG before

const field = (md, name) => (md.match(new RegExp(`^- ${name}: (.*)$`, 'm')) || [])[1] ?? '';
const textOf = md => ((md.split('## Text')[1] || '').match(/```\n([\s\S]*?)\n```/) || [])[1] ?? '';
const readJson = (f, d) => { try { return JSON.parse(fs.readFileSync(f, 'utf8')); } catch (e) { return d; } };
const firstHeading = (f, fallback) => { try { const m = fs.readFileSync(f, 'utf8').slice(0, 2000).match(/^#\s+(.+)$/m); return m ? m[1].trim() : fallback; } catch (e) { return fallback; } };
// Owner routes (feedback/routes.json, written by the coordinator): { "routes": [ { "game", "scene"?, "thread", "title" } ] }.
// A route with a scene wins over the game's own route. Missing file = no owners yet (the page says so).
export function loadRoutes(root) {
  const j = readJson(path.join(root, 'feedback/routes.json'), null);
  const list = Array.isArray(j) ? j : Array.isArray(j?.routes) ? j.routes : [];
  return list.filter(r => r && typeof r.game === 'string').map(r => ({ game: r.game, scene: r.scene || '', thread: r.thread || '', title: r.title || '' }));
}
export function ownerOf(routes, game, scene) {
  return routes.find(r => r.game === game && r.scene && r.scene === scene) || routes.find(r => r.game === game && !r.scene) || null;
}
// The report's "## Logs" section (tools/web/feedback-pull.mjs): how many error lines, and those lines.
const logsOf = md => { const sec = md.split('\n## Logs\n')[1]; if (!sec) return { errors: null, excerpt: '' }; return { errors: +(sec.match(/^- Errors: (\d+)/m) || [])[1] || 0, excerpt: ((sec.match(/```\n([\s\S]*?)\n```/) || [])[1] || '').trim() }; };
// Which reports are fixed: a commit (not a feedback push, a triage record or a desk transcription) names the report's short id (last 8 characters), or
// feedback/human/web/fixed.json says so (`npm run feedback:fixed`). A lower bound: a fix that does not cite the id shows as open.
let fixedCache = { root: '', head: '', commits: [] };
const cleanGitEnv = () => Object.fromEntries(Object.entries(process.env).filter(([k]) => !['GIT_DIR', 'GIT_WORK_TREE', 'GIT_INDEX_FILE', 'GIT_PREFIX', 'GIT_COMMON_DIR'].includes(k)));   // run from a git hook, these would aim at another repo
// Every commit since the oldest report (was the newest 4000, which main outgrew in three weeks: old fixes fell off and reports reopened).
const sinceOf = reports => { const ids = reports.map(r => r.id).filter(id => /^\d{8}/.test(id)).sort(); const d = ids[0] || '20260101'; return `${d.slice(0, 4)}-${d.slice(4, 6)}-${d.slice(6, 8)}`; };
function fixedMap(root, reports, web) {
  const out = {};
  try {
    const head = execFileSync('git', ['-C', root, 'rev-parse', 'HEAD'], { encoding: 'utf8', timeout: 5000, stdio: ['ignore', 'pipe', 'ignore'], env: cleanGitEnv() }).trim();
    if (fixedCache.root !== root || fixedCache.head !== head) {
      const log = execFileSync('git', ['-C', root, 'log', `--since=${sinceOf(reports)}`, '--format=%h%x1f%cs%x1f%s%x1f%b%x1e'], { encoding: 'utf8', timeout: 15000, maxBuffer: 64e6, stdio: ['ignore', 'pipe', 'ignore'], env: cleanGitEnv() });
      fixedCache = { root, head, commits: log.split('\x1e').map(x => x.trim()).filter(Boolean).map(x => { const [h, d, s, b] = x.split('\x1f'); return { h, d, s: s || '', b: b || '' }; }).filter(c => !/^(Feedback|Review Desk)( triage\b.*)?:/.test(c.s)) };
    }
    for (const r of reports) { const short = r.id.slice(-8); const c = fixedCache.commits.find(c => c.s.includes(short) || c.b.includes(short)); if (c) out[r.id] = { commit: c.h, date: c.d, subject: c.s.slice(0, 110) }; }
  } catch (e) { /* not a git checkout (tests): nothing is detected */ }
  const manual = readJson(path.join(web, 'fixed.json'), {});
  // parked.json wins over a commit match: a commit that only mentions a report (a backlog row, a Proposed decision, "back to open")
  // is not a fix. fixed.json (kr0's "Already fixed") still wins over parked.json.
  for (const id of Object.keys(parkedMap(web, reports))) delete out[id];
  for (const r of reports) { const v = manual[r.id] || manual[r.id.slice(-8)]; if (v) out[r.id] = { commit: v.commit || '', date: String(v.at || '').slice(0, 10), subject: v.note || 'marked fixed', manual: true }; }
  return out;
}
// Reports that are not fixed and not on the open list: feedback/human/web/parked.json, keyed by short id (last 8 characters):
//   { "<short>": { "state": "backlog" | "verify", "backlog": "<item name in design/backlog.md>", "note": "...", "at": "..." } }
// backlog: kr0 called it Later, or the crew parked it on a design/backlog.md row; the slim desk lists it under Backlog.
// verify: a fix landed but kr0 wants to check it in a build; it stays on the open list with a Verify tag.
export function parkedMap(web, reports) {
  const j = readJson(path.join(web, 'parked.json'), {}), out = {};
  for (const r of reports) { const v = j[r.id.slice(-8)] || j[r.id]; if (v && typeof v === 'object') out[r.id] = { state: v.state === 'verify' ? 'verify' : 'backlog', backlog: v.backlog || '', note: v.note || '', at: v.at || '' }; }
  return out;
}
const dateOf = name => (name.match(/^(\d{4}-\d{2}-\d{2})/) || [])[1] || '';

function listMd(root, rel, { deep = false, skip = () => false } = {}) {
  const dir = path.join(root, rel); if (!fs.existsSync(dir)) return [];
  const out = [];
  const walk = (d, r, depth) => {
    for (const e of fs.readdirSync(d, { withFileTypes: true })) {
      if (e.name.startsWith('.')) continue;
      const p = path.join(d, e.name), rp = r + '/' + e.name;
      if (e.isDirectory()) { if (deep && depth < 2) walk(p, rp, depth + 1); continue; }
      if (!/\.(md|json)$/i.test(e.name) || skip(e.name, rp)) continue;
      const st = fs.statSync(p);
      out.push({ path: rp, name: e.name, date: dateOf(e.name) || st.mtime.toISOString().slice(0, 10), title: e.name.endsWith('.md') ? firstHeading(p, e.name) : e.name, bytes: st.size });
    }
  };
  walk(dir, rel, 0);
  return out.sort((a, b) => (b.date + b.name).localeCompare(a.date + a.name));
}

export function feedbackIndex(root) {
  const web = path.join(root, 'feedback/human/web');
  const routed = readJson(path.join(web, 'routed.json'), {});
  const reports = [];
  if (fs.existsSync(web)) for (const id of fs.readdirSync(web)) {
    const f = path.join(web, id, 'report.md');
    if (!fs.existsSync(f)) continue;
    const md = fs.readFileSync(f, 'utf8');
    const surface = field(md, 'Surface'), game = field(md, 'Game') || surface, scene = field(md, 'Scene'), kind = field(md, 'Kind'), marked = field(md, 'Marked'), platform = field(md, 'Platform') || (md.match(/^Platform: (.*)$/m) || [])[1] || '';
    reports.push({ id, received: field(md, 'Received') || '', build: field(md, 'Build'), surface, game, scene, kind, marked, platform, level: field(md, 'Level'), box: field(md, 'Box'),
      text: textOf(md).trim(), owner: null, logs: fs.existsSync(path.join(web, id, 'logs.txt')) ? `feedback/human/web/${id}/logs.txt` : null, logErrors: logsOf(md).errors, logExcerpt: logsOf(md).excerpt, shot: shotOf(path.join(web, id)) ? `feedback/human/web/${id}/${shotOf(path.join(web, id))}` : null, report: `feedback/human/web/${id}/report.md`, routed: routed[id] || null });
  }
  reports.sort((a, b) => (b.received || b.id).localeCompare(a.received || a.id));
  const fixed = fixedMap(root, reports, web);
  for (const r of reports) r.fixed = fixed[r.id] || null;
  const parked = parkedMap(web, reports);
  for (const r of reports) r.parked = parked[r.id] || null;
  const routes = loadRoutes(root);
  for (const r of reports) { const o = ownerOf(routes, r.game, r.scene); r.owner = o ? { thread: o.thread, title: o.title || o.game } : null; }
  const triage = listMd(root, 'feedback/human/web').filter(x => /triage\.md$/.test(x.name));
  const sumFile = path.join(root, 'feedback/triage.json');
  const summary = fs.existsSync(sumFile) ? readJson(sumFile, null) : null;
  const notes = [
    ...listMd(root, 'feedback/human', { skip: (n, rp) => rp.includes('/web/') }).filter(x => !x.path.includes('/web/') && !x.path.includes('/lab/')).map(x => ({ ...x, kind: /review-desk-marks|reference-sheets-marks/.test(x.name) ? 'marks' : 'note' })),
    ...listMd(root, 'feedback/human/lab').map(x => ({ ...x, kind: 'lab' })),
  ].sort((a, b) => (b.date + b.name).localeCompare(a.date + a.name));
  const crew = [...listMd(root, 'feedback/agent').map(x => ({ ...x, kind: 'playtest' })), ...listMd(root, 'feedback/synthetic', { deep: true }).map(x => ({ ...x, kind: 'review' }))]
    .sort((a, b) => (b.date + b.name).localeCompare(a.date + a.name)).slice(0, 300);
  const groups = [], routes0 = loadRoutes(root);
  if (fs.existsSync(web)) for (const f of fs.readdirSync(web).filter(x => /-groups\.json$/.test(x)).sort()) {
    const j = readJson(path.join(web, f), null); if (!j || !Array.isArray(j.groups)) continue;
    for (const g of j.groups) groups.push({ ...g, fixedCount: (g.reports || []).filter(id => fixed[id]).length, owner: (() => { const o = ownerOf(routes0, g.game || '', g.scene || ''); return o ? { thread: o.thread, title: o.title || o.game } : null; })(), file: `feedback/human/web/${f}`, triage: j.triage || null, at: j.at || null, count: (g.reports || []).length });
  }
  // Sends of priorities (tools/desk/priorities.mjs): status new until a thread routes it and sets received.
  const sends = fs.existsSync(web) ? fs.readdirSync(web).filter(x => /-priorities-\d+\.json$/.test(x)).sort().reverse().map(f => { const j = readJson(path.join(web, f), {}); return { file: `feedback/human/web/${f.replace(/\.json$/, '.md')}`, at: j.at || null, count: (j.items || []).length, status: j.status || 'new' }; }) : [];
  // Which games have reached the desk: expected ones (every game with a route, plus the four Unity games) and their latest report.
  const expected = [...new Set(['hardlight', 'hardlight-lab', 'sailout', 'foundrylab', ...routes0.filter(r => r.game && !['web', 'desktop', 'lab'].includes(r.game)).map(r => r.game)])];
  const gameStats = {}; for (const r of reports) { const g = gameStats[r.game || 'unknown'] ||= { count: 0, last: '' }; g.count++; if ((r.received || '') > g.last) g.last = r.received || ''; }
  const sources = [...new Set([...expected, ...Object.keys(gameStats)])].map(game => ({ game, count: (gameStats[game] || {}).count || 0, last: (gameStats[game] || {}).last || null, expected: expected.includes(game) }));
  const unrouted = reports.filter(r => !r.routed).length;
  return { built: new Date().toISOString(), counts: { reports: reports.length, fixed: reports.filter(r => r.fixed).length, parked: reports.filter(r => r.parked && r.parked.state === "backlog").length, unrouted, withShot: reports.filter(r => r.shot).length, withLogs: reports.filter(r => r.logs).length, triage: triage.length, notes: notes.length, crew: crew.length, groups: groups.length },
    groups, sends, sources,
    lastReport: reports[0]?.received || null, routes: routes.length, games: [...new Set(reports.map(r => r.game).filter(Boolean))].sort(), summary: summary ? { updated: summary.updated || null, text: summary.summary || '' } : null, reports, triage, notes, crew };
}

// Cached for a few seconds: the page asks once per visit.
export function createFeedback(root, { ttlMs = 15e3, now = () => Date.now() } = {}) {
  let cache = null, at = 0;
  return () => { if (!cache || now() - at > ttlMs) { cache = feedbackIndex(root); at = now(); } return cache; };
}
