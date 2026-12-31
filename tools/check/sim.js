/* Check topic: the Sim (docs/architecture.md → Sim and View, Assemblies). Engine-free folders have asmdefs with
   "noEngineReferences": true, and their code avoids what breaks determinism or fast Play Mode: threads and tasks, file IO,
   the clock, unseeded random, mutable statics, reflection (nobody: the JSON tree and hand-written readers need none). Every C# file has at most
   300 lines. A feature's tests (Features/<F>/Tests~) name no other feature (GD.Features.<Other>.): features know each other only through Core, so their
   tests read Core's components and the save, and a removed feature breaks no other's tests. The same holds for a feature's Unity tests (Features/<F>/View/Tests: its asmdef and code),
   except the two hosts every screen test loads the game through (HOSTS: the HUD opens the screens, Sol draws the world); a test of two features together goes in Editor/Tests. Then the Sim's dotnet tests run (tools/dotnet.js). Each ban is tested on a bad line below. */
const fs = require('node:fs'), path = require('node:path'), { spawnSync } = require('node:child_process');
const { root, bad, read, lines, files, short } = require('./ctx');

const GAME = path.join(root, 'game/Assets/_Game');
const ENGINE_FREE = /^(Core\/Sim|Data|App\/Sim|Features\/[^/]+\/Sim|DevTools\/Scenarios|DevTools\/Bot)(\/|$)/;   // relative to _Game
const BANS = [
  [/\bSystem\.Threading\b|\bThread(Pool)?\b|\bTask\b|\basync\b|\bawait\b|\bParallel\.|\bInterlocked\b|\block\s*\(/, 'threads and tasks'],
  [/\bSystem\.IO\b|\b(File|Directory|Path)\.\w+\(|\b(StreamReader|StreamWriter|FileStream)\b/, 'file IO'],
  [/\bDateTime(Offset)?\.(Now|UtcNow|Today)\b|\bStopwatch\b|\bEnvironment\.TickCount/, 'the clock (the Sim counts ticks)'],
  [/\bSystem\.Random\b|\bnew\s+Random\s*\(|\bUnityEngine\.Random\b|\bGuid\.NewGuid\b/, 'unseeded random (use the Sim\'s Rng)'],
  [/\bstatic\s+(?!readonly\b|class\b|partial\b|void\b|extern\b|implicit\b|explicit\b|async\b)[\w<>[\],.?]+(\s*<[^>]*>)?\s+\w+\s*(=(?![>=])|;|\{\s*(get|set))/, 'a mutable static (fast Play Mode keeps it between runs)'],
  [/\bstatic\s+readonly\s+(?!(int|uint|long|ulong|short|ushort|byte|sbyte|float|double|bool|char|string|decimal)\s+\w+\s*[=;])/, 'a static readonly object (its insides can still change between runs; only numbers, bools and strings)'],
  [/\bstatic\s+(readonly\s+)?event\b/, 'a static event (its listeners outlive the run)'],
  [/\bstatic\s+\([^)]*\)\s+\w+\s*(=(?![>=])|;|\{\s*(get|set))/, 'a mutable static tuple'],
  [/\((int|long)\)\s*(((global::)?System\.)?Math(F)?\.(Round|Floor|Ceiling))?\s*\([^;]*\bSimulation\.TickRate\b/, 'its own way from seconds to ticks (Simulation.Ticks rounds them, the same everywhere)'],
];
const REFLECTION = [/\bSystem\.Reflection\b|\bActivator\b|\btypeof\s*\(|\.GetType\s*\(|\bType\.GetType\b|\bAssembly\.|\bdynamic\b|\bJsonConvert\b|\bJsonSerializer\b|\.ToObject\s*<|\.FromObject\s*\(/, 'reflection'];

/* The problem of one engine-free asmdef, or null: no engine, and no precompiled references (the Sim needs no package). */
const asmdefProblem = def => def.noEngineReferences !== true ? 'an engine-free folder needs "noEngineReferences": true'
  : (def.precompiledReferences || []).length ? 'an engine-free asmdef may not use precompiled references (the Sim needs no package)' : null;

/* The problems of one engine-free C# file: comments and strings are not code. */
function bans(text) {
  const found = [], rules = [...BANS, REFLECTION];
  text.replace(/\/\*[\s\S]*?\*\//g, m => m.replace(/[^\n]/g, ' ')).split('\n').forEach((line, i) => {
    const code = line.replace(/@?"(?:[^"\\]|\\.)*"|'(?:[^'\\]|\\.)'/g, '""').replace(/\/\/.*$/, '');
    for (const [re, what] of rules) if (re.test(code)) found.push(`${i + 1}: ${what}`);
  });
  return found;
}

const CASES = { // line → must it be banned? (reflection is banned in every engine-free folder)
  'using System.Threading.Tasks;': 1, 'await Task.Delay(1);': 1, 'new Thread(Run).Start();': 1, 'lock (gate) { }': 1,
  'var t = File.ReadAllText(p);': 1, 'using System.IO;': 1, 'var now = DateTime.Now;': 1, 'var t = DateTime.UtcNow;': 1, 'var w = Stopwatch.StartNew();': 1,
  'var r = new Random(3);': 1, 'var r = new System.Random();': 1, 'float f = UnityEngine.Random.value;': 1, 'var g = Guid.NewGuid();': 1,
  'static int count;': 1, 'public static float Speed = 2f;': 1, 'static List<int> cache = new List<int>();': 1, 'public static int Count { get; set; }': 1,
  'var t = typeof(Body);': 1, 'x.GetType().Name': 1, 'using System.Reflection;': 1, 'JsonConvert.DeserializeObject<Body>(s)': 1, 'Activator.CreateInstance(t)': 1,
  'static readonly int[] Steps = { 1 };': 1, 'static readonly List<int> shared = new List<int>();': 1, 'private static readonly Dictionary<string, int> ids = new();': 1,
  'public static event Action<int> Died;': 1, 'static event System.Action Ticked;': 1, 'static (int, float) last;': 1, 'static (int a, int b) pair = (1, 2);': 1, 'static readonly (int, int) Origin = (0, 0);': 1,
  'public const int TickRate = 30;': 0, 'static readonly int Max = 3;': 0, 'public static readonly string Name = "x";': 0, 'static (int, int) Split(int v) => (v, v);': 0, 'public static Vec2 Zero => default;': 0, 'public static string Write(Simulation sim)': 0,
  'public static Vec2 operator +(Vec2 a, Vec2 b) => a;': 0, 'public static bool operator ==(Vec2 a, Vec2 b) => true;': 0, 'public static class Save': 0, 'var e = new Event("task.done", 1);': 0, '// a Thread here is a comment': 0,
  'wait = (int)(t.WaitSeconds * Simulation.TickRate);': 1, 'x = Math.Max(1, (int)System.Math.Round(s * GD.Core.Sim.Simulation.TickRate));': 1, 'x = (int)global::System.Math.Floor(s * Simulation.TickRate);': 1, 'x = (long)(s * Simulation.TickRate);': 1, 'wait = Simulation.Ticks(t.WaitSeconds);': 0, 'left = (int)Math.Clamp(died * Simulation.TickRate + back - now, 0L, back);': 0,
  'foreach (var c in sim.Commands)': 0, 'ref var b = ref bodies.Get(id);': 0, 'static T Need<T>(JObject o, string name)': 0,
};

/* Two doc summaries in a row with no declaration between them (an edit that put a new member above an old summary): the line numbers of the second ones. */
function doubled(text) {
  const found = [];
  let open = false;   // a summary ended and no declaration came yet
  text.split('\n').forEach((line, i) => {
    const t = line.trim();
    if (t.startsWith('/// <summary>')) { if (open) found.push(i + 1); }
    if (t.startsWith('///')) { if (t.includes('</summary>')) open = true; return; }
    if (t === '' || (t.startsWith('[') && t.endsWith(']'))) return;   // blank lines and attributes come between a summary and its declaration
    open = false;
  });
  return found;
}
const DOUBLED = [['/// <summary>A.</summary>\n/// <summary>B.</summary>\nint b;', 1], ['/// <summary>A\n/// more.</summary>\n\n/// <summary>B.</summary>\nint b;', 1],
  ['/// <summary>A.</summary>\nint a;\n/// <summary>B.</summary>\nint b;', 0], ['/// <summary>A.</summary>\n/// <param name="x">X.</param>\n[Test]\nvoid A(int x) { }', 0],
  ['/// <summary>A.</summary>\n[Preserve] public void A() { }\n/// <summary>B.</summary>\nint b;', 0]];

/* The other features a feature's test file names (comments are not code). */
const strangers = (feature, text) => [...text.replace(/\/\/.*$/gm, '').matchAll(/\bGD\.Features\.(\w+)\b/g)].map(m => m[1]).filter(f => f !== feature);
/* The hosts a feature's Unity tests may name besides Core and itself, and the other features its test asmdef references. */
const HOSTS = ['Hud', 'Sol'];
const refStrangers = (feature, def) => [...new Set((def.references || []).map(r => (r.match(/^GD\.Features\.(\w+)\./) || [])[1]).filter(f => f && f !== feature && !HOSTS.includes(f)))];
const REF_STRANGERS = [['Fit', { references: ['GD.Features.Combat.View'] }, 1], ['Fit', { references: ['GD.Features.Fit.Sim', 'GD.Features.Hud.View', 'GD.Features.Sol.View', 'GD.Core.View'] }, 0], ['Lab', {}, 0]];
const STRANGERS = [['Garage', 'var f = sim.World.Find<GD.Features.Combat.Sim.Fighter>();', 1], ['Missions', 'using GD.Features.Trade.Sim;', 1], ['Garage', 'using GD.Features.Garage.Sim;', 0],
  ['Garage', 'namespace GD.Features.Garage.Tests', 0], ['Garage', '// unlike GD.Features.Combat.Sim', 0], ['Garage', 'using GD.App.Sim.Tests;', 0]];

module.exports = () => {
  for (const [feature, def, wrong] of REF_STRANGERS)
    if (!!refStrangers(feature, def).length !== !!wrong) bad.push(`tools/check/sim.js: in ${feature}'s View/Tests asmdef ${JSON.stringify(def)} should be ${wrong ? 'refused' : 'allowed'}`);
  for (const [feature, line, wrong] of STRANGERS)
    if (!!strangers(feature, line).length !== !!wrong) bad.push(`tools/check/sim.js: in ${feature}'s tests "${line}" should be ${wrong ? 'refused' : 'allowed'}`);
  for (const [def, wrong] of [[{ noEngineReferences: true }, 0], [{ noEngineReferences: true, precompiledReferences: [] }, 0], [{ noEngineReferences: true, precompiledReferences: ['Some.dll'] }, 1], [{}, 1]])
    if (!!asmdefProblem(def) !== !!wrong) bad.push(`tools/check/sim.js: asmdef ${JSON.stringify(def)} should be ${wrong ? 'refused' : 'allowed'}`);
  for (const [text, wrong] of DOUBLED)
    if (!!doubled(text).length !== !!wrong) bad.push(`tools/check/sim.js: ${JSON.stringify(text)} should be ${wrong ? 'refused' : 'allowed'} (two summaries in a row)`);
  for (const [line, banned] of Object.entries(CASES))
    if (!!bans(line).length !== !!banned) bad.push(`tools/check/sim.js: "${line}" should be ${banned ? 'banned' : 'allowed'} in the Sim`);

  const cap = (file, re) => (read(path.join(root, file)).match(re) || [])[1];   // the save cap in KB: the game and the server must agree (docs/design/12-save.md)
  const gameCap = cap('game/Assets/_Game/Core/Sim/Save.cs', /MaxBytes\s*=\s*(\d+) \* 1024/), serverCap = cap('server/src/save.ts', /MAX_SAVE_BYTES\s*=\s*(\d+) \* 1024/);
  if (!gameCap || gameCap !== serverCap) bad.push(`Save.MaxBytes (${gameCap}) and MAX_SAVE_BYTES in server/src/save.ts (${serverCap}) must be the same number of KB`);

  for (const f of files(GAME, /\.(cs|asmdef)$/)) {
    const where = path.relative(GAME, f).replaceAll('\\', '/'), hidden = where.split('/').some(s => s.endsWith('~') || s.startsWith('.'));
    if (f.endsWith('.cs') && lines(f) > 300) bad.push(`${short(f)} has more than 300 lines: split it`);
    if (f.endsWith('.cs')) for (const n of doubled(read(f))) bad.push(`${short(f)}:${n}: a second /// <summary> with no declaration since the last one: one summary belongs to each member`);
    const tests = where.match(/^Features\/([^/]+)\/Tests~\//);
    if (tests && f.endsWith('.cs')) for (const other of new Set(strangers(tests[1], read(f)))) bad.push(`${short(f)} names the feature ${other}: a feature's tests use Core only (docs/architecture.md → Sim and View)`);
    const viewTests = where.match(/^Features\/([^/]+)\/View\/Tests\//);
    if (viewTests && f.endsWith('.asmdef')) for (const other of refStrangers(viewTests[1], JSON.parse(read(f)))) bad.push(`${short(f)} references the feature ${other}: a feature's tests load only Core, itself and the hosts ${HOSTS.join(', ')}; a test of two features goes in Editor/Tests (docs/architecture.md → Sim and View)`);
    if (viewTests && f.endsWith('.cs')) for (const other of new Set(strangers(viewTests[1], read(f)).filter(o => !HOSTS.includes(o)))) bad.push(`${short(f)} names the feature ${other}: a feature's tests use Core, itself and the hosts ${HOSTS.join(', ')} only; a test of two features goes in Editor/Tests`);
    if (hidden || !ENGINE_FREE.test(where)) continue;
    if (f.endsWith('.asmdef')) { const p = asmdefProblem(JSON.parse(read(f))); if (p) bad.push(`${short(f)}: ${p}`); continue; }
    for (const p of bans(read(f))) bad.push(`${short(f)}:${p.replace(": ", ": uses ")}, which the Sim bans (docs/architecture.md)`);
  }
  for (const dir of ['Core/Sim', 'Data']) if (fs.existsSync(path.join(GAME, dir)) && !files(path.join(GAME, dir), /\.asmdef$/).length) bad.push(`game/Assets/_Game/${dir} has no .asmdef`);

  const dotnet = require('../dotnet.js');
  if (!dotnet.available()) {
    if (process.env.CI) bad.push('dotnet is missing on GitHub: check.yml must install it (actions/setup-dotnet)');
    else console.log('Skipped the Sim tests: the .NET SDK 10 is not installed (cloud session: bash tools/cloud-setup.sh; PC: docs/operations.md).');
    return;
  }
  const run = spawnSync(process.execPath, [path.join(root, 'tools/dotnet.js'), 'test'], { encoding: 'utf8', maxBuffer: 1 << 26 });
  const text = (run.stdout + run.stderr).trim().split('\n');
  if (run.status) bad.push(`node tools/dotnet.js test failed:\n${text.filter(l => /error|fail/i.test(l)).slice(0, 15).join('\n') || text.slice(-15).join('\n')}`);
  else console.log('Sim tests: ' + (text.find(l => /Passed!|Total:/.test(l)) || 'passed').trim());
};
