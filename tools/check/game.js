/* Check topic: game. Planted faults for the guard's rules on the game's C# and .jslib code (more of them: tools/check/security.js),
   and every feature folder under game/Assets/_Game/Features/ has at least one test (Tests~/ for the Sim, View/Tests or View/PlayTests for the View);
   a feature's own Sim tests (Tests~/) name no other feature, or that one could not be removed: tests across features live in game/Assets/_Game/App/Sim/Tests~/; no box of the GUI is drawn round. */
const path = require('node:path');
const { root, bad, read, repoFiles } = require('./ctx');
const { problems } = require('../guard.js');

const CS = 'game/Assets/_Game/App/View/Login.cs', JS = 'game/Assets/_Game/Platform/Web/Store.jslib';
const GUARD_CASES = [ // [file, one line, must the guard stop it?]
  [CS, 'PlayerPrefs.SetString("authToken", value);', 1], [CS, 'PlayerPrefs.SetString("k", userPassword);', 1], [CS, 'PlayerPrefs.SetString(Name(owner), apiSecret);', 1],
  [CS, 'PlayerPrefs.SetString("gd.device.key", made);', 1], [CS, 'PlayerPrefs.SetString(DeviceKey, made);', 1], ['game/Assets/_Game/Core/View/SessionStore.cs', 'PlayerPrefs.SetString("gd.device.key", made);', 0],
  [CS, 'PlayerPrefs.SetString(KeyBindingsKey, keys);', 0], [CS, 'var t = PlayerPrefs.GetString("gd.account.token", "");', 0],
  [CS, 'handler.ServerCertificateCustomValidationCallback = (a, b, c, d) => true;', 1], [CS, 'var h = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;', 1],
  [CS, 'var note = "the certificate is checked by the browser";', 0],
  [CS, 'var f = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter();', 1], [CS, 'var f = new BinaryWriter(stream);', 0],
  [CS, 'Debug.Log("kept " + authToken);', 1], [CS, 'Debug.Log("tokenizer ready");', 0],
  [JS, 'localStorage.setItem("authToken", t);', 1], [JS, 'window.localStorage.setItem("secret", s);', 1], [JS, 'localStorage["token"] = t;', 1], [JS, 'localStorage.userToken = t;', 1],
  [JS, 'localStorage.setItem(Pointer_stringify(k), token);', 1], [JS, 'localStorage.setItem("volume", v);', 0], [JS, 'var kept = localStorage.length;', 0],
];

/* A test file is a .cs file in a feature's test folder that declares a test. */
const TEST_FILE = /^game\/Assets\/_Game\/Features\/([^/]+)\/(Tests~|View\/Tests|View\/PlayTests)\/.*\.cs$/;
const DECLARES = /^\s*\[(Test|TestCase|TestCaseSource|UnityTest)\b/m;
function untested(files, text) {
  const features = new Set(), tested = new Set();
  for (const f of files) {
    const feature = f.match(/^game\/Assets\/_Game\/Features\/([^/]+)\//), test = f.match(TEST_FILE);
    if (feature) features.add(feature[1]);
    if (test && DECLARES.test(text(f))) tested.add(test[1]);
  }
  return [...features].filter(f => !tested.has(f));
}
const F = 'game/Assets/_Game/Features/Toy/';
const TEST_CASES = [ // [files of a feature with their text, is it reported as untested?]
  [{ [F + 'View/Toy.cs']: 'class Toy { }' }, 1],
  [{ [F + 'Tests~/Kit.cs']: 'static class Kit { }' }, 1],
  [{ [F + 'View/Toy.cs']: '[Test] public void Not_in_a_test_folder() { }' }, 1],
  [{ [F + 'Tests~/ToyTests.cs']: '    [Test] public void Works() { }' }, 0],
  [{ [F + 'View/Tests/ToyViewTests.cs']: '    [TestCase(1)] public void Draws(int n) { }' }, 0],
  [{ [F + 'View/PlayTests/ToyPlayTest.cs']: '    [UnityTest] public IEnumerator Plays() { }' }, 0],
];

/* The other features a feature's Sim test names ("GD.Features.Other"), comments left out. */
function others(file, text) {
  const own = file.match(/\/Features\/([^/]+)\/Tests~\/.*\.cs$/)?.[1];
  const code = text.replace(/"(?:\\.|[^"\\\n])*"|\/\/[^\n]*|\/\*[\s\S]*?\*\//g, s => s[0] === '"' ? s : ' ');
  return own ? [...new Set([...code.matchAll(/\bGD\.Features\.(\w+)/g)].map(m => m[1]))].filter(n => n !== own) : [];
}
const OTHER_CASES = [ // [file, text, is it reported?]
  [F + 'Tests~/ToyTests.cs', 'using GD.Features.Trade.Sim;', 1], [F + 'Tests~/ToyTests.cs', 'var x = new GD.Features.Trade.Sim.Purse();', 1],
  [F + 'Tests~/ToyTests.cs', 'using GD.Features.Toy.Sim;', 0], [F + 'Tests~/ToyTests.cs', '// as GD.Features.Trade does', 0],
  [F + 'View/Tests/ToyViewTests.cs', 'using GD.Features.Hud.View;', 0], ['game/Assets/_Game/App/Sim/Tests~/AllTests.cs', 'using GD.Features.Trade.Sim;', 0],
];

/* A round box: every box of the GUI has two cut corners (docs/design-system.md), only the kit's gauges are softened. */
const ROUND_HOME = /\/_Game\/UI\/(Kit|UiBar|Frames)\.cs$|Tests\//;
const round = (file, text) => !ROUND_HOME.test(file) && /\bFrames\.Panel\s*\(/.test(text.replace(/\/\/[^\n]*/g, ''));
const ROUND_CASES = [ // [file, text, is it reported?]
  [F + 'View/Toy.cs', 'img.sprite = Frames.Panel(4, style);', 1], ['game/Assets/_Game/UI/UiInput.cs', 'Frames.Panel(3, Idle)', 1],
  [F + 'View/Toy.cs', 'Kit.Card(root, 0, 0, 10, 10);', 0], ['game/Assets/_Game/UI/UiBar.cs', 'Frames.Panel(radius, style)', 0], [F + 'View/Toy.cs', '// not Frames.Panel(', 0],
];

module.exports = () => {
  for (const [file, text, reported] of ROUND_CASES)
    if (round(file, text) !== !!reported) bad.push(`tools/check/game.js: "${text}" in ${file} should ${reported ? '' : 'not '}be reported as a round box`);
  for (const f of repoFiles().filter(f => /^game\/Assets\/_Game\/.*\.cs$/.test(f)))
    if (round(f, read(path.join(root, f)))) bad.push(`${f} draws a round box: use Kit.Card (two cut corners), or Kit.Track for a gauge`);
  for (const [file, line, stop] of GUARD_CASES)
    if (!!problems(file, line).length !== !!stop) bad.push(`tools/guard.js: "${line}" in ${file} should be ${stop ? 'stopped' : 'let through'}`);
  TEST_CASES.forEach(([files, reported], i) => {
    if (!!untested(Object.keys(files), f => files[f]).length !== !!reported) bad.push(`tools/check/game.js: test case ${i + 1} should ${reported ? '' : 'not '}report an untested feature`);
  });
  for (const [file, text, reported] of OTHER_CASES)
    if (!!others(file, text).length !== !!reported) bad.push(`tools/check/game.js: "${text}" in ${file} should ${reported ? '' : 'not '}be reported as another feature`);
  for (const f of repoFiles().filter(f => /\/Features\/[^/]+\/Tests~\/.*\.cs$/.test(f)))
    for (const n of others(f, read(path.join(root, f)))) bad.push(`${f} uses the feature ${n}: a feature's tests use only their own (move it to game/Assets/_Game/App/Sim/Tests~/)`);
  for (const f of untested(repoFiles(), f => read(path.join(root, f))))
    bad.push(`game/Assets/_Game/Features/${f} has no test (Tests~/ for the Sim, View/Tests/ for the View)`);
};
