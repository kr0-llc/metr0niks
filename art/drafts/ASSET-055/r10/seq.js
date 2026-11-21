// ---- ASSET-055 r8 sequence layer: every beat, easing and value comes from game/<scene>/sequence.json (the build follows the same file) ----
const VARIANT = new URLSearchParams(location.search).get('v') || 'review';
let SEQ = null, V = null, TXT = null, TIMELINE = [];
const EASE = { linear: x => x, outCubic: x => 1 - Math.pow(1 - x, 3), inQuad: x => x * x };
const eo = EASE.outCubic, ei = EASE.inQuad;
function keyEval(spec, k) {                       // spec = { keys: [[x, v], ...], ease }
  const ks = spec.keys, ez = EASE[spec.ease || 'linear'];
  if (k <= ks[0][0]) return ks[0][1]; if (k >= ks[ks.length - 1][0]) return ks[ks.length - 1][1];
  for (let i = 1; i < ks.length; i++) if (k <= ks[i][0]) { const a = ks[i - 1], b = ks[i], u = ez((k - a[0]) / (b[0] - a[0])); return a[1] + (b[1] - a[1]) * u; }
}
const ui = document.getElementById('ui');
const esc = s => s.replace(/&/g, '&amp;').replace(/</g, '&lt;');
function buildUi() {
  const T = SEQ.text, cc = T.cards;
  ui.innerHTML = `<div id="frame" class="x" style="inset:0;box-shadow:inset 0 0 0 26px var(--paper),inset 0 0 0 34px var(--ink)"></div>
<div id="op" class="x dp out" style="left:80px;top:56px;width:1700px"><div style="font-size:48px;color:var(--amber)">${esc(T.op)}</div></div>
<div id="name" class="x dp out" style="left:80px;top:104px;width:1700px;transform-origin:0 60%"><div style="font-size:196px;line-height:.92;white-space:nowrap">${esc(T.name)}</div></div>
<div id="card1" class="x pp" style="left:84px;top:560px;width:600px;height:120px"><div style="padding:8px 20px"><span class="dp pk" style="font-size:32px">${esc(cc[0].head)}</span><div style="font-size:44px;line-height:1.1">${esc(cc[0].value)}</div></div></div>
<div id="card2" class="x pd" style="left:96px;top:694px;width:600px;height:130px"><div style="padding:8px 20px"><span class="dp am" style="font-size:32px">${esc(cc[1].head)}</span><div style="font-size:44px;line-height:1.1">${esc(cc[1].value)}</div></div></div>
<div id="card3" class="x pp" style="left:84px;top:830px;width:600px;height:130px"><div style="padding:6px 20px"><span class="dp cy" style="font-size:30px">${esc(cc[2].head)}</span><div style="font-size:44px;line-height:1.1">${esc(cc[2].value)}</div></div></div>
<div id="job" class="x dp out" style="left:90px;top:990px;width:1400px"><div style="font-size:38px;letter-spacing:.03em">${esc(T.job)}</div></div>
<div id="drop" class="x" style="left:1440px;top:900px;width:440px;height:80px"><div class="dp out" style="font-size:30px;text-align:right">${esc(T.dropButton)}</div><div style="height:14px;border:4px solid var(--ink);border-radius:8px;background:#fff"><i id="bar" style="display:block;height:100%;width:0%;background:var(--pink)"></i></div></div>`;
}
let B = null, FALL = null, TI = 0;
const FX = () => SEQ.beats;
// breaker pose over time, from beats.fall / beats.impactSquash
function pose(t) {
  const s = (t - FALL.start) / FALL.dur;
  if (s < 0) return null;
  if (s < 1) { const f = FX().fall; return { dy: -(B.footY + 60) * (1 - ei(s)), sx: f.stretch.sx, sy: f.stretch.sy, fall: s }; }
  const q = t - TI, sq = FX().impactSquash.phase1;
  let sx = 1, sy = 1;
  if (q < sq.dur) { const k = q / sq.dur; sx = 1 + (sq.sx[1] - 1) * k; sy = 1 + (sq.sy[1] - 1) * k; }
  else { const k = q - sq.dur; const w = Math.exp(-k * 7) * Math.cos(k * 22); sx = 1 + 0.07 * w; sy = 1 - 0.12 * w; }
  return { dy: 0, sx, sy, q };
}
function puff(x, y, r, a, col) { const gr = g.createRadialGradient(x, y, 0, x, y, r); gr.addColorStop(0, `rgba(${col},${a})`); gr.addColorStop(0.6, `rgba(${col},${a * 0.6})`); gr.addColorStop(1, `rgba(${col},0)`); g.fillStyle = gr; g.beginPath(); g.arc(x, y, r, 0, TAU); g.fill(); }
function ring(t, front) {
  const d = FX().dustRing, q = (t - TI) / d.dur; if (q < 0 || q > 1) return;
  const e = eo(Math.min(1, q * 1.4)), n = d.puffs, r0 = d.radiusPx.from, r1 = d.radiusPx.to - d.radiusPx.from;
  for (let i = 0; i < n; i++) {
    const th = (i / n) * TAU + rnd(i) * 0.3, sn = Math.sin(th); if ((sn >= 0) !== front) continue;
    const rx = r0 + r1 * e, x = B.footX + Math.cos(th) * rx * (0.85 + 0.3 * rnd(i + 9)), y = B.footY - 14 + sn * rx * d.ellipseSquashY - 50 * q * rnd(i + 4);
    puff(x, y, 36 + 70 * e * (0.7 + 0.5 * rnd(i + 2)), 0.5 * (1 - q) * (1 - q * 0.4), d.color);
  }
}
function restLayer(t) {   // the canon panel's own pixels between the Breaker's limbs: the landed frame is the concept again
  if (!img.rest) return; const a = Math.min(1, Math.max(0, (t - TI + 0.02) / 0.08)); if (a <= 0) return;
  g.globalAlpha = a; g.drawImage(img.rest, RESTBOX.x, RESTBOX.y, RESTBOX.w, RESTBOX.h); g.globalAlpha = 1;
}
function dustLayer(t) {   // the painted landing dust from the canon panel: bursts out from the feet at impact, then settles
  const q = t - TI; if (q < 0 || !img.dust) return;
  const D = DUSTBOX, k = Math.min(1, q / 0.2), sc = 0.5 + 0.5 * eo(k), a = Math.min(1, q / 0.06) * (1 - 0.35 * Math.min(1, Math.max(0, (q - 0.8) / 1.4)));
  g.save(); g.globalAlpha = a; g.translate(B.footX, B.footY); g.scale(sc, 0.6 + 0.4 * eo(k)); g.translate(-B.footX, -B.footY);
  g.drawImage(img.dust, D.x, D.y, D.w, D.h); g.restore(); g.globalAlpha = 1;
}
function chips(t) {
  const q = t - TI; if (q < 0 || q > 0.9) return;
  for (let i = 0; i < 26; i++) {
    const a = (rnd(i + 70) - 0.5) * 2.6, v = 380 + 520 * rnd(i + 80), vx = Math.sin(a) * v * 1.3, vy = -Math.cos(a) * v * 0.9 - 200 * rnd(i + 90);
    const x = B.footX + vx * q, y = B.footY - 10 + vy * q + 1500 * q * q; if (y > B.footY + 4) continue;
    g.save(); g.translate(x, y); g.rotate(q * 12 * (rnd(i) - 0.5)); g.fillStyle = 'rgb(48,44,58)'; g.strokeStyle = 'rgb(16,18,34)'; g.lineWidth = 1.5;
    g.globalAlpha = clamp(1.4 - q * 1.5); const w = 4 + 8 * rnd(i + 5); g.fillRect(-w / 2, -w / 3, w, w * 0.66); g.restore();
  }
  for (let i = 0; i < 10; i++) {
    const th = (i / 10) * Math.PI + 0.1, l = 40 + 180 * eo(q * 3); g.strokeStyle = `rgba(205,222,250,${0.7 * (1 - q / 0.9)})`; g.lineWidth = 3;
    g.beginPath(); g.moveTo(B.footX + Math.cos(th) * 90 * (i % 2 ? 2 : -2) * 0.5, B.footY - 6); g.lineTo(B.footX + Math.cos(th) * (100 + l) * (i % 2 ? 1 : -1), B.footY - 10 - Math.sin(th) * l * 0.6); g.stroke();
  }
}
function renderAt(t) {
  const sk = FX().plateShake, q = t - TI, sh = q >= 0 && q < sk.dur ? (1 - q / sk.dur) : 0;
  const ox = sh * sk.ampPx[0] * Math.sin(q * 90), oy = sh * sk.ampPx[1] * Math.cos(q * 77 + 1);
  g.setTransform(1, 0, 0, 1, 0, 0); g.globalAlpha = 1; g.globalCompositeOperation = 'source-over';
  g.fillStyle = '#0e1118'; g.fillRect(0, 0, W, H);
  const ps = SEQ.plate.scale;
  // plate, ambient and the Breaker live in the shaken, 1.015x scaled layer (no dark edge shows)
  BASE = [ps, 0, 0, ps, 960 * (1 - ps) + ox, 540 * (1 - ps) + oy]; g.setTransform(...BASE);
  ambientAt(t);
  g.save(); const cr = SEQ.clip.rect; g.beginPath(); g.rect(cr[0], cr[1], cr[2] - cr[0], cr[3] - cr[1]); g.clip();   // fx never reach the dark band under the picture
  const p = pose(t);
  if (p) {
    const sa = p.fall !== undefined ? 0.55 * p.fall * p.fall : 0.42;
    g.fillStyle = `rgba(8,10,22,${sa})`; g.beginPath(); g.ellipse(B.footX, B.footY - 6, 170 * (p.fall !== undefined ? 0.5 + 0.5 * p.fall : 1), 22, 0, 0, TAU); g.fill();
    ring(t, false); restLayer(t); dustLayer(t);
    g.save(); g.translate(B.footX, B.footY + p.dy); g.scale(p.sx, p.sy); g.translate(-B.footX, -B.footY);
    if (p.fall !== undefined) for (let k = 3; k >= 1; k--) { g.globalAlpha = 0.14 * (4 - k) / 3; g.drawImage(img.breaker, B.x, B.y - k * 26, B.w, B.h); }
    g.globalAlpha = 1; g.drawImage(img.breaker, B.x, B.y, B.w, B.h);
    g.globalCompositeOperation = 'screen';
    const lf = FX().lensFlash, fl = q >= 0 ? Math.pow(Math.max(0, 1 - q / lf.dur), 1.5) : 0, L = SEQ.breaker.lensPoint;
    if (fl > 0) { glow(L[0], L[1], lf.outer.radiusPx, 'rgba(255,180,220,A)', lf.outer.alpha.startsWith('0.85') ? 0.85 * fl : fl); glow(L[0], L[1], lf.inner.radiusPx, 'rgba(255,255,255,A)', 0.95 * fl); }
    glow(L[0], L[1], 34, PINK, p.fall !== undefined ? 0.1 : 0.05 + 0.04 * Math.sin(TAU * t / 4));
    g.restore(); g.globalCompositeOperation = 'source-over';
    ring(t, true); chips(t);
  }
  g.restore(); g.setTransform(1, 0, 0, 1, 0, 0);
  if (SEQ.darkness && t < TI) {   // dark reveal: night until the impact
    const D = SEQ.darkness; g.fillStyle = D.color; g.fillRect(0, 0, W, H); g.globalCompositeOperation = 'screen';
    D.lamps.forEach(([x, y, r]) => glow(x, y, r * D.lampGlow.radiusScale, D.lampGlow.colour, D.lampGlow.alpha));
    D.signs.forEach(([x0, y0, x1, y1, col]) => glow((x0 + x1) / 2, (y0 + y1) / 2, D.signGlow.radiusPx, col === 'cyan' ? CYAN : PINK, D.signGlow.alpha));
    g.globalCompositeOperation = 'source-over';
  }
  // ---- UI layers from the timeline (DOM, not shaken) ----
  TIMELINE.forEach(l => {
    const el = document.getElementById(l.id), k = (t - l.start) / l.dur;
    if (k <= 0) { el.style.opacity = 0; return; }
    const kc = Math.min(1, k), P = l.props;
    const op = P.opacity ? keyEval(P.opacity, kc) : 1, x = P.x ? keyEval(P.x, kc) : 0, y = P.y ? keyEval(P.y, kc) : 0;
    const sc = P.scale ? keyEval(P.scale, kc) : 1, rot = (l.restRotDeg || 0) + (P.rot ? keyEval(P.rot, kc) : 0);
    let kx = 0, ky = 0;
    if (l.kick) { const pk = t - l.start - l.kick.after; if (pk >= 0 && pk < l.kick.dur) { const a = (1 - pk / l.kick.dur) * l.kick.ampPx * Math.sin(pk * l.kick.freqRad); kx = a; ky = a * l.kick.yFactor; } }
    el.style.opacity = op; el.style.transform = `translate(${(x + kx).toFixed(1)}px,${(y + ky).toFixed(1)}px) rotate(${rot.toFixed(2)}deg) scale(${sc.toFixed(3)})`;
  });
  const bar = document.getElementById('bar'); if (bar) bar.style.width = (100 * Math.min(1, t / V.duration)).toFixed(1) + '%';
}
function renderAmbient(t) { BASE = [1, 0, 0, 1, 0, 0]; g.setTransform(1, 0, 0, 1, 0, 0); g.globalAlpha = 1; g.globalCompositeOperation = 'source-over'; ambientAt(t); }
fetch(`game/${scene}/sequence.json`).then(r => r.json()).then(sq => {
  SEQ = sq; V = sq.variants[VARIANT]; TIMELINE = V.timeline; FALL = V.fall; TI = FALL.start + FALL.dur; window.SEQ_END = V.duration;
  buildUi();
  return Promise.all([load('empty', `game/${scene}/background.jpg`), load('breaker', `game/${scene}/breaker.png`)]);
}).then(() => { B = { x: SEQ.breaker.png.x, y: SEQ.breaker.png.y, w: SEQ.breaker.png.w, h: SEQ.breaker.png.h, footX: SEQ.breaker.footPoint[0], footY: SEQ.breaker.footPoint[1] }; renderAt(0); window.READY = true; });
window.renderAt = renderAt; window.renderAmbient = renderAmbient;
