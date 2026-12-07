// Editor slot reservations (README.md, "Cap and sentinel"; 2026-11-23). Checking the cap and then starting an Editor is a race: utest
// shards and agents that check in the same second all see a free slot and all start, and the sentinel then kills the extras. A start
// now takes a reservation under a machine-wide lock. Until its Editor shows up in `ps`, a reservation counts as an open Editor (and as
// 8 GB of memory), so the next check sees it. A reservation ends when an Editor for its project is running, when its holder process
// exits (utest), or after RESERVE_MIN minutes.
import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path';
import { slot } from './cap-lib.mjs';
import { editors, mem, limits, sleep, disk } from './probe.mjs';
import { mainCheckout } from './probe.mjs';
import { resolve as resolvePath } from 'node:path';
const isKr0 = (p) => !!p && resolvePath(p) === resolvePath(process.env.HL_KR0_PROJECT || mainCheckout());

export const RESERVE_MIN = 3;       // an Editor that has not appeared in ps 3 minutes after its reservation never started
export const EDITOR_GB = 8;         // memory one starting Editor will take
const DIR = process.env.HL_SLOTS_DIR || path.join(os.homedir(), '.local/share/metr0niks-editors/slots');
const LOCK = path.join(DIR, '.lock');
const alive = pid => { try { process.kill(pid, 0); return true; } catch (e) { return e.code === 'EPERM'; } };

// Pure: which reservations still count. rs: [{ project, holder, at (ms) }], open: Set of projects with an Editor, now (ms).
export function pending(rs, open, now, isAlive = alive, reserveMin = RESERVE_MIN) {
  return rs.filter(r => !open.has(r.project) && now - r.at < reserveMin * 60000 && (!r.holder || isAlive(r.holder)));
}

async function withLock(fn) {
  fs.mkdirSync(DIR, { recursive: true });
  for (let i = 0; ; i++) {
    try { fs.mkdirSync(LOCK); break; } catch (e) {
      if (e.code !== 'EEXIST') throw e;
      try { if (Date.now() - fs.statSync(LOCK).mtimeMs > 30000) { fs.rmdirSync(LOCK); continue; } } catch {}   // a holder that died mid-lock
      await sleep(100 + Math.random() * 200);
    }
  }
  try { return fn(); } finally { try { fs.rmdirSync(LOCK); } catch {} }
}

function readAll() {
  const out = [];
  for (const f of fs.readdirSync(DIR)) { if (!f.endsWith('.json')) continue; try { out.push({ file: path.join(DIR, f), ...JSON.parse(fs.readFileSync(path.join(DIR, f), 'utf8')) }); } catch {} }
  return out;
}

// Try once. project: the Unity project folder the new Editor will open. holder: a pid whose exit ends the reservation (0: time only).
// Returns { ok, reason }; on ok the reservation is written.
export function tryReserve(project, { utest = false, holder = 0, isPool } = {}) {
  return withLock(() => {
    const eds = editors(); const open = new Set(eds.map(e => e.project)); const now = Date.now();
    const all = readAll(); const live = pending(all, open, now);
    for (const r of all) if (!live.includes(r)) { try { fs.unlinkSync(r.file); } catch {} }
    const L = limits();
    const ghosts = live.map(r => ({ pid: 0, project: r.project, batch: !!r.utest, tests: !!r.utest, ageSec: 0 }));
    const free = mem().availGB - live.length * EDITOR_GB;
    const r = slot([...eds, ...ghosts], free, { ...L, utest, isKr0, isPool: isPool || (() => false), diskGB: disk() });
    if (!r.ok) return { ok: false, reason: r.reason + (live.length ? ` (${live.length} starting)` : '') };
    const name = `${now}-${process.pid}-${Math.random().toString(36).slice(2, 8)}.json`;
    fs.writeFileSync(path.join(DIR, name), JSON.stringify({ project: path.resolve(project || '.'), holder, utest, at: now }));
    return r;
  });
}

// Wait until a reservation is granted (or timeoutMin passes). onWait(reason) is called when the reason changes.
export async function reserve(project, opts = {}, timeoutMin = 60, onWait = () => {}) {
  const until = Date.now() + timeoutMin * 60000; let said = '';
  for (;;) {
    const r = await tryReserve(project, opts); if (r.ok) return r;
    if (Date.now() > until) return r;
    if (r.reason !== said) { onWait(r.reason); said = r.reason; }
    await sleep(10000 + Math.random() * 5000);
  }
}
