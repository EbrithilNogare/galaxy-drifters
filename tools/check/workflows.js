/* Check topic: GitHub workflows. Every one starts with a comment saying why it exists and when it runs;
   every action is pinned to a full commit hash (docs/security.md). */
const path = require('node:path');
const { root, bad, read, files, short } = require('./ctx');

/* One version, one implementation (docs/operations.md → Versions): only tools/version.js reads the tags; every place that
   stamps a version (the builds, the server deploy, tools/unity.js) takes it from there, and the Unity builds also pass the commit. */
function versionOnce() {
  const places = [...files(path.join(root, '.github/workflows'), /\.ya?ml$/), ...files(path.join(root, 'tools'), /\.js$/)];
  for (const f of places) {
    const text = read(f);
    if (!['tools/version.js', 'tools/check/workflows.js'].includes(short(f)) && /--match['",\s]+v\[0-9\]|git\s+describe\s+--tags|git\s+tag\s+(-l|--list)/.test(text)) bad.push(`${short(f)}: computes the version itself; use tools/version.js`);
  }
  for (const name of ['build-web', 'build-android', 'build-ios', 'deploy-server']) {
    const text = read(path.join(root, `.github/workflows/${name}.yml`)).replace(/^\s*#.*$/gm, '').replace(/\s#\s.*$/gm, '');
    if (!/tools\/version\.js/.test(text)) bad.push(`${name}.yml: take the version from node tools/version.js`);
    if (name.startsWith('build-') && !/customParameters:.*-buildCommit/.test(text)) bad.push(`${name}.yml: pass -buildCommit in customParameters (the game shows version and commit)`);
  }
  const unity = read(path.join(root, 'tools/unity.js'));
  const code = unity.replace(/\/\*[\s\S]*?\*\//, '');
  if (!/require\('\.\/version'\)/.test(code) || !/'-buildVersion'/.test(code) || !/'-buildCommit'/.test(code) || (code.match(/\.\.\.stamp\(\)/g) || []).length < 3) bad.push("tools/unity.js: the build commands must pass -buildVersion and -buildCommit from tools/version.js");
}

module.exports = () => {
  versionOnce();
  for (const f of files(path.join(root, '.github/workflows'), /\.ya?ml$/)) {
    const text = read(f);
    if (!/^#\s*\S.{20,}/.test(text)) bad.push(`${short(f)}: the first line must be a comment saying why this workflow exists and when it runs`);
    for (const [, use] of text.matchAll(/uses:\s*([^\s#]+)/g))
      if (!use.startsWith('./') && !/@[0-9a-f]{40}$/.test(use)) bad.push(`${short(f)}: pin ${use} to a full commit hash (docs/security.md)`);
  }
};
