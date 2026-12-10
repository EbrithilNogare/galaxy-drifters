/* Check topic: dependencies (docs/dependencies.md). Every direct dependency has its line there: npm (root and server), NuGet,
   Unity packages, GitHub Actions. The Unity built-in modules are named once as com.unity.modules.*. */
const path = require('node:path');
const { root, bad, read, files, short } = require('./ctx');

module.exports = () => {
  const doc = read(path.join(root, 'docs/dependencies.md'));
  const need = (name, from) => { if (!doc.includes('`' + name) && !doc.includes(name + '`')) bad.push(`${from}: dependency ${name} is not in docs/dependencies.md (one line: what it does and why)`); };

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

  /* NuGet (pinned in tools/dotnet.js), and the one-version rule: Unity's Newtonsoft package is the one whose DLL is the NuGet version. */
  const { NUGET, UNITY_NEWTONSOFT } = require('../dotnet.js');
  for (const [name, version] of Object.entries(NUGET)) {
    need(name, 'tools/dotnet.js');
    if (!doc.split('\n').some(l => l.includes('`' + name + '`') && l.includes(version))) bad.push(`tools/dotnet.js: NuGet ${name} ${version} is not the version docs/dependencies.md names`);
  }
  const unity = JSON.parse(read(path.join(root, 'game/Packages/manifest.json'))).dependencies['com.unity.nuget.newtonsoft-json'];
  if (unity !== UNITY_NEWTONSOFT) bad.push(`one version: game/Packages/manifest.json has com.unity.nuget.newtonsoft-json ${unity}, tools/dotnet.js pairs NuGet Newtonsoft.Json ${NUGET['Newtonsoft.Json']} with ${UNITY_NEWTONSOFT}: change both together`);
};
