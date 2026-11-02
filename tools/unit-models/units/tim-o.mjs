// Tim-o (crew, ASSET-012 turn-r2): round salmon torso with sage panels, one warm lens, reactor pack with two
// tall steel cylinders, rotary gun on the right forearm, drill spike on the left, chunky legs with sage knees.
import { unit } from '../author.mjs';

export default function () {
  const u = unit({
    id: 'tim-o', name: 'Tim-o', side: 'crew', size: { metres: 8, axis: 'y' }, root: 'feet',
    sheet: 'art/drafts/ASSET-012/turn-r2/ASSET-012-turn-r2.jpg', preview: { side: 'right' },
  });
  const S = 'TimSalmon', G = 'TimSage', St = 'Steel', Fe = 'Iron';

  const hips = u.pivot('Hips', 'Root', [0, 3.7, 0]);
  hips.ball([0, -0.05, 0], [1.8, 1.1, 1.45], S);
  hips.box([0, -0.25, 0.62], [0.8, 0.55, 0.3], G, { euler: [-12, 0, 0] });      // sage crotch plate
  hips.cyl([0, 0.42, 0], [1.75, 0.22, 1.45], Fe);                               // waist ring
  hips.cyl([0, 0.3, 0], [1.6, 0.2, 1.35], Fe);
  hips.box([0.92, -0.1, 0], [0.3, 0.5, 0.5], Fe, { mirror: true });             // hip joint housings

  const legs = [];
  for (const [name, sx] of [['LegL', -1], ['LegR', 1]]) {
    const leg = u.pivot(name, 'Hips', [sx * 0.86, -0.2, 0]);
    legs.push(name);
    leg.capsule([0, -0.75, 0], [1.08, 1.55, 1.08], S);                           // thigh
    leg.cyl([0, -1.55, 0], [0.82, 0.3, 0.82], Fe);                              // knee ring
    leg.rod([0, -1.55, 0], [0.5, 0.98], 'x', Fe);                              // knee axle
    leg.ball([0, -1.6, 0.4], [0.82, 0.78, 0.5], G);                              // sage knee pad
    leg.capsule([0, -2.4, -0.02], [1.05, 1.4, 1.1], S);                         // shin
    leg.ball([sx * 0.5, -2.45, -0.05], [0.12, 0.34, 0.34], Fe);                 // bolt
    leg.cyl([0, -3.02, 0], [0.8, 0.22, 0.8], Fe);                               // ankle ring
    leg.box([0, -3.32, 0.18], [0.95, 0.36, 1.55], S);                           // foot
    leg.box([0, -3.24, 0.86], [0.92, 0.42, 0.42], G, { euler: [-18, 0, 0] });   // sage toe cap
    leg.box([0, -3.34, -0.58], [0.9, 0.3, 0.4], G);                             // heel
  }

  u.pivot('TorsoYaw', 'Hips', [0, 0.45, 0]);
  const tp = u.pivot('TorsoPitch', 'TorsoYaw', [0, 0, 0]);
  const body = u.pivot('Body', 'TorsoPitch', [0, 1.45, 0]);
  body.ball([0, 0, 0], [2.8, 2.85, 2.6], S);                                    // the round torso
  body.ball([0, 0.22, 0.04], [2.9, 1.25, 2.7], G, { euler: [-6, 0, 0] });      // sage band round the face
  body.box([0, -0.65, 1.05], [1.6, 0.62, 0.5], G, { euler: [-22, 0, 0] });      // sage chest plate
  body.box([0, -1.05, 0.85], [1.75, 0.3, 0.6], S, { euler: [-35, 0, 0] });
  body.box([-0.52, 0.08, 1.2], [0.2, 0.16, 0.1], Fe, { euler: [0, -24, 0] });   // small slots
  body.box([0.6, -0.15, 1.15], [0.2, 0.16, 0.1], Fe, { euler: [0, 28, 0] });
  body.box([0.6, 0.42, 1.12], [0.42, 0.42, 0.1], "Pink", { euler: [-12, 30, 0] });  // crew tag
  body.box([0, 0.85, 0.95], [0.5, 0.12, 0.2], Fe, { euler: [-38, 0, 0] });      // brow vent
  // the eye: dark socket, steel ring, warm lens
  body.cyl([0, 0.3, 1.36], [0.8, 0.3, 0.8], Fe, { euler: [78, 0, 0] });
  body.cyl([0, 0.31, 1.5], [0.64, 0.12, 0.64], St, { euler: [78, 0, 0] });
  body.ball([0, 0.31, 1.54], [0.46, 0.46, 0.22], 'Lamp', { euler: [-12, 0, 0], glow: true });
  const eye = u.pivot('Eye', 'Body', [0, 0.31, 1.66]);

  // reactor pack: a salmon backplate, two tall steel cylinders in salmon sleeves, a dark vent block
  body.box([0, 0.15, -1.25], [1.7, 1.9, 0.7], S);
  body.box([0, -0.05, -1.62], [0.72, 1.4, 0.2], Fe);
  body.box([0, 0.25, -1.66], [0.5, 0.2, 0.12], St);
  body.box([0, -0.85, -1.4], [1.5, 0.3, 0.7], G);
  for (const sx of [-1, 1]) {
    body.cyl([sx * 0.88, 0.0, -1.3], [0.66, 1.9, 0.66], S);                       // salmon sleeve
    body.cyl([sx * 0.88, -1.05, -1.3], [0.56, 0.3, 0.56], St);
    body.cyl([sx * 0.88, 1.75, -1.3], [0.55, 1.9, 0.55], St);                     // tall steel cylinder
    body.cyl([sx * 0.88, 1.05, -1.3], [0.6, 0.1, 0.6], S);                        // copper band
    body.cyl([sx * 0.88, 2.45, -1.3], [0.58, 0.08, 0.58], S);
    body.ball([sx * 0.88, 2.7, -1.3], [0.55, 0.32, 0.55], St);                    // dome top
  }

  // shoulders and arms
  for (const [name, sx] of [['ArmR', 1], ['ArmL', -1]]) {
    const arm = u.pivot(name, 'TorsoPitch', [sx * 1.65, 1.6, 0]);
    arm.ball([sx * 0.05, 0.1, 0], [1.3, 1.15, 1.35], G);                           // sage pauldron
    arm.ball([sx * 0.2, 0.32, 0], [1.2, 0.62, 1.4], G, { euler: [0, 0, sx * -16] });
    arm.cyl([sx * 0.12, -0.85, 0], [0.55, 1.2, 0.55], St);                         // upper arm
    arm.cyl([sx * 0.12, -1.42, 0], [0.7, 0.32, 0.7], Fe);                          // elbow
    arm.capsule([sx * 0.15, -2.05, 0.05], [1.0, 1.35, 1.05], S);                   // forearm
    arm.box([sx * 0.5, -2.0, 0.05], [0.22, 0.95, 0.8], G);                         // side plate
    arm.box([sx * 0.15, -1.75, 0.55], [0.36, 0.36, 0.16], Fe);
  }
  const gun = u.pivot('Gun', 'ArmR', [0.15, -2.75, 0.15], [-48, 0, 0]);           // rotary gun, angled forward
  gun.cyl([0, 0, 0], [0.86, 0.36, 0.86], Fe);
  for (let i = 0; i < 6; i++) {
    const a = (i / 6) * Math.PI * 2;
    gun.cyl([Math.cos(a) * 0.24, -0.75, Math.sin(a) * 0.24], [0.17, 1.4, 0.17], Fe);
  }
  gun.cyl([0, -0.75, 0], [0.32, 1.35, 0.32], 'InkBlack');
  gun.cyl([0, -0.45, 0], [0.72, 0.14, 0.72], Fe);
  gun.cyl([0, -1.3, 0], [0.7, 0.16, 0.7], Fe);
  u.pivot('Muzzle0', 'Gun', [0, -1.5, 0], [90, 0, 0]);
  const armL = u.get('ArmL');                                                     // drill spike
  armL.cyl([-0.15, -2.78, 0.05], [0.8, 0.3, 0.8], Fe);
  armL.cone([-0.15, -3.9, 0.05], [0.66, 2.0, 0.66], St, { euler: [180, 0, 0] });

  u.pivot('Mark', 'Body', [0, 3.3, -0.4]);
  Object.assign(u.rig, { hips: 'Hips', body: 'Body', torsoYaw: 'TorsoYaw', torsoPitch: 'TorsoPitch', eye: eye.name, mark: 'Mark', muzzles: ['Muzzle0'], legs });
  return u;
}
