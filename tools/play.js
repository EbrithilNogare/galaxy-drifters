/* Plays the Unity web build in headless Chromium and checks that it draws something: node tools/play.js [scenario.json] [--swiftshader] [--build <run-id>]
   (no option)        serves out/build/web (npm run unity -- build-web-dev) with Unity's headers; Chromium uses the PC's graphics card
   <scenario.json>    (npm run play -- <scenario>) also runs the scenario in the dev build through window.gd.runScenario (the C# interpreter of
                      DevTools/Scenarios), phone and desktop each: out/play/<name>/<shot>-<snapshot>.png, state-<snapshot>.json, console.log, result.json;
                      exit 1 on a failed expectation, a page error, a phone and a desktop run that end in different Sim hashes, or a
                      snapshot with "differs" whose picture is the same as the earlier one's (under 0.1% of the pixels changed)
   --svg <files>      no game: turns SVG maps (npm run sim -- <scenario> writes them) into PNGs next to them, to look at
   --swiftshader      Chromium draws in software, the way it must in the cloud (these 3 flags, or WebGL draws black)
   --build <run-id>   serves the web artifact of a GitHub run instead (gh run download, into out/build/run-<id>/, kept)
   Saves out/play/spike/<gpu|swiftshader>[-run-<id>]/: phone.png (844x390 at 3x), desktop.png (1920x1080), console.log, result.json;
   a dev build (TestBridge, window.gd) also <shot>-state.json (gd.state()) and <shot>-log.json (gd.log()). With window.gd it waits for gd.ready
   and 10 frames; without it (release) until the picture is calm. Either way the game must log its "data_ok" line (App/View/GameData.cs).
   A shot is black when under 1% of the canvas (0.2% once gd.ready said the game runs) has a pixel brighter than 40 of 255. WebGL that fails shows a pure black canvas or the page's
   dark grey (35,31,32); a drawn frame, even a dark one, has a lit ship or stars well above 1%. Exit 1 when a shot is black or the page threw. */
const fs = require('node:fs'), path = require('node:path'), http = require('node:http'), { spawnSync } = require('node:child_process');
const { chromium } = require('playwright');
const root = path.join(__dirname, '..'), args = process.argv.slice(2);
const soft = args.includes('--swiftshader'), runId = args.includes('--build') ? args[args.indexOf('--build') + 1] : null;
const svgFiles = args.includes('--svg') ? args.slice(args.indexOf('--svg') + 1).filter(a => !a.startsWith('--')) : null; // --svg: draw maps to PNG and stop
const scenarioFile = svgFiles ? null : args.find((a, i) => !a.startsWith('--') && args[i - 1] !== '--build'); // a scenario to play (docs/testing.md → Scenarios), else the spike's check
const SHOTS = [
  { name: 'phone', viewport: { width: 844, height: 390 }, deviceScaleFactor: 3, isMobile: true, hasTouch: true,
    userAgent: 'Mozilla/5.0 (Linux; Android 14; Pixel 8) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0.0.0 Mobile Safari/537.36' }, // a phone, as the page sees it: touch, 3x
  { name: 'desktop', viewport: { width: 1920, height: 1080 }, deviceScaleFactor: 1 },
];
const TIMEOUT = 60000, BRIGHT = 40, MIN_LIT = 0.01, MIN_LIT_READY = 0.002, CALM = 3, MIN_DIFF = 0.001;
// MIN_LIT_READY: with the TestBridge, gd.ready already says the game runs, so the small Nano and the stars (0.6% lit) count as drawn (user, 2026-12-10).
// MIN_DIFF: a snapshot with "differs" changes at least 0.1% of the pixels.
const TYPES = { '.html': 'text/html', '.js': 'application/javascript', '.wasm': 'application/wasm', '.data': 'application/octet-stream', '.json': 'application/json', '.css': 'text/css', '.png': 'image/png', '.ico': 'image/x-icon', '.svg': 'image/svg+xml' };

function findIndex(dir) { // the folder holding index.html, however deep the artifact put it
  if (fs.existsSync(path.join(dir, 'index.html'))) return dir;
  for (const e of fs.readdirSync(dir, { withFileTypes: true })) {
    const found = e.isDirectory() && findIndex(path.join(dir, e.name));
    if (found) return found;
  }
  return null;
}

function buildDir() {
  if (!runId) return path.join(root, 'out/build/web');
  if (!/^\d+$/.test(runId || '')) throw new Error('--build needs a GitHub run id (digits)'); // it reaches a shell on Windows
  const dir = path.join(root, 'out/build', `run-${runId}`);
  if (!fs.existsSync(dir)) {
    const r = spawnSync('gh', ['run', 'download', runId, '--pattern', 'web-*', '--dir', dir], { stdio: 'inherit', shell: process.platform === 'win32' });
    if (r.status !== 0) { fs.rmSync(dir, { recursive: true, force: true }); throw new Error(`gh run download ${runId} failed`); } // no half download kept as a cache
  }
  return dir;
}

function serve(dir) { // Unity's rules: .gz and .br files say how they are packed, the type is the one under the suffix
  const server = http.createServer((req, res) => {
    let file;
    try { file = path.join(dir, decodeURIComponent(new URL(req.url, 'http://x').pathname)); } catch { res.writeHead(400).end(); return; }
    const rel = path.relative(dir, file);
    if (rel.startsWith('..') || path.isAbsolute(rel)) { res.writeHead(403).end(); return; }
    if (fs.existsSync(file) && fs.statSync(file).isDirectory()) file = path.join(file, 'index.html');
    if (!fs.existsSync(file)) { res.writeHead(404).end(); return; }
    const enc = { '.gz': 'gzip', '.br': 'br' }[path.extname(file)];
    res.writeHead(200, { 'Content-Type': TYPES[path.extname(enc ? file.slice(0, -path.extname(file).length) : file)] || 'application/octet-stream',
      ...(enc && { 'Content-Encoding': enc }), 'Cache-Control': 'no-store', 'Content-Length': fs.statSync(file).size });
    fs.createReadStream(file).pipe(res);
  });
  return new Promise(ok => server.listen(0, '127.0.0.1', () => ok(server)));
}

/** Mean brightness (0-255) and the share of lit pixels of a PNG region, read by a page's canvas: no extra dependency. */
function analyse(page, png, box, scale) {
  return page.evaluate(async ({ b64, box, scale, bright }) => {
    const bmp = await createImageBitmap(await (await fetch(`data:image/png;base64,${b64}`)).blob());
    const x = Math.round(box.x * scale), y = Math.round(box.y * scale), w = Math.round(box.width * scale), h = Math.round(box.height * scale);
    const c = new OffscreenCanvas(w, h), g = c.getContext('2d');
    g.drawImage(bmp, x, y, w, h, 0, 0, w, h);
    const d = g.getImageData(0, 0, w, h).data;
    let sum = 0, lit = 0;
    for (let i = 0; i < d.length; i += 4) { sum += (d[i] + d[i + 1] + d[i + 2]) / 3; if (Math.max(d[i], d[i + 1], d[i + 2]) > bright) lit++; }
    return { mean: sum / (d.length / 4), lit: lit / (d.length / 4) };
  }, { b64: png.toString('base64'), box, scale, bright: BRIGHT });
}

/** The share of pixels that differ (any channel by more than 32 of 255) between two PNGs of the same size. */
function difference(page, a, b) {
  return page.evaluate(async ({ a, b }) => {
    const read = async b64 => {
      const bmp = await createImageBitmap(await (await fetch(`data:image/png;base64,${b64}`)).blob());
      const g = new OffscreenCanvas(bmp.width, bmp.height).getContext('2d');
      g.drawImage(bmp, 0, 0);
      return g.getImageData(0, 0, bmp.width, bmp.height).data;
    };
    const [p, q] = [await read(a), await read(b)];
    if (p.length !== q.length) return 1;
    let n = 0;
    for (let i = 0; i < p.length; i += 4) if (Math.max(Math.abs(p[i] - q[i]), Math.abs(p[i + 1] - q[i + 1]), Math.abs(p[i + 2] - q[i + 2])) > 32) n++;
    return n / (p.length / 4);
  }, { a: a.toString('base64'), b: b.toString('base64') });
}

/** A snapshot step with "differs": its picture must differ from the earlier snapshot's in every shot (the View drew the change). */
async function checkDiffers(tool, scenario, out, result) {
  let steps = [];
  try { steps = JSON.parse(scenario.text).steps || []; } catch { return; }
  for (const s of steps.filter(s => s.snapshot && s.differs))
    for (const { name: shot } of SHOTS) {
      const [a, b] = [s.differs, s.snapshot].map(n => path.join(out, `${shot}-${n}.png`));
      if (!fs.existsSync(a) || !fs.existsSync(b)) continue; // the run failed earlier and said so
      const share = await difference(tool, fs.readFileSync(a), fs.readFileSync(b));
      const ok = share >= MIN_DIFF;
      if (!ok) result.errors++;
      (result.differs ||= []).push({ shot, from: s.differs, to: s.snapshot, share: +share.toFixed(4), ok });
      console[ok ? 'log' : 'error'](`${shot}: ${s.snapshot} differs from ${s.differs} in ${(share * 100).toFixed(2)}% of pixels${ok ? '' : ` (needs ${MIN_DIFF * 100}%): the picture did not follow the Sim`}`);
    }
}

/** --svg: each SVG map becomes a PNG next to it (the Sim runner draws them; the AI looks at the PNG). No game, no graphics card. */
async function drawMaps(files) {
  if (!files.length) throw new Error('--svg needs SVG files');
  const browser = await chromium.launch(), page = await (await browser.newContext({ deviceScaleFactor: 1 })).newPage();
  for (const f of files) {
    await page.setContent(`<body style="margin:0">${fs.readFileSync(f, 'utf8')}</body>`);
    const png = f.replace(/\.svg$/i, '') + '.png';
    await page.locator('svg').screenshot({ path: png });
    console.log(`${path.relative(root, png)}`);
  }
  await browser.close();
}

/** Plays the scenario in the page (gd.runScenario, the C# interpreter): one PNG per snapshot, state JSON from the first shot. Returns the run's summary. */
async function playScenario(page, shot, scenario, out, result, note) {
  await page.exposeFunction('__gdSnapshot', async snap => {
    await page.screenshot({ path: path.join(out, `${shot}-${snap.name}.png`) });
    if (shot === SHOTS[0].name) fs.writeFileSync(path.join(out, `state-${snap.name}.json`), JSON.stringify(snap.state, null, 2) + '\n');
    console.log(`${shot}: snapshot ${snap.name} at tick ${snap.tick}`);
  });
  let run;
  try { run = await page.evaluate(json => window.gd.runScenario(json, window.__gdSnapshot), scenario.text); }
  catch (e) { result.errors++; note(`[${shot}] SCENARIO ERROR: ${e.message}`); console.error(`${shot}: scenario error: ${e.message}`); return null; }
  run.perf = await page.evaluate(() => window.gd.perf()).catch(() => null);
  for (const f of run.failures) { result.errors++; note(`[${shot}] FAILED steps[${f.step}] (tick ${f.tick}): ${f.message}`); console.error(`${shot}: FAILED steps[${f.step}] (tick ${f.tick}): ${f.message}`); }
  console.log(`${shot}: scenario ${run.name}: ${run.ticks} ticks, hash ${run.hash}, ${run.checked} expectation(s), ${run.failures.length} failed${run.perf ? `, frames avg ${run.perf.avgMs} ms max ${run.perf.maxMs} ms` : ''}`);
  return run;
}

async function main() {
  if (svgFiles) return drawMaps(svgFiles);
  let scenario = null;
  if (scenarioFile) {
    const text = fs.readFileSync(path.resolve(scenarioFile), 'utf8');
    let name = null;
    try { name = JSON.parse(text).name; } catch { /* the interpreter says what is wrong with it */ }
    scenario = { text, name: String(name || path.basename(scenarioFile, '.json')).replace(/[^\w-]/g, '_') };
  }
  const dir = findIndex(buildDir());
  if (!dir) throw new Error('no index.html found: build first (node tools/unity.js build-web-dev)');
  const out = scenario ? path.join(root, 'out/play', scenario.name) : path.join(root, 'out/play/spike', `${soft ? 'swiftshader' : 'gpu'}${runId ? `-run-${runId}` : ''}`);
  fs.rmSync(out, { recursive: true, force: true });
  fs.mkdirSync(out, { recursive: true });
  const server = await serve(dir), url = `http://127.0.0.1:${server.address().port}/`;
  const log = [], note = (...a) => log.push(`${new Date().toISOString()} ${a.join(' ')}`);
  const browser = await chromium.launch({ args: soft ? ['--use-gl=angle', '--use-angle=swiftshader-webgl', '--enable-unsafe-swiftshader'] : ['--enable-gpu', '--ignore-gpu-blocklist'] }); // headless Chromium falls back to software unless told
  const tool = await (await browser.newContext()).newPage(); // a blank page: reads pictures and asks which graphics card WebGL got
  const gpu = await tool.evaluate(() => {
    const gl = new OffscreenCanvas(1, 1).getContext('webgl2'), i = gl && gl.getExtension('WEBGL_debug_renderer_info');
    return gl ? (i ? gl.getParameter(i.UNMASKED_RENDERER_WEBGL) : 'webgl2 (name hidden)') : 'no webgl2';
  });
  console.log(`serving ${path.relative(root, dir)} at ${url}\nWebGL: ${gpu}`);
  const result = { build: path.relative(root, dir), mode: soft ? 'swiftshader' : 'gpu', webgl: gpu, shots: [], errors: 0 }, runs = [];
  if (!soft && /swiftshader|llvmpipe|no webgl/i.test(gpu)) { result.errors++; console.error('no graphics card: Chromium fell back to software (use --swiftshader on a machine without one)'); }
  for (const s of SHOTS) {
    const { name, ...opts } = s;
    const context = await browser.newContext(opts), page = await context.newPage();
    page.on('console', m => note(`[${name}] ${m.type()}: ${m.text()}`));
    page.on('pageerror', e => { result.errors++; note(`[${name}] PAGE ERROR: ${e.stack || e.message}`); });
    page.on('requestfailed', r => note(`[${name}] request failed: ${r.url()} ${r.failure()?.errorText}`));
    let dataOk = false;
    page.on('console', m => { if (/^data_ok /.test(m.text())) dataOk = true; });
    const started = Date.now(), canvas = page.locator('#unity-canvas');
    await page.goto(url, { waitUntil: 'commit' });
    let box, stats, prev, calm = 0, firstCalm = 0, loadMs = null, bridge = null;
    while (Date.now() - started < TIMEOUT) { // poll, no fixed sleep; done when the picture is lit and has stopped changing (the loader goes first)
      await page.waitForTimeout(250);
      box = await canvas.boundingBox().catch(() => null);
      if (!box || !box.width || !box.height) continue;
      if (await page.locator('#loader-error').isVisible()) { result.errors++; note(`[${name}] LOADER ERROR: ${await page.locator('#loader-error').innerText()}`); break; } // the page says it could not start: no use waiting
      if (await page.locator('#loader').isVisible()) continue; // our loader (name and line) is drawn over the canvas until the instance is ready
      bridge = await page.evaluate(() => (window.gd ? !!window.gd.ready : null)).catch(() => null); // dev builds have the TestBridge
      if (bridge === false) continue;
      if (bridge) { // ready: the Sim runs; let it draw a few frames, then one shot, no waiting for calm
        await page.evaluate(() => window.gd.frames(10));
        stats = await analyse(tool, await page.screenshot({ clip: box }), { x: 0, y: 0, width: box.width, height: box.height }, opts.deviceScaleFactor);
        if (stats.lit < MIN_LIT_READY) continue;
        loadMs = Date.now() - started;
        const state = await page.evaluate(() => window.gd.state());
        fs.writeFileSync(path.join(out, `${name}-state.json`), JSON.stringify(state, null, 2) + '\n');
        console.log(`${name}: gd.state() = ${JSON.stringify(state)}`);
        if (scenario) { const run = await playScenario(page, name, scenario, out, result, note); if (run) runs.push({ shot: name, ...run }); }
        break;
      }
      stats = await analyse(tool, await page.screenshot({ clip: box }), { x: 0, y: 0, width: box.width, height: box.height }, opts.deviceScaleFactor);
      const same = prev && Math.abs(stats.mean - prev.mean) < 0.05 && Math.abs(stats.lit - prev.lit) < 0.002;
      if (!same) firstCalm = Date.now() - started;
      calm = same ? calm + 1 : 0;
      prev = stats;
      if (stats.lit >= MIN_LIT && calm >= CALM) { loadMs = firstCalm; break; }
    }
    const png = await page.screenshot(); // the whole page, as a person would see it
    fs.writeFileSync(path.join(out, `${name}.png`), png);
    if (box) stats = await analyse(tool, png, box, opts.deviceScaleFactor);
    const black = loadMs === null || stats.lit < (bridge ? MIN_LIT_READY : MIN_LIT); // no timeout or loader error: the loader draws a lit name, so the pixels alone would not say
    if (!dataOk) { result.errors++; note(`[${name}] no "data_ok" line: the game data did not load (App/View/GameData.cs)`); }
    if (bridge) fs.writeFileSync(path.join(out, `${name}-log.json`), JSON.stringify(await page.evaluate(() => window.gd.log()), null, 2) + '\n');
    result.shots.push({ name, file: `${name}.png`, mean: stats && +stats.mean.toFixed(2), litShare: stats && +stats.lit.toFixed(4), verdict: black ? 'black' : 'drawn', loadMs, bridge: !!bridge, dataOk });
    console.log(`${name}: ${black ? 'BLACK' : 'drawn'}, mean ${stats?.mean.toFixed(1)}, lit ${((stats?.lit ?? 0) * 100).toFixed(1)}%, ${loadMs === null ? 'timed out' : `${loadMs} ms`}, ${bridge ? 'waited for gd.ready' : 'no TestBridge (pixel check)'}, data ${dataOk ? 'ok' : 'MISSING'}`);
    await context.close();
  }
  if (scenario) await checkDiffers(tool, scenario, out, result);
  await browser.close();
  server.close();
  if (scenario) {
    result.scenario = { name: scenario.name, runs };
    if (runs.length !== SHOTS.length) { result.errors++; console.error(`the scenario ran in ${runs.length} of ${SHOTS.length} shots (a dev build with the TestBridge is needed)`); }
    else if (new Set(runs.map(r => r.hash)).size > 1) { result.errors++; console.error(`phone and desktop ended in different Sim hashes (${runs.map(r => r.hash)}): the run is not deterministic`); }
  }
  result.ok = result.errors === 0 && result.shots.every(s => s.verdict === 'drawn');
  fs.writeFileSync(path.join(out, 'console.log'), log.join('\n') + '\n');
  fs.writeFileSync(path.join(out, 'result.json'), JSON.stringify(result, null, 2) + '\n');
  console.log(`${result.errors} error(s) (page errors, failed expectations). Saved ${path.relative(root, out)}/ (${result.ok ? 'ok' : 'FAILED'})`);
  process.exitCode = result.ok ? 0 : 1;
}
main().catch(e => { console.error(e.message); process.exitCode = 1; });
