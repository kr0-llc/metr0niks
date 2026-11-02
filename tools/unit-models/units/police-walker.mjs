// Police walker (government, canon turnaround-v1; provisional model): a hunched four-legged red bull. An
// arched carapace of overlapping red plates slopes nose-down to a low dark visor with a red lamp-eye slit;
// a broad dark plough blade spans the whole low front; thick splayed legs in red armour on round dark hip
// and knee joints, hazard bands on the shins; a red light strip runs down the spine and the back; a small
// turret with a barrel sits on top.
import { unit } from '../author.mjs';

export default function () {
  const u = unit({
    id: 'police-walker', name: 'Police walker', side: 'gov', provisional: true, size: { metres: 6.5, axis: 'y' }, root: 'feet',
    sheet: 'art/characters/police-walker/canon/turnaround-v1.jpg', preview: { side: 'left' },
  });
  const R = 'GovRed', D = 'GovDark', Gy = 'GovGrey', K = 'InkBlack', Z = 'Hazard';
  const HY = 2.25, y = v => v - HY;                                               // author in ground heights

  const hips = u.pivot('Hips', 'Root', [0, HY, 0]);
  hips.box([0, y(2.3), -0.1], [2.2, 0.6, 3.3], D);                                 // dark belly
  hips.box([0, y(2.0), -0.1], [1.6, 0.3, 2.6], Gy);
  for (let i = 0; i < 5; i++) hips.box([0, y(2.1), -1.3 + i * 0.6], [2.25, 0.1, 0.12], K); // underside ribs
  hips.box([1.12, y(2.55), -0.1], [0.12, 0.35, 3.0], K, { mirror: true });        // machinery seam
  for (let i = 0; i < 3; i++) hips.rod([1.15, y(2.35), -0.6 + i * 0.6], [0.16, 0.12], 'x', Gy, { mirror: true }); // pistons
  // plough arms run from the belly to the blade
  hips.link([0.7, y(2.1), 1.3], [0.7, y(1.25), 2.55], [0.22, 0.24], D, { shape: 'box', mirror: true });
  hips.link([0.3, y(1.95), 1.5], [0.3, y(1.45), 2.55], [0.16, 0.18], Gy, { shape: 'box', mirror: true });

  // legs: FL, FR, RL, RR. Front knees fold back, rear knees too; feet splay out
  const legs = [];
  for (const [name, sx, front] of [['LegFL', -1, true], ['LegFR', 1, true], ['LegRL', -1, false], ['LegRR', 1, false]]) {
    const leg = u.pivot(name, 'Hips', [sx * 1.3, y(2.3), front ? 1.05 : -1.15]);
    legs.push(name);
    const knee = front ? [sx * 0.15, -0.8, -0.4] : [sx * 0.18, -1.0, -0.3];
    const foot = front ? [sx * 0.25, -2.24, 0.2] : [sx * 0.28, -2.24, -0.5];
    const ankle = [foot[0], foot[1] + 0.42, foot[2]];
    leg.ball([sx * 0.05, 0.15, 0], [1.05, 1.35, 1.35], R);                           // red shoulder armour
    leg.rod([sx * 0.42, 0.0, 0], [0.82, 0.28], 'x', D);                           // hip disc
    leg.rod([sx * 0.56, 0.0, 0], [0.6, 0.06], 'x', K);
    leg.box([sx * 0.6, 0.0, 0], [0.04, 0.08, 0.5], Gy, { euler: [35, 0, 0] });     // slotted bolt
    leg.link([0, -0.1, 0], knee, [0.78, 0.82], R, { shape: 'box' });              // upper leg
    leg.link([0, -0.2, -0.05], [knee[0], knee[1] + 0.1, knee[2] - 0.05], [0.6, 0.86], D, { shape: 'box' });
    leg.rod([knee[0] + sx * 0.08, knee[1], knee[2]], [0.62, 0.95], 'x', D);       // knee joint
    leg.rod([knee[0] + sx * 0.56, knee[1], knee[2]], [0.42, 0.06], 'x', K);
    if (!front) leg.rod([knee[0] + sx * 0.1, knee[1] - 0.05, knee[2] - 0.45], [0.5, 0.85], 'x', D); // second knee disc
    leg.link(knee, ankle, [0.78, 0.82], R, { shape: 'box' });                     // lower leg
    const t = 0.18, band = [0, 1, 2].map(i => knee[i] + (ankle[i] - knee[i]) * t), band2 = [0, 1, 2].map(i => knee[i] + (ankle[i] - knee[i]) * (t + 0.2));
    leg.link(band, band2, [0.84, 0.88], Z, { shape: 'box' });                     // hazard band
    leg.box([ankle[0], ankle[1] + 0.55, ankle[2] + 0.42], [0.42, 0.34, 0.06], D); // shin vent
    leg.cyl([ankle[0], ankle[1] - 0.05, ankle[2]], [0.62, 0.16, 0.62], D);        // ankle
    leg.box([foot[0] + 0.18, foot[1] + 0.18, foot[2] + 0.08], [0.32, 0.36, 0.8], D, { euler: [-8, 0, 0] }); // split hoof
    leg.box([foot[0] - 0.18, foot[1] + 0.18, foot[2] + 0.08], [0.32, 0.36, 0.8], D, { euler: [-8, 0, 0] });
  }

  // the carapace: a red dome pitched nose-down, dressed with overlapping plates laid on its curve
  const body = u.pivot('Body', 'Hips', [0, 0, 0]);
  const CY = 2.75, CZ = -0.05, A = 2.45, B = 1.25, W = 1.5, PITCH = 9;           // dome centre, half length, half height, half width
  body.ball([0, y(CY), CZ], [2 * W, 2 * B, 2 * A], R, { euler: [PITCH, 0, 0] });
  const onDome = th => {                                                           // a point and its normal angle on the dome's spine
    const t = th * Math.PI / 180, p = PITCH * Math.PI / 180;
    const lz = A * Math.sin(t), ly = B * Math.cos(t);
    const ny = Math.cos(t) / B, nz = Math.sin(t) / A, a = Math.atan2(nz, ny) * 180 / Math.PI + PITCH;
    return { y: CY + ly * Math.cos(p) - lz * Math.sin(p), z: CZ + ly * Math.sin(p) + lz * Math.cos(p), a, half: Math.cos(t * 0.75) };
  };
  [[62, 1.05], [30, 1.25], [-2, 1.35], [-34, 1.3], [-64, 1.0]].forEach(([th, len], i) => {
    const q = onDome(th), off = 0.06;
    const pos = [0, y(q.y) + off * Math.cos(q.a * Math.PI / 180), q.z + off * Math.sin(q.a * Math.PI / 180)];
    body.box(pos, [2 * W * (0.5 + 0.22 * q.half) * (Math.abs(th) > 45 ? 0.8 : 1), 0.16, len], R, { euler: [q.a, 0, 0], ...(i === 2 ? { slot: 'trim' } : {}) });
    body.box([1.18 * (0.62 + 0.38 * q.half), y(q.y) - 0.5, q.z * 0.97], [0.16, 0.75, len * 0.9], R, { euler: [q.a * 0.45, 0, -48], mirror: true }); // side plates
  });
  body.box([1.4, y(2.4), -0.1], [0.14, 0.3, 3.4], D, { mirror: true });
  // red light strip down the spine and the back; a grille slit low on the rear
  for (const th of [10, -20, -48]) {
    const q = onDome(th);
    body.box([0, y(q.y) + 0.15 * Math.cos(q.a * Math.PI / 180), q.z + 0.15 * Math.sin(q.a * Math.PI / 180)], [0.14, 0.05, 1.0], R, { glow: true, euler: [q.a, 0, 0] });
  }
  body.box([0, y(2.2), -2.2], [1.5, 0.3, 0.3], D);
  body.box([0, y(2.2), -2.36], [1.1, 0.07, 0.04], R, { glow: true });
  // the face: a red brow lip, a dark visor with the lamp-eye slit, a dark jaw
  body.box([0, y(2.78), 2.42], [1.75, 0.32, 0.55], R, { euler: [16, 0, 0], slot: 'trim' });
  body.box([0, y(2.4), 2.45], [1.7, 0.45, 0.5], D);
  body.box([0, y(2.4), 2.71], [1.2, 0.09, 0.04], R, { glow: true });               // lamp-eye slit
  for (const sx of [-0.42, -0.26, 0.26, 0.42]) body.box([sx, y(2.4), 2.73], [0.1, 0.13, 0.04], R, { glow: true });
  for (let i = 0; i < 5; i++) body.box([-0.5 + i * 0.25, y(2.58), 2.71], [0.08, 0.05, 0.04], R, { glow: true }); // small dots above
  body.box([0, y(2.08), 2.3], [1.45, 0.3, 0.5], D);
  const eye = u.pivot('Eye', 'Body', [0, y(2.4), 2.75]);
  u.pivot('Tell', 'Body', [0, y(2.4), 2.8]);

  // the plough: a broad dark blade across the whole low front, top leaning forward, wings swept back
  const plow = u.pivot('Plow', 'Hips', [0, y(1.25), 2.75], [10, 0, 0]);
  plow.box([0, 0, 0], [1.25, 1.3, 0.2], Gy);
  plow.box([1.0, 0, -0.24], [0.85, 1.25, 0.18], Gy, { euler: [0, -28, 0], mirror: true });
  plow.box([0, 0, 0.12], [0.16, 1.3, 0.08], D);                                    // centre rib
  plow.box([0.64, 0, 0.12], [0.1, 1.2, 0.06], D, { mirror: true });
  plow.box([0, 0.66, -0.06], [2.95, 0.1, 0.26], D);                                // top lip
  plow.box([0, -0.66, 0.0], [2.8, 0.08, 0.24], K);                                 // worn edge

  // turret on top: dark collar, red housing, lens, barrel forward
  const tur = u.pivot('Turret', 'Body', [0, y(onDome(14).y + 0.08), onDome(14).z]);
  tur.cyl([0, 0.08, 0], [0.9, 0.18, 0.9], D);
  tur.box([0, 0.3, -0.05], [0.8, 0.32, 0.85], R);
  tur.box([0, 0.3, 0.38], [0.55, 0.22, 0.1], D);
  tur.cyl([0.16, 0.3, 0.44], [0.15, 0.06, 0.15], R, { euler: [90, 0, 0], glow: true });
  tur.rod([0, 0.28, 0.95], [0.17, 1.0], 'z', D);                                  // barrel
  tur.rod([0, 0.28, 0.7], [0.26, 0.3], 'z', K);
  tur.rod([0, 0.28, 1.42], [0.23, 0.12], 'z', K);
  u.pivot('Muzzle0', 'Turret', [0, 0.28, 1.5]);

  u.pivot('Mark', 'Turret', [0, 1.1, 0]);
  Object.assign(u.rig, {
    hips: 'Hips', body: 'Body', eye: eye.name, mark: 'Mark', tell: 'Tell', turret: 'Turret', muzzles: ['Muzzle0'],
    legs, gaitA: ['LegFL', 'LegRR'], gaitB: ['LegFR', 'LegRL'],
  });
  return u;
}
