// ASSET-055 r4: loop helpers only (from r3/puppet.js; no puppet warp in r4, the Breaker is held still)
(function () {
  const sm = x => { x = Math.max(0, Math.min(1, x)); return x * x * (3 - 2 * x); };
  // Shared loop helpers (pure functions of t, period T = 24 s)
  const T = 24, TAU = Math.PI * 2;
  const mod = (t, p = T) => ((t % p) + p) % p;
  const clamp = (x, a = 0, b = 1) => Math.max(a, Math.min(b, x));
  function win(t, a, b, fi = 0.3, fo = 0.3) { t = mod(t); return t >= a && t <= b ? Math.min(sm((t - a) / fi), sm((b - t) / fo)) : 0; }
  function rnd(i) { const s = Math.sin(i * 127.1 + 311.7) * 43758.5453; return s - Math.floor(s); }
  // drips: a drop swells under an edge, lets go and falls; period divides T so the loop closes
  function drips(g, list, t, alpha = 1) {
    list.forEach((d, i) => {
      const per = d.per, q = mod(t + d.ph * per, per) / per, hold = 0.62;
      const x = d.x;
      if (q < hold) { const s = q / hold; const r = 1.2 + 3.2 * s; g.fillStyle = `rgba(206,218,248,${0.75 * alpha})`; g.strokeStyle = `rgba(16,18,34,${0.7 * alpha})`; g.lineWidth = 1.4;
        g.beginPath(); g.ellipse(x, d.y + r * 1.1, r * 0.8, r * 1.15, 0, 0, TAU); g.fill(); g.stroke(); return; }
      const a = (q - hold) * per, y = d.y + 5 + 1300 * a * a; if (y - d.y > (d.fall || 160)) { // splash at the bottom of the fall
        const sq = clamp((y - d.y - (d.fall || 160)) / 60); if (sq >= 1) return;
        g.strokeStyle = `rgba(206,218,248,${0.6 * (1 - sq) * alpha})`; g.lineWidth = 1.6; g.beginPath(); g.ellipse(x, d.y + (d.fall || 160), 3 + 12 * sq, 1 + 3 * sq, 0, 0, TAU); g.stroke(); return; }
      g.strokeStyle = `rgba(214,224,250,${0.85 * alpha})`; g.lineWidth = 2.2; g.beginPath(); g.moveTo(x, y - 9); g.lineTo(x, y); g.stroke();
    });
  }
  // steam: soft puffs rising and drifting; life divides T
  function steam(g, sx, sy, t, o = {}) {
    const n = o.n || 14, life = o.life || 4, drift = o.drift || 40, rise = o.rise || 180, size = o.size || 26, col = o.col || '150,155,190', a0 = o.a || 0.16;
    for (let i = 0; i < n; i++) {
      const q = mod(t + (i / n) * life, life) / life, wob = Math.sin(TAU * (q * 1.3 + rnd(i)));
      const x = sx + drift * q + 10 * wob, y = sy - rise * q, r = size * (0.5 + 1.6 * q), a = a0 * Math.sin(Math.PI * Math.min(1, q * 1.4)) * (0.6 + 0.4 * rnd(i + 3));
      const gr = g.createRadialGradient(x, y, 0, x, y, r); gr.addColorStop(0, `rgba(${col},${a})`); gr.addColorStop(1, `rgba(${col},0)`);
      g.fillStyle = gr; g.beginPath(); g.arc(x, y, r, 0, TAU); g.fill();
    }
  }
  // rain splashes: tiny crowns popping on a surface band
  function splashes(g, band, t, n, density = 1, alpha = 0.5) {
    const [x0, y0, x1, y1] = band;
    for (let i = 0; i < n; i++) {
      const per = [0.75, 1, 1.5, 2][i % 4], slot = Math.floor(mod(t + rnd(i) * per, T) / per), q = mod(t + rnd(i) * per, per) / per;
      if (q > 0.35 || rnd(i * 31 + slot) > density) continue;
      const s = q / 0.35, x = x0 + rnd(i * 7 + slot * 13) * (x1 - x0), y = y0 + rnd(i * 11 + slot * 17) * (y1 - y0);
      g.strokeStyle = `rgba(210,220,250,${alpha * (1 - s)})`; g.lineWidth = 1.5;
      g.beginPath(); g.ellipse(x, y, 2 + 9 * s, 1 + 2.5 * s, 0, 0, TAU); g.stroke();
      if (s < 0.5) { g.beginPath(); g.moveTo(x - 3, y - 2); g.lineTo(x - 6, y - 8 * (1 - s)); g.moveTo(x + 3, y - 2); g.lineTo(x + 6, y - 8 * (1 - s)); g.stroke(); }
    }
  }
  window.Loop = { T, TAU, mod, clamp, sm, win, rnd, drips, steam, splashes };
})();
