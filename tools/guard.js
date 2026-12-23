/* Security guard: no secrets, no secret files, no unsafe shortcuts in code.
   node tools/guard.js            every tracked file (GitHub runs this on every push)
   node tools/guard.js --staged   what is about to be committed (.githooks/pre-commit)
   node tools/guard.js --history  every line ever added, in every commit
   Rules and why: docs/security.md */
const { execFileSync } = require('node:child_process'), path = require('node:path');
const root = path.join(__dirname, '..'), git = (...a) => execFileSync('git', a, { cwd: root, maxBuffer: 1 << 30 });
const mode = (process.argv[2] || '--all').trim(), bad = [];

/* Files that hold secrets or player data. The .example copies are allowed, they hold only placeholders. */
const SECRET_FILE = [
  [/(^|\/)\.env(\.[\w-]+)?$/, 'environment file'], [/(^|\/)\.dev\.vars(\.[\w-]+)?$/, 'Wrangler local secrets'],
  [/\.(pem|key|p12|pfx|jks|keystore|crt|cer|der|asc|gpg|p8|mobileprovision)$/i, 'key or certificate'], [/\.(ulf|alf)$/i, 'Unity licence'], [/(^|\/)id_(rsa|dsa|ecdsa|ed25519)/, 'SSH key'],
  [/(^|\/)(credentials|service-account[\w-]*|client_secret[\w-]*)\.json$/i, 'credentials file'], [/(^|\/)\.npmrc$/, 'npm login'],
  [/(^|\/)settings\.local\.json$/, 'local settings'], [/\.(sqlite3?|db)(-wal|-shm)?$/i, 'database copy (may hold player data)'],
  [/(^|\/)\.wrangler\//, 'Wrangler local state'], [/\.(har|log)$/i, 'log or network capture'],
];
const EXAMPLE = /\.example$/;

/* Secrets by their shape. Never allowed, not even with guard:allow. */
const SECRET = [
  [/-----BEGIN [A-Z ]*PRIVATE KEY-----/, 'private key'], [/\bAKIA[0-9A-Z]{16}\b/, 'AWS key'],
  [/\bgh[pousr]_[A-Za-z0-9]{36,}/, 'GitHub token'], [/\bgithub_pat_[A-Za-z0-9_]{40,}/, 'GitHub token'],
  [/\bAIza[0-9A-Za-z_-]{35}\b/, 'Google API key'], [/\bGOCSPX-[A-Za-z0-9_-]{20,}/, 'Google OAuth secret'],
  [/\bNRAK-[A-Z0-9]{20,}/, 'New Relic user key'], [/\b[a-z0-9]{36}NRAL\b/i, 'New Relic licence key']  /* EU keys start with "eu01x", so not only hex */, [/\bNRJS-[a-f0-9]{16,}/, 'New Relic browser key'], [/\b[a-z0-9]{36}NRJB\b/i, 'New Relic browser key'], [/\bNRBR-[a-f0-9]{16,}/i, 'New Relic browser key'],
  [/\bxox[abposr]-[A-Za-z0-9-]{10,}/, 'Slack token'], [/\b[rs]k_live_[A-Za-z0-9]{16,}/, 'Stripe key'], [/\bre_[A-Za-z0-9]{8,}_[A-Za-z0-9]{16,}/, 'Resend key'],
  [/\beyJ[A-Za-z0-9_-]{10,}\.eyJ[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}/, 'signed token (JWT)'],
  [/\b[a-z][a-z0-9+.-]*:\/\/[^\s/:@'"`]+:[^\s/@'"`]{3,}@/i, 'password inside a URL'],
  [/\b(pass(word|wd)?|secret|token|api[_-]?key|client[_-]?secret|licen[cs]e[_-]?key|private[_-]?key|auth[_-]?key|access[_-]?key)["']?\s*[:=]\s*["'`]([^"'`\s]{12,})["'`]/i, 'value assigned to a secret name'],
];
const PLACEHOLDER = /example|placeholder|your[_-]|xxx|<[^>]*>|\$\{|process\.env|env\.|changeme|dummy|test[_-]?only|\*{3}/i;

/* Unsafe shortcuts in app code (server/, and the game's web code: .jslib bridges, the WebGL template). A real exception needs `guard:allow <reason>` on the same line. */
const APP = /^(server\/.*\.(ts|tsx|js|mjs|cjs|html)|game\/.*\.jslib|game\/Assets\/WebGLTemplates\/.*\.(js|html))$/;
const TOKEN_RULE = 'keeps a secret where any script can read it; only session.ts may store the token';
const UNSAFE = [
  [/\beval\s*\(|\bnew\s+Function\s*\(/, 'runs text as code'],
  [/\.(innerHTML|outerHTML)\s*\+?=|\binsertAdjacentHTML\s*\(|\bdocument\.write(ln)?\s*\(/, 'writes HTML from text (XSS); use textContent or the ui kit'],
  [/\.(prepare|exec)\s*\(\s*`[^`]*\$\{|\.(prepare|exec)\s*\([^)]*['"`]\s*\+/, 'SQL built from text; use ? and .bind()'],
  [/Access-Control-Allow-Origin['"]?\s*[,:]\s*['"]\*['"]/, 'lets every website call the server'],
  [/rejectUnauthorized\s*:\s*false|NODE_TLS_REJECT_UNAUTHORIZED/, 'turns off HTTPS checks'],
  [/console\.\w+\([^)]*\b(password|passwd|token|secret|cookie|authorization|session)\b/i, 'may print a secret into the logs'],
  [/\bMath\.random\s*\(/, 'not random enough for tokens and breaks replays; use crypto.getRandomValues'],
  [/\blocalStorage\s*(?:\.\w+\s*\(|\[)(?:[^;]*|[^)]*)(token|session|passw(or)?d|secret|device[._-]?key)|\blocalStorage\.\w*(token|session|passw(or)?d|secret|device_?key)\w*\s*=/i, TOKEN_RULE],
  [/\bdebugger\s*;/, 'left-over debugger stop'],
];
/* Unsafe shortcuts in the game's C# (every .cs file in game/); the same guard:allow exception. The Sim's own bans: tools/check/sim.js. */
const CS = /^game\/.*\.cs$/;
const PREFS_RULE = 'keeps a secret where any app can read it; only SessionStore may store the token';
const UNSAFE_CS = [
  [/\b[cC]ertificateHandler\b|\b(Server|Remote)CertificateValidationCallback\b|\bServerCertificateCustomValidationCallback\b|\bDangerousAcceptAnyServerCertificateValidator\b/, 'bypasses or replaces HTTPS certificate checks'],
  [/\b(BinaryFormatter|SoapFormatter|NetDataContractSerializer|LosFormatter|ObjectStateFormatter)\b/, 'unsafe deserializer: it can run code from a file; use JSON'],
  [/\bPlayerPrefs\.Set\w*\s*\((?:[^;]*|[^)]*)(token|session|passw(or)?d|secret|device[._-]?key)/i, PREFS_RULE],
  [/\b(Debug\.Log\w*|Console\.Write\w*)\s*\([^;]*(\b(password|passwd|token|secret|cookie|authorization|session)\b|[a-z_](password|passwd|token|secret)\b)/i, 'may print a secret into the logs'],
];
const MAX_MB = 5;

function secretName(f) {
  for (const [re, what] of SECRET_FILE) if (re.test(f) && !EXAMPLE.test(f)) bad.push(`${f}: ${what} must never be committed`);
}
function check(file, buf) {
  const f = file.replaceAll('\\', '/');
  secretName(f);
  if (buf.length > MAX_MB * 1048576) bad.push(`${f}: ${(buf.length / 1048576).toFixed(1)} MB, more than ${MAX_MB} MB (big files do not belong in git)`);
  if (buf.subarray(0, 8000).includes(0)) return; // picture or other binary file
  const lines = buf.toString('utf8').split('\n');
  const rules = APP.test(f) && !/\.test\.[jt]s$/.test(f) ? UNSAFE : CS.test(f) ? UNSAFE_CS : null;
  lines.forEach((line, i) => scan(`${f}:${i + 1}`, line, rules));
}
function scan(where, line, rules) {
  for (const [re, what] of SECRET) { const m = line.match(re); if (m && !(what.startsWith('value') && PLACEHOLDER.test(m[0]))) bad.push(`${where}: looks like a ${what}`); }
  if (rules && !/guard:allow \S/.test(line)) for (const [re, what] of rules)
    if (re.test(line) && !(what === TOKEN_RULE && /\/session\.ts:/.test(where)) && !(what === PREFS_RULE && /\/SessionStore\.cs:/.test(where))) bad.push(`${where}: ${what}`);
}

/* For the check's own tests (tools/check/security.js): the problems the guard finds in one file. */
module.exports = { problems(file, text) { const from = bad.length; check(file, Buffer.from(text)); return bad.splice(from); } };
if (require.main !== module) return;

if (mode === '--history') {
  let commit = '', file = '', n = 0;
  for (const line of git('log', '-p', '--all', '--no-color', '--format=@@commit %h').toString('utf8').split('\n')) {
    if (line.startsWith('@@commit ')) commit = line.slice(9);
    else if (line.startsWith('+++ b/')) { file = line.slice(6); n = 0; for (const [re, what] of SECRET_FILE) if (re.test(file) && !EXAMPLE.test(file)) bad.push(`${commit} ${file}: ${what} in history`); }
    else if (line.startsWith('+') && !line.startsWith('+++')) scan(`${commit} ${file}`, line.slice(1), null, ++n);
  }
} else {
  const staged = mode === '--staged';
  const list = staged ? git('diff', '--cached', '--name-only', '-z', '--diff-filter=ACMR') : git('ls-files', '-z');
  for (const f of list.toString('utf8').split('\0').filter(Boolean)) {
    if (!staged && !require('node:fs').existsSync(path.join(root, f))) { secretName(f); continue; } // tracked but already moved or deleted on disk: only its name can be judged (--history reads the rest)
    check(f, staged ? git('show', ':' + f) : require('node:fs').readFileSync(path.join(root, f)));
  }
  const ignore = require('node:fs').readFileSync(path.join(root, '.gitignore'), 'utf8');
  for (const need of ['.env', '.dev.vars', '.wrangler/', '*.pem', '*.sqlite']) if (!ignore.split(/\r?\n/).includes(need)) bad.push(`.gitignore must list ${need}`);
}

if (bad.length) { console.error(`Security guard stopped this: ${bad.length} problem(s)\n- ${[...new Set(bad)].join('\n- ')}\nRules: docs/security.md`); process.exitCode = 1; }
else console.log(`Security guard: clean (${mode.slice(2)}).`);
