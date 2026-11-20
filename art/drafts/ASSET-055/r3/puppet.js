// Copy of art/drafts/ASSET-052/r6/puppet.js with a larger scratch canvas (GW 1500, GH 900) for ASSET-055 r3.
// ASSET-052 r6: puppet warp for cut-out people and plate patches (draft tool, not game code).
// A layer is drawn as a fine triangle mesh in WebGL; each vertex moves by a blend of small bone
// transforms (rotate / translate / scale about a pivot), weighted by distance to the bone's capsule.
// Small, smooth displacements: no holes, no doubled limbs, ink lines bend instead of tearing.
// Plate patches (a crop of the background) fade their weights to zero at the crop border, so the
// warped patch meets the untouched plate exactly (used for swinging signs and swaying cables).
(function () {
  const VS = 'attribute vec2 p;attribute vec2 uv;uniform vec2 S;varying vec2 v;void main(){v=uv;gl_Position=vec4(p.x/S.x*2.0-1.0,1.0-p.y/S.y*2.0,0.0,1.0);}';
  const FS = 'precision mediump float;varying vec2 v;uniform sampler2D tx;void main(){gl_FragColor=texture2D(tx,v);}';
  const GW = 1500, GH = 900, PAD = 24;
  let gl, glc, prog, loc;
  function initGL() {
    if (gl) return;
    glc = document.createElement('canvas'); glc.width = GW; glc.height = GH;
    gl = glc.getContext('webgl', { premultipliedAlpha: true, preserveDrawingBuffer: true, antialias: false, alpha: true });
    if (!gl) throw new Error('WebGL unavailable');
    const sh = (type, src) => { const s = gl.createShader(type); gl.shaderSource(s, src); gl.compileShader(s); if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(s)); return s; };
    prog = gl.createProgram(); gl.attachShader(prog, sh(gl.VERTEX_SHADER, VS)); gl.attachShader(prog, sh(gl.FRAGMENT_SHADER, FS)); gl.linkProgram(prog);
    gl.useProgram(prog);
    loc = { p: gl.getAttribLocation(prog, 'p'), uv: gl.getAttribLocation(prog, 'uv'), S: gl.getUniformLocation(prog, 'S') };
    gl.uniform2f(loc.S, GW, GH);
    gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, true);
    gl.disable(gl.BLEND);
  }
  const sm = x => { x = Math.max(0, Math.min(1, x)); return x * x * (3 - 2 * x); };
  function segDist(px, py, a, b) {
    const vx = b[0] - a[0], vy = b[1] - a[1], L = vx * vx + vy * vy;
    const q = L ? Math.max(0, Math.min(1, ((px - a[0]) * vx + (py - a[1]) * vy) / L)) : 0;
    return Math.hypot(px - a[0] - q * vx, py - a[1] - q * vy);
  }
  // src: an Image (whole layer) or {img, crop:[x0,y0,x1,y1]} for a plate patch; bones: [{name,a,b,r,f,pivot}]
  function Puppet(src, bones, opt = {}) {
    initGL();
    const cell = opt.cell || 6, fade = opt.edgeFade || 0;
    let w, h, tex = gl.createTexture(), source = src;
    if (src.crop) {
      const [x0, y0, x1, y1] = src.crop; w = x1 - x0; h = y1 - y0;
      const c = document.createElement('canvas'); c.width = w; c.height = h; c.getContext('2d').drawImage(src.img, -x0, -y0); source = c;
    } else { w = src.width; h = src.height; }
    if (w + 2 * PAD > GW || h + 2 * PAD > GH) throw new Error('puppet too large ' + w + 'x' + h);
    gl.bindTexture(gl.TEXTURE_2D, tex);
    gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, source);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
    const nx = Math.ceil(w / cell) + 1, ny = Math.ceil(h / cell) + 1, N = nx * ny;
    const P0 = new Float32Array(N * 2), UV = new Float32Array(N * 2), P = new Float32Array(N * 2), Wt = bones.map(() => new Float32Array(N));
    for (let j = 0; j < ny; j++) for (let i = 0; i < nx; i++) {
      const k = j * nx + i, x = Math.min(w, i * cell), y = Math.min(h, j * cell);
      P0[2 * k] = x; P0[2 * k + 1] = y; UV[2 * k] = x / w; UV[2 * k + 1] = y / h;
      const ef = fade ? sm(Math.min(x, y, w - x, h - y) / fade) : 1;
      bones.forEach((b, n) => { const d = segDist(x, y, b.a, b.b || b.a); Wt[n][k] = ef * (1 - sm((d - b.r) / Math.max(1e-3, b.f))); });
    }
    const idx = []; for (let j = 0; j < ny - 1; j++) for (let i = 0; i < nx - 1; i++) { const k = j * nx + i; idx.push(k, k + 1, k + nx, k + 1, k + nx + 1, k + nx); }
    const ib = gl.createBuffer(); gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, ib); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new Uint16Array(idx), gl.STATIC_DRAW);
    if (N > 65535) throw new Error('mesh too fine');
    const pb = gl.createBuffer(), ub = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER, ub); gl.bufferData(gl.ARRAY_BUFFER, UV, gl.STATIC_DRAW);
    const byName = {}; bones.forEach((b, n) => byName[b.name] = n);
    // transform of one bone for a pose entry {rot,dx,dy,sx,sy,wx,wy,wl,wp}: wave terms add a travelling sine (cables, hoses, hair)
    function apply(b, q, x, y) {
      const px = b.pivot ? b.pivot[0] : b.a[0], py = b.pivot ? b.pivot[1] : b.a[1];
      let X = (x - px) * (q.sx ?? 1), Y = (y - py) * (q.sy ?? 1);
      const r = q.rot || 0, c = Math.cos(r), s = Math.sin(r);
      let ox = px + X * c - Y * s + (q.dx || 0), oy = py + X * s + Y * c + (q.dy || 0);
      if (q.wx || q.wy) { const ph = Math.sin(2 * Math.PI * ((q.wp || 0) + (x + y * 0.5) / (q.wl || 200))); ox += (q.wx || 0) * ph; oy += (q.wy || 0) * ph; }
      return [ox, oy];
    }
    // the transform of a point that moves fully with bone `name` (e.g. a spark at the torch tip)
    function follow(name, pose, x, y) { const b = bones[byName[name]], q = pose[name]; return q ? apply(b, q, x, y) : [x, y]; }
    function draw(g, pose, x, y) {
      for (let k = 0; k < N; k++) {
        const x0 = P0[2 * k], y0 = P0[2 * k + 1]; let dx = 0, dy = 0;
        for (let n = 0; n < bones.length; n++) {
          const wgt = Wt[n][k]; if (wgt <= 0) continue; const q = pose[bones[n].name]; if (!q) continue;
          const [ax, ay] = apply(bones[n], q, x0, y0); dx += wgt * (ax - x0); dy += wgt * (ay - y0);
        }
        P[2 * k] = x0 + dx + PAD; P[2 * k + 1] = y0 + dy + PAD;
      }
      gl.viewport(0, 0, GW, GH); gl.clearColor(0, 0, 0, 0); gl.clear(gl.COLOR_BUFFER_BIT);
      gl.bindTexture(gl.TEXTURE_2D, tex);
      gl.bindBuffer(gl.ARRAY_BUFFER, pb); gl.bufferData(gl.ARRAY_BUFFER, P, gl.DYNAMIC_DRAW); gl.enableVertexAttribArray(loc.p); gl.vertexAttribPointer(loc.p, 2, gl.FLOAT, false, 0, 0);
      gl.bindBuffer(gl.ARRAY_BUFFER, ub); gl.enableVertexAttribArray(loc.uv); gl.vertexAttribPointer(loc.uv, 2, gl.FLOAT, false, 0, 0);
      gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, ib); gl.drawElements(gl.TRIANGLES, idx.length, gl.UNSIGNED_SHORT, 0);
      const sw = w + 2 * PAD, shh = h + 2 * PAD;
      g.drawImage(glc, 0, 0, sw, shh, x - PAD, y - PAD, sw, shh);
    }
    return { draw, follow, w, h };
  }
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
  window.Puppet = Puppet;
  window.Loop = { T, TAU, mod, clamp, sm, win, rnd, drips, steam, splashes };
})();
