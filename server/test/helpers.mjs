/* Shared by the server tests: starts the real Worker in a local Workers runtime with a local D1 (wrangler's test harness), applies the migrations, gives small request helpers.
   Every test uses its own device key and its own network address, so the rate limits do not meet. */
import { randomBytes } from 'node:crypto';
import { readFileSync, readdirSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { createTestHarness } from 'wrangler';

const serverDir = new URL('..', import.meta.url);
export const GAME = /"ALLOWED_ORIGINS":\s*"([^"]+)"/.exec(readFileSync(new URL('wrangler.jsonc', serverDir), 'utf8'))[1];
export const MAX = 16 * 1024;

export const newKey = () => randomBytes(32).toString('base64url');
let ipCounter = 0;
export const newIp = () => `10.1.${Math.floor(++ipCounter / 250)}.${(ipCounter % 250) + 1}`;

/* extraSecrets override the production values for one server (a secret of the same name also beats a .dev.vars on the developer's computer). */
export async function start(extraSecrets = {}) {
  const harness = createTestHarness({
    root: fileURLToPath(serverDir),
    workers: [{ configPath: './wrangler.jsonc', secrets: { ALLOWED_ORIGINS: GAME, ...extraSecrets } }],
  });
  await harness.listen();
  const env = await harness.getWorker().getEnv();
  const dir = new URL('migrations/', serverDir);
  for (const name of readdirSync(dir).filter(f => f.endsWith('.sql')).sort()) {
    const statements = readFileSync(new URL(name, dir), 'utf8').replace(/--.*$/gm, '').split(';').map(s => s.trim()).filter(Boolean);
    await env.DB.batch(statements.map(s => env.DB.prepare(s)));
  }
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
