// Style Guide Agent: the code checks score known-bad text low with reasons and known-good text high,
// every rule cites a source that guide.md lists, and the loop's merge never returns a bare pass/fail.
import fs from 'node:fs';
import { RULES, autoReport, merge } from '../../tools/style/rules.mjs';

let fails = 0;
const ok = (c, m) => { if (!c) { console.error('FAIL', m); fails++; } };
const guide = fs.readFileSync('tools/style/guide.md', 'utf8');
for (const r of RULES) ok(guide.includes(`| ${r.id} |`), `${r.id} missing from guide.md`);

const bad = 'Hey crew, the boss is coming! Our red mech needs the extraction point in Neo-Tokyo before the government drones swarm.';
const good = 'Dz33: Terminal is mine. Juggernaut inbound in eight. Hold the zone, Krew.';
const eb = merge('comms', autoReport('comms', bad), {});
const eg = merge('comms', autoReport('comms', good), {});
ok(typeof eb.overall === 'number' && eb.overall < 90 && !eb.pass, `bad text should score under 90, got ${eb.overall}`);
ok(eg.overall >= 90 && eg.pass, `good text should pass, got ${eg.overall}: ${eg.reason}`);
for (const id of ['SG-02', 'SG-03', 'SG-04', 'SG-05', 'SG-07', 'SG-12', 'SG-18']) {
  const r = eb.rules.find((x) => x.id === id);
  ok(r && r.score < 10 && r.reason.length > 10, `${id} should flag the bad text with a reason`);
}
ok(eb.rules.every((r) => typeof r.score === 'number' && r.reason), 'every rule has a score and a reason');
ok(autoReport('codex', 'The Uplink Upl1nk stands.')['SG-04'].score < 10, 'Upl1nk is comms-only');
ok(autoReport('comms', 'Upl1nk is ours, Krew.')['SG-04'].score === 10, 'Upl1nk allowed in comms');
ok(autoReport('comms', 'Hold the Uplink raid, Krew.')['SG-03'].score === 10, 'Uplink raid is a mission type');
ok(autoReport('art', 'State walkers with cyan eyes').hasOwnProperty('SG-12') && autoReport('art', 'State walkers with cyan eyes')['SG-12'].score < 10, 'cyan on State flagged');
if (fails) process.exit(1);
console.log('style-check: ok');
