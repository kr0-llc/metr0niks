// The desk's Feedback view: every kind of feedback in the repo, indexed read-only.
//   reports  feedback/human/web/<id>/report.md + shot.png: what players (and kr0) send from the game's feedback button, web
//            and desktop. kr0-linux pushes them from Firebase and the local server every 15 minutes (tools/web/feedback-push.sh),
//            so a new report is on the desk within about 16 minutes. `routed` comes from feedback/human/web/routed.json.
//   triage   feedback/human/web/*-triage.md (the crew's grouping of the reports) and feedback/triage.json (the summary)
//   notes    kr0's own notes: feedback/human/*.md (the desk marks files are listed apart) and feedback/human/lab
//   crew     feedback/agent (playtest logs) and feedback/synthetic (reviewer and specialist reports), newest first
import fs from 'node:fs';
import path from 'node:path';

const field = (md, name) => (md.match(new RegExp(`^- ${name}: (.*)$`, 'm')) || [])[1] ?? '';
const textOf = md => ((md.split('## Text')[1] || '').match(/```\n([\s\S]*?)\n```/) || [])[1] ?? '';
const readJson = (f, d) => { try { return JSON.parse(fs.readFileSync(f, 'utf8')); } catch (e) { return d; } };
const firstHeading = (f, fallback) => { try { const m = fs.readFileSync(f, 'utf8').slice(0, 2000).match(/^#\s+(.+)$/m); return m ? m[1].trim() : fallback; } catch (e) { return fallback; } };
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
    reports.push({ id, received: field(md, 'Received') || '', build: field(md, 'Build'), surface: field(md, 'Surface'), level: field(md, 'Level'), box: field(md, 'Box'),
      text: textOf(md).trim(), shot: fs.existsSync(path.join(web, id, 'shot.png')) ? `feedback/human/web/${id}/shot.png` : null, report: `feedback/human/web/${id}/report.md`, routed: routed[id] || null });
  }
  reports.sort((a, b) => (b.received || b.id).localeCompare(a.received || a.id));
  const triage = listMd(root, 'feedback/human/web').filter(x => /triage\.md$/.test(x.name));
  const sumFile = path.join(root, 'feedback/triage.json');
  const summary = fs.existsSync(sumFile) ? readJson(sumFile, null) : null;
  const notes = [
    ...listMd(root, 'feedback/human', { skip: (n, rp) => rp.includes('/web/') }).filter(x => !x.path.includes('/web/') && !x.path.includes('/lab/')).map(x => ({ ...x, kind: /review-desk-marks|reference-sheets-marks/.test(x.name) ? 'marks' : 'note' })),
    ...listMd(root, 'feedback/human/lab').map(x => ({ ...x, kind: 'lab' })),
  ].sort((a, b) => (b.date + b.name).localeCompare(a.date + a.name));
  const crew = [...listMd(root, 'feedback/agent').map(x => ({ ...x, kind: 'playtest' })), ...listMd(root, 'feedback/synthetic', { deep: true }).map(x => ({ ...x, kind: 'review' }))]
    .sort((a, b) => (b.date + b.name).localeCompare(a.date + a.name)).slice(0, 300);
  const groups = [];
  if (fs.existsSync(web)) for (const f of fs.readdirSync(web).filter(x => /-groups\.json$/.test(x)).sort()) {
    const j = readJson(path.join(web, f), null); if (!j || !Array.isArray(j.groups)) continue;
    for (const g of j.groups) groups.push({ ...g, file: `feedback/human/web/${f}`, triage: j.triage || null, at: j.at || null, count: (g.reports || []).length });
  }
  const unrouted = reports.filter(r => !r.routed).length;
  return { built: new Date().toISOString(), counts: { reports: reports.length, unrouted, withShot: reports.filter(r => r.shot).length, triage: triage.length, notes: notes.length, crew: crew.length, groups: groups.length },
    groups,
    lastReport: reports[0]?.received || null, summary: summary ? { updated: summary.updated || null, text: summary.summary || '' } : null, reports, triage, notes, crew };
}

// Cached for a few seconds: the page asks once per visit.
export function createFeedback(root, { ttlMs = 15e3, now = () => Date.now() } = {}) {
  let cache = null, at = 0;
  return () => { if (!cache || now() - at > ttlMs) { cache = feedbackIndex(root); at = now(); } return cache; };
}
