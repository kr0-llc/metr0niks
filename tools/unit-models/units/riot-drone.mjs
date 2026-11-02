// Riot drone (government, ASSET-005 turn-r3; provisional model): a boxy red pod with a dark hood and one big
// red eye, two hazard-banded rotor rings on each side (four in all, pitched forward), claw feet underneath,
// two small red lamps low on the front. Root is the hover centre; Body is the tilt pivot.
import { unit } from '../author.mjs';

export default function () {
  const u = unit({
    id: 'riot-drone', name: 'Riot drone', side: 'gov', provisional: true, size: { metres: 5.3, axis: 'x' }, root: 'hover',
    sheet: 'art/drafts/ASSET-005/turn-r3/ASSET-005-turn-r3.jpg', preview: { side: 'right' },
  });
  const R = 'GovRed', D = 'GovDark', Gy = 'GovGrey', K = 'InkBlack', Z = 'Hazard';

  const body = u.pivot('Body', 'Root', [0, 0, 0]);
  body.box([0, 0, 0], [1.45, 1.45, 1.35], R);                                    // the pod
  body.box([0.0, 0.0, 0.0], [1.55, 1.2, 1.2], R);                                // bevelled sides
  body.box([0, 0.74, -0.05], [1.05, 0.3, 1.3], D, { slot: 'trim' });                               // dark hood on top
  body.box([0, 0.62, 0.66], [0.9, 0.22, 0.12], D, { euler: [-20, 0, 0], slot: 'trim' });
  body.box([0, -0.78, 0], [1.2, 0.2, 1.1], D);                                   // dark underside
  // the big eye
  body.cyl([0, 0.2, 0.7], [0.66, 0.12, 0.66], D, { euler: [90, 0, 0] });
  body.cyl([0, 0.2, 0.74], [0.5, 0.06, 0.5], K, { euler: [90, 0, 0] });
  body.ball([0, 0.2, 0.76], [0.4, 0.4, 0.2], R, { glow: true });
  const eye = u.pivot('Eye', 'Body', [0, 0.2, 0.86]);
  // vents and plates
  for (let i = 0; i < 3; i++) body.box([0, -0.3 - i * 0.12, 0.69], [0.42, 0.06, 0.04], K);
  body.box([0, -0.42, 0.67], [0.56, 0.42, 0.04], D);
  body.box([0.6, -0.05, 0.62], [0.16, 0.5, 0.12], D, { mirror: true });
  for (let i = 0; i < 3; i++) body.box([0.6, 0.12 - i * 0.12, 0.69], [0.1, 0.05, 0.03], K, { mirror: true });
  body.box([0, -0.05, -0.69], [0.5, 0.42, 0.04], D);                             // back vents and a grey hatch
  for (let i = 0; i < 4; i++) body.box([0, 0.1 - i * 0.1, -0.71], [0.4, 0.05, 0.03], K);
  body.box([0, -0.48, -0.69], [0.42, 0.32, 0.06], Gy);
  body.box([0.45, -0.15, -0.69], [0.16, 0.5, 0.04], Gy);
  // two small red lamps low on the front
  body.ball([0.15, -0.82, 0.48], [0.14, 0.14, 0.12], R, { glow: true, mirror: true });

  // claw feet
  for (const [sx, sz] of [[-1, 1], [1, 1], [-1, -1], [1, -1]]) {
    const top = [sx * 0.5, -0.8, sz * 0.4], knee = [sx * 0.72, -1.15, sz * 0.5], tip = [sx * 0.6, -1.55, sz * 0.48];
    body.link(top, knee, [0.14, 0.16], R, { shape: 'box' });
    body.link(knee, tip, [0.12, 0.14], D, { shape: 'box' });
  }

  // rotors: four rings of hazard segments around a hub with two blades; each Prop pivot can spin
  const rotors = [], props = [];
  [[-1, 1], [1, 1], [-1, -1], [1, -1]].forEach(([sx, sy], i) => {
    const name = `Rotor${i}`; rotors.push(name);
    const c = [sx * 1.5, sy * 0.38 + 0.02, 0.0];
    const arm = sy > 0 ? [sx * 0.75, 0.38, 0] : [sx * 0.75, -0.3, 0];
    body.link(arm, [c[0] - sx * 0.12, c[1], c[2]], [0.18, 0.22], D, { shape: 'box' }); // strut out to the hub
    const rot = u.pivot(name, 'Body', c, [4, 0, sx * 8]);                          // outer edge tipped up
    const N = 14, rad = 0.66;
    for (let k = 0; k < N; k++) {
      const a = (k / N) * 360;
      rot.box([Math.sin(a * Math.PI / 180) * rad, 0, Math.cos(a * Math.PI / 180) * rad], [2 * Math.PI * rad / N + 0.03, 0.26, 0.12], Z, { euler: [0, a, 0] });
    }
    rot.cyl([0, -0.12, 0], [1.22, 0.04, 1.22], K);                                 // inner lip
    rot.cyl([0, 0.0, 0], [0.24, 0.24, 0.24], D);                                   // hub
    const prop = u.pivot(`Prop${i}`, name, [0, 0.06, 0]); props.push(prop.name);
    prop.box([0, 0, 0], [1.2, 0.04, 0.14], Gy, { euler: [8, 0, 0] });
    prop.box([0, 0, 0], [0.14, 0.04, 1.2], Gy, { euler: [0, 0, 8] });
    prop.ball([0, 0.05, 0], [0.16, 0.12, 0.16], D);
  });

  u.pivot('Muzzle0', 'Body', [0.15, -0.85, 0.56]);
  u.pivot('Muzzle1', 'Body', [-0.15, -0.85, 0.56]);
  u.pivot('Mark', 'Body', [0, 1.5, 0]);
  Object.assign(u.rig, { body: 'Body', eye: eye.name, mark: 'Mark', muzzles: ['Muzzle0', 'Muzzle1'], rotors, props });
  return u;
}
