// Ink Raid Lab renderer: the generated district in the ink boards' look (toon bands, hatching in shadow,
// watercolour wash, hand-drawn outlines, cream paper), and the Netsight hologram view of the same district.
import * as THREE from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';
import { generate, SIZE } from './raidgen.js';
import { meshGrid } from './mesher.js';

const INDIGO = new THREE.Color(0x5a5f8a), INK = new THREE.Color(0x2a2c44), PAPER = new THREE.Color(0xf1e6d0);

export function createLab(canvas, opts = {}) {
  const renderer = new THREE.WebGLRenderer({ canvas, antialias: false, preserveDrawingBuffer: true });
  renderer.setPixelRatio(Math.min(2, window.devicePixelRatio || 1));
  renderer.shadowMap.enabled = true; renderer.shadowMap.type = THREE.PCFShadowMap;
  renderer.outputColorSpace = THREE.SRGBColorSpace;

  const scene = new THREE.Scene(), overlay = new THREE.Scene();
  const camera = new THREE.PerspectiveCamera(35, 1, 1, 1200);
  const controls = new OrbitControls(camera, canvas);
  controls.enableDamping = true; controls.maxPolarAngle = Math.PI * .49;

  const sun = new THREE.DirectionalLight(0xfff6e8, 2.2);
  sun.position.set(-60, 110, 40); sun.castShadow = true;
  sun.shadow.mapSize.set(4096, 4096);
  Object.assign(sun.shadow.camera, { left: -120, right: 120, top: 120, bottom: -120, near: 1, far: 400 });
  sun.shadow.bias = -.0006; sun.shadow.normalBias = .4;
  scene.add(sun, sun.target, new THREE.HemisphereLight(0xf4ecdc, 0x6a6e94, 1.1));

  // Toon with hatching: three's toon lighting, then lines in screen space where the light falls off,
  // and a slow world-space wash so flat walls look painted rather than filled.
  const gradient = new THREE.DataTexture(new Uint8Array([90, 90, 90, 255, 170, 170, 170, 255, 255, 255, 255, 255]), 3, 1);
  gradient.minFilter = gradient.magFilter = THREE.NearestFilter; gradient.needsUpdate = true;
  const inkify = (m) => {
    m.onBeforeCompile = (sh) => {
      sh.uniforms.uIndigo = { value: INDIGO };
      sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 vW;')
        .replace('#include <worldpos_vertex>', '#include <worldpos_vertex>\nvW = (modelMatrix * vec4(transformed, 1.0)).xyz;');
      sh.fragmentShader = sh.fragmentShader.replace('#include <common>', `#include <common>
varying vec3 vW; uniform vec3 uIndigo;
float h21(vec2 p){ return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float vn(vec2 p){ vec2 i = floor(p), f = fract(p); f = f*f*(3.-2.*f);
  return mix(mix(h21(i), h21(i+vec2(1,0)), f.x), mix(h21(i+vec2(0,1)), h21(i+vec2(1,1)), f.x), f.y); }`)
        .replace('#include <color_fragment>', `#include <color_fragment>
float wash = vn(vW.xz * .07 + vW.y * .05) * .6 + vn(vW.zy * .21 + vW.x * .03) * .4;
diffuseColor.rgb *= .9 + wash * .16;`)
        .replace('#include <opaque_fragment>', `
float lum = dot(outgoingLight, vec3(.299,.587,.114)) / max(.02, dot(diffuseColor.rgb, vec3(.299,.587,.114)));
vec2 fc = gl_FragCoord.xy;
float hatch1 = step(.62, fract((fc.x + fc.y) / 7.)) * step(lum, .78);
float hatch2 = step(.62, fract((fc.x - fc.y) / 7.)) * step(lum, .5);
outgoingLight = mix(outgoingLight, mix(outgoingLight, uIndigo, .55) * .85, max(hatch1, hatch2) * .55);
outgoingLight = mix(outgoingLight, outgoingLight * mix(vec3(1.), uIndigo * 1.6, .35), step(lum, .78) * .5);
#include <opaque_fragment>`);
    };
    return m;
  };
  const solidMat = inkify(new THREE.MeshToonMaterial({ vertexColors: true, gradientMap: gradient }));
  const glowMat = new THREE.MeshBasicMaterial({ vertexColors: true });

  // Post: outlines from depth and normal edges, wobbled by noise; paper grain; or the Netsight hologram.
  const rtColor = new THREE.WebGLRenderTarget(1, 1, { samples: 4 });
  const rtNormal = new THREE.WebGLRenderTarget(1, 1);
  rtNormal.depthTexture = new THREE.DepthTexture(1, 1);
  const normalMat = new THREE.MeshNormalMaterial();
  const post = new THREE.ShaderMaterial({
    uniforms: {
      tColor: { value: rtColor.texture }, tNormal: { value: rtNormal.texture }, tDepth: { value: rtNormal.depthTexture },
      uRes: { value: new THREE.Vector2() }, uNear: { value: 1 }, uFar: { value: 1200 }, uMode: { value: 0 },
      uInk: { value: INK }, uPaper: { value: PAPER }, uLine: { value: 1.3 },
    },
    vertexShader: 'varying vec2 vUv; void main(){ vUv = uv; gl_Position = vec4(position.xy, 0., 1.); }',
    fragmentShader: `
varying vec2 vUv;
uniform sampler2D tColor, tNormal, tDepth; uniform vec2 uRes; uniform float uNear, uFar, uMode, uLine; uniform vec3 uInk, uPaper;
float h21(vec2 p){ return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float vn(vec2 p){ vec2 i = floor(p), f = fract(p); f = f*f*(3.-2.*f);
  return mix(mix(h21(i), h21(i+vec2(1,0)), f.x), mix(h21(i+vec2(0,1)), h21(i+vec2(1,1)), f.x), f.y); }
float lin(float d){ float z = d * 2. - 1.; return 2. * uNear * uFar / (uFar + uNear - z * (uFar - uNear)); }
float edge(vec2 uv, float px){
  vec2 o = px / uRes; float dc = lin(texture2D(tDepth, uv).r); vec3 nc = texture2D(tNormal, uv).rgb;
  float e = 0.;
  for (int i = 0; i < 4; i++) {
    vec2 d = i == 0 ? vec2(o.x, 0.) : i == 1 ? vec2(-o.x, 0.) : i == 2 ? vec2(0., o.y) : vec2(0., -o.y);
    float ds = lin(texture2D(tDepth, uv + d).r); vec3 ns = texture2D(tNormal, uv + d).rgb;
    e = max(e, step(.035 * dc, abs(ds - dc)));
    e = max(e, step(.35, distance(ns, nc)));
  }
  return e;
}
void main(){
  vec2 p = vUv * uRes;
  vec2 wob = (vec2(vn(p * .045), vn(p * .045 + 17.)) - .5) * 2.2 / uRes;   // the hand wobbles
  float w = uLine * (.7 + .6 * vn(p * .02));                                    // and the pen pressure varies
  float e = edge(vUv + wob, w);
  float sky = step(.9999, texture2D(tDepth, vUv).r);
  float grain = vn(p * .9) * .5 + vn(p * .23) * .3 + vn(p * .05) * .2;
  float fibre = smoothstep(.75, 1., vn(vec2(p.x * .02, p.y * .6)));
  if (uMode < .5) {
    vec3 c = texture2D(tColor, vUv).rgb;
    c = mix(c, uPaper, sky);
    c = mix(c, uInk, e * (1. - sky) * .92);
    c *= .93 + grain * .1 - fibre * .03;
    float vig = smoothstep(1.25, .45, length(vUv - .5) * 1.6);
    gl_FragColor = vec4(mix(c * vec3(.93, .9, .86), c, vig), 1.);
  } else {
    vec3 n = texture2D(tNormal, vUv).rgb; float d = lin(texture2D(tDepth, vUv).r);
    vec3 cyan = vec3(.27, .88, 1.);
    float scan = .85 + .15 * step(.5, fract(p.y / 3.));
    vec3 face = cyan * (.06 + .1 * n.g) * (1. - sky);
    vec3 c = vec3(.02, .03, .07) + face + cyan * e * (1. - sky) * 1.1;
    float grid = (step(.97, fract(p.x / 40.)) + step(.97, fract(p.y / 40.))) * .03;
    gl_FragColor = vec4((c + grid) * scan, 1.);
  }
}`,
    depthTest: false, depthWrite: false,
  });
  const quad = new THREE.Mesh(new THREE.PlaneGeometry(2, 2), post);
  const postScene = new THREE.Scene(); postScene.add(quad);
  const postCam = new THREE.OrthographicCamera(-1, 1, 1, -1, 0, 1);

  let level = null, meshes = [], mode = 0, markersGroup = null, unitsGroup = null;

  function buildMesh(set, mat, shadows) {
    const geo = new THREE.BufferGeometry();
    geo.setAttribute('position', new THREE.Float32BufferAttribute(set.pos, 3));
    geo.setAttribute('normal', new THREE.Float32BufferAttribute(set.nrm, 3));
    geo.setAttribute('color', new THREE.Float32BufferAttribute(set.col, 3));
    const m = new THREE.Mesh(geo, mat); m.castShadow = m.receiveShadow = shadows;
    m.position.set(-SIZE.L / 2, 0, -SIZE.D / 2);
    return m;
  }

  // A blocky mech stand-in, 7 m tall before scaling (the crew's are scaled to 10 m), so the scale reads: legs, torso, shoulder gun, accent colour.
  function mech(accent, enemy) {
    const g = new THREE.Group();
    const body = inkify(new THREE.MeshToonMaterial({ color: enemy ? 0xc9c4d6 : 0xf1e6d0, gradientMap: gradient }));
    const acc = inkify(new THREE.MeshToonMaterial({ color: accent, gradientMap: gradient }));
    const part = (w, h, d, x, y, z, m) => { const b = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), m); b.position.set(x, y, z); b.castShadow = b.receiveShadow = true; g.add(b); };
    part(1.1, 3.2, 1.3, -1, 1.6, 0, body); part(1.1, 3.2, 1.3, 1, 1.6, 0, body);
    part(3.6, 2.4, 2.6, 0, 4.4, 0, body); part(1.4, .9, 1.2, 0, 6, .4, acc);
    part(1, 1, 3.2, -2.4, 4.8, .6, acc); part(1, 1.6, 1.6, 2.4, 5.2, -.2, body);
    return g;
  }

  function placeUnits() {
    if (unitsGroup) scene.remove(unitsGroup);
    unitsGroup = new THREE.Group(); unitsGroup.position.set(-SIZE.L / 2, 1 / level.v, -SIZE.D / 2);
    const ins = level.markers.find(m => m.kind === 'insert');
    [[0xff4f9a, 5, -3], [0x44e0ff, 12, 3]].forEach(([c, dx, dz]) => { const m = mech(c); m.position.set(ins.x + dx, ins.y, ins.z + dz); m.rotation.y = -Math.PI / 2; m.scale.setScalar(10 / 7); unitsGroup.add(m); });   // 10 m mechs
    level.markers.filter(m => m.kind === 'patrol').forEach(p => { const m = mech(0xf08a3a, true); m.position.set(p.x, p.y, p.z); m.rotation.y = Math.PI / 2; m.scale.setScalar(1.15); unitsGroup.add(m); });
    scene.add(unitsGroup);
  }

  // Netsight marks: heat blobs for enemies, diamonds for uplinks, the crew in pink, load lines from pillars.
  function placeMarkers() {
    if (markersGroup) overlay.remove(markersGroup);
    markersGroup = new THREE.Group(); markersGroup.position.set(-SIZE.L / 2, 1 / level.v, -SIZE.D / 2);
    const col = { patrol: 0xff8a3a, turret: 0xff6a2a, camera: 0xffb04a, uplink: 0x44e0ff, insert: 0xff4f9a, vault: 0xffffff, extract: 0xff4f9a, glass: 0x9ff4ff };
    const add = (obj, x, y, z) => { obj.position.set(x, y, z); markersGroup.add(obj); };
    for (const m of level.markers) {
      if (m.kind === 'pillar') continue;
      const c = col[m.kind] ?? 0xffffff;
      const geo = m.kind === 'uplink' ? new THREE.OctahedronGeometry(2.4) : m.kind === 'patrol' || m.kind === 'insert' ? new THREE.SphereGeometry(2.2, 12, 8)
        : m.kind === 'extract' || m.kind === 'vault' ? new THREE.TorusGeometry(4, .6, 6, 24) : new THREE.ConeGeometry(1.4, 3, 4);
      const mesh = new THREE.Mesh(geo, new THREE.MeshBasicMaterial({ color: c, transparent: true, opacity: .9, depthTest: false }));
      if (geo.type === 'TorusGeometry') mesh.rotation.x = Math.PI / 2;
      add(mesh, m.x, m.y + 3, m.z);
    }
    // load lines: each pillar to the middle of the spans it holds
    const lp = [];
    for (const p of level.markers.filter(m => m.kind === 'pillar'))
      for (const si of p.holds) { const s = level.spans[si]; if (!s) continue; lp.push(p.x, level.tiers.deck - 2, p.z, s.x + s.w / 2, s.y, (s.z0 + s.z1) / 2); }
    const lg = new THREE.BufferGeometry(); lg.setAttribute('position', new THREE.Float32BufferAttribute(lp, 3));
    markersGroup.add(new THREE.LineSegments(lg, new THREE.LineBasicMaterial({ color: 0xffb04a, transparent: true, opacity: .55, depthTest: false })));
    // the route
    const rp = new THREE.BufferGeometry().setFromPoints(level.route.map(p => new THREE.Vector3(p[0], p[1] + 1.5, p[2])));
    const line = new THREE.Line(rp, new THREE.LineDashedMaterial({ color: 0xff4f9a, dashSize: 3, gapSize: 2, depthTest: false }));
    line.computeLineDistances(); markersGroup.add(line);
    overlay.add(markersGroup);
  }

  function load(seed, v = 1) {
    level = generate(seed, v);
    for (const m of meshes) { scene.remove(m); m.geometry.dispose(); }
    const mesh = meshGrid(level.grid);
    meshes = [buildMesh(mesh.solid, solidMat, true), buildMesh(mesh.glow, glowMat, false)];
    scene.add(...meshes);
    placeUnits(); placeMarkers();
    setMode(mode);
    return level;
  }

  function setMode(m) {
    mode = m; post.uniforms.uMode.value = m;
    if (markersGroup) markersGroup.visible = m === 1;
    if (unitsGroup) unitsGroup.visible = m === 0;
    if (meshes[1]) meshes[1].visible = m === 0;
  }

  // Camera presets in world metres (the district is centred on the origin).
  const W = (x, y, z) => new THREE.Vector3(x - SIZE.L / 2, y, z - SIZE.D / 2);
  function shot(name) {
    const pz = level.route[6][2], b = level.bands, ins = level.markers.find(m => m.kind === 'insert'), vault = level.markers.find(m => m.kind === 'vault');
    const presets = {
      overview: [W(-80, 200, SIZE.D + 95), W(SIZE.L * .55, 0, SIZE.D * .45), 35],
      street: [W(ins.x - 6, 10, ins.z + 2), W(b.avA + 40, 16, ins.z - 1), 55],
      deck: [W(b.deckX + 12, level.tiers.deck + 11, pz + (pz > SIZE.D / 2 ? -60 : 60)), W(b.deckX + 18, level.tiers.deck + 7, pz), 55],
      plaza: [W(b.podX - 6, level.tiers.podium + 18, vault.z + 46), W(vault.x + 8, 36, vault.z), 45],
      netsight: [W(SIZE.L * .5, 280, SIZE.D * 1.05), W(SIZE.L * .5, 0, SIZE.D * .5), 35],
    };
    const [pos, at, fov] = presets[name];
    camera.position.copy(pos); controls.target.copy(at); camera.fov = fov; camera.updateProjectionMatrix(); controls.update();
  }

  function resize() {
    const w = canvas.clientWidth, h = canvas.clientHeight, pr = renderer.getPixelRatio();
    renderer.setSize(w, h, false);
    camera.aspect = w / h; camera.updateProjectionMatrix();
    rtColor.setSize(w * pr, h * pr); rtNormal.setSize(w * pr, h * pr);
    post.uniforms.uRes.value.set(w * pr, h * pr); post.uniforms.uLine.value = 1.1 * pr;
  }

  function render() {
    controls.update();
    sun.target.position.set(0, 0, 0);
    renderer.setRenderTarget(rtColor); renderer.setClearColor(PAPER); renderer.render(scene, camera);
    scene.overrideMaterial = normalMat;
    renderer.setRenderTarget(rtNormal); renderer.setClearColor(0x000000); renderer.render(scene, camera);
    scene.overrideMaterial = null;
    renderer.setRenderTarget(null); renderer.render(postScene, postCam);
    if (mode === 1) { renderer.autoClear = false; renderer.render(overlay, camera); renderer.autoClear = true; }
  }

  return { load, shot, setMode, resize, render, get level() { return level; }, controls };
}
