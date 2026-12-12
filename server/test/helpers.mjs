/* Shared by the server tests: starts the real Worker in a local Workers runtime with a local D1 (wrangler's test harness), applies the migrations, gives small request helpers.
   Every test uses its own device key and its own network address, so the rate limits do not meet. */
import { randomBytes } from 'node:crypto';
import { readFileSync, readdirSync } from 'node:fs';
import { createServer } from 'node:http';
import { fileURLToPath } from 'node:url';
import { createTestHarness } from 'wrangler';

const serverDir = new URL('..', import.meta.url);
export const GAME = /"ALLOWED_ORIGINS":\s*"([^"]+)"/.exec(readFileSync(new URL('wrangler.jsonc', serverDir), 'utf8'))[1];
export const MAX = 16 * 1024;

export const newKey = () => randomBytes(32).toString('base64url');
let ipCounter = 0;
export const newIp = () => `10.1.${Math.floor(++ipCounter / 250)}.${(ipCounter % 250) + 1}`;

/* extraSecrets override the production values for one server (a secret of the same name also beats a .dev.vars on the developer's computer).
   configPath: another Worker for tests of code that no route reaches (test/fixtures/). */
export async function start(extraSecrets = {}, configPath = './wrangler.jsonc', { migrate = true } = {}) {
  const harness = createTestHarness({
    root: fileURLToPath(serverDir),
    workers: [{ configPath, secrets: { ALLOWED_ORIGINS: GAME, ...extraSecrets } }],
  });
  await harness.listen();
  const env = await harness.getWorker().getEnv();
  if (migrate) await applyMigrations(env);
  const call = (method, key, { body, headers = {}, ip = newIp() } = {}) =>
    harness.fetch('/save', { method, body, headers: { ...(key === null ? {} : { authorization: `Bearer ${key}` }), 'cf-connecting-ip': ip, ...headers } });
  return {
    harness,
    env,
    call,
    put: (key, body, headers, ip) => call('PUT', key, { body, headers, ip }),
    get: (key, headers) => call('GET', key, { headers }),
  };
}

/* Applies the migrations whose file name is in [from, to] (all by default), the way the deploy does: each file as one batch. */
export async function applyMigrations(env, { from = "", to = "\uffff" } = {}) {
  const dir = new URL("migrations/", serverDir);
  for (const name of readdirSync(dir).filter(f => f.endsWith(".sql") && f >= from && f.slice(0, 4) <= to).sort()) {
    const statements = readFileSync(new URL(name, dir), "utf8").replace(/--.*$/gm, "").split(";").map(s => s.trim()).filter(Boolean);
    await env.DB.batch(statements.map(s => env.DB.prepare(s)));
  }
}

/* A stand-in for New Relic's browser logs endpoint on this computer: keeps every POST it gets. mode: 'ok' answers 202, a number answers with that status, 'hang' never answers. */
export async function receiver(mode = 'ok') {
  const posts = [];
  const sockets = new Set();
  const server = createServer((req, res) => {
    const chunks = [];
    req.on('data', c => chunks.push(c));
    req.on('end', () => {
      posts.push({ method: req.method, url: req.url, headers: req.headers, body: Buffer.concat(chunks).toString('utf8') });
      if (mode === 'hang') return;
      res.statusCode = mode === 'ok' ? 202 : mode;
      res.end('{"requestId":"test"}');
    });
  });
  server.on('connection', s => {
    sockets.add(s);
    s.once('close', () => sockets.delete(s));
  });
  await new Promise(done => server.listen(0, '127.0.0.1', done));
  return {
    posts,
    url: `http://127.0.0.1:${server.address().port}/log/v1`,
    close: () => new Promise(done => { for (const s of sockets) s.destroy(); server.close(done); }),
  };
}

/* Waits until `ready()` is true (a send happens after the answer), at most `ms`. */
export async function until(ready, ms = 4000) {
  const end = Date.now() + ms;
  while (!ready() && Date.now() < end) await new Promise(r => setTimeout(r, 25));
  return ready();
}

/* The JSON lines the Worker wrote to the console since the last clearLogs(). */
export const consoleLines = harness => harness.getLogs().map(l => l.message ?? l.text ?? '').flatMap(m => String(m).split('\n')).filter(l => l.startsWith('{')).map(l => JSON.parse(l));
