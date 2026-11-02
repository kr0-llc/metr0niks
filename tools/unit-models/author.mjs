// Authoring helpers for the unit part trees. Each unit source in units/<id>.mjs builds its tree with these,
// and build.mjs scales it to the style-guide size and writes the JSON the Unity builder and the renderer read.

/** Start a unit. opts: id, name, side, size {metres, axis}, root, provisional, sheet, preview. */
export function unit(opts) {
  const u = { ...opts, rig: {}, pivots: [] };
  const byName = {};
  /** Add a pivot (an empty transform that holds parts). Returns a handle with shape adders. */
  u.pivot = (name, parent = 'Root', pos = [0, 0, 0], euler) => {
    const p = { name, parent: parent === 'Root' ? undefined : parent, pos, euler, parts: [] };
    u.pivots.push(p); byName[name] = p;
    return handle(p);
  };
  u.get = name => handle(byName[name]);
  return u;
}

function handle(p) {
  const add = shape => (pos, size, paint, o = {}) => {
    const part = { shape, pos, size, paint };
    if (o.euler) part.euler = o.euler;
    if (o.glow) part.glow = true;
    if (o.slot) part.slot = o.slot;
    p.parts.push(part);
    if (o.mirror) p.parts.push({ ...part, pos: [-pos[0], pos[1], pos[2]], ...(o.euler ? { euler: [o.euler[0], -o.euler[1], -o.euler[2]] } : {}) });
    return h;
  };
  const h = {
    name: p.name,
    /** A cyl, capsule or box from point a to point b (its local Y runs a to b); size is [width, depth]. */
    link: (a, b, [wd, dp = wd], paint, o = {}) => {
      const v = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], L = Math.hypot(...v);
      const ex = Math.acos(Math.max(-1, Math.min(1, v[1] / L))) * 180 / Math.PI, ey = Math.atan2(v[0], v[2]) * 180 / Math.PI;
      const mid = [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2, (a[2] + b[2]) / 2];
      const len = (o.shape || 'cyl') === 'capsule' ? L + wd : L;
      return add(o.shape || 'cyl')(mid, [wd, len, dp], paint, { ...o, euler: [ex, ey, 0] });
    },
    box: add('box'), ball: add('ball'), cyl: add('cyl'), cone: add('cone'), capsule: add('capsule'),
    /** A cylinder lying along X (axis = 'x') or Z (axis = 'z'); size is [diameter, length]. */
    rod: (pos, [d, len], axis, paint, o = {}) => add('cyl')(pos, [d, len, d], paint, { ...o, euler: axis === 'x' ? [0, 0, 90] : axis === 'z' ? [90, 0, 0] : o.euler }),
  };
  return h;
}

const r3 = v => Math.round(v * 1000) / 1000;
const sc = (v, k) => v.map(x => r3(x * k));

/** Scale every position and size by k, round to millimetres and drop the authoring helpers. */
export function finish(u, k) {
  const out = { id: u.id, name: u.name, side: u.side };
  if (u.provisional) out.provisional = true;
  Object.assign(out, { sheet: u.sheet, size: u.size, root: u.root });
  if (u.preview) out.preview = u.preview;
  out.rig = u.rig;
  out.pivots = u.pivots.map(p => {
    const q = { name: p.name };
    if (p.parent) q.parent = p.parent;
    q.pos = sc(p.pos, k);
    if (p.euler) q.euler = p.euler.map(r3);
    q.parts = p.parts.map(part => {
      const o = { shape: part.shape, pos: sc(part.pos, k), size: sc(part.size, k) };
      if (part.euler) o.euler = part.euler.map(r3);
      o.paint = part.paint;
      if (part.glow) o.glow = true;
      if (part.slot) o.slot = part.slot;
      return o;
    });
    return q;
  });
  return out;
}

/** JSON with one part per line, so a diff shows which part moved. */
export function stringify(u) {
  const lines = JSON.stringify({ ...u, pivots: '__P__' }, null, 2).split('\n');
  const piv = u.pivots.map(p => {
    const head = { ...p }; delete head.parts;
    const h = JSON.stringify(head).slice(0, -1);
    const parts = p.parts.map(x => '        ' + JSON.stringify(x)).join(',\n');
    return `    ${h},\n      "parts": [\n${parts}${parts ? '\n' : ''}      ]\n    }`;
  }).join(',\n');
  return lines.join('\n').replace('"__P__"', `[\n${piv}\n  ]`) + '\n';
}
