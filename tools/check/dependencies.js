/* Check topic: dependencies (docs/dependencies.md). Every direct dependency has its line there: npm (root and server), NuGet,
   Unity packages, GitHub Actions. The Unity built-in modules are named once as com.unity.modules.*. */
const path = require('node:path');
const { root, bad, read, files, short } = require('./ctx');

module.exports = () => {
  const doc = read(path.join(root, 'docs/dependencies.md'));
  // the whole name, not a part of a longer one: `foo` does not document `foo-bar`
  const listed = name => new RegExp('(?<![\\w@./-])' + name.replace(/[.*+?^${}()|[\]\\]/g, '\\$&') + '(?![\\w/-]|\\.\\w)').test(doc);
  const need = (name, from) => { if (!listed(name)) bad.push(`${from}: dependency ${name} is not in docs/dependencies.md (one line: what it does and why)`); };

  for (const p of ['package.json', 'server/package.json']) {
    const pkg = JSON.parse(read(path.join(root, p)));
    for (const name of Object.keys({ ...pkg.dependencies, ...pkg.devDependencies, ...pkg.optionalDependencies })) need(name, p);
  }
  for (const name of Object.keys(JSON.parse(read(path.join(root, 'game/Packages/manifest.json'))).dependencies)) {
    if (name.startsWith('com.unity.modules.')) { if (!doc.includes('com.unity.modules.*')) bad.push('game/Packages/manifest.json: name the built-in modules in docs/dependencies.md as com.unity.modules.*'); }
    else need(name, 'game/Packages/manifest.json');
  }
  for (const f of files(path.join(root, '.github/workflows'), /\.ya?ml$/))
    for (const [, use] of read(f).matchAll(/uses:\s*([^\s#@]+)/g)) if (!use.startsWith('./')) need(use, short(f));

  /* NuGet (pinned in tools/dotnet.js: only the test tools; the Sim uses no package, and sim.js refuses precompiled references in engine-free asmdefs). */
  const { NUGET } = require('../dotnet.js');
  for (const [name, version] of Object.entries(NUGET)) {
    need(name, 'tools/dotnet.js');
    if (!doc.split('\n').some(l => l.includes('`' + name + '`') && l.includes(version))) bad.push(`tools/dotnet.js: NuGet ${name} ${version} is not the version docs/dependencies.md names`);
  }
};
