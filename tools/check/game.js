/* Check topic: game. Planted faults for the guard's rules on the game's C# and .jslib code (more of them: tools/check/security.js),
   and every feature folder under game/Assets/_Game/Features/ has at least one test (Tests~/ for the Sim, View/Tests or View/PlayTests for the View). */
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

module.exports = () => {
  for (const [file, line, stop] of GUARD_CASES)
    if (!!problems(file, line).length !== !!stop) bad.push(`tools/guard.js: "${line}" in ${file} should be ${stop ? 'stopped' : 'let through'}`);
  TEST_CASES.forEach(([files, reported], i) => {
    if (!!untested(Object.keys(files), f => files[f]).length !== !!reported) bad.push(`tools/check/game.js: test case ${i + 1} should ${reported ? '' : 'not '}report an untested feature`);
  });
  for (const f of untested(repoFiles(), f => read(path.join(root, f))))
    bad.push(`game/Assets/_Game/Features/${f} has no test (Tests~/ for the Sim, View/Tests/ for the View)`);
};
