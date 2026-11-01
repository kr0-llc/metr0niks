// Ink Raid generator: one Hardlight Raid district from a seed, as a voxel grid plus the raid's layout
// (route, nodes, pillars and the spans they hold) for the Netsight map.
//
// This file is the web twin of unity/Assets/RaidLab/Gen/RaidGen.cs. Both use only integer maths and the same
// SplitMix64 draws in the same order, so a seed gives the same grid hash in Unity and in the browser.
// Change one, change the other, and update the hashes in tests/raid-lab/raidgen-check.mjs and RaidGenTests.cs.
//
// Layout (metres, x east, y up from the street, z south). The raid climbs the district from west to east:
//   Undercity (market shacks)  ->  Avenue under the transit deck  ->  Civic strip  ->  Government podium
//   insertion on the west edge     uplink, on-ramp up to the deck     skybridge        plaza, vault, extraction pad

export const P = {
  Street: 1, Pave: 2, Cream: 3, Stone: 4, Indigo: 5, Slate: 6, Rust: 7, Ochre: 8, AwnRed: 9, AwnTeal: 10,
  Glass: 11, Pillar: 12, Deck: 13, Rail: 14, Garden: 15, Tree: 16, NeonPink: 17, NeonCyan: 18, WinWarm: 19,
  WinCyan: 20, PadPaint: 21, Holo: 22, Vault: 23, Lane: 24, Podium: 25, Tram: 26,
};

// The ink boards' palette: cream paper, muted indigo, slate, hot pink #ff4f9a, cyan. Index = cell value.
export const RGB = [
  0x000000,
  0x9a98a8, 0xc8c2b4, 0xf1e6d0, 0xd9d6d0, 0x5a5f8a, 0x8a93a3, 0xa8674a, 0xd6a75c, 0xc8584f, 0x4f8f8a,
  0xb8d4dc, 0xbcb6aa, 0x6f6f80, 0x4a4a5a, 0x7f9a6a, 0x4f6a4a, 0xff4f9a, 0x44e0ff, 0xffc870,
  0x7ff0ff, 0xff4f9a, 0x44e0ff, 0x3e4258, 0xf1e6d0, 0xe4ded2, 0xe8e2d4,
];
export const glows = c => c === P.NeonPink || c === P.NeonCyan || c === P.WinWarm || c === P.WinCyan || c === P.PadPaint || c === P.Holo;

const M64 = (1n << 64n) - 1n;

// SplitMix64, bit for bit the same as Metr0niks.CityLab.Rng.
export class Rng {
  constructor(seed) { this.s = (BigInt(seed >>> 0) * 0x9E3779B97F4A7C15n + 0x632BE59BD9B4E019n) & M64; }
  next() {
    this.s = (this.s + 0x9E3779B97F4A7C15n) & M64;
    let z = this.s;
    z = ((z ^ (z >> 30n)) * 0xBF58476D1CE4E5B9n) & M64;
    z = ((z ^ (z >> 27n)) * 0x94D049BB133111EBn) & M64;
    return z ^ (z >> 31n);
  }
  range(lo, hiEx) { return lo + Number(this.next() % BigInt(hiEx - lo)); }
  pct(p) { return this.range(0, 100) < p; }
  pick(a) { return a[this.range(0, a.length)]; }
}

export class Grid {
  constructor(w, h, d, v) { this.W = w; this.H = h; this.D = d; this.V = v; this.cells = new Uint8Array(w * h * d); }
  idx(x, y, z) { return (y * this.D + z) * this.W + x; }
  get(x, y, z) { return x < 0 || y < 0 || z < 0 || x >= this.W || y >= this.H || z >= this.D ? 0 : this.cells[this.idx(x, y, z)]; }
  fill(x0, y0, z0, x1, y1, z1, c) {
    x0 = Math.max(0, x0); y0 = Math.max(0, y0); z0 = Math.max(0, z0);
    x1 = Math.min(this.W, x1); y1 = Math.min(this.H, y1); z1 = Math.min(this.D, z1);
    for (let y = y0; y < y1; y++) for (let z = z0; z < z1; z++) this.cells.fill(c, this.idx(x0, y, z), this.idx(x0, y, z) + Math.max(0, x1 - x0));
  }
  // FNV-1a over the size and every cell, the same as VoxelGrid.Hash(). Returned as 16 hex digits.
  hash() {
    let h = 1469598103934665603n;
    for (const v of [this.W, this.H, this.D]) { h ^= BigInt(v >>> 0); h = (h * 1099511628211n) & M64; }
    // 32-bit halves keep this fast enough for a million cells: FNV prime = 2^40 + 435
    let hi = Number(h >> 32n), lo = Number(h & 0xffffffffn);
    for (let i = 0; i < this.cells.length; i++) {
      lo = (lo ^ this.cells[i]) >>> 0;
      const l435 = lo * 435, h435 = hi * 435;
      const nlo = l435 % 4294967296, carry = Math.floor(l435 / 4294967296);
      const nhi = (h435 + carry + ((lo << 8) >>> 0)) % 4294967296;   // lo * 2^40 lands in hi as lo << 8
      lo = nlo; hi = nhi;
    }
    return hi.toString(16).padStart(8, '0') + lo.toString(16).padStart(8, '0');
  }
  countSolid() { let n = 0; for (const c of this.cells) if (c) n++; return n; }
}

export const SIZE = { L: 144, D: 144, H: 64 };   // metres
export const DECK_Y = 10, POD_Y = 14;           // top of the transit deck and of the podium
export const CLEAR = 6;                          // metres of headroom a mech needs to walk

export function generate(seed, v = 1) {
  const { L, D, H } = SIZE;
  const R = new Rng((Math.imul(seed, 31) + 7) | 0);
  const g = new Grid(L * v, H * v + 1, D * v, v);
  const markers = [], spans = [], reserved = [];
  g.fill(0, 0, 0, g.W, 1, g.D, P.Street);

  // A box in whole metres: x along, y up from the street top, z across.
  const box = (x, y, z, w, h, d, c) => g.fill(x * v, 1 + y * v, z * v, (x + w) * v, 1 + (y + h) * v, (z + d) * v, c);
  const paint = (x, z, w, d, c) => g.fill(x * v, 0, z * v, (x + w) * v, 1, (z + d) * v, c);
  const mark = (kind, x, y, z, extra) => markers.push(Object.assign({ kind, x, y, z }, extra || {}));
  const free = (x, z, w, d) => !reserved.some(r => x < r[0] + r[2] && r[0] < x + w && z < r[1] + r[3] && r[1] < z + d);
  // The first reserved rect a lot runs into (lowest x), so a lot can shrink to fit before it or jump past it.
  const blocker = (x, z, w, d) => { let b = null; for (const r of reserved) if (x < r[0] + r[2] && r[0] < x + w && z < r[1] + r[3] && r[1] < z + d && (!b || r[0] < b[0])) b = r; return b; };
  // A crown of leaves or a dome: cells whose centre is within r metres of (cx, cy, cz), in doubled integer units.
  const ball = (cx, cy, cz, r, c, upperOnly) => {
    for (let y = (upperOnly ? cy : cy - r) * v; y < (cy + r) * v; y++)
      for (let z = (cz - r) * v; z < (cz + r) * v; z++)
        for (let x = (cx - r) * v; x < (cx + r) * v; x++) {
          const dx = 2 * x + 1 - 2 * cx * v, dy = 2 * y + 1 - 2 * cy * v, dz = 2 * z + 1 - 2 * cz * v;
          if (dx * dx + dy * dy + dz * dz <= 4 * r * r * v * v) g.fill(x, 1 + y, z, x + 1, 2 + y, z + 1, c);
        }
  };
  const windows = (x, y0, z, w, d, h, c, lit) => {
    for (let y = y0 + 2; y < y0 + h - 2; y += 3)
      for (let u = x + 1; u < x + w - 1; u += 3) {
        if (R.pct(lit)) box(u, y, z, 1, 2, 1, c);
        if (R.pct(lit)) box(u, y, z + d - 1, 1, 2, 1, c);
      }
  };

  // Rows of blocks along x, split by 8 m east-west streets; every band shares them, so streets run through.
  const rows = [], streets = [];
  for (let z = 0; ;) {
    const depth = R.range(16, 25);
    if (z + depth + 8 + 14 > D) { rows.push([z, D]); break; }
    rows.push([z, z + depth]); z += depth;
    streets.push(z); z += 8;
  }
  const n = streets.length;
  const plazaSt = streets[R.range(1, n - 1)];                       // the skybridge lands here
  const insertSt = R.pct(50) ? streets[0] : streets[n - 1];
  const stairSt = streets.filter(s => s !== plazaSt && s !== insertSt)[0] ?? streets[0];   // the loud way up

  const avA = 36 + R.range(0, 9), deckX = avA + 2, deckW = 12, avB = deckX + deckW + 2;
  const podX = avB + 14 + R.range(0, 7);
  const pc = plazaSt + 4;                                           // plaza centre line

  // ---- Undercity: shacks two deep on every row, awnings and neon on the street faces.
  const shackWalls = [P.Cream, P.Rust, P.Ochre, P.Slate, P.Cream];
  for (const [z0, z1] of rows) {
    const halves = z1 - z0 >= 16 ? [[z0, (z0 + z1) >> 1, -1], [(z0 + z1) >> 1, z1, 1]] : [[z0, z1, 0]];
    for (const [a, b, face] of halves)
      for (let x = 0; x < avA - 4;) {
        const w = Math.min(R.range(5, 11), avA - x), h = R.range(5, 15);
        const wall = R.pick(shackWalls);
        box(x, 0, a, w, h, b - a, wall);
        box(x, h, a, w, 1, b - a, R.pick([P.Slate, P.Slate, P.Rust, P.AwnTeal]));
        windows(x, 0, a, w, b - a, h, P.WinWarm, 30);
        const fz = face < 0 ? a - 2 : b, streetSide = face < 0 ? a > 0 : face > 0 ? b < D : false;
        if (streetSide && R.pct(55)) box(x + 1, 3, fz, w - 2, 1, 2, R.pick([P.AwnRed, P.AwnTeal]));
        if (streetSide && R.pct(25)) box(x + w - 1, 5, face < 0 ? a - 1 : b, 1, R.range(3, 7), 1, R.pick([P.NeonPink, P.NeonCyan]));
        if (R.pct(30)) box(x + 1, h + 1, a + 1, 2, 2, 2, R.pick([P.Rail, P.Rust]));   // tank or AC unit
        x += w + (R.pct(20) ? 2 : 0);
      }
  }

  // ---- The avenue and the transit deck on paired pillars every 12 m; each pair holds the spans either side.
  for (let z = 0; z < D; z += 6) paint(avA + 7, z, 1, 3, P.Lane);
  box(deckX, DECK_Y - 2, 0, deckW, 2, D, P.Deck);
  box(deckX + 3, DECK_Y - 1, 0, 1, 1, D, P.Rail);
  box(deckX + deckW - 4, DECK_Y - 1, 0, 1, 1, D, P.Rail);
  const pillarZ = [];
  for (let z = 6; z < D - 2; z += 12) {
    box(deckX + 1, 0, z, 2, DECK_Y - 3, 2, P.Pillar);
    box(deckX + deckW - 3, 0, z, 2, DECK_Y - 3, 2, P.Pillar);
    box(deckX, DECK_Y - 3, z - 1, deckW, 1, 4, P.Pillar);
    pillarZ.push(z);
  }
  for (let i = 0; i <= pillarZ.length; i++) {
    const z0 = i === 0 ? 0 : pillarZ[i - 1] + 1, z1 = i === pillarZ.length ? D : pillarZ[i] + 1;
    spans.push({ x: deckX, z0, z1, y: DECK_Y, w: deckW });
  }
  pillarZ.forEach((z, i) => {
    mark('pillar', deckX + 2, 0, z + 1, { holds: [i, i + 1] });
    mark('pillar', deckX + deckW - 2, 0, z + 1, { holds: [i, i + 1] });
  });
  const tz = R.range(0, D - 40);
  for (let k = 0; k < 2; k++) {                                     // a parked tram, two cars
    box(deckX + 2, DECK_Y, tz + k * 20, 4, 4, 18, P.Tram);
    box(deckX + 2, DECK_Y + 2, tz + k * 20 + 1, 4, 1, 16, P.WinCyan);
  }

  // On-ramp beside the avenue, up to the deck's east edge, 1 m up for every 2 m along.
  let rz = R.range(4, D - 2 * DECK_Y - 8);
  // keep the ramp clear of the skybridge over the plaza street (its slab leaves too little headroom over the steps)
  if (rz < plazaSt + 10 && plazaSt - 2 < rz + 2 * DECK_Y + 4) rz = plazaSt + 10 + 2 * DECK_Y + 4 <= D - 4 ? plazaSt + 10 : plazaSt - 2 - 2 * DECK_Y - 4;
  for (let i = 0; i < DECK_Y; i++) box(avB, 0, rz + 2 * i, 6, i + 1, 2, P.Pave);
  box(avB, 0, rz + 2 * DECK_Y, 6, DECK_Y, 4, P.Pave);
  box(avB - 2, DECK_Y - 2, rz + 2 * DECK_Y, 2, 2, 4, P.Deck);
  reserved.push([avB, rz, 6, 2 * DECK_Y + 4]);

  // Deck parapets, open where the ramp and the skybridge join.
  for (let z = 0; z < D; z++) {
    box(deckX, DECK_Y, z, 1, 1, 1, P.Rail);
    const gap = (z >= rz + 2 * DECK_Y && z < rz + 2 * DECK_Y + 4) || (z >= plazaSt && z < plazaSt + 8);
    if (!gap) box(deckX + deckW - 1, DECK_Y, z, 1, 1, 1, P.Rail);
  }

  // ---- Skybridge from the deck to the podium over the plaza street, flat, then 4 steps up to the podium.
  for (let x = deckX + deckW; x < podX; x++) {
    const top = DECK_Y + (x < podX - 8 ? 0 : Math.min(4, ((x - (podX - 8)) >> 1) + 1));
    box(x, top - 2, plazaSt, 1, 2, 8, P.Deck);
  }

  // ---- Civic strip: mid-rise offices between the avenue and the podium wall.
  for (const [z0, z1] of rows)
    for (let x = avB; x < podX - 4;) {
      const w = Math.min(R.range(6, 12), podX - x);
      if (free(x, z0, w, z1 - z0) && R.pct(85)) {
        const h = R.range(12, 25), wall = R.pick([P.Slate, P.Indigo, P.Stone]);
        box(x, 0, z0, w, h, z1 - z0, wall);
        box(x, h, z0, w, 1, z1 - z0, P.Stone);
        windows(x, 0, z0, w, z1 - z0, h, P.WinCyan, 35);
        if (R.pct(30)) mark('camera', x, Math.min(h, 8), z0);
      }
      x += w;
    }

  // ---- The government podium, with a grand stair cut into its west face on another street.
  box(podX, 0, 0, L - podX, POD_Y, D, P.Podium);
  for (let i = 0; i < POD_Y; i++) box(podX + 2 * i, i + 1, stairSt, 2, POD_Y - i - 1, 8, 0);
  mark('turret', podX + 2 * POD_Y + 1, POD_Y, stairSt - 2);
  mark('turret', podX + 2 * POD_Y + 1, POD_Y, stairSt + 9);

  // Plaza with the hologram plinth (an uplink), the vault tower east of it, and the extraction pad on the far edge.
  const plX = podX, plZ = Math.max(2, Math.min(D - 38, pc - 18)), plW = 36, plD = 36;
  reserved.push([plX, plZ, plW, plD], [podX, stairSt - 1, 2 * POD_Y + 2, 10]);
  for (let x = plX + 2; x < plX + plW - 2; x++) { box(x, POD_Y - 1, plZ + 2, 1, 1, 1, P.Lane); box(x, POD_Y - 1, plZ + plD - 3, 1, 1, 1, P.Lane); }
  const hx = plX + 18;
  box(hx - 4, POD_Y, pc - 4, 8, 1, 8, P.Stone);
  box(hx - 3, POD_Y + 1, pc - 3, 6, 1, 6, P.Holo);
  box(hx - 3, POD_Y + 5, pc, 6, 4, 1, P.Holo);
  mark('uplink', hx, POD_Y + 1, pc);
  mark('turret', plX + 2, POD_Y, plZ + 2); mark('turret', plX + plW - 3, POD_Y, plZ + plD - 3);
  // Cover in the plaza: waist-high planters and barriers either side of the approach, the fight happens here.
  for (let i = 0; i < 4; i++)
    for (const side of [-1, 1]) {
      if (!R.pct(75)) continue;
      const cx = plX + 4 + 8 * i + R.range(0, 3), cz = pc + side * R.range(7, 13), big = R.pct(40);
      if (Math.abs(cx - hx) < 7 && Math.abs(cz - pc) < 7) continue;
      box(cx, POD_Y, cz, big ? 4 : 3, big ? 3 : 2, big ? 2 : 3, big ? P.Stone : P.Garden);
      if (!big && R.pct(60)) ball(cx + 1, POD_Y + 4, cz + 1, 2, P.Tree);
    }

  const vx = plX + plW, vH = R.range(40, 57), vz = Math.max(0, Math.min(D - 20, pc - 10));
  box(vx, POD_Y, vz, 20, vH - POD_Y, 20, P.Cream);
  for (let y = POD_Y + 6; y < vH - 2; y += 6) box(vx - 1, y, vz - 1, 22, 1, 22, P.Indigo);   // ink bands
  box(vx + 4, vH, vz + 4, 12, 3, 12, P.Stone);
  box(vx + 9, vH + 3, vz + 9, 2, Math.min(6, H - vH - 4), 2, P.Rail);                        // mast
  box(vx, POD_Y, pc - 3, 1, 8, 6, P.Vault);
  box(vx - 1, POD_Y + 3, pc + 4, 1, 1, 1, P.NeonCyan);                                       // biometric scanner
  mark('vault', vx - 1, POD_Y, pc);
  reserved.push([vx, vz, 20, 20]);

  const padZ = insertSt === streets[0] ? D - 22 : 6, padX = L - 20;
  for (let x = padX; x < padX + 16; x++) for (let z = padZ; z < padZ + 16; z++) {
    const e = x === padX + 1 || x === padX + 14 || z === padZ + 1 || z === padZ + 14;
    const h = (x === padX + 5 || x === padX + 10) && z >= padZ + 4 && z < padZ + 12 || (z === padZ + 7 || z === padZ + 8) && x > padX + 5 && x < padX + 10;
    if ((e && x > padX && x < padX + 15 && z > padZ && z < padZ + 15) || h) box(x, POD_Y - 1, z, 1, 1, 1, P.PadPaint);
  }
  for (const [bx, bz] of [[0, 0], [15, 0], [0, 15], [15, 15]]) box(padX + bx, POD_Y, padZ + bz, 1, 2, 1, P.NeonPink);
  mark('extract', padX + 8, POD_Y, padZ + 8);
  reserved.push([padX - 2, padZ - 2, 20, 20]);
  // A walkway from the plaza, past the vault's west face, along to the pad, kept clear of towers.
  const wz0 = Math.min(pc, padZ), wz1 = Math.max(pc, padZ + 16);
  reserved.push([vx - 8, wz0, 8, wz1 - wz0], [vx - 8, padZ, padX - vx + 8, 16]);

  // Podium towers on the rows, with 8 m walkways between them, rooftop gardens and glass skywalks.
  const towerWalls = [P.Stone, P.Cream, P.Indigo, P.Glass];
  for (const [z0, z1] of rows) {
    let prev = null;
    for (let x = podX + 2; x < L - 6;) {
      let w = Math.min(R.range(14, 23), L - x);
      const d = z1 - z0, bl = blocker(x, z0, w, d);
      if (bl && bl[0] - x < 12) { x = bl[0] + bl[2] + 2; prev = null; continue; }
      if (bl) w = bl[0] - x - 2;
      if (!R.pct(85)) { x += w + 8; prev = null; continue; }
      const h = Math.min(R.range(POD_Y + 10, POD_Y + 41), H - 4), wall = R.pick(towerWalls);
      const set = h - POD_Y > 18 ? POD_Y + Math.floor((h - POD_Y) * 3 / 5) : h;
      box(x, POD_Y, z0, w, set - POD_Y, d, wall);
      if (set < h) box(x + 2, set, z0 + 2, w - 4, h - set, d - 4, wall);
      windows(x, POD_Y, z0, w, d, set - POD_Y, wall === P.Glass ? P.WinWarm : P.WinCyan, 40);
      const rx = set < h ? x + 2 : x, rzz = set < h ? z0 + 2 : z0, rw = set < h ? w - 4 : w, rd = set < h ? d - 4 : d;
      const roof = R.range(0, 4);
      if (roof === 0) {                                               // rooftop garden: beds and trees
        box(rx + 1, h, rzz + 1, rw - 2, 1, rd - 2, P.Garden);
        for (let t = 0; t < 2; t++) { const ex = rx + 3 + R.range(0, Math.max(1, rw - 6)), ez = rzz + 3 + R.range(0, Math.max(1, rd - 6)); box(ex, h + 1, ez, 1, 2, 1, P.Rust); ball(ex, h + 4, ez, 2, P.Tree); }
      } else if (roof === 1 && rw >= 10 && rd >= 10) ball(rx + (rw >> 1), h, rzz + (rd >> 1), 4, P.Glass, true);   // glass dome
      else if (roof === 2) box(rx + 2, h, rzz + 2, 3, 4, 3, P.Rail);
      if (prev && prev.x1 + 8 === x && R.pct(60)) {                   // a glass skywalk over the walkway
        const sy = Math.min(prev.h, h) - R.range(4, 9);
        if (sy > POD_Y + 6) { box(prev.x1, sy, z0 + (d >> 1) - 2, 8, 2, 4, P.Glass); mark('glass', prev.x1 + 4, sy, z0 + (d >> 1)); }
      }
      prev = { x1: x + w, h: set };
      x += w + 8;
    }
  }

  // ---- The raid: insertion, uplinks, patrols and the route the Netsight map draws.
  const ix = 1, iz = insertSt + 4;
  mark('insert', ix, 0, iz);
  mark('uplink', avA + 7, 0, iz);
  mark('patrol', avA - 10, 0, iz); mark('patrol', avA + 7, 0, rz - 4);
  mark('patrol', deckX + 8, DECK_Y, pc); mark('patrol', hx + 6, POD_Y, pc + 8);
  mark('turret', deckX + deckW - 2, DECK_Y, rz + 2 * DECK_Y + 6);
  const route = [[ix, 0, iz], [avA + 7, 0, iz], [avA + 7, 0, rz + 1], [avB - 1, 0, rz + 1], [avB + 3, DECK_Y, rz + 2 * DECK_Y + 2],
    [deckX + 9, DECK_Y, rz + 2 * DECK_Y + 2], [deckX + 9, DECK_Y, pc], [podX + 1, POD_Y, pc], [hx - 6, POD_Y, pc], [vx - 2, POD_Y, pc],
    [vx - 4, POD_Y, padZ + 8], [padX + 8, POD_Y, padZ + 8]];

  return { seed, v, grid: g, markers, spans, route, stairTop: [podX + 2 * POD_Y + 2, POD_Y, stairSt + 4], stairFoot: [podX - 2, 0, stairSt + 4], tiers: { street: 0, deck: DECK_Y, podium: POD_Y }, bands: { avA, deckX, deckW, avB, podX } };
}

// Mech walk test: breadth-first over standable cells (solid below, CLEAR m of air above), one metre up per step,
// any drop up to 4 m. Returns the set of reached cells as a Uint8Array over the grid.
export function walkable(g, from) {
  const v = g.V, clear = CLEAR * v, maxDrop = 4 * v;
  const seen = new Uint8Array(g.W * g.H * g.D);
  const stand = (x, y, z) => g.get(x, y - 1, z) !== 0 && (() => { for (let k = 0; k < clear; k++) if (g.get(x, y + k, z) !== 0) return false; return true; })();
  const q = [];
  const sx = from[0] * v, sz = from[2] * v;
  for (let y = 1; y < g.H; y++) if (stand(sx, y, sz)) { q.push(sx, y, sz); seen[g.idx(sx, y, sz)] = 1; break; }
  for (let i = 0; i < q.length; i += 3) {
    const x = q[i], y = q[i + 1], z = q[i + 2];
    for (const [dx, dz] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
      const nx = x + dx, nz = z + dz;
      if (nx < 0 || nz < 0 || nx >= g.W || nz >= g.D) continue;
      for (let ny = Math.min(g.H - 1, y + v); ny >= Math.max(1, y - maxDrop); ny--) {
        if (!stand(nx, ny, nz)) continue;
        const k = g.idx(nx, ny, nz);
        if (!seen[k]) { seen[k] = 1; q.push(nx, ny, nz); }
        break;
      }
    }
  }
  return seen;
}

// True if a reached cell stands within r metres (in x and z) of the point, at the point's height (+-1 m).
export function reaches(g, seen, p, r = 2) {
  const v = g.V;
  for (let y = (p[1] - 1) * v + 1; y <= (p[1] + 1) * v + 1; y++)
    for (let z = (p[2] - r) * v; z <= (p[2] + r) * v; z++)
      for (let x = (p[0] - r) * v; x <= (p[0] + r) * v; x++)
        if (x >= 0 && y >= 0 && z >= 0 && x < g.W && y < g.H && z < g.D && seen[g.idx(x, y, z)]) return true;
  return false;
}
