// ---- ASSET-055 r7 sequence layer ----
const TXT = {
  underpass: { op: 'OP 1 · FIRST LIGHT · UPLINK RAID', name: 'UNDERCITY', con: 'Full combo', cond: 'Scrap storm', tw: 'Wave 4 elsewhere' },
  'smelter-row': { op: 'FOUNDRY BELT · CONVOY', name: 'FOUNDRY BELT', con: 'Wrecking crew', cond: 'Heat wave', tw: 'Deeper insertion' },
  'freight-yard': { op: 'FOUNDRY BELT · SABOTAGE', name: 'FOUNDRY BELT', con: 'Full combo', cond: 'Reinforced', tw: 'Elite on wave 4' },
}[scene];
const TL = { fall: 0.8, dur: 0.22, frame: 1.75, op: 1.8, name: 2.15, c1: 2.6, c2: 2.75, c3: 2.9, job: 3.1, end: 4.5 };
// optional compressed variant: node capture-seq.mjs <scene> --fast uses TL scaled by 2.5/4.5 (see spec Look line)
const eo = x => 1 - Math.pow(1 - clamp(x), 3), ei = x => clamp(x) * clamp(x);
const ui = document.getElementById('ui');
ui.innerHTML = `<div id="frame" class="x" style="inset:0;box-shadow:inset 0 0 0 26px var(--paper),inset 0 0 0 34px var(--ink)"></div>
<div id="op" class="x dp out" style="left:80px;top:56px;width:1700px"><div style="font-size:48px;color:var(--amber)">${TXT.op}</div></div>
<div id="name" class="x dp out" style="left:80px;top:104px;width:1700px;transform-origin:0 60%"><div style="font-size:196px;line-height:.92;white-space:nowrap">${TXT.name}</div></div>
<div id="c1" class="x pp" style="left:84px;top:560px;width:600px;height:120px;--r:-2deg"><div style="padding:8px 20px"><span class="dp pk" style="font-size:32px">CONTRACT · SHARED</span><div style="font-size:44px;line-height:1.1">${TXT.con}</div></div></div>
<div id="c2" class="x pd" style="left:96px;top:694px;width:600px;height:130px;--r:1.5deg"><div style="padding:8px 20px"><span class="dp am" style="font-size:32px">CONDITION</span><div style="font-size:44px;line-height:1.1">${TXT.cond}</div></div></div>
<div id="c3" class="x pp" style="left:84px;top:830px;width:600px;height:130px;--r:-1deg"><div style="padding:6px 20px"><span class="dp cy" style="font-size:30px">TWIST</span><div style="font-size:44px;line-height:1.1">${TXT.tw}</div></div></div>
<div id="job" class="x dp out" style="left:90px;top:990px;width:1400px"><div style="font-size:38px;letter-spacing:.03em">Clear the waves, get to the Uplink, drop the Juggernaut, hold the zone.</div></div>
<div id="drop" class="x" style="left:1580px;top:900px;width:300px;height:80px"><div class="dp out" style="font-size:30px;text-align:right">SPACE: DROP NOW</div><div style="height:14px;border:4px solid var(--ink);border-radius:8px;background:#fff"><i style="display:block;height:100%;width:60%;background:var(--pink)"></i></div></div>`;
const $ = id => document.getElementById(id);
const E = { frame: $('frame'), op: $('op'), name: $('name'), c1: $('c1'), c2: $('c2'), c3: $('c3'), job: $('job'), drop: $('drop') };
let B = null; // breaker sprite geometry
// breaker pose over time: returns { dy, sx, sy } anchored at the foot point
function pose(t) {
  const s = (t - TL.fall) / TL.dur;
  if (s < 0) return null;
  if (s < 1) return { dy: -(B.footY + 60) * (1 - ei(s) * 0.0 - 0) * (1 - s * s), sx: 0.96, sy: 1.06, fall: s };
  const q = t - (TL.fall + TL.dur);                 // seconds since impact
  let sx = 1, sy = 1;
  if (q < 0.07) { const k = q / 0.07; sx = 1 + 0.07 * k; sy = 1 - 0.12 * k; }                  // squash
  else { const k = q - 0.07; const w = Math.exp(-k * 7) * Math.cos(k * 22); sx = 1 + 0.07 * w; sy = 1 - 0.12 * w; } // spring back, settles by ~0.6 s
  return { dy: 0, sx, sy, q };
}
function puff(x, y, r, a, col) { const gr = g.createRadialGradient(x, y, 0, x, y, r); gr.addColorStop(0, `rgba(${col},${a})`); gr.addColorStop(0.6, `rgba(${col},${a * 0.6})`); gr.addColorStop(1, `rgba(${col},0)`); g.fillStyle = gr; g.beginPath(); g.arc(x, y, r, 0, TAU); g.fill(); }
const TI = TL.fall + TL.dur; // impact time
function ring(t, front) {
  const q = (t - TI) / 1.0; if (q < 0 || q > 1) return;
  const e = eo(q * 1.4), n = 18;
  for (let i = 0; i < n; i++) {
    const th = (i / n) * TAU + rnd(i) * 0.3, sn = Math.sin(th); if ((sn >= 0) !== front) continue;
    const rx = 70 + 560 * e, x = B.footX + Math.cos(th) * rx * (0.85 + 0.3 * rnd(i + 9)), y = B.footY - 14 + sn * rx * 0.16 - 50 * q * rnd(i + 4);
    puff(x, y, 36 + 70 * e * (0.7 + 0.5 * rnd(i + 2)), 0.5 * (1 - q) * (1 - q * 0.4), '214,196,168');
  }
}
function chips(t) {
  const q = t - TI; if (q < 0 || q > 0.9) return;
  for (let i = 0; i < 26; i++) {
    const a = (rnd(i + 70) - 0.5) * 2.6, v = 380 + 520 * rnd(i + 80), vx = Math.sin(a) * v * 1.3, vy = -Math.cos(a) * v * 0.9 - 200 * rnd(i + 90);
    const x = B.footX + vx * q, y = B.footY - 10 + vy * q + 1500 * q * q; if (y > B.footY + 4) continue;
    g.save(); g.translate(x, y); g.rotate(q * 12 * (rnd(i) - 0.5)); g.fillStyle = 'rgb(48,44,58)'; g.strokeStyle = 'rgb(16,18,34)'; g.lineWidth = 1.5;
    g.globalAlpha = clamp(1.4 - q * 1.5); const w = 4 + 8 * rnd(i + 5); g.fillRect(-w / 2, -w / 3, w, w * 0.66); g.restore();
  }
  for (let i = 0; i < 10; i++) { // water streaks
    const th = (i / 10) * Math.PI + 0.1, l = 40 + 180 * eo(q * 3); g.strokeStyle = `rgba(205,222,250,${0.7 * (1 - q / 0.9)})`; g.lineWidth = 3;
    g.beginPath(); g.moveTo(B.footX + Math.cos(th) * 90 * (i % 2 ? 2 : -2) * 0.5, B.footY - 6); g.lineTo(B.footX + Math.cos(th) * (100 + l) * (i % 2 ? 1 : -1), B.footY - 10 - Math.sin(th) * l * 0.6); g.stroke();
  }
}
function renderAt(t) {
  const tt = t; // ambient runs on the same clock from 0
  // plate shake: 2 to 3 px for 0.3 s after impact (the UI overlay is not shaken)
  const q = t - TI, sh = q >= 0 && q < 0.3 ? (1 - q / 0.3) : 0;
  const ox = sh * 2.6 * Math.sin(q * 90), oy = sh * 2.2 * Math.cos(q * 77 + 1);
  g.setTransform(1, 0, 0, 1, 0, 0); g.globalAlpha = 1; g.globalCompositeOperation = 'source-over';
  g.fillStyle = '#0e1118'; g.fillRect(0, 0, W, H);
  g.setTransform(1, 0, 0, 1, ox, oy);
  g.save(); g.translate(0, 0); g.scale(1.0, 1.0);
  ambientAt(tt);
  const p = pose(t);
  if (p) {
    // contact shadow
    const sa = p.fall !== undefined ? 0.55 * p.fall * p.fall : 0.42;
    g.fillStyle = `rgba(8,10,22,${sa})`; g.beginPath(); g.ellipse(B.footX, B.footY - 6, 170 * (p.fall !== undefined ? 0.5 + 0.5 * p.fall : 1), 22, 0, 0, TAU); g.fill();
    ring(t, false);
    g.save(); g.translate(B.footX, B.footY + p.dy); g.scale(p.sx, p.sy); g.translate(-B.footX, -B.footY);
    if (p.fall !== undefined) for (let k = 3; k >= 1; k--) { g.globalAlpha = 0.14 * (4 - k) / 3; g.drawImage(img.breaker, B.x, B.y - k * 26, B.w, B.h); }
    g.globalAlpha = 1; g.drawImage(img.breaker, B.x, B.y, B.w, B.h);
    // lens flash at impact, then the faint breathing glow of r4
    g.globalCompositeOperation = 'screen';
    const fl = q >= 0 ? Math.pow(Math.max(0, 1 - q / 0.4), 1.5) : 0;
    if (fl > 0) { glow(C.lens[0], C.lens[1], 110, 'rgba(255,180,220,A)', 0.85 * fl); glow(C.lens[0], C.lens[1], 38, 'rgba(255,255,255,A)', 0.95 * fl); }
    glow(C.lens[0], C.lens[1], 34, PINK, p.fall !== undefined ? 0.1 : 0.05 + 0.04 * Math.sin(TAU * t / 4));
    g.restore(); g.globalCompositeOperation = 'source-over';
    ring(t, true); chips(t);
  }
  g.restore();
  // ---- UI overlay (DOM), staged ----
  const show = (el, a, tr) => { el.style.opacity = a; el.style.transform = tr || 'none'; };
  show(E.frame, eo((t - TL.frame) / 0.25));
  { const k = eo((t - TL.op) / 0.28); show(E.op, k, `translateX(${(-520 * (1 - k)).toFixed(1)}px)`); }
  { const k = (t - TL.name) / 0.2, a = k <= 0 ? 0 : 1, sc = 1 + 1.4 * (1 - ei(k)) * (k < 1 ? 1 : 0), pk = (t - TL.name - 0.2), kick = pk >= 0 && pk < 0.14 ? (1 - pk / 0.14) * 7 * Math.sin(pk * 120) : 0;
    show(E.name, a * clamp(k * 6), `translate(${kick.toFixed(1)}px,${(kick * 0.6).toFixed(1)}px) scale(${sc.toFixed(3)}) rotate(${(-2.5 * (1 - ei(k))).toFixed(2)}deg)`); }
  [['c1', TL.c1, '-2deg'], ['c2', TL.c2, '1.5deg'], ['c3', TL.c3, '-1deg']].forEach(([id, t0, r]) => {
    const k = (t - t0) / 0.24; const sc = k <= 0 ? 0.6 : k >= 1 ? 1 : 0.6 + 0.48 * Math.sin(k * Math.PI * 0.6) / Math.sin(Math.PI * 0.6) * 1.0 - 0.0; // overshoot then settle
    const s2 = k <= 0 ? 0.6 : k < 0.7 ? 0.6 + 0.5 * (k / 0.7) : 1.1 - 0.1 * ((k - 0.7) / 0.3); const sc2 = k >= 1 ? 1 : s2;
    show(E[id], k <= 0 ? 0 : clamp(k * 4), `rotate(${r}) scale(${sc2.toFixed(3)})`);
  });
  { const k = eo((t - TL.job) / 0.3); show(E.job, k, `translateY(${(24 * (1 - k)).toFixed(1)}px)`); show(E.drop, k, `translateY(${(24 * (1 - k)).toFixed(1)}px)`); }
}
const BJ = fetch('plates/breaker.json').then(r => r.json());
Promise.all([load('empty', `plates/${scene}-empty.jpg`), load('breaker', `plates/${scene}-breaker.png`), BJ]).then(([, , bj]) => {
  B = bj[scene]; renderAt(0); window.READY = true;
});
window.renderAt = renderAt; window.SEQ_END = TL.end;
