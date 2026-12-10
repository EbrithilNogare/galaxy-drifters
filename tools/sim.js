/* The Sim runner (docs/testing.md → The three runners): plays a scenario on the Sim with no engine and writes out/sim/<name>/
   (state-<snapshot>.json, events.ndjson, map-<snapshot>.svg, result.json). Exit 1 when an expectation failed, 2 when the scenario cannot be read.
     npm run sim -- <scenario.json> [--png]     --png also turns every map into a PNG next to it (tools/play.js --svg, needs Chromium), to look at
   The work is done by the C# runner (game/Assets/_Game/DevTools/Scenarios/Runner~), built and started by tools/dotnet.js. */
const fs = require('node:fs'), path = require('node:path'), { spawnSync } = require('node:child_process');
const root = path.join(__dirname, '..'), args = process.argv.slice(2), png = args.includes('--png');
const rest = args.filter(a => a !== '--png');
if (!rest.some(a => !a.startsWith('--'))) { console.error('usage: npm run sim -- <scenario.json> [--png]'); process.exit(2); }

// The output folder is out/sim/<scenario name> (its "name", else the file name); passed on, so nothing is read back from the runner's text.
const file = rest.find(a => !a.startsWith('--') && rest[rest.indexOf(a) - 1] !== '--out');
let name = null;
try { name = JSON.parse(fs.readFileSync(path.resolve(root, file), 'utf8')).name; } catch { /* the runner says what is wrong with the file */ }
const dir = rest.includes('--out') ? rest[rest.indexOf('--out') + 1] : path.join('out/sim', String(name || path.basename(file, '.json')).replace(/[^\w-]/g, '_'));
const passed = rest.includes('--out') ? rest : [...rest, '--out', dir];

const run = spawnSync(process.execPath, [path.join(__dirname, 'dotnet.js'), 'run', ...passed], { cwd: root, encoding: 'utf8' });
process.stdout.write(run.stdout);
process.stderr.write(run.stderr);
let status = run.status ?? 1;
if (png && status <= 1) {
  const maps = fs.readdirSync(path.join(root, dir)).filter(f => /^map-.*\.svg$/.test(f)).map(f => path.join(root, dir, f));
  const shot = spawnSync(process.execPath, [path.join(__dirname, 'play.js'), '--svg', ...maps], { cwd: root, stdio: 'inherit' });
  if (shot.status) status = shot.status;
}
process.exitCode = status;
