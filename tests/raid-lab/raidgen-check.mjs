// Raid Lab web twin: the same checks as unity/Assets/Hardlight/Gen/Tests/RaidGenTests.cs, with the same hashes.
import { generate, walkable, reaches, POD_Y, ST } from '../../level-concepts/ink-raid/raidgen.js';

let fail = 0;
const check = (ok, msg) => { if (!ok) { fail++; console.error('FAIL', msg); } };

for (const [seed, v, hash] of [[1, 1, 'b3d36e039643f787'], [4, 1, '5606055ecec46bd0'], [42, 1, '20460203737ab3b2'], [1, 2, 'b179366adee7f958']])
  check(generate(seed, v).grid.hash() === hash, `seed ${seed} at ${v} vox/m hashes to ${hash} (RaidGenTests.cs expects the same)`);
check(generate(9).grid.hash() === generate(9).grid.hash(), 'same seed, same district');
check(generate(1).grid.hash() !== generate(2).grid.hash(), 'different seeds, different districts');

for (const seed of [1, 2, 3, 4, 5, 6, 7, 8, 42, 1234]) {
  const lv = generate(seed), seen = walkable(lv.grid, lv.route[0]);
  lv.route.forEach((p, i) => check(reaches(lv.grid, seen, p), `seed ${seed}: a mech walks to route point ${i}`));
  check(reaches(lv.grid, seen, lv.stairTop), `seed ${seed}: a mech walks up the grand stair`);
  const n = k => lv.markers.filter(m => m.kind === k).length;
  check(n('insert') === 1 && n('vault') === 1 && n('extract') === 1 && n('uplink') === 2, `seed ${seed}: one insertion, vault and pad, two uplinks`);
}
// The quiet way in works on its own: with the grand stair filled in, the ramp, deck and skybridge still reach the pad.
for (let seed = 1; seed <= 60; seed++) {
  const lv = generate(seed), g = lv.grid, sz = lv.stairSt, x0 = lv.bands.podX;
  g.fill(x0, 1, sz, x0 + 2 * POD_Y, 1 + POD_Y, sz + ST, 25);
  const seen = walkable(g, lv.route[0]);
  lv.route.forEach((p, i) => check(reaches(g, seen, p), `seed ${seed}: route point ${i} without the grand stair`));
}
const lv = generate(4);
for (const p of lv.markers.filter(m => m.kind === 'pillar'))
  check(p.holds.length === 2 && lv.spans[p.holds[0]].z1 === lv.spans[p.holds[1]].z0, 'a pillar holds the two spans either side');

if (fail) { console.error(`raid lab: ${fail} failed`); process.exit(1); }
console.log('raid lab: all checks pass');
