// Rooftop sniper (government, canon turnaround-v1): a tall thin red-and-gunmetal biped with a hammerhead
// head (red cap over a dark face with three red lamp eyes), hazard-edged shoulder pads, a ribbed spine,
// red thigh plates on thin dark shins, and a long twin-barrel rifle held low across the body.
import { unit } from '../author.mjs';

export default function () {
  const u = unit({
    id: 'rooftop-sniper', name: 'Rooftop sniper', side: 'gov', size: { metres: 5, axis: 'y' }, root: 'feet',
    sheet: 'art/characters/rooftop-sniper/canon/turnaround-v1.jpg', preview: { side: 'right' },
  });
  const R = 'GovRed', D = 'GovDark', Gy = 'GovGrey', K = 'InkBlack';

  const hips = u.pivot('Hips', 'Root', [0, 3.3, 0]);
  hips.box([0, 0, 0.05], [0.95, 0.42, 0.55], R);                                 // red pelvis plate
  hips.box([0, -0.15, 0.22], [0.42, 0.42, 0.25], R, { euler: [-10, 0, 0] });
  hips.box([0, 0.1, -0.05], [0.7, 0.35, 0.5], D);
  hips.ball([0.42, -0.1, 0], [0.32, 0.32, 0.32], D, { mirror: true });            // hip balls

  const legs = [];
  for (const [name, sx] of [['LegL', -1], ['LegR', 1]]) {
    const leg = u.pivot(name, 'Hips', [sx * 0.45, -0.15, 0]);
    legs.push(name);
    const knee = [sx * 0.1, -1.35, 0.32], ankle = [sx * 0.22, -2.85, -0.22];
    leg.link([0, 0, 0], knee, [0.3, 0.3], D);                                     // thigh strut
    leg.link([sx * 0.02, -0.15, 0.02], [sx * 0.08, -1.12, 0.3], [0.44, 0.38], R, { shape: 'capsule' }); // red thigh plate
    leg.ball(knee, [0.3, 0.3, 0.3], D);
    leg.box([knee[0], knee[1] + 0.05, knee[2] + 0.12], [0.3, 0.22, 0.16], R);     // knee cap
    leg.link(knee, ankle, [0.2, 0.26], D, { shape: 'box' });                      // shin
    leg.link([knee[0], knee[1] - 0.25, knee[2] - 0.12], [ankle[0], ankle[1] + 0.5, ankle[2] + 0.08], [0.26, 0.2], Gy, { shape: 'box' }); // calf plate
    leg.ball(ankle, [0.22, 0.22, 0.22], K);
    leg.link(ankle, [ankle[0] + sx * 0.1, -3.12, ankle[2] + 0.42], [0.14, 0.1], D, { shape: 'box' }); // front toe
    leg.link(ankle, [ankle[0] - sx * 0.12, -3.12, ankle[2] + 0.3], [0.12, 0.08], D, { shape: 'box' });
    leg.link(ankle, [ankle[0], -3.12, ankle[2] - 0.3], [0.12, 0.08], D, { shape: 'box' }); // heel spur
  }

  const body = u.pivot('Body', 'Hips', [0, 0.3, 0]);
  for (let i = 0; i < 4; i++) body.box([0, 0.15 + i * 0.2, 0], [0.42 - i * 0.02 + (i % 2) * 0.05, 0.14, 0.32], i % 2 ? Gy : D); // ribbed spine
  body.box([0, 1.05, 0.02], [0.95, 0.6, 0.5], R);                                // red chest
  body.box([0, 1.0, 0.24], [0.42, 0.34, 0.12], D, { euler: [-8, 0, 0] });         // chest vent
  body.box([0, 1.0, 0.31], [0.24, 0.1, 0.04], R, { glow: true });
  body.box([0, 0.92, -0.22], [0.8, 0.55, 0.22], R, { euler: [8, 0, 0] });         // back plate
  body.box([0, 0.92, -0.33], [0.24, 0.3, 0.06], D);
  body.box([0, 1.3, 0], [1.0, 0.2, 0.46], D);                                     // collar
  for (const sx of [-1, 1]) {
    body.box([sx * 0.66, 1.42, 0], [0.48, 0.24, 0.62], R, { euler: [0, 0, sx * -12], slot: 'trim' }); // shoulder pad
    body.box([sx * 0.8, 1.53, 0], [0.24, 0.1, 0.64], 'Hazard', { euler: [0, 0, sx * -12] }); // hazard edge on top
    body.box([sx * 0.9, 1.4, 0], [0.06, 0.2, 0.64], 'Hazard', { euler: [0, 0, sx * -12] });
    body.ball([sx * 0.28, 0.75, -0.3], [0.18, 0.18, 0.12], R, { glow: true });     // back lamps
  }
  for (let i = 0; i < 3; i++) body.cyl([0, 1.5 + i * 0.1, 0], [0.18 - i * 0.01, 0.07, 0.18], i % 2 ? Gy : D); // neck rings

  const head = u.pivot('Head', 'Body', [0, 1.86, 0.02]);
  head.box([0, 0.0, 0.06], [0.46, 0.6, 0.38], D);                                 // face block
  head.box([0, 0.4, 0.0], [0.68, 0.2, 0.8], R);                                  // red hammerhead cap
  head.box([0, 0.56, -0.02], [0.5, 0.2, 0.66], R, { slot: 'trim' });
  head.box([0, 0.38, 0.38], [0.6, 0.18, 0.05], D);
  head.cyl([0, 0.1, 0.25], [0.21, 0.06, 0.21], R, { euler: [90, 0, 0], glow: true }); // lamp eyes: two centre, one side
  head.cyl([0, -0.15, 0.25], [0.21, 0.06, 0.21], R, { euler: [90, 0, 0], glow: true });
  head.cyl([0.2, -0.03, 0.22], [0.13, 0.06, 0.13], R, { euler: [90, 0, 0], glow: true });
  head.cyl([0, 0.1, 0.23], [0.28, 0.04, 0.28], K, { euler: [90, 0, 0] });
  head.cyl([0, -0.15, 0.23], [0.28, 0.04, 0.28], K, { euler: [90, 0, 0] });
  head.box([-0.24, -0.02, 0.0], [0.1, 0.3, 0.2], Gy);                             // ear block
  const eye = u.pivot('Eye', 'Head', [0, 0.1, 0.3]);

  // rifle: held low across the body, pointing forward, down and to the left
  const gun = u.pivot('Rifle', 'Body', [0.38, 0.62, 0.36], [16, -52, 0]);
  gun.box([0, 0, 0.1], [0.16, 0.26, 1.3], D);                                    // receiver
  gun.box([0, -0.18, -0.05], [0.12, 0.3, 0.14], D, { euler: [15, 0, 0] });       // grip
  gun.box([0, -0.02, -0.75], [0.12, 0.2, 0.6], Gy);                              // stock
  gun.box([0, 0.2, 0.2], [0.1, 0.1, 0.8], K);                                    // scope
  gun.cyl([0, 0.2, 0.62], [0.13, 0.12, 0.13], K, { euler: [90, 0, 0] });
  gun.box([0.085, 0.02, 0.2], [0.02, 0.06, 0.5], R, { glow: true });             // red sight strip
  gun.rod([0, 0.05, 1.95], [0.07, 2.4], 'z', D);                                 // twin barrels
  gun.rod([0, -0.07, 1.95], [0.07, 2.4], 'z', D);
  gun.box([0, -0.01, 1.0], [0.12, 0.18, 0.5], Gy);                               // foregrip
  gun.box([0, -0.01, 3.1], [0.12, 0.22, 0.1], K);                                // muzzle brake
  u.pivot('Muzzle0', 'Rifle', [0, 0, 3.2]);

  // arms: thin dark upper arms, red forearms reaching the grip and the foregrip
  const arms = u.pivot('Arms', 'Body', [0, 0, 0]);
  const shR = [0.8, 1.3, 0], elR = [0.86, 0.75, -0.05], hR = [0.36, 0.52, 0.28];
  const shL = [-0.8, 1.3, 0], elL = [-0.62, 0.62, 0.35], hL = [-0.04, 0.22, 1.18];
  for (const [sh, el, hd] of [[shR, elR, hR], [shL, elL, hL]]) {
    arms.ball(sh, [0.24, 0.24, 0.24], K);
    arms.link(sh, el, [0.17, 0.17], D);
    arms.ball(el, [0.2, 0.2, 0.2], K);
    arms.link(el, hd, [0.26, 0.24], R, { shape: 'capsule' });
    arms.ball(hd, [0.2, 0.18, 0.22], D);
  }

  u.pivot('Mark', 'Head', [0, 0.95, 0]);
  Object.assign(u.rig, { hips: 'Hips', body: 'Body', eye: eye.name, mark: 'Mark', muzzles: ['Muzzle0'], legs });
  return u;
}
