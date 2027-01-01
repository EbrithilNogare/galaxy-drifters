/* Unity's command line, for PC sessions (cloud sessions never run Unity): node tools/unity.js <command>
   compile                          open the project, import and compile
   test [editmode|playmode] [names] Unity's tests (default editmode), results in out/unity/tests.xml; names: only tests whose full name has one of them, "CombatView;GarageView"
   The build commands pass the version and commit of tools/version.js to the game (-buildVersion, -buildCommit).
   build-web-dev                    dev web build into out/build/web (Unity never compresses dev builds)
   build-web                        release web build (gzip) into out/build/web
   build-android                    APK into out/build/android
   shot                             picture of the Boot scene drawn by the editor: out/unity/boot.png
   zfight [id,id...]                which models show surfaces fighting for one depth, drawn like the web build: out/unity/zfight.json (Editor/ZFightShot.cs)
   run <Namespace.Class.Method>     an Editor method, e.g. GD.EditorTools.ProjectSetup.Run
   Unity's version comes from game/ProjectSettings/ProjectVersion.txt; the editor from UNITY_EXE or Unity Hub's folder.
   Every run is silent on the speakers (game/Assets/_Game/Editor/QuietRuns.cs).
   Prints the errors of Unity's log (out/unity/<command>.log) and exits with Unity's code. */
const fs = require('node:fs'), path = require('node:path'), os = require('node:os'), { spawnSync } = require('node:child_process');
const root = path.join(__dirname, '..'), game = path.join(root, 'game'), out = path.join(root, 'out', 'unity');
const [cmd, arg] = process.argv.slice(2);
const { version } = require('./version'); // the one place the version is computed (a check keeps it so)
const stamp = () => { const v = version(); return ['-buildVersion', v.version, '-buildCommit', v.commit]; };

function editor() {
  if (process.env.UNITY_EXE) return process.env.UNITY_EXE;
  const v = /m_EditorVersion:\s*(\S+)/.exec(fs.readFileSync(path.join(game, 'ProjectSettings/ProjectVersion.txt'), 'utf8'))[1];
  const exe = { win32: `C:/Program Files/Unity/Hub/Editor/${v}/Editor/Unity.exe`, darwin: `/Applications/Unity/Hub/Editor/${v}/Unity.app/Contents/MacOS/Unity` }[process.platform]
    || path.join(os.homedir(), `Unity/Hub/Editor/${v}/Editor/Unity`);
  if (!fs.existsSync(exe)) throw new Error(`Unity ${v} not found at ${exe}. Install it with Unity Hub, or set UNITY_EXE.`);
  return exe;
}

function editorOpen() { // Unity locks a project it has open
  if (!fs.existsSync(path.join(game, 'Temp/UnityLockfile'))) return false;
  if (process.platform === 'win32') return /Unity\.exe/i.test(spawnSync('tasklist', ['/FI', 'IMAGENAME eq Unity.exe'], { encoding: 'utf8' }).stdout);
  // Mac/Linux: a crashed batch run leaves the file behind; only a live Unity with this project open counts (Unity takes a stale lock over)
  const ps = spawnSync('ps', ['-axo', 'command'], { encoding: 'utf8' }).stdout || '';
  // the program itself (its path before the first option), not a shell or a search whose words name it
  return ps.split('\n').some(l => /(^|\/)Unity$/.test(l.split(' -')[0].trim()) && (l.includes(game) || !/-batchmode/.test(l)));
}

const ARGS = {
  compile: () => ['-quit'],
  test: () => ['-runTests', '-testPlatform', arg || 'editmode', '-testResults', path.join(out, 'tests.xml'), ...(process.argv[4] ? ['-testFilter', process.argv[4]] : [])],
  'build-web-dev': () => ['-quit', '-executeMethod', 'GD.EditorTools.Build.Web', '-customBuildPath', path.join(root, 'out/build/web'), '-buildTarget', 'WebGL', '-dev', ...stamp()],
  'build-web': () => ['-quit', '-executeMethod', 'GD.EditorTools.Build.Web', '-customBuildPath', path.join(root, 'out/build/web'), '-buildTarget', 'WebGL', ...stamp()],
  'build-android': () => ['-quit', '-executeMethod', 'GD.EditorTools.Build.Android', '-customBuildPath', path.join(root, 'out/build/android/galaxy-drifters.apk'), '-buildTarget', 'Android', ...stamp()],
  shot: () => ['-quit', '-executeMethod', 'GD.EditorTools.Snapshot.Boot'],
  zfight: () => ['-quit', '-force-glcore', '-executeMethod', 'GD.EditorTools.ZFightShot.Run'],   // OpenGL: 24-bit depth, near plane at 0, as WebGL
  run: () => { if (!arg) throw new Error('run needs a method, e.g. GD.EditorTools.ProjectSetup.Run'); return ['-quit', '-executeMethod', arg]; },
};

function main() {
  if (!ARGS[cmd]) { console.log(fs.readFileSync(__filename, 'utf8').split('*/')[0].slice(3)); process.exitCode = cmd ? 1 : 0; return; }
  if (editorOpen()) { console.error('The Unity editor has this project open. Close it, then run this again.'); process.exitCode = 2; return; }
  fs.mkdirSync(out, { recursive: true });
  const log = path.join(out, `${cmd}.log`), started = Date.now();
  const run = spawnSync(editor(), ['-batchmode', ...(cmd === 'shot' || cmd === 'zfight' ? [] : ['-nographics']), '-projectPath', game, '-logFile', log, ...ARGS[cmd]()], { stdio: 'inherit', env: cmd === 'zfight' ? { ...process.env, GD_MODELS: arg || 'all' } : process.env });
  const text = fs.existsSync(log) ? fs.readFileSync(log, 'utf8') : '';
  const errors = [...new Set(text.split(/\r?\n/).filter(l => /error CS\d+|Exception:|^Error|BuildFailed|compilation errors|Aborting batchmode|Failed to /i.test(l) && !/Access token is unavailable/.test(l)))];
  if (errors.length) console.error(`${errors.length} error line(s) in ${path.relative(root, log)}:\n- ${errors.slice(0, 40).join('\n- ')}`);
  if (cmd === 'test' && fs.existsSync(path.join(out, 'tests.xml'))) {
    const r = /<test-run[^>]*total="(\d+)"[^>]*passed="(\d+)"[^>]*failed="(\d+)"/.exec(fs.readFileSync(path.join(out, 'tests.xml'), 'utf8'));
    if (r) console.log(`Tests: ${r[1]} run, ${r[2]} passed, ${r[3]} failed.`);
  }
  console.log(`Unity ${cmd}: exit ${run.status} after ${Math.round((Date.now() - started) / 1000)} s (log: ${path.relative(root, log)})`);
  process.exitCode = run.status ?? 1;
}
if (require.main === module) main();
module.exports = { editor };
