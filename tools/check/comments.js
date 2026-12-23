/* Check topic: comments. A file path named in a code comment of art/, tools/ or game/Assets/_Game must exist, so a comment does not send the reader to a
   file that was renamed or deleted. A path is the end of any repository file, or read from the file's folder (a bare name: any file
   of that name). Placeholders (<name>, *, {a,b}) are not paths. C# and JS comments, Python comments and docstrings. */
const path = require('node:path');
const { root, bad, read, repoFiles } = require('./ctx');

const SCOPE = /^(art|tools|game\/Assets\/_Game)\/.*\.(cs|js|mjs|cjs|py|jslib|shader|hlsl|cginc)$/;
const NAMED = /(?<![\w.\/\\<>*{}$|;~-])((?:\.{0,2}[\w~-]*\/)*[\w-][\w.-]*\.(?:glb|js|py|cs|md|json|html|yml|yaml|shader|hlsl|cginc|asset|asmdef|jslib|sh|unity|prefab))(?![\w\/<*{-]|\.\w)/g;
/* Named but never in the repository: written by a build or a run, or an example. */
const NOT_OURS = /^out\/|^(meta|match|scenario|result|models|plan|milestones)\.json$|^report\.md$|(^|\/)(gd-data\.json|package\.json)$/;
/* Comments that name a missing file on purpose, or in a file this check's author may not change: path of the file, the name, why. */
const ALLOWED = {};

const CSTYLE = /\/\*[\s\S]*?\*\/|\/\/.*|@"(?:[^"]|"")*"|"(?:[^"\\\n]|\\.)*"|'(?:[^'\\\n]|\\.)*'|`(?:[^`\\]|\\.)*`/g;
const PYTHON = /"""[\s\S]*?"""|'''[\s\S]*?'''|#.*|"(?:[^"\\\n]|\\.)*"|'(?:[^'\\\n]|\\.)*'/g;
/* The comments of one file as [line number, text]. */
function comments(file, text) {
  const py = file.endsWith('.py'), found = [];
  for (const m of text.matchAll(py ? PYTHON : CSTYLE)) {
    if (!(py ? /^(#|"""|''')/ : /^\/[/*]/).test(m[0])) continue;
    const at = text.slice(0, m.index).split('\n').length;
    m[0].split('\n').forEach((line, i) => found.push([at + i, line]));
  }
  return found;
}

/* The problems of one file's comments: exists(name, file) says whether the named file is there. */
const problems = (file, text, exists) => comments(file, text).flatMap(([line, comment]) =>
  [...comment.replace(/https?:\/\/\S+/g, '').matchAll(NAMED)].map(m => m[1])
    .filter(name => !NOT_OURS.test(name) && !ALLOWED[file]?.[name] && !exists(name, file))
    .map(name => `${file}:${line}: the comment names ${name}, which does not exist`));

module.exports = () => {
  const all = repoFiles(), ends = new Set();
  for (const f of all) { const parts = f.split('/'); for (let i = 0; i < parts.length; i++) ends.add(parts.slice(i).join('/')); }
  const exists = (name, file) => ends.has(name.replace(/^(\.\/)+/, '')) || ends.has(path.posix.join(path.posix.dirname(file), name));
  for (const file of all.filter(f => SCOPE.test(f))) bad.push(...problems(file, read(path.join(root, file)), exists));

  const no = () => false, cases = [ // [file, text, is it reported?]
    ['tools/a.js', '// see docs/gone.md', 1], ['game/A.cs', '/* RimArrowOld.cs draws it */', 1], ['art/a.py', '"""As gone.py does."""', 1], ['art/a.py', 'x = 1  # see gone.py', 1],
    ['tools/a.js', 'const f = "docs/gone.md";', 0], ['tools/a.js', '// data/<name>.json and out/x.json, https://a.b/c.html', 0], ['art/a.py', 'open("gone.py")', 0],
  ];
  for (const [file, text, reported] of cases)
    if (!!problems(file, text, no).length !== !!reported) bad.push(`tools/check/comments.js: "${text}" should ${reported ? '' : 'not '}be reported`);
};
