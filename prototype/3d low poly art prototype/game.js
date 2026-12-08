// Galaxy Drifters - 3D low poly art prototype.
// Art test only: numbers are copied from design/gdd-data.js and simplified. Not game code.
window.startGame = function (L) {
'use strict';
const THREE = L.THREE, V3 = THREE.Vector3;
const $ = id => document.getElementById(id);
const rnd = (a, b) => a + Math.random() * (b - a);
const pick = a => a[Math.floor(Math.random() * a.length)];
const fmt = n => Math.round(n).toLocaleString('en').replace(/,/g, ' ');

// ---------------------------------------------------------------- data (from design/gdd-data.js)
const SHIPS = [
  ['nano', 'Nano', 'Starter', 0, 1, 1, 3, 1, 1, 100, 200, 100, 4],
  ['micro', 'Micro', 'Starter', 5000, 1, 2, 3, 1, 1, 160, 300, 100, 6],
  ['mili', 'Mili', 'All-round', 30000, 1, 3, 3, 1, 2, 300, 500, 100, 10],
  ['mids', 'Mid Speed', 'Speed', 110000, 2, 2, 5, 4, 4, 400, 600, 130, 12],
  ['midt', 'Mid Transporter', 'Transporter', 500000, 2, 3, 6, 2, 4, 700, 5000, 85, 24],
  ['bigs', 'Big Speed', 'Speed', 900000, 2, 3, 7, 6, 6, 800, 1000, 150, 16],
  ['bigt', 'Big Transporter', 'Transporter', 1800000, 2, 4, 8, 4, 6, 1500, 15000, 75, 45],
  ['max', 'Max', 'All-round', 2800000, 2, 5, 8, 4, 10, 2400, 5000, 90, 50],
  ['maxs', 'Max Speed', 'Speed', 3800000, 2, 4, 6, 8, 8, 1200, 1500, 180, 19],
  ['maxf', 'Max Fighter', 'Fighter', 5200000, 2, 4, 7, 4, 16, 3000, 1500, 115, 32],
  ['maxt', 'Max Transporter', 'Transporter', 7500000, 3, 5, 9, 6, 8, 3500, 40000, 65, 90],
].map(([id, name, role, price, floors, w, h, engines, outer, hull, cargo, speed, mass]) => ({ id, name, role, price, floors, w, h, engines, outer, hull, cargo, speed, mass }));
const SHIP = Object.fromEntries(SHIPS.map(s => [s.id, s]));
const CAT = { defense: '#5fb8ff', power: '#ffd24a', cargo: '#8fcf6a', boost: '#c78bff', laser: '#ff6a5f', engine: '#4fd1c5' };
const MODS = {
  shield: { name: 'Shield', cat: 'defense', slot: 'inner', grows: true, price: 200, use: 1, out: { shield: 50, regen: 2 } },
  generator: { name: 'Generator', cat: 'power', slot: 'inner', grows: true, price: 250, use: 0, out: { power: 4 } },
  cargo: { name: 'Cargo', cat: 'cargo', slot: 'inner', grows: true, price: 150, use: 0, out: { cargo: 500 } },
  repair: { name: 'Repair Bot', cat: 'boost', slot: 'inner', price: 300, use: 0, out: { repair: 100 } },
  pickup: { name: 'Pickup Booster', cat: 'boost', slot: 'inner', price: 250, use: 0, out: { pickup: 50 } },
  laser: { name: 'Pulse Laser', cat: 'laser', slot: 'outer', price: 300, use: 2, out: { dps: 20 } },
  heavy: { name: 'Heavy Laser', cat: 'laser', slot: 'outer', price: 1200, use: 4, out: { dps: 36 } },
  thruster: { name: 'Thruster', cat: 'engine', slot: 'engine', price: 300, use: 2, out: { thrust: 240 } },
};
const MARKS = [null,
  { name: 'M1', size: [1, 1], grow: 1, mult: 1, price: 1, color: '#a9b3c4' },
  { name: 'M2', size: [1, 2], grow: 2.5, mult: 1.5, price: 20, color: '#5fd17a' },
  { name: 'M3', size: [2, 2], grow: 6, mult: 2.2, price: 100, color: '#4aa8ff' },
  { name: 'M4', size: [2, 2], grow: 10, mult: 3.2, price: 1000, color: '#ffb03a' }];
const LOOKS = [
  { id: 'steel', name: 'Steel', main: '#4a4f57', accent: '#b0602c' },
  { id: 'red', name: 'Wakeful', main: '#5c2f2a', accent: '#8f8a80' },
  { id: 'blue', name: 'Ocean', main: '#2c4560', accent: '#a0442c', price: 20000 },
  { id: 'green', name: 'Moss', main: '#3a4a3c', accent: '#a08236', price: 50000 },
  { id: 'sand', name: 'Sand', main: '#6e5f4a', accent: '#5a3626', price: 100000 },
  { id: 'night', name: 'Hush', main: '#2c2e3a', accent: '#6c4f96' }];
const ORES = [
  ['iron', 'Iron', 1, '#f04a10'], ['cobalt', 'Cobalt', 1, '#0a22e8'], ['copper', 'Copper', 2, '#07cfb3'], ['quartz', 'Rose Quartz', 2, '#ff6dca'],
  ['titanium', 'Titanium', 2, '#e6eaee'], ['aurelite', 'Aurelite', 3, '#f0bc00'], ['cryonite', 'Cryonite', 3, '#128df9'],
  ['pyrax', 'Pyrax', 4, '#70fe04'], ['voidglass', 'Voidglass', 4, '#a816fd'], ['nexium', 'Nexium', 5, '#089a30'],
].map(([id, name, tier, color]) => ({ id, name, tier, color }));
const ORE = Object.fromEntries(ORES.map(o => [o.id, o]));
const SALV = { scrap: ['Scrap', '#b08a6c'], boards: ['Circuit Boards', '#3fae6a'], lens: ['Pulse Lens', '#ff5a36'], core: ['Flux Core', '#ff4fd8'], relic: ['Relic Fragment', '#ffd36b'] };
const RV = [0, 1, 2, 3, 5, 8];
const ZONES = {
  haven: { name: 'Haven', color: '#3fd6a8', weapons: false, ores: ['iron', 'cobalt'] },
  frontier: { name: 'Frontier', color: '#f2b84b', weapons: true, ores: ['iron', 'cobalt', 'copper', 'quartz', 'titanium'] },
  badlands: { name: 'Badlands', color: '#ff5a4f', weapons: true, ores: ['aurelite', 'cryonite', 'pyrax'] },
  void: { name: 'Deep Void', color: '#a070ff', weapons: true, ores: ['voidglass', 'nexium'] },
};
const PAL = { pilot: { main: '#5a5650', accent: '#b8782e' }, wakeful: { main: '#3e2c28', accent: '#a83a2c' } };
const LASER_RANGE = 36, FORGET = 250, SENSOR = 62, WORLD = 680;
const STATION = new V3(0, 0, 0), STATION_R = 42, HAVEN_R = 190;
const BAD = new V3(430, 0, -340), BAD_R = 225, VOID = new V3(-440, 0, 350), VOID_R = 215;

// ---------------------------------------------------------------- renderer, scene
const canvas = $('game');
const renderer = new THREE.WebGLRenderer({ canvas, antialias: true });
renderer.setPixelRatio(Math.min(devicePixelRatio, 2));
renderer.toneMapping = THREE.ACESFilmicToneMapping;
renderer.toneMappingExposure = .95;
const scene = new THREE.Scene();
scene.background = new THREE.Color('#07080b');
const camera = new THREE.PerspectiveCamera(40, 1, 0.5, 1500);
const CAM_OFF = new V3(0, 68, 30);
const hemi = new THREE.HemisphereLight('#aeb8c8', '#1a1a20', .7);
const sunL = new THREE.DirectionalLight('#ffe8cc', 2.6);
sunL.position.set(-40, 80, -30);
scene.add(hemi, sunL, sunL.target);
// post-processing skips the canvas antialiasing, so render into a 4x multisampled target instead
const composer = new L.EffectComposer(renderer, new THREE.WebGLRenderTarget(1, 1, { samples: 4, type: THREE.HalfFloatType }));
composer.addPass(new L.RenderPass(scene, camera));
const bloom = new L.UnrealBloomPass(new THREE.Vector2(256, 256), 0.4, 0.4, 0.88);
composer.addPass(bloom);
composer.addPass(new L.OutputPass());
function resize() {
  const w = innerWidth, h = innerHeight;
  renderer.setSize(w, h, false); composer.setSize(w, h);
  camera.aspect = w / h; camera.updateProjectionMatrix();
}
addEventListener('resize', resize); resize();

// ---------------------------------------------------------------- model library
const LIB = {};
function loadModels() {
  const bin = Uint8Array.from(atob(window.MODELS_GLB), c => c.charCodeAt(0)).buffer;
  return new Promise((res, rej) => new L.GLTFLoader().parse(bin, '', g => {
    g.scene.traverse(o => {
      if (o.isMesh) {
        o.material.flatShading = true; o.material.metalness = Math.min(o.material.metalness, .3);
        o.material.needsUpdate = true;
      }
    });
    for (const n of [...g.scene.children]) LIB[n.name] = n;
    // planets shade smooth: normals point away from the centre (rings stay faceted)
    for (const name of ['planet_earth', 'planet_ringed', 'planet_red', 'moon', 'sun']) LIB[name].traverse(m => {
      if (!m.isMesh || m.material.name.startsWith('ring')) return;
      m.material = m.material.clone(); m.material.flatShading = false; m.material.needsUpdate = true;
      const p = m.geometry.attributes.position, nrm = new Float32Array(p.count * 3), v = new V3();
      for (let i = 0; i < p.count; i++) { v.fromBufferAttribute(p, i).normalize(); nrm.set([v.x, v.y, v.z], i * 3); }
      m.geometry.setAttribute('normal', new THREE.BufferAttribute(nrm, 3));
    });
    res();
  }, rej));
}
// clone a model; colors = { materialName: '#hex' } recolours (and re-glows) those materials
function model(name, colors) {
  const o = LIB[name].clone(true);
  o.position.set(0, 0, 0); o.rotation.set(0, 0, 0); o.scale.set(1, 1, 1);
  if (colors) o.traverse(m => {
    if (!m.isMesh || colors[m.material.name] === undefined) return;
    const glow = m.material.emissive && m.material.emissive.getHex() !== 0;
    m.material = m.material.clone();
    m.material.color.set(colors[m.material.name]);
    if (glow) m.material.emissive.set(colors[m.material.name]);
  });
  return o;
}
function anchors(o, prefix) {
  const out = [];
  o.traverse(n => { const m = n.name.match(new RegExp('^' + prefix + '_(\\d+)')); if (m && !n.isMesh) out[+m[1]] = n; });
  return out.filter(Boolean);
}
function mix(a, b, t) { return '#' + new THREE.Color(a).lerp(new THREE.Color(b), t).getHexString(); }
function paint(p) {   // the two paint colours and the shades the models use
  return { paint_main: p.main, paint_main_dark: mix(p.main, '#20242e', .3), paint_accent: p.accent, paint_accent_light: mix(p.accent, '#eef1f4', .45), paint_accent_dark: mix(p.accent, '#20242e', .3) };
}
function eachMat(o, f) { o.traverse(m => { if (m.isMesh) f(m.material, m); }); }

// ---------------------------------------------------------------- shared fx
const FLAME_GEO = new THREE.ConeGeometry(.3, 1.3, 8).translate(0, .5, 0).rotateX(Math.PI / 2);
const flameMat = new THREE.MeshBasicMaterial({ color: '#6fd0f0', transparent: true, opacity: .85, blending: THREE.AdditiveBlending, depthWrite: false });
const hushFlameMat = flameMat.clone(); hushFlameMat.color.set('#ff4fd8');
const CHUNK_GEO = new THREE.IcosahedronGeometry(.32, 0);
const SPARK_GEO = new THREE.OctahedronGeometry(.13, 0);
const glowTex = (() => {
  const c = document.createElement('canvas'); c.width = c.height = 128;
  const g = c.getContext('2d'), gr = g.createRadialGradient(64, 64, 0, 64, 64, 64);
  gr.addColorStop(0, '#fff'); gr.addColorStop(.25, 'rgba(255,255,255,.5)'); gr.addColorStop(1, 'rgba(255,255,255,0)');
  g.fillStyle = gr; g.fillRect(0, 0, 128, 128);
  return new THREE.CanvasTexture(c);
})();
function glowSprite(color, size, opacity = 1) {
  const s = new THREE.Sprite(new THREE.SpriteMaterial({ map: glowTex, color, transparent: true, opacity, blending: THREE.AdditiveBlending, depthWrite: false }));
  s.scale.set(size, size, 1); return s;
}
const SHIELD_MAT = new THREE.ShaderMaterial({
  uniforms: { uHit: { value: new V3(0, 0, -1) }, uT: { value: 9 }, uCol: { value: new THREE.Color('#6fc8ff') } },
  vertexShader: 'varying vec3 vN; varying vec2 vUv; void main(){ vN = normalize(position); vUv = uv; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.); }',
  fragmentShader: `uniform vec3 uHit; uniform float uT; uniform vec3 uCol; varying vec3 vN; varying vec2 vUv;
    float hexd(vec2 p){ p = abs(p); return max(dot(p, vec2(.8660254, .5)), p.y); }
    void main(){
      vec2 p = vUv * vec2(40., 14.); vec2 r = vec2(1., 1.7320508); vec2 h = r * .5;
      vec2 a = mod(p, r) - h; vec2 b = mod(p - h, r) - h; vec2 g = dot(a, a) < dot(b, b) ? a : b;
      float edge = smoothstep(.36, .47, hexd(g));
      float near = smoothstep(.45, 1., dot(normalize(vN), uHit));
      float al = near * clamp(1. - uT / .75, 0., 1.) * (.18 + .82 * edge);
      if (al < .01) discard;
      gl_FragColor = vec4(uCol * al * 1.6, al);
    }`,
  transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, side: THREE.DoubleSide,
});
const fx = [];   // { obj, t, life, update(dt, k) }
function addFx(obj, life, update) { scene.add(obj); fx.push({ obj, t: 0, life, update }); }

// ---------------------------------------------------------------- state
const S = {
  coins: 10000000, xp: 0, level: 1, cargo: {}, salvage: {},
  owned: {}, setups: {}, ships: ['nano'], cls: 'nano', look: 'steel', looksOwned: ['steel', 'red', 'night'],
  queue: [], achievements: new Set(),
};
for (const id in MODS) for (let l = 1; l <= 4; l++) S.owned[id + ':' + l] = [6, 3, 2, 1][l - 1];
function emptySetup(cls) {
  const sh = SHIP[cls];
  return { floors: Array.from({ length: sh.floors }, () => []), engines: Array.from({ length: sh.floors }, (_, f) => Array(engOnFloor(sh, f)).fill(null)), hull: Array(sh.outer).fill(null) };
}
function engOnFloor(sh, f) { return Math.floor(sh.engines / sh.floors) + (f < sh.engines % sh.floors ? 1 : 0); }
function setupOf(cls) {
  if (!S.setups[cls]) {
    const s = emptySetup(cls), sh = SHIP[cls];
    // a sensible first setup: lasers, thrusters, shield / generator / cargo
    s.hull[0] = { id: 'laser', lvl: 1 };
    s.engines[0][0] = { id: 'thruster', lvl: 1 };
    const inner = ['shield', 'generator', 'cargo'];
    for (let i = 0; i < Math.min(3, sh.w * sh.h); i++) s.floors[0].push({ id: inner[i], lvl: 1, c: i % sh.w, r: Math.floor(i / sh.w), w: 1, h: 1 });
    S.setups[cls] = s;
  }
  return S.setups[cls];
}
function aiSetup(cls, heavyEvery) {
  const s = emptySetup(cls), sh = SHIP[cls];
  s.hull = s.hull.map((_, i) => ({ id: heavyEvery && i % heavyEvery === 0 ? 'heavy' : 'laser', lvl: 1 }));
  s.engines = s.engines.map(f => f.map(() => ({ id: 'thruster', lvl: 1 })));
  for (let i = 0; i < Math.ceil(sh.w * sh.h / 3); i++) s.floors[0].push({ id: 'shield', lvl: 1, c: i % sh.w, r: Math.floor(i / sh.w), w: 1, h: 1 });
  return s;
}
function modK(it) { const m = MODS[it.id]; return m.grows ? MARKS[it.lvl].grow : MARKS[it.lvl].mult; }
function allMods(setup) {
  const out = [];
  setup.floors.forEach(f => f.forEach(it => out.push(it)));
  setup.engines.forEach(f => f.forEach(it => it && out.push(it)));
  setup.hull.forEach(it => it && out.push(it));
  return out;
}
function stats(cls, setup) {
  const sh = SHIP[cls];
  const r = { hull: sh.hull, shield: 0, regen: 0, cargo: sh.cargo, thrust: 0, repair: 0, pickup: 0, power: 2 + sh.engines + sh.outer, use: 0, dps: 0 };
  for (const it of allMods(setup)) {
    const m = MODS[it.id], k = modK(it);
    for (const key in m.out) if (key in r) r[key] += m.out[key] * k;
    r.use += m.use * (m.grows ? MARKS[it.lvl].grow : 1);
  }
  r.speed = sh.speed + r.thrust / sh.mass;
  return r;
}

// ---------------------------------------------------------------- background layers (parallax)
const layers = [];
function layer(f) { const g = new THREE.Group(); g.userData.f = f; scene.add(g); layers.push(g); return g; }
const starL = layer(.01), planetL = layer(.06), nebL = layer(.25), moteL = layer(.7);
function points(n, spread, y, size, color, opacity) {
  const p = new Float32Array(n * 3);
  for (let i = 0; i < n; i++) { p[i * 3] = rnd(-spread, spread); p[i * 3 + 1] = y + rnd(-5, 5); p[i * 3 + 2] = rnd(-spread, spread); }
  const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(p, 3));
  return new THREE.Points(g, new THREE.PointsMaterial({ size, color, transparent: true, opacity, sizeAttenuation: false, depthWrite: false }));
}
starL.add(points(1800, 260, -260, 1.5, '#b8c0cc', .6), points(400, 260, -250, 2.4, '#e8dcc4', .7));
moteL.add(points(1600, 700, -4, 1.4, '#8f9cc8', .35));
function nebula(color, x, z, s, o) {
  const m = new THREE.Mesh(new THREE.PlaneGeometry(s, s).rotateX(-Math.PI / 2),
    new THREE.MeshBasicMaterial({ map: glowTex, color, transparent: true, opacity: o, blending: THREE.AdditiveBlending, depthWrite: false }));
  m.position.set(x, -60, z); nebL.add(m);
}
nebula('#2c2a3a', -90, -40, 260, .25); nebula('#1c2a3a', 120, 90, 300, .22); nebula('#3a2a24', 160, -140, 220, .16); nebula('#22303a', -160, 160, 260, .18);

// ---------------------------------------------------------------- world objects
const ents = [];      // ships
const ores = [];
const wrecks = [];
const bolts = [];
let player = null;
let station, earth;

function zoneAt(p) {
  if (p.distanceTo(STATION) < HAVEN_R) return 'haven';
  if (p.distanceTo(BAD) < BAD_R) return 'badlands';
  if (p.distanceTo(VOID) < VOID_R) return 'void';
  return 'frontier';
}

const PAINT = p => paint(p);
function buildShipObj(cls, paint, setup, faction) {
  const g = new THREE.Group();
  const hush = cls.startsWith('hush');
  const hull = hush ? model(cls) : model('ship_' + cls, PAINT(paint));
  g.add(hull);
  const guns = [], flames = [];
  const sockets = anchors(hull, 'socket');
  const laserCol = faction === 'player' ? '#ff6a5f' : faction === 'hush' ? '#ff4fd8' : '#ff9a3a';
  sockets.forEach((s, i) => {
    const m = hush ? { id: cls === 'hush_hive' ? 'heavy' : 'laser', lvl: 1 } : setup.hull[i];
    if (!m) return;
    let t = s, muzzles = [s];
    if (!hush) {
      t = model(m.id === 'heavy' ? 'turret_heavy' : 'turret_pulse', { laser_glow: laserCol, mod_laser: faction === 'player' ? '#ff6a5f' : paint.accent });
      t.position.copy(s.position); g.add(t); muzzles = anchors(t, 'muzzle');
    }
    guns.push({ obj: t, id: m.id, lvl: m.lvl, turret: !hush, cd: Math.random() * .5, muzzles, color: laserCol });
  });
  anchors(hull, 'engine').forEach(e => {
    const f = new THREE.Mesh(FLAME_GEO, hush ? hushFlameMat : flameMat);
    f.position.copy(e.position); g.add(f); flames.push(f);
  });
  return { g, hull, guns, flames };
}

function makeShip(opt) {
  // opt: { cls, faction, paint, setup, pos, name, boss, hostile, home }
  const hush = opt.cls.startsWith('hush');
  const setup = opt.setup || (hush ? null : aiSetup(opt.cls, opt.boss ? 3 : 0));
  const st = hush ? (opt.cls === 'hush_hive' ? { hull: 2600, shield: 600, regen: 8, speed: 70, pickup: 0, repair: 0 } : { hull: 90, shield: 40, regen: 2, speed: 150, pickup: 0, repair: 0 })
    : stats(opt.cls, setup);
  const o = buildShipObj(opt.cls, opt.paint || LOOKS[0], setup, opt.faction);
  const sh = SHIP[opt.cls];
  const e = {
    type: 'ship', ...opt, setup, st, ...o,
    pos: o.g.position, vel: new V3(), heading: rnd(0, 6.28), dest: null,
    hpMax: st.hull, hp: st.hull, shMax: st.shield, sh: st.shield, shPause: 0, lastHit: -99,
    maxSpeed: st.speed / 7.5, radius: (() => { const s = new THREE.Box3().setFromObject(o.hull).getSize(new V3()); return Math.max(s.x, s.z) * .42; })(),
    target: null, firing: false, state: 'patrol', angry: false, thrustK: 0, alive: true,
  };
  e.accel = e.maxSpeed * 1.7;
  e.pos.copy(opt.pos || new V3());
  e.g.rotation.y = e.heading;
  const shield = new THREE.Mesh(new THREE.SphereGeometry(e.radius * 1.05, 32, 16), SHIELD_MAT.clone());
  shield.material.uniforms.uT.value = 9; shield.scale.y = .55;
  e.g.add(shield); e.shield = shield;
  scene.add(e.g); ents.push(e);
  return e;
}

function spawnOre(zone, pos) {
  const z = zone || pick(['haven', 'haven', 'frontier', 'frontier', 'frontier', 'badlands', 'void']);
  let p = pos;
  for (let i = 0; !p && i < 50; i++) {
    const c = z === 'badlands' ? BAD : z === 'void' ? VOID : STATION;
    const r = z === 'haven' ? rnd(70, HAVEN_R - 5) : z === 'frontier' ? rnd(HAVEN_R + 10, WORLD - 20) : rnd(10, (z === 'void' ? VOID_R : BAD_R) - 10);
    const a = rnd(0, 6.283), q = new V3(c.x + Math.cos(a) * r, 0, c.z + Math.sin(a) * r);
    if (Math.abs(q.x) < WORLD - 10 && Math.abs(q.z) < WORLD - 10 && zoneAt(q) === z) p = q;
  }
  if (!p) return;
  const ore = ORE[pick(ZONES[z].ores)];
  const g = model('ore_' + Math.floor(rnd(0, 4)), { vein: ore.color });
  g.position.copy(p); g.rotation.set(rnd(0, 6), rnd(0, 6), rnd(0, 6));
  g.scale.setScalar(2.2);
  const glow = glowSprite(ore.color, 8, .2); glow.position.y = -.2; const holder = new THREE.Group(); holder.add(g, glow); holder.position.copy(p); g.position.set(0, 0, 0);
  scene.add(holder);
  ores.push({ type: 'ore', g: holder, rock: g, pos: holder.position, ore, radius: 2.6, spin: new V3(rnd(-.4, .4), rnd(-.4, .4), rnd(-.4, .4)), taken: false });
}

function buildWorld() {
  station = model('station_wheel');
  station.scale.setScalar(2); station.position.set(0, -13, 0); scene.add(station);
  const sg = glowSprite('#8fb0c0', 60, .05); sg.position.set(0, -14, 0); scene.add(sg);
  earth = model('planet_earth'); earth.scale.setScalar(2);
  const tilt = new THREE.Group(); tilt.rotation.set(1.2, 0, .4); tilt.position.set(40, -95, -4); tilt.add(earth); planetL.add(tilt);
  const moon = model('moon'); moon.position.set(58, -95, -30); planetL.add(moon);
  const ringed = model('planet_ringed'); ringed.scale.setScalar(1.6); ringed.position.set(-60, -150, 48); ringed.rotation.z = .3; planetL.add(ringed);
  const red = model('planet_red'); red.rotation.set(1.1, 0, .5); red.position.set(70, -140, 60); planetL.add(red);
  const sun = model('sun'); sun.scale.setScalar(.6); sun.position.set(-170, -260, -210); planetL.add(sun);
  const sglow = glowSprite('#e8a860', 80, .2); sglow.position.copy(sun.position); planetL.add(sglow);
  for (let i = 0; i < 55; i++) spawnOre();
  // plain rocks for decoration
  for (let i = 0; i < 90; i++) {
    const r = model('rock_' + (i % 3)); const s = rnd(.6, 2);
    r.scale.setScalar(s); r.position.set(rnd(-WORLD, WORLD), rnd(-14, -3), rnd(-WORLD, WORLD)); r.rotation.set(rnd(0, 6), rnd(0, 6), 0);
    if (r.position.distanceTo(STATION) > 70) scene.add(r);
  }
  // zone markers: faint rings on the floor
  for (const [c, r, col] of [[STATION, HAVEN_R, ZONES.haven.color], [BAD, BAD_R, ZONES.badlands.color], [VOID, VOID_R, ZONES.void.color]]) {
    const ring = new THREE.Mesh(new THREE.RingGeometry(r - .6, r, 96).rotateX(-Math.PI / 2),
      new THREE.MeshBasicMaterial({ color: col, transparent: true, opacity: .16, depthWrite: false }));
    ring.position.set(c.x, -16, c.z); scene.add(ring);
  }
  const vglow = glowSprite('#24163a', 420, .45); vglow.position.set(VOID.x, -40, VOID.z); scene.add(vglow);
  const bglow = glowSprite('#3a1a14', 400, .3); bglow.position.set(BAD.x, -40, BAD.z); scene.add(bglow);
  // NPCs
  for (let i = 0; i < 6; i++) spawnPilot();
  for (let i = 0; i < 5; i++) spawnEnemy('wakeful', 'mili', BAD, true);
  for (let i = 0; i < 2; i++) spawnEnemy('wakeful', 'bigs', BAD, true);
  spawnEnemy('wakeful', 'maxf', BAD, true, true);
  for (let i = 0; i < 3; i++) spawnEnemy('wakeful', 'mili', new V3(rnd(-300, 300), 0, rnd(-420, -200)), false);
  for (let p = 0; p < 2; p++) { const c = VOID.clone().add(new V3(rnd(-80, 80), 0, rnd(-80, 80))); for (let i = 0; i < 4; i++) spawnEnemy('hush', 'hush_drone', c, true); }
  spawnEnemy('hush', 'hush_hive', VOID, true, true);
}
function spawnPilot() {
  const cls = pick(['micro', 'micro', 'midt', 'maxt']);
  const a = rnd(0, 6.28), r = rnd(30, 200);
  const e = makeShip({ cls, faction: 'pilot', paint: PAL.pilot, pos: new V3(Math.cos(a) * r, 0, Math.sin(a) * r), name: 'Pilot · ' + SHIP[cls].name });
  e.state = 'toOre';
}
function spawnEnemy(faction, cls, home, hostile, boss) {
  const pos = home.clone().add(new V3(rnd(-100, 100), 0, rnd(-100, 100)));
  const name = faction === 'hush' ? (cls === 'hush_hive' ? 'Hush Hive' : 'Hush Drone') : 'Wakeful ' + SHIP[cls].name;
  makeShip({ cls, faction, paint: PAL.wakeful, pos, home: home.clone(), hostile, boss, name: boss ? name + ' (boss)' : name });
}

function spawnPlayer() {
  const p = player ? player.pos.clone() : new V3(0, 0, 30);
  const heading = player ? player.heading : 0;
  if (player) removeShip(player);
  const look = LOOKS.find(l => l.id === S.look);
  player = makeShip({ cls: S.cls, faction: 'player', paint: look, setup: setupOf(S.cls), pos: p, name: 'You' });
  player.heading = heading; player.cargoCap = player.st.cargo;
}
function removeShip(e) {
  e.alive = false; scene.remove(e.g);
  const i = ents.indexOf(e); if (i >= 0) ents.splice(i, 1);
}

// ---------------------------------------------------------------- flight
const tmp = new V3(), tmp2 = new V3();
function fly(e, dt) {
  let want = tmp.set(0, 0, 0);
  if (e.dest) {
    const d = tmp2.copy(e.dest).sub(e.pos); d.y = 0;
    const dist = d.length(), stop = e.stopAt || 0;
    if (dist > stop + .15) {
      const sp = Math.min(e.maxSpeed, Math.sqrt(2 * e.accel * .8 * (dist - stop)));
      want.copy(d).multiplyScalar(sp / dist);
    } else if (!e.keepDest) e.dest = null;
  }
  const dv = want.sub(e.vel), max = e.accel * dt, l = dv.length();
  e.thrustK += ((e.dest ? Math.min(1, l / (e.maxSpeed * .2) + .35) : .12) - e.thrustK) * Math.min(1, dt * 6);
  if (l > max && l > 0) dv.multiplyScalar(max / l);
  e.vel.add(dv);
  if (!e.dest) e.vel.multiplyScalar(1 - Math.min(1, dt * .8));   // light drag
  e.pos.addScaledVector(e.vel, dt);
  e.pos.x = THREE.MathUtils.clamp(e.pos.x, -WORLD, WORLD); e.pos.z = THREE.MathUtils.clamp(e.pos.z, -WORLD, WORLD);
  const sp = e.vel.length();
  if (sp > .6) {
    const target = Math.atan2(-e.vel.x, -e.vel.z);
    let da = target - e.heading; da = Math.atan2(Math.sin(da), Math.cos(da));
    e.heading += da * Math.min(1, dt * 5);
    e.g.rotation.z = THREE.MathUtils.lerp(e.g.rotation.z, THREE.MathUtils.clamp(-da * .6, -.45, .45), Math.min(1, dt * 4));
  }
  e.g.rotation.y = e.heading;
  const fl = .25 + e.thrustK * 1.4 + Math.sin(performance.now() * .04 + e.radius) * .08;
  for (const f of e.flames) f.scale.set(1 + e.thrustK * .3, 1, fl);
}

// ---------------------------------------------------------------- combat
function fireGun(e, gun, target) {
  const m = gun.muzzles[(gun.n = (gun.n || 0) + 1) % gun.muzzles.length];
  const from = m.getWorldPosition(new V3()); from.y = Math.max(from.y, .4);
  const heavy = gun.id === 'heavy';
  const speed = heavy ? 55 : 75;
  const lead = target.vel.clone().multiplyScalar(from.distanceTo(target.pos) / speed);
  const dir = target.pos.clone().add(lead).sub(from); dir.y = 0; dir.normalize();
  const b = model(heavy ? 'bolt_heavy' : 'bolt_pulse', { laser_glow: gun.color });
  b.position.copy(from); b.rotation.y = Math.atan2(-dir.x, -dir.z);
  const g = glowSprite(gun.color, heavy ? 2.6 : 1.6, .9); b.add(g);
  scene.add(b);
  const k = e.faction === 'player' ? 1 : .35;
  const interval = heavy ? .9 : .32;
  bolts.push({ obj: b, vel: dir.multiplyScalar(speed), life: (LASER_RANGE + 6) / speed, owner: e, target, dmg: MODS[gun.id].out.dps * MARKS[gun.lvl].mult * interval * k });
  gun.cd = interval * rnd(.9, 1.1);
  const flash = glowSprite(gun.color, heavy ? 2.2 : 1.4, 1); flash.position.copy(from);
  addFx(flash, .12, (f, k2) => { f.material.opacity = 1 - k2; });
}
function updateGuns(e, dt) {
  const t = e.firing && e.target && e.target.alive ? e.target : null;
  const inRange = t && t.pos.distanceTo(e.pos) < LASER_RANGE;
  const allowed = e.faction !== 'player' || ZONES[zoneAt(e.pos)].weapons;
  for (const gun of e.guns) {
    if (gun.turret) {
      let want = 0;
      if (t) { e.g.worldToLocal(tmp.copy(t.pos)); want = Math.atan2(-(tmp.x - gun.obj.position.x), -(tmp.z - gun.obj.position.z)); }
      let da = want - gun.obj.rotation.y; da = Math.atan2(Math.sin(da), Math.cos(da));
      gun.obj.rotation.y += da * Math.min(1, dt * 8);
    }
    gun.cd -= dt;
    if (inRange && allowed && gun.cd <= 0) fireGun(e, gun, t);
  }
}
function damage(e, dmg, from, attacker) {
  if (!e.alive) return;
  e.lastHit = now;
  if (attacker === player && e.faction !== 'player') { e.angry = true; e.state = 'attack'; e.target = player; e.firing = true; }
  if (e.sh > 0) {
    e.sh -= dmg;
    const u = e.shield.material.uniforms;
    e.shield.worldToLocal(u.uHit.value.copy(from)); u.uHit.value.y *= .3; u.uHit.value.normalize(); u.uT.value = 0;
    if (e.sh <= 0) { dmg = -e.sh; e.sh = 0; e.shPause = 5; } else dmg = 0;
  }
  if (dmg > 0) {
    e.hp -= dmg;
    sparks(from, '#ffb35a', 5);
  }
  if (e.hp <= 0) destroy(e, attacker);
}
function sparks(p, color, n) {
  for (let i = 0; i < n; i++) {
    const m = new THREE.Mesh(SPARK_GEO, new THREE.MeshBasicMaterial({ color, transparent: true }));
    m.position.copy(p); const v = new V3(rnd(-1, 1), rnd(0, 1), rnd(-1, 1)).multiplyScalar(rnd(4, 10));
    addFx(m, .45, (o, k, dt) => { o.position.addScaledVector(v, dt); o.material.opacity = 1 - k; o.scale.setScalar(1 - k * .7); });
  }
}
function breakApart(obj, pos, materialFrom, n, size) {
  const mats = [];
  obj.traverse(m => { if (m.isMesh && !(m.material instanceof THREE.ShaderMaterial) && m.material.isMeshStandardMaterial) mats.push(m.material); });
  for (let i = 0; i < n; i++) {
    const mat = (mats[i % mats.length] || new THREE.MeshStandardMaterial({ color: '#666' })).clone();
    mat.transparent = true;
    const m = new THREE.Mesh(CHUNK_GEO, mat);
    m.position.copy(pos).add(new V3(rnd(-1, 1), rnd(0, .5), rnd(-1, 1)).multiplyScalar(size * .5));
    m.scale.setScalar(rnd(.5, 1.3) * size * .6);
    const v = m.position.clone().sub(pos).setY(rnd(-.5, .5)).normalize().multiplyScalar(rnd(1.5, 4.5));
    const spin = new V3(rnd(-4, 4), rnd(-4, 4), rnd(-4, 4)), s0 = m.scale.x;
    addFx(m, rnd(1.1, 1.8), (o, k, dt) => {
      o.position.addScaledVector(v, dt); o.rotation.x += spin.x * dt; o.rotation.y += spin.y * dt;
      o.material.opacity = 1 - k * k; o.scale.setScalar(s0 * (1 - k * .5));
    });
  }
}
function explode(pos, size, color = '#ffa040') {
  const f = glowSprite(color, size * 3, 1); f.position.copy(pos).setY(1);
  addFx(f, .6, (o, k) => { o.scale.setScalar(size * (3 + k * 6)); o.material.opacity = 1 - k; });
  sparks(pos, '#ffd080', 12);
}
function destroy(e, attacker) {
  e.alive = false;
  explode(e.pos, e.radius, e.faction === 'hush' ? '#ff4fd8' : '#ffa040');
  breakApart(e.g, e.pos, null, 10 + Math.round(e.radius * 3), Math.min(2, e.radius * .5));
  removeShip(e);
  if (e === player) return playerDied();
  if (target === e) setTarget(null);
  if (attacker === player) {
    gainXp(e.boss ? 50 : 8);
    achieve('kill', 'First kill', 'Wrecks can be looted: click them.');
    if (e.faction !== 'pilot') spawnWreck(e);
  }
  setTimeout(() => e.faction === 'pilot' ? spawnPilot() : spawnEnemy(e.faction, e.cls, e.home || BAD, e.hostile, e.boss), 40000);
}
function spawnWreck(e) {
  const loot = {};
  const table = e.faction === 'hush' ? (e.boss ? { core: [4, 6], relic: [6, 9] } : { scrap: [1, 3] })
    : e.cls === 'mili' ? { scrap: [1, 3] } : e.cls === 'bigs' ? { boards: [6, 9], lens: [4, 6] } : { core: [6, 9], relic: [4, 6] };
  for (const k in table) loot[k] = Math.round(rnd(table[k][0], table[k][1]));
  const g = model('wreck', { paint_main_dark: mix((e.paint || LOOKS[0]).main, '#20242e', .45) });
  g.scale.setScalar(Math.max(.9, e.radius * .4)); g.position.copy(e.pos); g.rotation.y = rnd(0, 6);
  const glow = glowSprite('#ffd36b', 3.5, .3); g.add(glow);
  scene.add(g);
  wrecks.push({ type: 'wreck', g, pos: g.position, radius: Math.max(1.5, e.radius * .6), loot, spin: rnd(-.2, .2), taken: false });
}

// ---------------------------------------------------------------- collecting
let collecting = null;   // { item, t, dur }
function updateCollect(dt) {
  if (!player.alive) return;
  if (collecting) {
    collecting.t += dt;
    const k = collecting.t / collecting.dur, it = collecting.item;
    if (Math.random() < dt * 40) flowParticle(it, it.type === 'ore' ? it.ore.color : '#ffd36b');
    if (it.type === 'ore') eachMat(it.rock, m => { if (m.name === 'vein') m.emissiveIntensity = Math.max(0, 2.5 * (1 - k)); });
    if (k >= 1) finishCollect(it);
    return;
  }
  while (S.queue.length && S.queue[0].taken) S.queue.shift();
  const it = S.queue[0];
  if (!it) { player.stopAt = 0; return; }
  const d = it.pos.distanceTo(player.pos);
  if (d > it.radius + player.radius + 2.5) { player.dest = it.pos.clone(); player.stopAt = it.radius + player.radius + 1; }
  else {
    if (it.type === 'ore' && cargoUsed() + 100 > player.cargoCap) { toast('Cargo full: sell at the station'); S.queue.shift(); return; }
    it.taken = true; player.dest = null;
    collecting = { item: it, t: 0, dur: 1.1 / (1 + player.st.pickup / 100) };
  }
}
function flowParticle(it, color) {
  const m = new THREE.Mesh(SPARK_GEO, new THREE.MeshBasicMaterial({ color, transparent: true, blending: THREE.AdditiveBlending }));
  const a = it.pos.clone().add(new V3(rnd(-1, 1), rnd(0, .6), rnd(-1, 1)));
  const side = new V3(rnd(-3, 3), rnd(1, 3), rnd(-3, 3));
  m.scale.setScalar(rnd(.8, 1.6));
  addFx(m, .55, (o, k) => {
    const b = player.pos;
    o.position.lerpVectors(a, b, k * k).addScaledVector(side, Math.sin(k * Math.PI) * .5);
    o.material.opacity = 1 - k * .5;
  });
}
function finishCollect(it) {
  collecting = null;
  S.queue.shift();
  if (it.type === 'ore') {
    S.cargo[it.ore.id] = (S.cargo[it.ore.id] || 0) + 100;
    breakApart(it.rock, it.pos, null, 8, 1.1);
    scene.remove(it.g); ores.splice(ores.indexOf(it), 1);
    gainXp(1); toast('+100 ' + it.ore.name, it.ore.color);
    achieve('ore', 'First ore', 'Sell it at Earth Station (fly over it).');
    setTimeout(() => spawnOre(), 15000);
  } else {
    for (const k in it.loot) { S.salvage[k] = (S.salvage[k] || 0) + it.loot[k]; toast('+' + it.loot[k] + ' ' + SALV[k][0], SALV[k][1]); }
    breakApart(it.g, it.pos, null, 10, 1.2);
    scene.remove(it.g); wrecks.splice(wrecks.indexOf(it), 1);
  }
}
const cargoUsed = () => Object.values(S.cargo).reduce((a, b) => a + b, 0);

// ---------------------------------------------------------------- AI
function updateAI(e, dt) {
  if (e.faction === 'pilot') return pilotAI(e, dt);
  const d = player.alive ? e.pos.distanceTo(player.pos) : 1e9;
  const playerSafe = player.alive && player.pos.distanceTo(STATION) < STATION_R + 10;
  if (player.alive && !playerSafe && ((e.hostile && d < SENSOR) || e.angry)) { e.state = 'attack'; e.target = player; e.firing = true; }
  if (d > FORGET || playerSafe || !player.alive) { if (e.state === 'attack') { e.state = 'patrol'; e.dest = null; } e.angry = false; e.firing = false; e.target = null; }
  if (e.state === 'attack') {
    const away = e.pos.clone().sub(player.pos); away.y = 0;
    if (away.lengthSq() < .01) away.set(1, 0, 0);
    const orbit = e.orbit || (e.orbit = rnd(-1, 1) > 0 ? 1 : -1);
    away.setLength(e.boss ? 26 : 18).applyAxisAngle(new V3(0, 1, 0), orbit * .6);
    e.dest = player.pos.clone().add(away); e.stopAt = 0;
  } else if (!e.dest || e.pos.distanceTo(e.dest) < 3) {
    const h = e.home || e.pos;
    e.dest = h.clone().add(new V3(rnd(-60, 60), 0, rnd(-60, 60))); e.stopAt = 0;
    if (e.pos.distanceTo(STATION) < HAVEN_R) e.dest = h.clone();
  }
}
function pilotAI(e, dt) {
  if (e.state === 'toOre') {
    if (!e.oreT || e.oreT.taken || !ores.includes(e.oreT)) {
      const near = ores.filter(o => !o.taken && zoneAt(o.pos) !== 'badlands' && zoneAt(o.pos) !== 'void').sort((a, b) => a.pos.distanceTo(e.pos) - b.pos.distanceTo(e.pos));
      e.oreT = near[Math.floor(rnd(0, Math.min(4, near.length)))];
      if (!e.oreT) return;
    }
    e.dest = e.oreT.pos.clone(); e.stopAt = e.radius + 2;
    if (e.pos.distanceTo(e.oreT.pos) < e.radius + 3.5) { e.state = 'mine'; e.mineT = 0; }
  } else if (e.state === 'mine') {
    e.dest = null; e.mineT += dt;
    const o = e.oreT;
    if (!o || o.taken) { e.state = 'toOre'; return; }
    if (Math.random() < dt * 25) { const m = new THREE.Mesh(SPARK_GEO, new THREE.MeshBasicMaterial({ color: o.ore.color, transparent: true, blending: THREE.AdditiveBlending })); const a = o.pos.clone(); addFx(m, .5, (p, k) => { p.position.lerpVectors(a, e.pos, k); p.material.opacity = 1 - k; }); }
    if (e.mineT > 1.6) {
      o.taken = true; breakApart(o.rock, o.pos, null, 7, 1); scene.remove(o.g); ores.splice(ores.indexOf(o), 1); setTimeout(() => spawnOre(), 15000);
      e.loads = (e.loads || 0) + 1; e.state = e.loads >= 3 ? 'toStation' : 'toOre';
    }
  } else if (e.state === 'toStation') {
    e.dest = STATION.clone().add(new V3(rnd(-8, 8), 0, rnd(-8, 8))); e.stopAt = 0; e.state = 'docking';
  } else if (e.state === 'docking' && !e.dest) { e.loads = 0; e.state = 'toOre'; }
}

// ---------------------------------------------------------------- player
let now = 0, target = null, hover = null;
const ringPts = (() => {
  const n = 28, p = new Float32Array(n * 3);
  for (let i = 0; i < n; i++) { p[i * 3] = Math.cos(i / n * 6.283); p[i * 3 + 2] = Math.sin(i / n * 6.283); }
  const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(p, 3));
  const m = new THREE.Points(g, new THREE.PointsMaterial({ size: 4, sizeAttenuation: false, color: '#aaa', transparent: true, depthWrite: false }));
  m.visible = false; scene.add(m); return m;
})();
function setTarget(e) {
  target = e;
  if (player) { player.target = e; player.firing = false; }
}
function gainXp(n) {
  S.xp += n;
  while (S.xp >= S.level * 55) { S.xp -= S.level * 55; S.level++; toast('Level ' + S.level + '!', '#9a5fe0'); }
}
function playerDied() {
  collecting = null; S.queue = []; S.cargo = {};
  setTarget(null);
  const sh = SHIP[S.cls];
  $('deathTxt').textContent = 'Your ' + sh.name + ' and its cargo are gone. Coins, salvage, modules and the setup stay.';
  const btns = $('deathBtns'); btns.innerHTML = '';
  const respawn = cls => { $('death').classList.remove('open'); S.cls = cls; player = null; spawnPlayerAt(STATION.clone().add(new V3(0, 0, 30))); };
  if (sh.price) btns.append(button('Get it back · ' + fmt(sh.price * .1), () => { S.coins -= sh.price * .1; respawn(S.cls); }, S.coins < sh.price * .1));
  btns.append(button('Take the free Nano', () => { if (!S.ships.includes('nano')) S.ships.push('nano'); respawn('nano'); }));
  setTimeout(() => $('death').classList.add('open'), 900);
}
function spawnPlayerAt(p) { spawnPlayer(); player.pos.copy(p); player.vel.set(0, 0, 0); }

// ---------------------------------------------------------------- input
const ray = new THREE.Raycaster(), ndc = new THREE.Vector2(), plane = new THREE.Plane(new V3(0, 1, 0), 0);
function worldAt(ev) {
  ndc.set(ev.clientX / innerWidth * 2 - 1, -(ev.clientY / innerHeight) * 2 + 1);
  ray.setFromCamera(ndc, camera);
  return ray.ray.intersectPlane(plane, new V3()) || player.pos.clone();
}
function thingAt(p) {
  let best = null, bd = 1e9;
  for (const list of [ents, ores, wrecks]) for (const e of list) {
    if (e === player || e.taken) continue;
    const d = e.pos.distanceTo(p) - (e.radius + 1);
    if (d < 0 && d < bd) { bd = d; best = e; }
  }
  return best;
}
let holding = false, lastClick = { t: 0, e: null };
canvas.addEventListener('pointerdown', ev => {
  if (ev.button !== 0 || !player || !player.alive) return;
  canvas.setPointerCapture(ev.pointerId);
  const p = worldAt(ev), hit = thingAt(p);
  if (hit && (hit.type === 'ore' || hit.type === 'wreck')) {
    if (!S.queue.includes(hit)) S.queue.push(hit);
    return;
  }
  if (hit && hit.type === 'ship') {
    const dbl = lastClick.e === hit && now - lastClick.t < .4;
    lastClick = { t: now, e: hit };
    if (target !== hit) setTarget(hit);
    else if (dbl) {
      if (hit.faction === 'pilot') toast('Pilots cannot be attacked');
      else if (!ZONES[zoneAt(player.pos)].weapons) toast('Weapons are locked in Haven');
      else { player.firing = !player.firing; player.target = hit; }
    }
    return;
  }
  holding = true; S.queue = []; player.dest = p; player.stopAt = 0;
});
canvas.addEventListener('pointermove', ev => {
  if (!player) return;
  const p = worldAt(ev);
  if (holding) player.dest = p;
  const h = thingAt(p); hover = h && h.type === 'ship' ? h : null;
  canvas.style.cursor = h ? 'pointer' : 'default';
});
addEventListener('pointerup', () => { holding = false; });
addEventListener('contextmenu', ev => ev.preventDefault());
const keys = {};
addEventListener('keydown', ev => {
  keys[ev.key.toLowerCase()] = true;
  if (ev.key === 'Escape') closeOv();
  if (ev.key.toLowerCase() === 'r' && ov.kind === 'fit') { fitRot = !fitRot; renderFitSide(); }
});
addEventListener('keyup', ev => { keys[ev.key.toLowerCase()] = false; });
function keyFly() {
  if (!player || !player.alive || $('ov').classList.contains('open')) return;
  const x = (keys.d ? 1 : 0) - (keys.a ? 1 : 0), z = (keys.s ? 1 : 0) - (keys.w ? 1 : 0);
  if (x || z) { S.queue = []; player.dest = player.pos.clone().add(new V3(x, 0, z).setLength(8)); player.stopAt = 0; }
}

// ---------------------------------------------------------------- HUD
const ICONS = {
  fit: 'M4 4h7v7H4zM13 4h7v7h-7zM4 13h7v7H4zM15 13h3v3h3v2h-3v3h-2v-3h-3v-2h2z',
  lab: 'M9 2h6v2h-1v5l5 9a2 2 0 0 1-2 3H7a2 2 0 0 1-2-3l5-9V4H9zM8 15l-2 4h12l-2-4z',
  trade: 'M7 4h10l2 4H5zM4 9h16v2H4zM6 12h12l-1 8H7zM10 14v4h4v-4z',
  garage: 'M12 2l3 6 6 2-4 4 1 7-6-3-6 3 1-7-4-4 6-2z',
  models: 'M12 2l9 5v10l-9 5-9-5V7zM12 4.3L5.5 8 12 11.7 18.5 8zM5 9.7v6.1l6 3.4v-6.1zm14 0l-6 3.4v6.1l6-3.4z',
  help: 'M12 2a10 10 0 1 1 0 20 10 10 0 0 1 0-20zm0 14a1.3 1.3 0 1 0 0 2.6A1.3 1.3 0 0 0 12 16zm0-10c-2.2 0-3.8 1.4-3.8 3.4h2.2c0-.9.7-1.4 1.6-1.4.9 0 1.5.5 1.5 1.3 0 1.6-2.6 1.7-2.6 4.4h2.2c0-1.9 2.7-2.2 2.7-4.6C15.8 7.3 14.3 6 12 6z',
  trophy: 'M6 3h12v3h3v3a4 4 0 0 1-4 4 5 5 0 0 1-4 3v2h3v3H8v-3h3v-2a5 5 0 0 1-4-3 4 4 0 0 1-4-4V6h3zm-1 5v1a2 2 0 0 0 1 1.7V8zm13 0v2.7A2 2 0 0 0 19 9V8z',
};
const MENU = [['fit', 'Fit', () => openFit()], ['lab', 'Lab', () => toast('The lab is not part of this art prototype')],
  ['trophy', 'Achievements', () => toast('Achievements: ' + (S.achievements.size ? [...S.achievements].join(', ') : 'none yet'))],
  ['models', 'Models (Blender)', () => openGallery()], ['trade', 'Trade', () => openTrade(), true], ['garage', 'Garage', () => openGarage(), true], ['help', 'Help', () => openHelp()]];
for (const [ic, name, fn, st] of MENU) {
  const b = document.createElement('button');
  b.className = 'mbtn hex' + (st ? ' station hidden' : ''); b.title = name; b.dataset.id = ic;
  b.innerHTML = `<div class="hex"><svg viewBox="0 0 24 24"><path d="${ICONS[ic]}"/></svg></div>`;
  b.onclick = fn; $('menu').append(b);
}
function button(text, fn, disabled) { const b = document.createElement('button'); b.className = 'b'; b.textContent = text; b.onclick = fn; b.disabled = !!disabled; return b; }
function toast(text, color) {
  const t = document.createElement('div'); t.className = 'toast'; t.textContent = text;
  if (color) t.style.borderLeftColor = color;
  $('toasts').append(t); setTimeout(() => t.remove(), 3200);
  while ($('toasts').children.length > 5) $('toasts').firstChild.remove();
}
function achieve(id, title, text) {
  if (S.achievements.has(title)) return;
  S.achievements.add(title); toast('Achievement · ' + title + ' — ' + text, '#ffcf3f');
}
const setBar = (id, t, v, max) => { $('b' + id).style.transform = `scaleX(${max ? Math.max(0, Math.min(1, v / max)) : 0})`; $('t' + id).textContent = fmt(v) + '/' + fmt(max); };
let docked = false, hudT = 0;
function updateHud(dt) {
  hudT -= dt; if (hudT > 0) return; hudT = .1;
  if (player) {
    setBar('Hp', 0, Math.max(0, player.hp), player.hpMax);
    setBar('Sh', 0, player.sh, player.shMax);
    setBar('Ca', 0, cargoUsed(), player.cargoCap);
  }
  setBar('Xp', 0, S.xp, S.level * 55);
  $('lvlN').textContent = S.level; $('coins').textContent = fmt(S.coins);
  const z = player ? zoneAt(player.pos) : 'haven';
  $('place').textContent = 'SOL · ' + ZONES[z].name.toUpperCase();
  $('place').style.borderColor = ZONES[z].color;
  const over = player && player.alive && player.pos.distanceTo(STATION) < STATION_R;
  if (over !== docked) {
    docked = over;
    document.querySelectorAll('.mbtn.station').forEach(b => b.classList.toggle('hidden', !over));
    $('dock').style.display = over ? 'block' : 'none';
    if (over) achieve('dock', 'Docked', 'Earth Station is now your respawn point.');
    if (!over && (ov.kind === 'trade' || ov.kind === 'garage')) closeOv();
  }
  drawMap(z);
}
const mapC = $('map').getContext('2d');
function drawMap(z) {
  const c = mapC, W = 300, H = 260;
  c.clearRect(0, 0, W, H);
  c.fillStyle = '#121418'; c.fillRect(0, 0, W, H);
  const s = 118 / WORLD, cx = W / 2, cy = H / 2;
  const P = p => [cx + p.x * s, cy + p.z * s];
  c.globalAlpha = .18;
  for (const [p, r, col] of [[STATION, HAVEN_R, ZONES.haven.color], [BAD, BAD_R, ZONES.badlands.color], [VOID, VOID_R, ZONES.void.color]]) {
    c.fillStyle = col; c.beginPath(); c.arc(...P(p), r * s, 0, 7); c.fill();
  }
  c.globalAlpha = 1;
  c.strokeStyle = '#ffffff22'; c.lineWidth = 1;
  for (let i = -2; i <= 2; i++) { c.beginPath(); c.moveTo(cx + i * 50, 0); c.lineTo(cx + i * 50, H); c.stroke(); c.beginPath(); c.moveTo(0, cy + i * 50); c.lineTo(W, cy + i * 50); c.stroke(); }
  c.fillStyle = '#9aa3b5'; c.beginPath(); c.arc(...P(STATION), 9, 0, 7); c.fill();
  for (const e of ents) {
    if (e === player) continue;
    c.fillStyle = e.faction === 'pilot' || (!e.hostile && e.state !== 'attack') ? '#b8bfcc' : '#ff9a3a';
    c.fillRect(P(e.pos)[0] - 2.5, P(e.pos)[1] - 2.5, 5, 5);
  }
  if (player && player.alive) {
    const [x, y] = P(player.pos);
    c.save(); c.translate(x, y); c.rotate(-player.heading); c.fillStyle = '#fff';
    c.beginPath(); c.moveTo(0, -8); c.lineTo(6, 6); c.lineTo(-6, 6); c.fill(); c.restore();
    if (!docked) {   // side of the map that faces the station
      const a = Math.atan2(STATION.z - player.pos.z, STATION.x - player.pos.x);
      c.strokeStyle = '#8fb0c0'; c.lineWidth = 10; c.beginPath(); c.arc(cx, cy, 150, a - .35, a + .35); c.stroke();
    }
  }
  c.strokeStyle = ZONES[z].color; c.lineWidth = 10;
  c.beginPath(); c.moveTo(W / 2, 0); c.lineTo(W, H / 4); c.lineTo(W, H * .75); c.lineTo(W / 2, H); c.lineTo(0, H * .75); c.lineTo(0, H / 4); c.closePath(); c.stroke();
}
$('map').onclick = () => toast('Galaxy map: not part of this art prototype');
function updateLabel() {
  const e = (hover && hover.alive && hover) || (target && target.alive && target);
  const el = $('label');
  ringPts.visible = !!(target && target.alive);
  if (target && target.alive) {
    ringPts.position.copy(target.pos).setY(.2); ringPts.scale.setScalar(target.radius + 1.2);
    ringPts.material.color.set(player.firing && player.target === target ? '#ff3b30' : target.faction === 'pilot' || (!target.hostile && target.state !== 'attack') ? '#b8bfcc' : '#ff9a3a');
    ringPts.rotation.y += .01;
  }
  if (!e) { el.style.display = 'none'; return; }
  const p = e.pos.clone(); p.y = 1; p.z -= e.radius + 1; p.project(camera);
  el.style.display = 'block';
  el.style.left = (p.x + 1) / 2 * innerWidth + 'px'; el.style.top = (1 - p.y) / 2 * innerHeight + 'px';
  el.innerHTML = `${e.name}<div class="mini"><i style="width:${e.shMax ? e.sh / e.shMax * 100 : 0}%;background:var(--sh)"></i></div><div class="mini"><i style="width:${e.hp / e.hpMax * 100}%;background:var(--hp)"></i></div>`;
}

// ---------------------------------------------------------------- overlay viewer (Fit, Garage, Models)
const vcan = $('vcan');
const vr = new THREE.WebGLRenderer({ canvas: vcan, antialias: true, alpha: true });
vr.setPixelRatio(Math.min(devicePixelRatio, 2)); vr.toneMapping = THREE.ACESFilmicToneMapping;
const vscene = new THREE.Scene();
const vcam = new THREE.PerspectiveCamera(35, 1, .1, 500);
vscene.add(new THREE.HemisphereLight('#c8d0dc', '#1a1a20', 1.0));
const vsun = new THREE.DirectionalLight('#fff3e0', 2.4); vsun.position.set(-4, 10, -3); vscene.add(vsun);
const vroot = new THREE.Group(); vscene.add(vroot);
const ov = { kind: null, spin: true, yaw: 0, pitch: .9, dist: 10 };
let vdrag = null;
vcan.addEventListener('pointerdown', ev => { vdrag = { x: ev.clientX, y: ev.clientY, moved: false }; vcan.setPointerCapture(ev.pointerId); });
vcan.addEventListener('pointermove', ev => {
  if (!vdrag) return fitHover(ev);
  const dx = ev.clientX - vdrag.x, dy = ev.clientY - vdrag.y;
  if (Math.abs(dx) + Math.abs(dy) > 4) vdrag.moved = true;
  if (vdrag.moved && ov.kind !== 'fit') { ov.yaw -= dx * .01; ov.pitch = THREE.MathUtils.clamp(ov.pitch + dy * .01, .1, 1.5); ov.spin = false; vdrag.x = ev.clientX; vdrag.y = ev.clientY; }
});
vcan.addEventListener('pointerup', ev => { if (vdrag && !vdrag.moved && ov.kind === 'fit') fitClick(ev); vdrag = null; });
vcan.addEventListener('wheel', ev => { ov.dist = THREE.MathUtils.clamp(ov.dist * (1 + Math.sign(ev.deltaY) * .1), 2, 200); ev.preventDefault(); }, { passive: false });
function openOv(kind, title, sub) {
  ov.kind = kind; $('ovTitle').textContent = title; $('ovSub').textContent = sub || '';
  $('ov').classList.add('open'); $('ovLeft').innerHTML = ''; $('ovRight').innerHTML = ''; $('ovHint').textContent = '';
  $('ovLeft').style.cssText = ''; $('ovRight').style.cssText = '';
  $('ovLeft').style.display = kind === 'help' ? 'none' : '';
  $('ovView').style.display = kind === 'trade' || kind === 'help' ? 'none' : '';
  vroot.clear();
}
function closeOv() { $('ov').classList.remove('open'); ov.kind = null; vroot.clear(); }
$('ovClose').onclick = closeOv;
function frame(obj, pitch = .9) {
  const box = new THREE.Box3().setFromObject(obj), sph = box.getBoundingSphere(new THREE.Sphere());
  ov.center = sph.center; ov.dist = sph.radius * 2.9 + 1; ov.pitch = pitch;
}
function renderViewer(dt) {
  if (!ov.kind || ov.kind === 'trade') return;
  const w = vcan.clientWidth, h = vcan.clientHeight;
  if (vcan.width !== Math.floor(w * vr.getPixelRatio())) vr.setSize(w, h, false);
  vcam.aspect = w / Math.max(1, h); vcam.updateProjectionMatrix();
  if (ov.spin) ov.yaw += dt * .4;
  const c = ov.center || new V3();
  vcam.position.set(c.x + Math.sin(ov.yaw) * Math.cos(ov.pitch) * ov.dist, c.y + Math.sin(ov.pitch) * ov.dist, c.z + Math.cos(ov.yaw) * Math.cos(ov.pitch) * ov.dist);
  vcam.lookAt(c);
  vr.render(vscene, vcam);
}
function listItem(parent, text, sub, color, on, fn) {
  const d = document.createElement('div'); d.className = 'item' + (on ? ' on' : '');
  d.innerHTML = `${color ? `<span class="sw" style="background:${color}"></span>` : ''}<span class="n">${text}</span><span class="c">${sub || ''}</span>`;
  d.onclick = fn; parent.append(d); return d;
}
function h3(parent, t) { const e = document.createElement('h3'); e.textContent = t; parent.append(e); }

// ---- Models gallery
const GALLERY = [
  ['Ships', SHIPS.map(s => ['ship_' + s.id, s.name])],
  ['Faction looks', [['ship_micro@pilot', 'Earth pilot · Micro'], ['ship_maxt@pilot', 'Earth pilot · Max Transporter'], ['ship_bigs@wakeful', 'Wakeful · Big Speed'], ['ship_maxf@wakeful', 'Wakeful · Max Fighter (boss)'], ['hush_drone', 'Hush Drone'], ['hush_hive', 'Hush Hive (boss)']]],
  ['Ship insides', SHIPS.flatMap(s => Array.from({ length: s.floors }, (_, f) => ['interior_' + s.id + '_' + f, s.name + ' · Floor ' + (f + 1)]))],
  ['Modules', [['module_shield', 'Shield'], ['module_generator', 'Generator'], ['module_cargo', 'Cargo'], ['module_repair', 'Repair Bot'], ['module_pickup', 'Pickup Booster'], ['module_thruster', 'Thruster'], ['turret_pulse', 'Pulse Laser'], ['turret_heavy', 'Heavy Laser'], ['bolt_pulse', 'Pulse bolt'], ['bolt_heavy', 'Heavy bolt']]],
  ['Space', [['station_wheel', 'Earth Station (Wheel)'], ...ORES.map((o, i) => ['ore_' + (i % 4) + '#' + o.id, o.name + ' ore']), ['rock_0', 'Rock'], ['rock_1', 'Rock 2'], ['wreck', 'Wreck'], ['salvage', 'Salvage']]],
  ['Planets', [['planet_earth', 'Earth'], ['planet_ringed', 'Ringed giant'], ['planet_red', 'Red planet'], ['moon', 'Moon'], ['sun', 'Sun']]],
];
let galSel = 'ship_micro';
function openGallery() {
  openOv('models', 'Models', 'made in Blender (blender/build_models.py), flat colours only');
  const left = $('ovLeft');
  for (const [group, items] of GALLERY) {
    h3(left, group);
    const l = document.createElement('div'); l.className = 'list'; left.append(l);
    for (const [id, name] of items) listItem(l, name, '', null, id === galSel, () => { galSel = id; openGallery(); });
  }
  let [name, mod] = galSel.split(/[@#]/);
  let colors;
  if (galSel.includes('@')) colors = paint(PAL[mod]);
  if (galSel.includes('#')) colors = { vein: ORE[mod].color };
  const o = name.startsWith('ship_') ? buildShipObj(name.slice(5), colors ? PAL[mod] : LOOKS.find(l => l.id === S.look), aiSetup(name.slice(5), 3), mod || 'player').g : model(name, colors);
  vroot.add(o); frame(o, .8); ov.spin = true;
  $('ovHint').textContent = 'Drag: turn · wheel: zoom';
  const r = $('ovRight');
  let tris = 0; o.traverse(m => { if (m.isMesh) tris += m.geometry.index ? m.geometry.index.count / 3 : m.geometry.attributes.position.count / 3; });
  r.innerHTML = `<h3>${name}</h3><div class="kv"><span>Triangles</span><span>${fmt(tris)}</span><span>Materials</span><span>${new Set((() => { const a = []; o.traverse(m => m.isMesh && a.push(m.material.name)); return a; })()).size}</span></div>
  <h3>Colours</h3><div class="muted">No textures. Each part is one flat colour; paint_main / paint_accent are swapped per look and faction, the glowing veins per mineral, laser colour per side.</div>`;
}

// ---- Fit
const TILE_Y = .36;   // top of the grid tiles (blender/ships.py TILE_Z)
let fitLayer = 0, fitSel = { id: 'shield', lvl: 1 }, fitRot = false, fitView = null;
function openFit() {
  const sh = SHIP[S.cls];
  if (fitLayer > sh.floors) fitLayer = 0;
  openOv('fit', 'Fit · ' + sh.name, sh.floors + (sh.floors > 1 ? ' floors' : ' floor') + ' · ' + sh.w + '×' + sh.h + ' grid · ' + sh.engines + ' engine · ' + sh.outer + ' laser slots');
  const left = $('ovLeft');
  h3(left, 'Lift');
  const lift = document.createElement('div'); lift.className = 'lift'; left.append(lift);
  lift.append(button('Hull (outside)', () => { fitLayer = sh.floors; openFit(); }));
  for (let f = sh.floors - 1; f >= 0; f--) lift.append(button('Floor ' + (f + 1), () => { fitLayer = f; openFit(); }));
  [...lift.children].forEach((b, i) => b.classList.toggle('on', (i === 0 && fitLayer === sh.floors) || (i > 0 && fitLayer === sh.floors - i)));
  h3(left, 'Ship');
  const st = stats(S.cls, setupOf(S.cls));
  const kv = document.createElement('div'); kv.className = 'kv'; left.append(kv);
  kv.innerHTML = [['HP', st.hull], ['Shield', st.shield], ['Cargo', st.cargo], ['Speed', Math.round(st.speed)], ['Laser dps', Math.round(st.dps)], ['Power', Math.round(st.use) + ' / ' + Math.round(st.power)]].map(([k, v]) => `<span>${k}</span><span>${typeof v === 'number' ? fmt(v) : v}</span>`).join('');
  buildFitView();
  renderFitSide();
}
function buildFitView() {
  vroot.clear();
  const sh = SHIP[S.cls], setup = setupOf(S.cls), look = LOOKS.find(l => l.id === S.look);
  if (fitLayer === sh.floors) {
    const o = buildShipObj(S.cls, look, setup, 'player');
    o.flames.forEach(f => f.scale.z = .6);
    vroot.add(o.g);
    fitView = { hull: o.hull, sockets: anchors(o.hull, 'socket') };
    fitView.sockets.forEach((s, i) => {
      if (setup.hull[i]) return;
      const ring = new THREE.Mesh(new THREE.RingGeometry(.22, .3, 6).rotateX(-Math.PI / 2), new THREE.MeshBasicMaterial({ color: '#ff6a5f', transparent: true, opacity: .8 }));
      ring.position.copy(s.position).setY(s.position.y + .02); vroot.add(ring);
    });
    frame(o.g, 1.2); ov.yaw = 0; ov.spin = false;
    $('ovHint').textContent = 'Click a laser slot to fit the chosen laser, click a laser to take it off';
    return;
  }
  const inter = model('interior_' + S.cls + '_' + fitLayer, paint(look));
  vroot.add(inter);
  fitView = { inter, eslots: anchors(inter, 'eslot') };
  for (const it of setup.floors[fitLayer]) vroot.add(moduleMesh(it, cellPos(it.c + (it.w - 1) / 2, it.r + (it.h - 1) / 2)));
  setup.engines[fitLayer].forEach((it, i) => { if (it) { const m = moduleMesh({ ...it, w: 1, h: 1 }, fitView.eslots[i].position.clone()); vroot.add(m); } });
  fitView.ghost = null;
  frame(inter, 1.25); ov.yaw = 0; ov.spin = false; ov.dist *= 1.05;
  $('ovHint').textContent = 'Click a cell to fit the chosen module · click a module to take it off · R rotates 1×2';
}
function cellPos(c, r) { const sh = SHIP[S.cls]; return new V3(c - (sh.w - 1) / 2, TILE_Y, r - (sh.h - 1) / 2); }
function moduleMesh(it, pos) {
  const m = model(it.id === 'laser' || it.id === 'heavy' ? (it.id === 'heavy' ? 'turret_heavy' : 'turret_pulse') : 'module_' + it.id, { lamp: MARKS[it.lvl].color });
  m.position.copy(pos);
  const w = it.w || 1, h = it.h || 1;
  m.scale.set(w, Math.min(w, h), h);
  return m;
}
function renderFitSide() {
  if (ov.kind !== 'fit') return;
  const r = $('ovRight'); r.innerHTML = '';
  const sh = SHIP[S.cls], hullLayer = fitLayer === sh.floors, setup = setupOf(S.cls);
  const ids = hullLayer ? ['laser', 'heavy'] : ['shield', 'generator', 'cargo', 'repair', 'pickup', 'thruster'];
  if (!ids.includes(fitSel.id)) fitSel = { id: ids[0], lvl: 1 };
  h3(r, hullLayer ? 'Lasers' : 'Modules');
  const l = document.createElement('div'); l.className = 'list'; r.append(l);
  const used = {}; allMods(setup).forEach(it => used[it.id + ':' + it.lvl] = (used[it.id + ':' + it.lvl] || 0) + 1);
  for (const id of ids) {
    const key = id + ':' + fitSel.lvl;
    listItem(l, MODS[id].name, (S.owned[key] || 0) - (used[key] || 0) + ' free', CAT[MODS[id].cat], fitSel.id === id, () => { fitSel = { id, lvl: fitSel.lvl }; renderFitSide(); });
  }
  h3(r, 'Level');
  const lv = document.createElement('div'); lv.className = 'lv'; r.append(lv);
  for (let i = 1; i <= 4; i++) { const b = button('M' + i, () => { fitSel.lvl = i; renderFitSide(); }); b.classList.toggle('on', fitSel.lvl === i); b.style.borderBottom = '3px solid ' + MARKS[i].color; lv.append(b); }
  const M = MODS[fitSel.id], sz = size(fitSel);
  const d = document.createElement('div'); d.className = 'muted';
  d.innerHTML = `${M.slot === 'inner' ? 'Inner grid' : M.slot === 'engine' ? 'Engine slot (below the grid)' : 'Laser slot (hull)'} · ${sz[0]}×${sz[1]}<br>` +
    Object.entries(M.out).map(([k, v]) => k + ' ' + fmt(v * modK(fitSel))).join(' · ') + (M.grows && fitSel.lvl === 2 ? '<br>R rotates (' + (fitRot ? 'turned' : 'upright') + ')' : '');
  r.append(d);
  h3(r, 'Owned');
  const o = document.createElement('div'); o.className = 'muted'; o.textContent = 'You own ' + (S.owned[fitSel.id + ':' + fitSel.lvl] || 0) + ' of ' + MARKS[fitSel.lvl].name + ' ' + M.name + '. Buy more at a station (Trade).';
  r.append(o);
}
function size(it) {
  const M = MODS[it.id]; if (!M.grows) return [1, 1];
  const s = MARKS[it.lvl].size; return fitRot ? [s[1], s[0]] : s;
}
function fitPick(ev) {
  const rect = vcan.getBoundingClientRect();
  ndc.set((ev.clientX - rect.left) / rect.width * 2 - 1, -((ev.clientY - rect.top) / rect.height) * 2 + 1);
  ray.setFromCamera(ndc, vcam);
  const p = ray.ray.intersectPlane(new THREE.Plane(new V3(0, 1, 0), -TILE_Y), new V3());
  return p;
}
function fitHover() { }
function fitClick(ev) {
  const p = fitPick(ev); if (!p) return;
  const sh = SHIP[S.cls], setup = setupOf(S.cls);
  const free = key => (S.owned[key] || 0) - allMods(setup).filter(it => it.id + ':' + it.lvl === key).length;
  const key = fitSel.id + ':' + fitSel.lvl;
  if (fitLayer === sh.floors) {
    let bi = -1, bd = .6;
    fitView.sockets.forEach((s, i) => { const d = Math.hypot(s.position.x - p.x, s.position.z - p.z); if (d < bd) { bd = d; bi = i; } });
    if (bi < 0) return;
    if (setup.hull[bi]) setup.hull[bi] = null;
    else if (MODS[fitSel.id].slot !== 'outer') return toast('Only lasers fit on the hull');
    else if (free(key) <= 0) return toast('No free ' + MARKS[fitSel.lvl].name + ' ' + MODS[fitSel.id].name + ' left');
    else setup.hull[bi] = { ...fitSel };
    return refit();
  }
  // engine slot?
  const ei = fitView.eslots.findIndex(s => Math.hypot(s.position.x - p.x, s.position.z - p.z) < .5);
  if (ei >= 0) {
    const eng = setup.engines[fitLayer];
    if (eng[ei]) eng[ei] = null;
    else if (fitSel.id !== 'thruster') return toast('Engine slots take thrusters');
    else if (free(key) <= 0) return toast('No free thruster of that level');
    else eng[ei] = { ...fitSel };
    return refit();
  }
  const c = Math.round(p.x + (sh.w - 1) / 2), r = Math.round(p.z + (sh.h - 1) / 2);
  if (c < 0 || r < 0 || c >= sh.w || r >= sh.h) return;
  const list = setup.floors[fitLayer];
  const at = list.findIndex(it => c >= it.c && c < it.c + it.w && r >= it.r && r < it.r + it.h);
  if (at >= 0) { list.splice(at, 1); return refit(); }
  if (MODS[fitSel.id].slot !== 'inner') return toast(MODS[fitSel.id].slot === 'engine' ? 'Thrusters go into the engine slots (blue arrows)' : 'Lasers go on the hull');
  const [w, h] = size(fitSel);
  if (sh.w === 1 && MODS[fitSel.id].grows && fitSel.lvl > 2) return toast('The 1-wide Nano takes growing modules only up to M2');
  const c0 = Math.min(c, sh.w - w), r0 = Math.min(r, sh.h - h);
  if (c0 < 0 || r0 < 0) return toast('Does not fit');
  for (const it of list) if (c0 < it.c + it.w && c0 + w > it.c && r0 < it.r + it.h && r0 + h > it.r) return toast('Those cells are taken');
  if (free(key) <= 0) return toast('No free ' + MARKS[fitSel.lvl].name + ' ' + MODS[fitSel.id].name + ' left');
  list.push({ ...fitSel, c: c0, r: r0, w, h });
  refit();
}
function refit() {
  const st = stats(S.cls, setupOf(S.cls));
  if (cargoUsed() > st.cargo) { toast('Refused: the carried cargo would not fit'); }
  const hp = player.hp, sh = player.sh;
  spawnPlayer(); player.hp = Math.min(hp, player.hpMax); player.sh = Math.min(sh, player.shMax);   // fitting never refills
  const keep = { yaw: ov.yaw, pitch: ov.pitch, dist: ov.dist };
  openFit(); Object.assign(ov, keep);
}

// ---- Garage
let garSel = null;
function openGarage() {
  garSel = garSel || S.cls;
  const sh = SHIP[garSel];
  openOv('garage', 'Garage · Earth Station', 'choose or buy a ship, pick a paint');
  const left = $('ovLeft');
  h3(left, 'Ships');
  const l = document.createElement('div'); l.className = 'list'; left.append(l);
  for (const s of SHIPS) listItem(l, s.name, S.ships.includes(s.id) ? (s.id === S.cls ? 'flying' : 'owned') : fmt(s.price), null, s.id === garSel, () => { garSel = s.id; openGarage(); });
  const o = buildShipObj(garSel, LOOKS.find(x => x.id === S.look), setupOf(garSel), 'player');
  o.flames.forEach(f => f.scale.z = 1);
  vroot.add(o.g); frame(o.g, .7); ov.spin = true;
  $('ovHint').textContent = 'Drag: turn · wheel: zoom';
  const r = $('ovRight');
  h3(r, sh.name + ' · ' + sh.role);
  const kv = document.createElement('div'); kv.className = 'kv'; r.append(kv);
  kv.innerHTML = [['Floors', sh.floors], ['Grid', sh.w + '×' + sh.h], ['Engine slots', sh.engines], ['Laser slots', sh.outer], ['HP', sh.hull], ['Cargo', sh.cargo], ['Base speed', sh.speed], ['Mass', sh.mass], ['Price', fmt(sh.price)]].map(([k, v]) => `<span>${k}</span><span>${v}</span>`).join('');
  const act = document.createElement('div'); act.style.cssText = 'margin:12px 0;display:flex;gap:6px'; r.append(act);
  if (!S.ships.includes(garSel)) act.append(button('Buy · ' + fmt(sh.price), () => { S.coins -= sh.price; S.ships.push(garSel); achieve('ship', 'New ship', sh.name + ' is in your garage.'); openGarage(); }, S.coins < sh.price));
  else if (garSel !== S.cls) act.append(button('Fly this ship', () => {
    if (cargoUsed() > stats(garSel, setupOf(garSel)).cargo) return toast('Refused: your cargo would not fit');
    S.cls = garSel; spawnPlayer(); openGarage();
  }));
  h3(r, 'Paint');
  const sw = document.createElement('div'); sw.className = 'swatches'; r.append(sw);
  for (const lk of LOOKS) {
    const d = document.createElement('div'); d.className = 'swatch' + (lk.id === S.look ? ' on' : ''); d.style.background = lk.main;
    d.innerHTML = `<i style="background:${lk.accent}"></i>`; d.title = lk.name + (S.looksOwned.includes(lk.id) ? '' : ' · ' + fmt(lk.price));
    d.onclick = () => {
      if (!S.looksOwned.includes(lk.id)) { if (S.coins < lk.price) return toast('Not enough coins'); S.coins -= lk.price; S.looksOwned.push(lk.id); }
      S.look = lk.id; spawnPlayer(); openGarage();
    };
    sw.append(d);
  }
}

// ---- Trade
function openTrade() {
  openOv('trade', 'Trade · Earth Station', 'sell cargo, buy modules');
  const left = $('ovLeft'); left.style.width = '320px';
  h3(left, 'Cargo');
  const l = document.createElement('div'); l.className = 'list'; left.append(l);
  let total = 0;
  for (const id in S.cargo) {
    const v = S.cargo[id] * RV[ORE[id].tier]; total += v;
    listItem(l, ORE[id].name, fmt(S.cargo[id]) + ' · ' + fmt(v), ORE[id].color, false, () => { S.coins += v; delete S.cargo[id]; openTrade(); });
  }
  if (!total) l.innerHTML = '<div class="muted">Empty. Click glowing rocks in space to collect ore.</div>';
  else left.append(button('Sell all · ' + fmt(total), () => { S.coins += total; S.cargo = {}; toast('+' + fmt(total) + ' coins', '#ffcf3f'); openTrade(); }));
  h3(left, 'Salvage (kept, never sold)');
  const sl = document.createElement('div'); sl.className = 'list'; left.append(sl);
  for (const id in S.salvage) listItem(sl, SALV[id][0], S.salvage[id], SALV[id][1], false, () => { });
  if (!Object.keys(S.salvage).length) sl.innerHTML = '<div class="muted">Nothing yet. Loot wrecks of enemy ships.</div>';
  const r = $('ovRight'); r.style.width = 'auto'; r.style.flex = '1';
  h3(r, 'Modules');
  const tb = document.createElement('div'); tb.className = 'list'; r.append(tb);
  for (const id in MODS) {
    const row = document.createElement('div'); row.className = 'item'; row.style.cursor = 'default';
    row.innerHTML = `<span class="sw" style="background:${CAT[MODS[id].cat]}"></span><span class="n">${MODS[id].name}</span>`;
    for (let lvl = 1; lvl <= 4; lvl++) {
      const price = MODS[id].price * MARKS[lvl].price;
      const b = button('M' + lvl + ' · ' + fmt(price) + ' (' + (S.owned[id + ':' + lvl] || 0) + ')', () => { S.coins -= price; S.owned[id + ':' + lvl] = (S.owned[id + ':' + lvl] || 0) + 1; openTrade(); }, S.coins < price);
      b.style.borderBottom = '3px solid ' + MARKS[lvl].color; row.append(b);
    }
    tb.append(row);
  }
}

function openHelp() {
  openOv('help', 'Galaxy Drifters · 3D low poly art prototype', 'an art test, not the game');
  $('ovView').style.display = 'none';
  const r = $('ovRight'); r.style.width = 'auto'; r.style.flex = '1';
  r.innerHTML = `<div class="muted" style="font-size:13px;line-height:1.6">
  <h3>Fly</h3>Click to fly to a spot. Hold and move to steer. WASD also works.
  <h3>Collect</h3>Click a glowing rock (ore) or a wreck. The ship flies there and pulls it in. Several clicks make a queue.
  <h3>Fight</h3>Click a ship to focus it; double-click to fire, again to stop. Turrets aim on their own. Weapons are locked in Haven (green ring).
  Badlands (red, east) attack on sight, the Deep Void (purple, west) holds the Hush.
  <h3>Station</h3>Fly over Earth Station: Trade and Garage appear in the menu. It is also your respawn point.
  <h3>Fit</h3>Opens the inside of your ship. Use the lift for floors and the hull. Modules can be swapped anywhere.
  <h3>Models</h3>Every model in the scene was built in Blender from code and exported as one GLB; browse them all there.
  <h3>Prototype shortcuts</h3>You start with 10 000 000 coins and spare modules so every ship and module can be tried.</div>`;
}

// ---------------------------------------------------------------- main loop
let last = performance.now();
function tick(t) {
  requestAnimationFrame(tick);
  const dt = Math.max(0, Math.min(.05, (t - last) / 1000)); last = t; now += dt;
  if (!player) return;
  keyFly();
  if (player.alive) updateCollect(dt);
  for (const e of [...ents]) {
    if (!e.alive) continue;
    if (e !== player) updateAI(e, dt);
    fly(e, dt);
    updateGuns(e, dt);
    if (e.shPause > 0) e.shPause -= dt; else e.sh = Math.min(e.shMax, e.sh + e.st.regen * dt);
    if (now - e.lastHit > 10) e.hp = Math.min(e.hpMax, e.hp + e.hpMax * .02 * dt * (1 + e.st.repair / 100));
    e.shield.material.uniforms.uT.value += dt;
    e.shield.visible = e.shield.material.uniforms.uT.value < .8;
  }
  for (let i = bolts.length - 1; i >= 0; i--) {
    const b = bolts[i];
    b.obj.position.addScaledVector(b.vel, dt); b.life -= dt;
    const t2 = b.target;
    if (t2.alive && tmp.copy(b.obj.position).setY(0).distanceTo(t2.pos) < t2.radius * .9) { damage(t2, b.dmg, b.obj.position, b.owner); b.life = 0; }
    if (b.life <= 0) { scene.remove(b.obj); bolts.splice(i, 1); }
  }
  for (let i = fx.length - 1; i >= 0; i--) {
    const f = fx[i]; f.t += dt;
    const k = Math.min(1, f.t / f.life); f.update(f.obj, k, dt);
    if (k >= 1) { scene.remove(f.obj); fx.splice(i, 1); }
  }
  for (const o of ores) { o.rock.rotation.x += o.spin.x * dt; o.rock.rotation.y += o.spin.y * dt; }
  for (const w of wrecks) w.g.rotation.y += w.spin * dt;
  station.rotation.y += dt * .02; earth.rotation.y += dt * .02;
  // camera, parallax layers, darkness in the Deep Void
  const focus = player.pos;
  camera.position.copy(focus).add(CAM_OFF); camera.lookAt(focus);
  for (const l of layers) { const k = 1 - l.userData.f; l.position.set(focus.x * k, 0, focus.z * k); }
  sunL.position.set(focus.x - 40, 80, focus.z - 30); sunL.target.position.copy(focus);
  const dark = player.pos.distanceTo(VOID) < VOID_R ? .25 : 1;
  sunL.intensity += (2.6 * dark - sunL.intensity) * Math.min(1, dt * 2);
  updateHud(dt); updateLabel();
  composer.render();
  renderViewer(dt);
}

window.GD = { S, ents, ores, wrecks, get player() { return player; }, spawnPlayer, aiSetup, openFit, openGarage, openGallery, openTrade };   // for poking around in the console
loadModels().then(() => {
  buildWorld();
  spawnPlayer();
  $('loading').remove();
  toast('Welcome to Sol. Click a glowing rock to collect ore.', '#3fd6a8');
  requestAnimationFrame(tick);
}).catch(err => { $('loading').textContent = 'Could not load models: ' + err; console.error(err); });
};
