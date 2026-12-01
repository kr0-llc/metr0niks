// The design backlog (design/backlog.md) as data for the desk's Backlog view: the ranked table, the goals each item serves,
// a status read from the "why" text (on hold, deprioritized, paused, deferred), and the sections with their rows.
import fs from 'node:fs';
import path from 'node:path';

const cells = line => line.trim().replace(/^\|/, '').replace(/\|$/, '').split('|').map(c => c.trim());
const isSep = line => /^\|?\s*:?-{2,}/.test(line.trim());
const slugOf = (s, n = 48) => String(s).toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '').slice(0, n);
const STATUS = [[/on hold/i, 'on hold'], [/deprioritized/i, 'deprioritized'], [/paused|pause\b/i, 'paused'], [/deferred/i, 'deferred'], [/not yet|for later|after release/i, 'later']];
const statusOf = t => (STATUS.find(([re]) => re.test(t)) || [])[1] || '';

export function parseBacklog(md) {
  const lines = String(md).split('\n');
  const updated = (md.match(/^Updated (.+?)(?: ·|$)/m) || [])[1] || '';
  const goal = (md.match(/^kr0's goal: (.+)$/m) || [])[1] || '';
  const sections = []; let cur = null, inRanked = false, ranked = [];
  for (let i = 0; i < lines.length; i++) {
    const l = lines[i];
    const h = l.match(/^(#{2,3}) (.+)$/);
    if (h) {
      if (h[1] === '##') { inRanked = /^Ranked against the goal/.test(h[2]); cur = inRanked ? null : { title: h[2].trim(), rows: 0, items: [], note: '' }; if (cur) sections.push(cur); }
      else if (cur) cur.note = cur.note || h[2].trim();
      continue;
    }
    if (!l.startsWith('|') || isSep(l)) continue;
    const c = cells(l);
    if (/^(rank|item)$/i.test(c[0])) continue;
    if (inRanked) {
      const m = (c[1] || '').match(/^(.*?)(?:\s*\(([^()]*)\))?$/);
      ranked.push({ rank: +c[0] || ranked.length + 1, item: (m ? m[1] : c[1]).trim(), section: m && m[2] ? m[2].trim() : '', serves: (c[2] || '').split(',').map(x => x.trim().replace(/^Breaker looks nice$/i, 'Breaker looks')).filter(x => x && !/^none/i.test(x)), why: c[3] || '', status: statusOf(c[3] || '') });
    } else if (cur) { cur.rows++; cur.items.push({ item: (c[0] || '').replace(/\*\*/g, '').slice(0, 140), rule: (c[1] || '').replace(/\*\*/g, '').slice(0, 260) }); }
  }
  // Ids kr0's marks hang on (tools/review/build.mjs makes the same items): ranked rows by item, section rows by section and item.
  const seen = new Set(), uniq = id => { let u = id, n = 2; while (seen.has(u)) u = id + '-' + n++; seen.add(u); return u; };
  for (const r of ranked) r.id = uniq('bl-' + slugOf(r.item));
  for (const x of sections) for (const i of x.items) i.id = uniq('bl-' + slugOf(x.title.replace(/\(.*$/, ''), 24) + '--' + slugOf(i.item, 40));
  const goals = [...new Set(ranked.flatMap(r => r.serves))];
  return { updated, goal, goals, ranked, sections: sections.map(x => ({ ...x, status: statusOf(x.title) })) };
}

export function backlogIndex(root) {
  const f = path.join(root, 'design/backlog.md');
  return fs.existsSync(f) ? parseBacklog(fs.readFileSync(f, 'utf8')) : { updated: '', goal: '', goals: [], ranked: [], sections: [] };
}
