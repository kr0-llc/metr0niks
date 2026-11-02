// Bulwark (government, canon turnaround-v1): a heavy red armoured trooper on gunmetal joints, round helmet
// with a red visor slit, big pauldrons, a tall red riot shield on the left arm (hazard bands top, middle and
// bottom, a red slot lamp, dark back), a sidearm in the right hand, and an open machine back with a red core.
import { unit } from '../author.mjs';

export default function () {
  const u = unit({
    id: 'bulwark', name: 'Bulwark', side: 'gov', size: { metres: 7, axis: 'y' }, root: 'feet',
    sheet: 'art/characters/bulwark/canon/turnaround-v1.jpg', preview: { side: 'left' },
  });
  const R = 'GovRed', D = 'GovDark', Gy = 'GovGrey', K = 'InkBlack', Z = 'Hazard';

  const hips = u.pivot('Hips', 'Root', [0, 3.09, 0]);
  hips.box([0, 0, 0], [1.25, 0.55, 0.8], D);                                     // pelvis
  hips.box([0, -0.12, 0.38], [0.6, 0.5, 0.2], D, { euler: [-8, 0, 0] });
  hips.box([0.62, 0.02, 0], [0.22, 0.5, 0.7], R, { mirror: true });               // hip plates

  const legs = [];
  for (const [name, sx] of [['LegL', -1], ['LegR', 1]]) {
    const leg = u.pivot(name, 'Hips', [sx * 0.55, -0.25, 0]);
    legs.push(name);
    leg.box([0, -0.6, 0.02], [0.72, 1.05, 0.78], R);                              // thigh armour
    leg.box([sx * 0.38, -0.55, 0], [0.12, 0.6, 0.4], Gy);
    leg.ball([0, -1.2, 0], [0.55, 0.5, 0.55], D);                                 // knee
    leg.rod([0, -1.25, 0], [0.42, 0.78], 'x', K);
    leg.box([0, -1.22, 0.32], [0.48, 0.4, 0.22], D);                              // knee guard
    leg.box([0, -1.95, 0.05], [0.66, 1.05, 0.7], R);                              // shin armour
    leg.box([0, -1.95, -0.32], [0.46, 0.85, 0.2], D);                             // calf pistons
    leg.box([0, -1.65, 0.42], [0.42, 0.3, 0.1], D);
    leg.cyl([0, -2.52, 0], [0.5, 0.2, 0.5], K);                                   // ankle
    leg.box([0, -2.66, 0.18], [0.66, 0.36, 1.05], R);                             // boot
    leg.box([0, -2.57, 0.62], [0.62, 0.3, 0.2], D, { euler: [-25, 0, 0] });
    leg.box([0, -2.74, -0.3], [0.6, 0.18, 0.3], D);
  }

  const body = u.pivot('Body', 'Hips', [0, 0.3, 0]);
  for (let i = 0; i < 3; i++) body.box([0, 0.12 + i * 0.2, 0.05], [0.95 - i * 0.04, 0.14, 0.7], i % 2 ? Gy : D); // ribbed belly
  body.box([0, 1.12, 0.08], [1.55, 0.95, 1.0], R);                               // chest slab
  body.box([0, 1.0, 0.56], [1.1, 0.5, 0.12], R, { euler: [-10, 0, 0] });
  body.box([0, 1.35, 0.58], [0.1, 0.4, 0.08], D);
  body.box([0, 0.78, 0.5], [0.7, 0.12, 0.2], D);
  // open back: dark frame, cog plates and a red core
  body.box([0, 1.05, -0.48], [1.3, 1.2, 0.3], D);
  body.box([0, 1.05, -0.62], [1.05, 0.95, 0.12], Gy);
  body.cyl([0, 1.15, -0.7], [0.62, 0.1, 0.62], D, { euler: [90, 0, 0] });
  body.cyl([0, 1.15, -0.74], [0.32, 0.08, 0.32], R, { euler: [90, 0, 0], glow: true });
  body.cyl([0.36, 0.78, -0.69], [0.28, 0.08, 0.28], K, { euler: [90, 0, 0], mirror: true });
  body.box([0, 0.55, -0.64], [0.5, 0.26, 0.12], K);
  body.box([0.45, 1.9, -0.2], [0.26, 0.55, 0.5], D, { mirror: true });           // back fins either side of the head
  body.box([0, 1.66, 0], [0.7, 0.22, 0.65], D);                                  // collar
  for (const sx of [-1, 1]) {
    body.ball([sx * 1.0, 1.5, 0.02], [0.95, 0.85, 1.05], R, { slot: 'trim' });                     // pauldron
    body.box([sx * 1.08, 1.32, 0.02], [0.82, 0.32, 1.0], R, { euler: [0, 0, sx * -20] });
    body.box([sx * 1.2, 1.15, 0.02], [0.5, 0.18, 0.86], D, { euler: [0, 0, sx * -24] });
  }

  const head = u.pivot('Head', 'Body', [0, 2.0, 0.14], [0, 0, 0]);
  head.ball([0, 0.1, 0], [0.8, 0.85, 0.86], R);                                  // helmet
  head.box([0, 0.5, 0.0], [0.22, 0.14, 0.7], R, { slot: 'trim' });                                 // crest
  head.box([0, -0.08, 0.3], [0.56, 0.36, 0.34], D);                                // faceplate
  head.box([0, -0.28, 0.28], [0.36, 0.2, 0.3], K);
  head.box([0.15, 0.04, 0.46], [0.18, 0.06, 0.06], R, { euler: [0, 0, -12], glow: true }); // visor eyes
  head.box([-0.15, 0.04, 0.46], [0.18, 0.06, 0.06], R, { euler: [0, 0, 12], glow: true });
  head.ball([0.4, 0.0, 0], [0.14, 0.3, 0.3], D, { mirror: true });
  const eye = u.pivot('Eye', 'Head', [0, 0.04, 0.5]);

  // arms
  for (const [name, sx] of [['ArmR', 1], ['ArmL', -1]]) {
    const arm = u.pivot(name, 'Body', [sx * 1.08, 1.25, 0]);
    arm.link([0, 0, 0], [sx * 0.12, -0.75, 0.02], [0.4, 0.45], D, { shape: 'capsule' }); // upper arm
    arm.box([sx * 0.1, -0.5, 0.02], [0.5, 0.45, 0.55], R);
    arm.ball([sx * 0.12, -0.92, 0.04], [0.42, 0.42, 0.42], K);                    // elbow
    arm.box([sx * 0.12, -1.5, 0.12], [0.52, 1.0, 0.58], R, { euler: [-12, 0, 0] }); // forearm
    arm.box([sx * 0.12, -2.08, 0.25], [0.38, 0.32, 0.42], D);                       // fist
  }
  // sidearm in the right fist, pointing down and forward
  const gun = u.pivot('Sidearm', 'ArmR', [0.12, -2.15, 0.3], [62, 0, 0]);
  gun.box([0, 0, 0.25], [0.2, 0.3, 0.75], D);
  gun.rod([0, 0.04, 0.78], [0.16, 0.4], 'z', K);
  u.pivot('Muzzle0', 'Sidearm', [0, 0.04, 1.0]);

  // the riot shield on the left forearm
  const sh = u.pivot('Shield', 'ArmL', [-0.15, -1.6, 0.72], [0, -6, 0]);
  sh.box([0, 0.12, 0], [2.0, 4.0, 0.12], R);                                     // face, centre panel
  sh.box([0.97, 0.12, -0.08], [0.18, 4.0, 0.14], R, { euler: [0, -28, 0], mirror: true }); // bent edges
  sh.box([0, 2.08, 0.04], [1.92, 0.12, 0.08], Z);                                 // top hazard band
  sh.box([0, -1.82, 0.04], [1.92, 0.14, 0.08], Z);                                // bottom hazard band
  sh.box([0, 0.06, 0.04], [1.92, 0.5, 0.08], D);                                  // dark middle band
  sh.box([0, 0.38, 0.05], [1.92, 0.14, 0.08], Z);
  sh.box([0, -0.26, 0.05], [1.92, 0.14, 0.08], Z);
  sh.box([0, 1.25, 0.06], [0.82, 0.22, 0.08], D);                                 // slot lamp
  sh.box([0, 1.25, 0.08], [0.66, 0.1, 0.06], R, { glow: true });
  sh.box([0, 0.12, -0.09], [1.86, 3.86, 0.06], D);                                // dark back
  sh.box([0, 0.3, -0.24], [0.2, 0.9, 0.22], K);                                   // handle
  sh.box([0.55, 0.0, 0.065], [0.03, 3.6, 0.02], D, { mirror: true });             // panel seams
  u.pivot('Tell', 'Shield', [0, 1.25, 0.15]);

  u.pivot('Mark', 'Head', [0, 0.95, 0]);
  Object.assign(u.rig, { hips: 'Hips', body: 'Body', eye: eye.name, mark: 'Mark', tell: 'Tell', muzzles: ['Muzzle0'], legs });
  return u;
}
