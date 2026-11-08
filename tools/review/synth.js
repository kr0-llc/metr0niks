// Port of unity/Assets/Hardlight/Runtime/Feel/HlSynth.cs (same generators, same seed, mono 44.1 kHz).
const HL = (() => {
  const Rate = 44100; let seed = 0x9E3779B9 >>> 0;
  const Noise = () => { seed = (seed ^ (seed << 13)) >>> 0; seed = (seed ^ (seed >>> 17)) >>> 0; seed = (seed ^ (seed << 5)) >>> 0; return (seed & 0xffffff) / 8388608 - 1; };
  const c01 = x => Math.min(1, Math.max(0, x)), Lp = cut => 1 - Math.exp(-2 * Math.PI * cut / Rate);
  const Buf = len => new Float32Array(Math.max(64, Math.floor(len * Rate)));
  function Thump(len, f0, amp, click, cut) { const d = Buf(len); let ph = 0, lp = 0; const a = Lp(cut);
    for (let i = 0; i < d.length; i++) { const t = i / Rate, k = t / len, f = f0 * (1 + 2.5 * Math.exp(-t * 40)); ph += 2 * Math.PI * f / Rate;
      const env = Math.exp(-k * 5) * c01(t * 800); lp += a * (Noise() - lp); d[i] = amp * Math.sin(ph) * env + click * lp * Math.exp(-t * 60); } return d; }
  function Metal(len, f0, amp) { const d = Buf(len), r = [1, 2.76, 5.4, 8.93];
    for (let i = 0; i < d.length; i++) { const t = i / Rate; let v = 0; for (let p = 0; p < 4; p++) v += Math.sin(2 * Math.PI * f0 * r[p] * t) * Math.exp(-t * (6 + p * 5) / len * 0.4) / (p + 1); d[i] = amp * v * c01(t * 2000); } return d; }
  function NoiseBurst(len, amp, cut, decay, swell = false) { const d = Buf(len); let lp = 0, lp2 = 0; const a = Lp(cut);
    for (let i = 0; i < d.length; i++) { const t = i / Rate, k = t / len; lp += a * (Noise() - lp); lp2 += a * (lp - lp2);
      const env = swell ? Math.sin(Math.PI * Math.pow(k, 0.6)) : Math.exp(-k * decay) * c01(t * 400); d[i] = amp * lp2 * 2 * env; } return d; }
  function Grains(len, amp) { const d = Buf(len); let lp = 0; const a = Lp(2500);
    for (let i = 0; i < d.length; i++) { const k = i / d.length; if (Noise() > 0.9993 - 0.0015 * (1 - k)) lp = Noise(); lp *= 0.993; d[i] = amp * lp * (1 - k); }
    let s = 0; for (let i = 0; i < d.length; i++) { s += a * (d[i] - s); d[i] = s * 2; } return d; }
  function Tone(len, f, amp, decay, square = false) { const d = Buf(len);
    for (let i = 0; i < d.length; i++) { const t = i / Rate; let v = Math.sin(2 * Math.PI * f * t); if (square) v = Math.sign(v) * 0.6; d[i] = amp * v * Math.exp(-t * decay) * c01(t * 1500); } return d; }
  function Chord(len, fs, amp) { const d = Buf(len);
    for (let i = 0; i < d.length; i++) { const t = i / Rate; let v = 0;
      for (let p = 0; p < fs.length; p++) { const on = p * 0.035; if (t < on) continue; const u = t - on;
        v += (Math.sin(2 * Math.PI * fs[p] * u) + 0.3 * Math.sin(4 * Math.PI * fs[p] * u)) * Math.exp(-u * 3.2 / len) * c01(u * 900); }
      d[i] = amp * v / Math.sqrt(fs.length); } return d; }
  const sawOf = ph => ((ph / (2 * Math.PI)) % 1) * 2 - 1;
  function Sweep(len, f0, f1, amp, fade) { const d = Buf(len); let ph = 0;
    for (let i = 0; i < d.length; i++) { const k = i / d.length, f = f0 + (f1 - f0) * k; ph += 2 * Math.PI * f / Rate;
      const v = 0.6 * Math.sin(ph) + 0.25 * sawOf(ph), env = fade ? (1 - k) * c01(k * 40) : c01(k * 6) * c01((1 - k) * 12); d[i] = amp * v * env; } return d; }
  function Horn(len, f, start) { const d = Buf(start + len); let ph = 0;
    for (let i = Math.floor(start * Rate); i < d.length; i++) { const u = i / Rate - start; ph += 2 * Math.PI * f / Rate; d[i] = 0.35 * sawOf(ph) * c01(u * 30) * c01((len - u) * 8); }
    let s = 0; const a = Lp(1400); for (let i = 0; i < d.length; i++) { s += a * (d[i] - s); d[i] = s * 1.6; } return d; }
  function Creak(len) { const d = Buf(len); let ph = 0, lp = 0, bp = 0;
    for (let i = 0; i < d.length; i++) { const t = i / Rate, k = t / len;
      const f = 55 + 22 * Math.sin(t * 7.3) + 14 * Math.sin(t * 23) + (Math.sin(t * 61) > 0.6 ? 30 : 0); ph += 2 * Math.PI * f / Rate;
      const a = Lp(600 + 500 * k); lp += a * (sawOf(ph) - lp); bp += a * (lp - bp); d[i] = (lp - bp * 0.5) * 1.4 * c01(t * 20) * c01((len - t) * 6); } return d; }
  function LoopHum(len) { const d = Buf(len), n = d.length;
    for (let i = 0; i < n; i++) { const k = i / n, w = 2 * Math.PI * k;
      d[i] = 0.5 * Math.sin(w * 60) + 0.4 * Math.sin(w * 62) + 0.18 * Math.sin(w * 120 + 1) + 0.12 * Math.sin(w * 240) * (0.5 + 0.5 * Math.sin(w * 3)); } return d; }
  function Mix(...parts) { const n = Math.max(...parts.map(p => p.length)), d = new Float32Array(n); for (const p of parts) for (let i = 0; i < p.length; i++) d[i] += p[i]; return d; }
  // Page-only stand-ins for sounds the table lists but HlSynth does not define on main.
  function Bed(len) { const d = Buf(len); let b = 0, lp = 0; const a = Lp(300);
    for (let i = 0; i < d.length; i++) { const t = i / Rate; b = (b + 0.02 * Noise()) / 1.02; lp += a * (b - lp); d[i] = lp * 6 * (0.8 + 0.2 * Math.sin(t * 0.9)) * c01(t * 2) * c01((len - t) * 2); } return d; }
  function Wind(len) { const d = Buf(len); let lp = 0, lp2 = 0;
    for (let i = 0; i < d.length; i++) { const t = i / Rate, a = Lp(500 + 400 * Math.sin(t * 0.8)); lp += a * (Noise() - lp); lp2 += a * (lp - lp2);
      d[i] = (lp - lp2) * 3 * (0.6 + 0.4 * Math.sin(t * 1.3)) * c01(t * 1.5) * c01((len - t) * 1.5); } return d; }
  function Pulse(len) { const d = Buf(len);
    for (let i = 0; i < d.length; i++) { const t = i / Rate, beat = (t * 1.6) % 1; d[i] = Math.sin(2 * Math.PI * 55 * t) * Math.exp(-beat * 5) * 0.7 + 0.15 * Math.sin(2 * Math.PI * 110 * t) * c01((len - t) * 3); } return d; }
  function Siren(len) { const d = Buf(len); let ph = 0, lp = 0; const a = Lp(1200);
    for (let i = 0; i < d.length; i++) { const t = i / Rate, f = 650 + 250 * Math.sin(t * 2 * Math.PI * 0.45); ph += 2 * Math.PI * f / Rate;
      lp += a * (sawOf(ph) - lp); d[i] = lp * 0.5 * c01(t * 1.2) * c01((len - t) * 1.2); } return d; }
  const recipes = {
    Minigun: () => Thump(0.07, 140, 0.9, 0.55, 9000), Impact: () => Mix(Thump(0.09, 220, 0.5, 0.6, 5000), Metal(0.08, 1800, 0.25)),
    Ping: () => Tone(0.15, 1600, 0.4, 30), Kill: () => Mix(Thump(0.45, 70, 1, 0.8, 2500), Metal(0.35, 900, 0.4), NoiseBurst(0.5, 0.6, 1800, 6)),
    DroneZap: () => Sweep(0.18, 1900, 380, 0.5, true), Land: () => Mix(Thump(0.35, 55, 1, 0.4, 900), NoiseBurst(0.4, 0.4, 700, 7)),
    Tell: () => Sweep(0.5, 300, 900, 0.45, true), Charge: () => Mix(Sweep(0.8, 60, 110, 0.7, true), NoiseBurst(0.8, 0.3, 500, 2)),
    Whoosh: () => NoiseBurst(0.45, 0.7, 1400, 3, true), Crunch: () => Mix(Thump(0.5, 60, 1, 0.9, 1500), NoiseBurst(0.55, 0.8, 3000, 5), Metal(0.3, 500, 0.3)),
    Clang: () => Mix(Metal(0.4, 700, 0.7), Thump(0.15, 120, 0.6, 0.5, 2500)), MechDown: () => Mix(Thump(1.6, 38, 1, 0.6, 600), NoiseBurst(1.8, 0.8, 1200, 1.6), Metal(1.2, 300, 0.4)),
    Perfect: () => Mix(Thump(0.55, 48, 1, 1, 1800), NoiseBurst(0.3, 0.6, 4000, 12), Chord(0.7, [784, 988, 1175, 1568], 0.38)),
    Good: () => Mix(Thump(0.4, 60, 0.9, 0.8, 1600), Chord(0.4, [659, 988], 0.3)), Miss: () => Thump(0.3, 90, 0.6, 0.3, 700),
    RingHum: () => Sweep(1.0, 180, 520, 0.35, false), Denied: () => Mix(Tone(0.09, 140, 0.5, 18, true), Tone(0.18, 110, 0.4, 12, true)),
    Combo: () => Chord(0.25, [1046, 1568], 0.45), Overheat: () => Mix(NoiseBurst(0.9, 0.6, 6000, 2), Sweep(0.4, 900, 300, 0.3, true)),
    Cooled: () => Tone(0.08, 1200, 0.3, 40), Dash: () => Mix(NoiseBurst(0.35, 0.7, 2400, 5, true), Thump(0.2, 80, 0.5, 0.5, 900)),
    Jet: () => NoiseBurst(0.7, 0.65, 3200, 2.5, true), Crack: () => Mix(NoiseBurst(0.12, 0.9, 7000, 26), Thump(0.12, 160, 0.4, 0.4, 3000)),
    Crumble: () => Mix(NoiseBurst(1.1, 0.8, 1600, 2.6), Grains(1.1, 0.5), Thump(0.5, 50, 0.9, 0.6, 900)), Creak: () => Creak(0.9),
    Boom: () => Mix(Thump(1.8, 32, 1, 0.5, 500), NoiseBurst(1.9, 0.85, 900, 1.4), Grains(1.6, 0.4)), Scrap: () => Chord(0.12, [1760, 2637], 0.35),
    WaveHorn: () => Mix(Horn(0.45, 392, 0), Horn(0.6, 311, 0.45)), WaveClear: () => Chord(0.9, [523, 659, 784, 1046], 0.3),
    Mark: () => Mix(Tone(0.1, 1400, 0.35, 25), Tone(0.22, 1050, 0.3, 18)), Extract: () => Chord(1.8, [392, 523, 659, 784, 1046], 0.28),
    Lost: () => Mix(Sweep(1.8, 220, 70, 0.5, true), NoiseBurst(1.8, 0.3, 600, 1.5)), DroneCharge: () => Mix(Sweep(0.45, 420, 1500, 0.45, false), Tone(0.06, 1900, 0.25, 30)),
    Repair: () => Mix(Chord(0.6, [523, 784, 1046], 0.32), NoiseBurst(0.3, 0.15, 5000, 6)),
    BrownoutCast: () => Mix(Sweep(0.8, 520, 60, 0.6, true), NoiseBurst(0.8, 0.45, 2200, 2.5), Thump(0.6, 42, 1, 0.3, 600)),
    MarkCast: () => Mix(Metal(0.55, 430, 0.6), NoiseBurst(0.12, 0.9, 7000, 25), Thump(0.35, 70, 0.9, 0.4, 1200), Tone(0.1, 1900, 0.3, 30)),
    MarkHum: () => LoopHum(1.2), BwTick: () => Tone(0.05, 2200, 0.4, 60), PowerBuzz: () => Mix(Tone(0.14, 95, 0.6, 6, true), Tone(0.14, 101, 0.4, 6, true)),
    NetIn: () => Mix(NoiseBurst(0.35, 0.6, 900, 3, true), Sweep(0.35, 150, 700, 0.3, false)), NetOut: () => Mix(NoiseBurst(0.3, 0.6, 1800, 5), Sweep(0.3, 700, 160, 0.3, true)),
    UiClick: () => Mix(Tone(0.05, 1200, 0.4, 70), Thump(0.06, 200, 0.5, 0.3, 3000)), UiConfirm: () => Chord(0.22, [784, 1175], 0.4), UiHover: () => Tone(0.03, 1800, 0.2, 120),
    PodTake: () => Mix(Chord(0.4, [659, 880, 1319], 0.35), Thump(0.12, 120, 0.5, 0.2, 2500)), PodWarn: () => Mix(Tone(0.07, 1480, 0.45, 38), Thump(0.05, 180, 0.4, 0.25, 2500)),
    PodLost: () => Mix(Sweep(0.5, 900, 120, 0.4, true), NoiseBurst(0.5, 0.35, 4500, 7)),
    BlackoutZap: () => Mix(NoiseBurst(0.16, 0.8, 6000, 14), Tone(0.12, 2600, 0.25, 30, true)), Bed: () => Bed(3), Wind: () => Wind(3), Pulse: () => Pulse(3), Siren: () => Siren(4),
  };
  const cache = {}; let ctx = null;
  function buffer(name) {
    if (cache[name]) return cache[name];
    seed = 0x9E3779B9 >>> 0;
    const d = recipes[name](); let m = 1e-4; for (const v of d) m = Math.max(m, Math.abs(v)); for (let i = 0; i < d.length; i++) d[i] *= 0.92 / m;
    const b = ctx.createBuffer(1, d.length, Rate); b.copyToChannel(d, 0); return (cache[name] = b);
  }
  // steps: [[sfx, volume, pitch, delaySeconds, loops], ...]
  function play(steps) {
    ctx = ctx || new (window.AudioContext || window.webkitAudioContext)();
    if (ctx.state === 'suspended') ctx.resume();
    let end = 0;
    for (const [name, vol, pitch, at = 0, loops = 1] of steps) {
      const src = ctx.createBufferSource(), g = ctx.createGain(); src.buffer = buffer(name); src.playbackRate.value = pitch; g.gain.value = Math.min(1, vol * 1.3);
      src.connect(g).connect(ctx.destination); src.start(ctx.currentTime + at);
      if (loops > 1) { src.loop = true; src.stop(ctx.currentTime + at + loops * src.buffer.duration / pitch); }
      end = Math.max(end, at + loops * src.buffer.duration / pitch);
    }
    return end;
  }
  return { play, recipes };
})();
