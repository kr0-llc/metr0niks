// npm test: the Hardlight unit part trees (ASSET-017) are valid, sized to the style guide, keep faction
// colours, carry the pivots the slice drives, match their authored sources, and have a preview render.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import {
  ROOT, DATA_DIR, listUnits, loadUnit, loadPalette, checkUnit, unityBounds, AXIS, requiredRig, fileId,
  GOV_ONLY, CREW_ONLY, pivotMatrices, apply,
} from '../../tools/unit-models/spec.mjs';
import { buildAll } from '../../tools/unit-models/build.mjs';
import { encodePNG, W, H } from '../../tools/unit-models/render.mjs';

let n = 0; const t = async (name, fn) => { try { await fn(); n++; } catch (e) { e.message = `${name}: ${e.message}`; throw e; } };
const palette = loadPalette(), ids = listUnits(), units = Object.fromEntries(ids.map(id => [id, loadUnit(id)]));
const STYLE = { 'riot-drone': 5.3, 'police-walker': 6.5, 'rooftop-sniper': 5, scuttler: 2.7, bulwark: 7, enforcer: 8, 'tim-o': 8 };

await t('every part tree matches the schema', () => {
  for (const id of ids) assert.deepEqual(checkUnit(units[id], palette), [], id);
  assert.equal(palette.GovRed !== undefined && palette.TimSalmon !== undefined, true);
});

await t('the schema check refuses bad trees', () => {
  const u = structuredClone(units.scuttler);
  u.pivots[0].parts[0].paint = 'Chrome'; u.pivots[0].parts[1].shape = 'torus'; u.pivots[1].parent = 'Nowhere';
  const e = checkUnit(u, palette).join('\n');
  assert.match(e, /paint Chrome/); assert.match(e, /shape torus/); assert.match(e, /parent Nowhere/);
});

await t('every UnitId has a part tree and every part tree has a UnitId', () => {
  const cs = fs.readFileSync(path.join(ROOT, 'unity/Assets/HardlightUnits/Runtime/UnitId.cs'), 'utf8');
  const body = cs.match(/enum UnitId\s*\{([^}]*)\}/)[1];
  const members = body.split(',').map(s => s.trim()).filter(Boolean);
  assert.deepEqual(members.map(fileId).sort(), ids);
  for (const id of ids) assert.equal(units[id].id, id);
});

await t('bounds along size.axis are within 5% of the style-guide size', () => {
  for (const id of ids) {
    const u = units[id], b = unityBounds(u), got = b.size[AXIS[u.size.axis]];
    assert.equal(u.size.metres, STYLE[id], `${id} size.metres is the style-guide number`);
    assert.ok(Math.abs(got - u.size.metres) <= 0.05 * u.size.metres, `${id}: ${got.toFixed(2)} m vs ${u.size.metres} m`);
    if (u.root === 'feet') assert.ok(Math.abs(b.min[1]) < 0.03, `${id}: feet at Root (min y ${b.min[1].toFixed(3)})`);
  }
});

await t('faction colours: gov never pink or cyan, crew never government red or amber', () => {
  for (const id of ids) {
    const u = units[id], banned = u.side === 'gov' ? CREW_ONLY : GOV_ONLY;
    for (const p of u.pivots) for (const part of p.parts) assert.ok(!banned.includes(part.paint), `${id} ${p.name}: ${part.paint}`);
  }
});

await t('gov glow is red; trim slots are on gov units only', () => {
  for (const id of ids) {
    const u = units[id];
    const parts = u.pivots.flatMap(p => p.parts);
    for (const part of parts.filter(x => x.glow)) if (u.side === 'gov') assert.equal(part.paint, 'GovRed', `${id} glow`);
    const trims = parts.filter(x => x.slot === 'trim');
    if (u.side === 'gov') assert.ok(trims.length > 0, `${id} needs a trim slot for the Elite variant`);
    else assert.equal(trims.length, 0, `${id} is crew: no Elite trim`);
  }
});

await t('required pivots per unit', () => {
  for (const id of ids) {
    const u = units[id], need = requiredRig(u), names = new Set(u.pivots.map(p => p.name)), r = u.rig;
    for (const p of need.pivots) assert.ok(names.has(p), `${id} needs pivot ${p}`);
    assert.equal(r.eye, 'Eye', id); assert.equal(r.mark, 'Mark', id);
    if (u.root === 'feet') { assert.equal(r.hips, 'Hips', id); assert.ok((r.legs || []).length > 0, `${id} legs`); }
    if (need.legs) assert.equal(r.legs.length, need.legs, `${id} legs`);
    if (need.gait) { assert.equal(r.gaitA.length, need.gait); assert.equal(r.gaitB.length, need.gait); }
    if (need.muzzles) assert.ok((r.muzzles || []).length >= need.muzzles, `${id} muzzles`);
    if (need.turret) assert.ok(r.turret && names.has(r.turret), `${id} turret`);
    if (need.tell) assert.ok(r.tell && names.has(r.tell), `${id} tell`);
    if (id === 'riot-drone') assert.equal(r.body, 'Body');
    if (id === 'tim-o') { assert.equal(r.torsoYaw, 'TorsoYaw'); assert.equal(r.torsoPitch, 'TorsoPitch'); }
  }
  assert.deepEqual(units['police-walker'].rig.legs, ['LegFL', 'LegFR', 'LegRL', 'LegRR']);
  assert.deepEqual([...units['police-walker'].rig.gaitA].sort(), ['LegFL', 'LegRR']);
  assert.deepEqual([...units['police-walker'].rig.gaitB].sort(), ['LegFR', 'LegRL']);
  for (const id of ['police-walker', 'riot-drone']) assert.equal(units[id].provisional, true, `${id} is provisional`);
});

await t('Mark sits above the head on every unit', () => {
  for (const id of ids) {
    const u = units[id], m = pivotMatrices(u).Mark, top = unityBounds(u).max[1];
    assert.ok(apply(m, [0, 0, 0])[1] >= top - 0.01, `${id}: Mark below the top`);
  }
});

await t('readable silhouettes: 30 to 140 primitives per unit', () => {
  for (const id of ids) {
    const c = units[id].pivots.reduce((k, p) => k + p.parts.length, 0);
    assert.ok(c >= 30 && c <= 140, `${id}: ${c} parts`);
  }
});

await t('the JSON matches its authored source (npm run units:build)', async () => {
  const built = await buildAll();
  assert.deepEqual(Object.keys(built).sort(), ids);
  for (const id of ids) assert.equal(fs.readFileSync(path.join(DATA_DIR, `${id}.json`), 'utf8'), built[id], `${id}.json is stale: run npm run units:build`);
});

await t('every JSON in Resources has a Unity .meta', () => {
  for (const f of fs.readdirSync(DATA_DIR).filter(f => f.endsWith('.json'))) assert.ok(fs.existsSync(path.join(DATA_DIR, `${f}.meta`)), `${f}.meta`);
});

await t('the PNG writer makes a valid PNG', () => {
  const w = 3, h = 2, rgb = new Float32Array(w * h * 3).map((_, i) => (i % 7) / 7);
  const png = encodePNG(rgb, w, h);
  assert.deepEqual([...png.subarray(0, 8)], [137, 80, 78, 71, 13, 10, 26, 10]);
  assert.equal(png.readUInt32BE(16), w); assert.equal(png.readUInt32BE(20), h);
  const idatLen = png.readUInt32BE(33), raw = zlib.inflateSync(png.subarray(41, 41 + idatLen));
  assert.equal(raw.length, (w * 3 + 1) * h);
  assert.equal(raw[1 + 3], Math.round((3 / 7) * 255));
});

await t('every unit has a five-view preview on the review page', () => {
  const page = fs.readFileSync(path.join(ROOT, 'art/reviews/hardlight-units-r1.html'), 'utf8');
  for (const id of ids) {
    const f = path.join(ROOT, `art/hardlight-units/${id}-turn.png`);
    assert.ok(fs.existsSync(f), `${id}-turn.png (npm run units:render)`);
    const b = fs.readFileSync(f);
    assert.equal(b.readUInt32BE(16), W); assert.equal(b.readUInt32BE(20), H);
    assert.ok(page.includes(`../hardlight-units/${id}-turn.png`), `review page shows ${id}`);
    assert.ok(page.includes(units[id].sheet.replace(/^art\//, '../')), `review page shows the ${id} sheet`);
  }
});

console.log(`unit-models check: ${n} checks pass (${ids.length} units)`);
