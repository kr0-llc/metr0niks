// Which files other work holds, so the agent never builds on top of another thread.
// Two sources, weighted differently by priority_score:
//  - in flight: files changed on another worktree's branch (commits not on main, or uncommitted). Certain.
//  - claimed: paths in the **Claims.** lines of BOARD.md. Some belong to finished slices, so they count less.
import { readFileSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { execFileSync } from 'node:child_process';

const git = (cwd, args) => {
  try { return execFileSync('git', args, { cwd, encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'], timeout: 20000 }); } catch { return ''; }
};

// `Hardlight/Sim/{Raid,HlTune}.cs` -> two paths. One level of braces, which is all BOARD.md uses.
export function expandBraces(s) {
  const m = s.match(/^(.*?)\{([^{}]*)\}(.*)$/);
  if (!m) return [s];
  return m[2].split(',').flatMap((x) => expandBraces(m[1] + x.trim() + m[3]));
}

// A claim is written relative to unity/Assets, sometimes shortened (`Runtime/...` means Hardlight/Runtime).
export function normalise(p) {
  p = p.replace(/^unity\/Assets\//, '').replace(/\*\*?$/, '').replace(/\/$/, '');
  if (/^(Runtime|Sim|Gen|Net|Ink|Dev|Tests|Lab)\//.test(p)) p = `Hardlight/${p}`;
  if (/^(Ui|Feel|Dressing|EnemyViews|Garage|Diag)\//.test(p)) p = `Hardlight/Runtime/${p}`;
  return p;
}

export function boardClaims(boardText) {
  const out = new Set();
  for (const line of boardText.split('\n')) {
    if (!/\*\*Claims\.\*\*|\*\*New claim:\*\*/.test(line)) continue;
    for (const [, span] of line.matchAll(/`([^`]+)`/g)) {
      if (!/\.(cs|shader|asset|asmdef)\b|\/\*\*|\/$/.test(span) && !/\{/.test(span)) continue;
      for (const p of expandBraces(span.split(' ')[0])) out.add(normalise(p));
    }
  }
  return out;
}

// Only live work counts: commits whose patch is not on main yet (`git cherry`, so a branch rebased into main is
// clean) made in the last `days`, and uncommitted files touched in the last `days`. An old abandoned worktree holds nothing.
export function inFlight(root, days = 3) {
  const out = new Map();   // path (under unity/Assets) -> branch
  const since = Date.now() - days * 864e5;
  const list = git(root, ['worktree', 'list', '--porcelain']);
  const self = git(root, ['rev-parse', '--show-toplevel']).trim();
  for (const block of list.split('\n\n')) {
    const wt = block.match(/^worktree (.+)$/m)?.[1]; const br = block.match(/^branch refs\/heads\/(.+)$/m)?.[1] || 'detached';
    if (!wt || wt === self || br === 'main') continue;
    const files = [];
    for (const line of git(wt, ['cherry', 'origin/main', 'HEAD']).split('\n')) {
      const sha = line.match(/^\+ ([0-9a-f]+)/)?.[1]; if (!sha) continue;
      const [when, ...names] = git(wt, ['show', '--name-only', '--format=%ct', sha]).trim().split('\n');
      if (+when * 1000 >= since) files.push(...names);
    }
    for (const f of git(wt, ['status', '--porcelain']).split('\n').map((l) => l.slice(3).trim()).filter(Boolean)) {
      try { if (statSync(join(wt, f)).mtimeMs >= since) files.push(f); } catch { /* deleted */ }
    }
    for (const f of files) if (f.startsWith('unity/Assets/')) out.set(normalise(f), br);
  }
  return out;
}

export function loadClaims(root, { worktrees = true } = {}) {
  let board = '';
  try { board = readFileSync(`${root}/BOARD.md`, 'utf8'); } catch { /* no board */ }
  return { claimed: boardClaims(board), inFlight: worktrees ? inFlight(root) : new Map() };
}

// Does a planned path collide with a held one? A held folder (`Hardlight/Tests`) covers every file under it,
// except the shared test folder, where only the exact file collides (every thread adds its own test file there).
export function collides(path, held) {
  const p = normalise(path);
  if (held === p) return true;
  if (/Tests$/.test(held)) return false;
  return !held.endsWith('.cs') && p.startsWith(held + '/');
}
