// Enforcer (government, ASSET-011 turn-r1): the crew's cold mirror. A crimson armoured biped at mech height,
// round helmet with a red visor, big pauldrons with hazard patches, hazard patches on the knees, a rifle
// held across the body, and a backpack with two red-lit thrusters and two dark fins.
import { unit } from '../author.mjs';

export default function () {
  const u = unit({
    id: 'enforcer', name: 'Enforcer', side: 'gov', size: { metres: 8, axis: 'y' }, root: 'feet',
    sheet: 'art/drafts/ASSET-011/turn-r1/ASSET-011-turn-r1.jpg', preview: { side: 'left' },
  });
  const C = 'GovRedDeep', R = 'GovRed', D = 'GovDark', Gy = 'GovGrey', K = 'InkBlack', Z = 'Hazard';

  const hips = u.pivot('Hips', 'Root', [0, 3.35, 0]);
  hips.box([0, 0, 0], [1.2, 0.5, 0.75], C);                                     // pelvis
  hips.box([0, -0.22, 0.3], [0.5, 0.45, 0.2], C, { euler: [-10, 0, 0] });         // crotch plate
  hips.box([0, 0.3, 0], [0.95, 0.25, 0.62], D);                                   // waist
  hips.box([0.62, -0.05, 0], [0.18, 0.55, 0.68], D, { mirror: true });

  const legs = [];
  for (const [name, sx] of [['LegL', -1], ['LegR', 1]]) {
    const leg = u.pivot(name, 'Hips', [sx * 0.52, -0.25, 0]);
    legs.push(name);
    leg.box([sx * 0.06, -0.62, 0.02], [0.62, 1.15, 0.7], C, { euler: [0, 0, sx * 3] }); // thigh armour
    leg.box([sx * -0.25, -0.6, 0], [0.22, 1.0, 0.6], D);                         // inner thigh
    leg.ball([0, -1.32, 0], [0.52, 0.5, 0.52], D);                                // knee
    leg.box([0, -1.35, 0.3], [0.44, 0.44, 0.16], C);                              // knee cap
    leg.box([0, -1.35, 0.39], [0.3, 0.3, 0.04], Z);                               // knee hazard patch
    leg.box([0, -2.1, 0.06], [0.6, 1.15, 0.66], C);                               // shin
    leg.box([0, -2.0, -0.3], [0.42, 0.9, 0.18], D);                               // calf
    leg.box([0, -1.9, 0.4], [0.3, 0.6, 0.06], C);
    leg.cyl([0, -2.75, 0], [0.52, 0.18, 0.52], D);                                // ankle
    leg.box([0, -2.92, 0.2], [0.62, 0.34, 1.05], C);                              // boot
    leg.box([0, -2.88, 0.66], [0.58, 0.26, 0.16], D, { euler: [-25, 0, 0] });
    leg.box([0, -2.98, -0.26], [0.56, 0.16, 0.3], D);
  }

  const body = u.pivot('Body', 'Hips', [0, 0.45, 0]);
  body.box([0, 0.2, 0.0], [0.95, 0.5, 0.62], D);                                  // belly
  body.box([0, 0.12, 0.25], [0.6, 0.38, 0.2], C);
  body.box([0, 1.0, 0.04], [1.4, 1.1, 0.9], C);                                   // chest
  body.box([0.32, 1.12, 0.46], [0.6, 0.62, 0.1], C, { euler: [-6, 18, 0] });      // pectoral plates
  body.box([-0.32, 1.12, 0.46], [0.6, 0.62, 0.1], C, { euler: [-6, -18, 0] });
  body.box([0, 0.62, 0.46], [0.65, 0.2, 0.1], D);
  body.box([0, 1.62, 0.0], [0.8, 0.2, 0.6], D);                                   // collar
  for (const sx of [-1, 1]) {
    body.ball([sx * 1.02, 1.42, 0], [1.0, 0.85, 1.0], C, { slot: 'trim' });                         // pauldron dome
    body.box([sx * 1.1, 1.22, 0], [0.82, 0.5, 0.94], C);
    body.box([sx * 1.12, 0.9, 0], [0.7, 0.42, 0.82], D);                          // dark under-shoulder
    body.box([sx * 1.47, 0.95, 0], [0.04, 0.24, 0.5], Z);                         // hazard patch on the side
    body.box([sx * 1.12, 0.95, 0.42], [0.42, 0.24, 0.04], Z);                     // and on the front
  }
  // backpack with two thrusters and two fins
  body.box([0, 1.05, -0.68], [1.1, 1.25, 0.55], C);
  body.box([0, 1.0, -0.97], [0.5, 0.9, 0.08], D);
  for (const sx of [-1, 1]) {
    body.box([sx * 0.38, 1.85, -0.6], [0.26, 0.75, 0.5], D);                      // fin
    body.cyl([sx * 0.3, 0.3, -0.75], [0.36, 0.42, 0.36], D);                       // thruster
    body.cyl([sx * 0.3, 0.07, -0.75], [0.26, 0.06, 0.26], R, { glow: true });
  }

  const head = u.pivot('Head', 'Body', [0, 1.98, 0.08]);
  head.ball([0, 0.12, 0], [0.82, 0.92, 0.88], C);                                 // helmet
  head.box([0, 0.5, 0.05], [0.16, 0.14, 0.75], C, { slot: 'trim' });                                // crest ridge
  head.box([0, 0.06, 0.34], [0.62, 0.17, 0.18], K);                               // visor band
  head.box([0, 0.06, 0.42], [0.52, 0.08, 0.06], R, { glow: true });               // red visor
  head.box([0, -0.22, 0.3], [0.38, 0.28, 0.24], D);                               // jaw
  head.box([0, -0.3, 0.38], [0.04, 0.2, 0.04], C);
  const eye = u.pivot('Eye', 'Head', [0, 0.06, 0.48]);

  // arms: dark upper arm, crimson forearm, both hands on the rifle
  const arms = u.pivot('Arms', 'Body', [0, 0, 0]);
  const shR = [1.15, 1.0, 0], elR = [1.22, 0.3, 0.1], hR = [0.52, 0.36, 0.72];
  const shL = [-1.15, 1.0, 0], elL = [-1.1, 0.4, 0.55], hL = [-0.35, 0.28, 1.2];
  for (const [sh, el, hd] of [[shR, elR, hR], [shL, elL, hL]]) {
    arms.link(sh, el, [0.36, 0.36], D, { shape: 'capsule' });
    arms.ball(el, [0.36, 0.36, 0.36], K);
    arms.link(el, hd, [0.46, 0.44], C, { shape: 'capsule' });
    arms.ball(hd, [0.3, 0.28, 0.32], D);
  }
  const gun = u.pivot('Rifle', 'Body', [0.5, 0.55, 0.78], [12, -60, 0]);
  gun.box([0, 0, 0.4], [0.24, 0.42, 1.8], Gy);                                    // body
  gun.box([0, -0.02, -0.75], [0.18, 0.34, 0.6], D);                               // stock
  gun.box([0, -0.3, 0.0], [0.16, 0.4, 0.18], D, { euler: [15, 0, 0] });           // grip
  gun.box([0, 0.3, 0.55], [0.14, 0.16, 0.8], D);                                  // scope
  gun.cyl([0, 0.3, 0.97], [0.16, 0.06, 0.16], R, { euler: [90, 0, 0], glow: true });
  gun.box([0, -0.12, 1.05], [0.2, 0.26, 0.55], D);                                // foregrip
  gun.rod([0, 0.04, 1.8], [0.14, 1.1], 'z', D);                                   // barrel
  gun.box([0.125, 0.0, 0.35], [0.02, 0.06, 1.2], D);
  u.pivot('Muzzle0', 'Rifle', [0, 0.04, 2.36]);

  u.pivot('Mark', 'Head', [0, 1.0, 0]);
  Object.assign(u.rig, { hips: 'Hips', body: 'Body', eye: eye.name, mark: 'Mark', muzzles: ['Muzzle0'], legs });
  return u;
}
