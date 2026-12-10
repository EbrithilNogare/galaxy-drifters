/* .meta files for sessions without Unity (game/CLAUDE.md → .meta files). Unity needs one next to every file and folder
   under game/Assets; in a PC session Unity writes them (node tools/unity.js compile), in a cloud session this tool does.
     node tools/unity-meta.js          list what has no .meta (exit 1 when something has none)
     node tools/unity-meta.js --fix    write the missing ones (npm run fix)
     node tools/unity-meta.js hook     the Claude Code hook after Write (.claude/settings.json): the written file and its new
                                       folders get theirs. Only in cloud sessions (CLAUDE_CODE_REMOTE); on the PC Unity writes them.
   Every new .meta gets a fresh random GUID (never a copy: two assets with one GUID break silently), in the form Unity 6 writes
   for that kind of file, so Unity keeps it as it is. Kinds not listed get Unity's default importer; Unity then rewrites the
   importer part on import (the GUID stays) and the tool warns that a PC session must let Unity write it. Hidden names (".x", "x~") are skipped, like Unity does. */
const fs = require('node:fs'), path = require('node:path'), crypto = require('node:crypto');
const root = path.join(__dirname, '..'), assets = path.join(root, 'game', 'Assets');

const tail = '  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n';
const KINDS = {
  folder: 'folderAsset: yes\nDefaultImporter:\n' + tail,
  '.cs': '',
  '.asmdef': 'AssemblyDefinitionImporter:\n' + tail,
  '.asmref': 'AssemblyDefinitionReferenceImporter:\n' + tail,
  text: 'TextScriptImporter:\n' + tail,
  other: 'DefaultImporter:\n' + tail,
};
const TEXT = ['.json', '.txt', '.xml', '.bytes', '.csv', '.yaml', '.md'];

function metaText(file, isFolder) {
  const ext = path.extname(file).toLowerCase();
  const kind = isFolder ? 'folder' : ext in KINDS && ext !== 'folder' ? ext : TEXT.includes(ext) ? 'text' : 'other';
  const head = `fileFormatVersion: 2\nguid: ${crypto.randomBytes(16).toString('hex')}`;
  return kind === '.cs' ? head : `${head}\n${KINDS[kind]}`;   // Unity 6 ends a script's .meta without a newline
}

const hidden = name => name.startsWith('.') || name.endsWith('~') || name.toLowerCase() === 'cvs' || name.endsWith('.tmp');

/* Everything under game/Assets (on disk) that has no .meta. */
function missing(dir = assets, found = []) {
  for (const e of fs.readdirSync(dir, { withFileTypes: true })) {
    if (hidden(e.name) || e.name.endsWith('.meta')) continue;
    const p = path.join(dir, e.name);
    if (!fs.existsSync(p + '.meta')) found.push(p);
    if (e.isDirectory()) missing(p, found);
  }
  return found;
}

/* Kinds whose .meta Unity would write the same way; for the rest (pictures, models, shaders, .asset...) Unity rewrites it. */
const exact = (p, isFolder) => isFolder || /^(\.cs|\.asmdef|\.asmref)$/.test(path.extname(p).toLowerCase()) || TEXT.includes(path.extname(p).toLowerCase());
const WARN = 'Unity will rewrite this .meta on import (its kind needs its own importer), which turns the Unity check red: a PC session must run node tools/unity.js compile and commit what Unity wrote.';

function write(p) {
  const isFolder = fs.statSync(p).isDirectory(), name = path.relative(root, p).replaceAll('\\', '/') + '.meta';
  fs.writeFileSync(p + '.meta', metaText(p, isFolder));
  return exact(p, isFolder) ? name : `${name}. Warning: ${WARN}`;
}

/* The file a tool wrote, and each folder above it up to game/Assets, gets a .meta if it has none. */
function forPath(file) {
  const made = [], rel = path.relative(assets, path.resolve(file));
  if (!rel || rel.startsWith('..') || path.isAbsolute(rel) || !fs.existsSync(file)) return made;
  if (rel.split(path.sep).some(hidden) || file.endsWith('.meta')) return made;
  for (let p = path.resolve(file); p !== assets; p = path.dirname(p)) if (!fs.existsSync(p + '.meta')) made.push(write(p));
  return made;
}

function main() {
  const mode = process.argv[2] || '';
  if (mode === 'hook') {
    if (!process.env.CLAUDE_CODE_REMOTE) return;   // a PC session: Unity writes the .meta on its next import
    const input = JSON.parse(fs.readFileSync(0, 'utf8') || '{}'), file = input.tool_input?.file_path;
    const made = file ? forPath(file) : [];   // told to Claude as context, so a warning is read
    if (made.length) console.log(JSON.stringify({ hookSpecificOutput: { hookEventName: 'PostToolUse', additionalContext: made.map(m => 'unity-meta: wrote ' + m).join('\n') } }));
    return;
  }
  const list = missing();
  if (mode === '--fix') { for (const p of list) console.log('wrote ' + write(p)); return; }
  if (mode) throw new Error(`unknown option ${mode}: use --fix or hook`);
  for (const p of list) console.log('no .meta: ' + path.relative(root, p).replaceAll('\\', '/'));
  if (list.length) { console.log('Write them: node tools/unity-meta.js --fix (or let Unity: node tools/unity.js compile)'); process.exitCode = 1; }
}

module.exports = { metaText, missing, forPath };
if (require.main === module) {
  try { main(); } catch (e) { console.error('tools/unity-meta.js: ' + e.message); process.exitCode = 1; }
}
