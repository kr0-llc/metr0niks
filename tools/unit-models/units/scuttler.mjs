// Scuttler (government, ASSET-008 turn-r3): a red ball on six short red legs, a hazard band round its
// middle, a dark gunmetal belly band, one red lamp eye under a red hood in a dark face plate, a hex vent behind.
import { unit } from '../author.mjs';

export default function () {
  const u = unit({
    id: 'scuttler', name: 'Scuttler', side: 'gov', size: { metres: 2.7, axis: 'y' }, root: 'feet',
    sheet: 'art/drafts/ASSET-008/turn-r3/ASSET-008-turn-r3.jpg', preview: { side: 'left' },
  });
  const R = 'GovRed', D = 'GovDark', Gy = 'GovGrey', K = 'InkBlack';

  const hips = u.pivot('Hips', 'Root', [0, 1.3, 0]);
  hips.cyl([0, 0.02, 0], [1.75, 0.3, 1.75], D);                                  // leg ring under the ball
  hips.ball([0, -0.05, 0], [1.2, 0.5, 1.2], D);

  const legs = [];
  [40, 90, 140, -140, -90, -40].forEach((yaw, i) => {
    const name = `Leg${i}`; legs.push(name);
    const leg = u.pivot(name, 'Hips', [Math.sin(yaw * Math.PI / 180) * 0.82, 0, Math.cos(yaw * Math.PI / 180) * 0.82], [0, yaw, 0]);
    // in leg space +Z points out from the body
    leg.ball([0, 0, 0], [0.32, 0.32, 0.32], K);
    leg.link([0, 0, 0], [0, 0.22, 0.68], [0.2, 0.22], D, { shape: 'box' });     // upper strut
    leg.rod([0, 0.22, 0.68], [0.28, 0.34], 'x', K);                              // knee
    leg.link([0, 0.36, 0.8], [0, -0.82, 1.1], [0.38, 0.32], R, { shape: 'box' }); // red shin, splayed out
    leg.box([0, 0.0, 1.07], [0.16, 0.2, 0.06], K, { euler: [14, 0, 0] });        // dark tick on the shin
    leg.link([0, -0.82, 1.1], [0, -1.28, 1.16], [0.24, 0.22], D, { shape: 'box' }); // dark toe
  });

  const body = u.pivot('Body', 'Hips', [0, 1.25, 0]);
  body.ball([0, 0, 0], [2.85, 2.8, 2.85], R);                                    // the red ball
  body.cyl([0, -0.05, 0], [2.92, 0.26, 2.92], 'Hazard');                         // hazard band
  body.ball([0, -0.5, 0], [2.9, 1.5, 2.9], D);                                  // dark belly
  body.ball([0, -0.45, 0], [2.7, 2.3, 2.7], R);                                  // red underside
  // top plates and bolts
  body.box([0.68, 0.95, 0.62], [0.42, 0.42, 0.1], R, { euler: [-38, 40, 0] });
  body.box([-0.68, 0.95, 0.62], [0.42, 0.42, 0.1], R, { euler: [-38, -40, 0] });
  body.ball([0.85, 0.35, 1.0], [0.12, 0.12, 0.12], D, { mirror: true });
  body.ball([0.95, 0.35, -0.9], [0.12, 0.12, 0.12], D, { mirror: true });
  // face: red hood over the eye, dark hex plate round it and down to the belly
  body.box([0, 0.48, 1.22], [1.05, 0.4, 0.6], R, { euler: [-18, 0, 0], slot: 'trim' });
  body.box([0, -0.1, 1.28], [0.98, 0.72, 0.4], D);
  body.box([0, -0.62, 1.15], [0.62, 0.5, 0.36], D, { euler: [20, 0, 0] });
  body.box([0.52, -0.12, 1.16], [0.2, 0.6, 0.3], D, { euler: [0, 0, 12], mirror: true });
  body.cyl([0, 0.04, 1.46], [0.5, 0.1, 0.5], K, { euler: [90, 0, 0] });
  body.ball([0, 0.04, 1.5], [0.38, 0.38, 0.18], R, { glow: true });
  const eye = u.pivot('Eye', 'Body', [0, 0.04, 1.56]);
  // back: a tall hex vent
  body.box([0, -0.12, -1.3], [0.85, 1.25, 0.3], D);
  body.box([0, -0.12, -1.33], [0.55, 1.45, 0.28], D);
  body.box([0, -0.12, -1.46], [0.5, 0.82, 0.08], K);
  for (let i = 0; i < 4; i++) body.box([0, -0.42 + i * 0.2, -1.5], [0.42, 0.06, 0.04], Gy);
  body.ball([0.72, 0.42, -1.1], [0.14, 0.14, 0.1], D, { mirror: true });

  u.pivot('Mark', 'Body', [0, 2.0, 0]);
  Object.assign(u.rig, { hips: 'Hips', body: 'Body', eye: eye.name, mark: 'Mark', legs });
  return u;
}
