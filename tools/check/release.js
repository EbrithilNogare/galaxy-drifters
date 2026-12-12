/* Scans a web build for what a release must not contain (docs/security.md): secrets (the guard's patterns: keys, tokens,
   the New Relic licence key) and the names of DevTools and the TestBridge (dev builds only). Not part of node tools/check.js
   (it needs a build): build-web.yml runs it on every release build, and a PC session after node tools/unity.js build-web.
     node tools/check/release.js [dir]         dir defaults to out/build/web; exit 1 on anything found
     node tools/check/release.js [dir] --dev   the other way round: a dev build must contain the bridge (proves the scan sees it)
   Files are unpacked when gzipped (Unity's .unityweb / .gz) or brotli (.br); binary files are read as their printable text runs.
   It fails closed: the names of our own game code must be found, or it says the build could not be read. */
const fs = require('node:fs'), path = require('node:path'), zlib = require('node:zlib');
const { root } = require('./ctx');
const guard = require('../guard.js');

const DEV_NAMES = /TestBridge|GDBridge|GD\.DevTools|window\.gd\b/g;
const GAME_NAMES = /GD\.Core\.Sim|GameRoot/g; // in every build: if the scan cannot see these, it cannot see the others either (wrong folder, packing it cannot read)
const CHUNK = 1 << 20; // the guard skips files over 5 MB: hand it the text in pieces
const BROWSER_KEY = /looks like a New Relic browser key$/; // the one secret a build MUST hold: the browser key is public by design (docs/security.md) and the game sends its logs with it; the repository guard still refuses it in a commit

function texts(dir) { // [relative name, text] of every file, gzip unpacked, binaries reduced to their printable runs
  return fs.readdirSync(dir, { recursive: true }).map(f => path.join(dir, f)).filter(f => fs.statSync(f).isFile()).map(f => {
    let buf = fs.readFileSync(f);
    if (buf[0] === 0x1f && buf[1] === 0x8b) buf = zlib.gunzipSync(buf);
    else if (f.endsWith('.br')) buf = zlib.brotliDecompressSync(buf);
    const binary = buf.subarray(0, 8000).includes(0);
    const text = binary ? (buf.toString('latin1').match(/[\x20-\x7e\t]{6,}/g) || []).join('\n') : buf.toString('utf8');
    return [path.relative(dir, f).replaceAll('\\', '/'), text];
  });
}

function scan(dir) {
  const found = { secrets: [], devNames: {}, gameNames: 0 };
  for (const [name, text] of texts(dir)) {
    for (const m of text.matchAll(DEV_NAMES)) found.devNames[m[0]] = (found.devNames[m[0]] || 0) + 1;
    found.gameNames += (text.match(GAME_NAMES) || []).length;
    for (let i = 0; i < text.length; i += CHUNK) // the guard's secret rules; a .txt name, so no code rules apply
      found.secrets.push(...guard.problems(`build/${name}.txt`, text.slice(i, i + CHUNK + 200)).map(p => p.replace(/\.txt:\d+:/, ':')).filter(p => !BROWSER_KEY.test(p)));
  }
  return found;
}

if (require.main === module) {
  const args = process.argv.slice(2), dev = args.includes('--dev');
  const dir = path.resolve(args.find(a => !a.startsWith('--')) || path.join(root, 'out/build/web'));
  if (!fs.existsSync(dir)) { console.error(`${dir} does not exist: build first (node tools/unity.js build-web)`); process.exit(1); }
  const { secrets, devNames, gameNames } = scan(dir), names = Object.entries(devNames).map(([n, c]) => `${n} ×${c}`).join(', ');
  for (const s of secrets) console.error(`secret: ${s}`);
  if (!gameNames) console.error('the game\'s own names (GD.Core.Sim, GameRoot) are not in these files: not a web build, or packed in a way this scan cannot read');
  const ok = gameNames > 0 && !secrets.length && (dev ? names.length > 0 : !names.length);
  console.log(`${path.relative(root, dir) || dir}: ${secrets.length} secret(s); game names ${gameNames}; DevTools names: ${names || 'none'} → ${ok ? 'ok' : 'FAILED'}${dev ? ' (dev build: the bridge must be there)' : ''}`);
  process.exitCode = ok ? 0 : 1;
}
module.exports = { scan };
