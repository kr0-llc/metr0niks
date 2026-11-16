// priority_score(): how much building this gap is worth now, as one number (higher first).
//
//   score = value x 10 / effort  x readiness x partial x deps x sim x inFlight x claimed x known
//
// value      1-5, what a player gets (probes.json, else by area)
// effort     S 1, M 2, L 3, XL 5 (probes.json, else L)
// readiness  1 if kr0 accepted the design, 0.6 if not
// partial    1.25 when some of it is already in the code (less to write)
// deps       0 when it needs another requirement that is still missing (the Warden's music needs the Warden)
// sim        0.6 when it touches Hardlight/Sim or Gen: golden hashes and co-op determinism re-record
// inFlight   0.05 when a planned file is changed on another thread's branch right now (never build on top)
// claimed    1 - 0.5 x the share of planned files claimed on BOARD.md (some claims are of finished slices)
// known      0.7 when nothing says which files it touches, so no conflict check was possible
import { collides } from './claims.mjs';

export const EFFORT = { S: 1, M: 2, L: 3, XL: 5 };
export const AREA_VALUE = {
  'Bosses and enemies': 4, Parts: 4, 'Pods, call-ins and Netsight': 3, 'Contracts and sector conditions': 3,
  'City and world': 3, 'Players and interface': 3,
};

export function priority_score(gap, ctx = {}) {
  const meta = gap.meta || {};
  if (gap.status === 'present') return { score: 0, parts: { present: 0 }, why: 'already in the game' };
  const parts = {};
  parts.value = meta.value ?? AREA_VALUE[gap.area] ?? 3;
  parts.effort = EFFORT[meta.effort] ?? EFFORT.L;
  parts.readiness = meta.accepted === false ? 0.6 : 1;
  parts.partial = gap.status === 'partial' ? 1.25 : 1;
  const unmet = (meta.needs || []).filter((id) => ctx.statusOf?.(id) !== 'present');
  parts.deps = unmet.length ? 0 : 1;
  const touches = meta.touches || [];
  parts.sim = touches.some((p) => /(^|\/)(Sim|Gen)\//.test(p)) ? 0.6 : 1;
  const flight = [...new Set(touches.flatMap((p) => [...(ctx.inFlight || new Map())].filter(([h]) => collides(p, h)).map(([h, br]) => `${h} (${br})`)))];
  parts.inFlight = flight.length ? 0.05 : 1;
  const held = touches.filter((p) => [...(ctx.claimed || [])].some((h) => collides(p, h)));
  parts.claimed = touches.length ? 1 - 0.5 * (held.length / touches.length) : 1;
  parts.known = touches.length ? 1 : 0.7;
  const score = (parts.value * 10) / parts.effort * parts.readiness * parts.partial * parts.deps * parts.sim * parts.inFlight * parts.claimed * parts.known;
  const why = [];
  if (unmet.length) why.push(`blocked by ${unmet.join(', ')}`);
  if (flight.length) why.push(`in flight elsewhere: ${flight.slice(0, 3).join('; ')}`);
  if (held.length) why.push(`claimed on BOARD.md: ${held.join(', ')}`);
  if (parts.sim < 1) why.push('touches the sim (goldens re-record)');
  if (!touches.length) why.push('no file plan, conflicts unchecked');
  return { score: Math.round(score * 100) / 100, parts, why: why.join('; ') || 'clear' };
}
