/* Smoke test of the live server after a deploy (a step of .github/workflows/deploy-server.yml; docs/operations.md → Deploy).
     node tools/smoke.js wait <base url> <version>     until /health shows that version (3 answers in a row), at most 60 s
     node tools/smoke.js routes <base url>             every kind of route once
   Two phases, two workflow steps, so GitHub shows which one is slow. No load: one call per route, never a bulk run against the live server.
   1. Checks /health every second and returns as soon as the version has answered 3 times in a row (seen 2026-12-12: right after the first answer with the new
      version, other requests still reached the old code, so one answer is not enough; three take about 2 s). Fails after 60 s.
   2. Calls every kind of route once and checks the answer: guest save PUT, GET, DELETE with a throwaway device key (nothing is left behind),
      /auth/me with a made-up token, register with an invalid nickname (refused: 400 bad_nickname, or 503 while accounts are closed; it never makes an account), CORS from the game and from elsewhere.
   Never prints a key, a token or a secret. No dependencies. */
const { randomBytes } = require('node:crypto');

const [phase, base, version] = process.argv.slice(2);
if (!['wait', 'routes'].includes(phase) || !base || (phase === 'wait' && !version)) {
  console.error('usage: node tools/smoke.js wait <base url> <version> | routes <base url>');
  process.exit(2);
}
const GAME = 'https://ebrithilnogare.github.io';
const WAIT_MS = 60000, IN_A_ROW = 3;
let failed = 0;
const fail = msg => { failed++; console.log(`::error::smoke: ${msg}`); };
const sleep = ms => new Promise(r => setTimeout(r, ms));
const call = (path, init = {}) => fetch(base + path, { ...init, signal: AbortSignal.timeout(5000) });

async function expect(name, path, init, status) {
  try {
    const res = await call(path, init);
    const ok = Array.isArray(status) ? status.includes(res.status) : res.status === status;
    const body = await res.text();
    if (!ok) fail(`${name}: got ${res.status}, wanted ${status} (${body.slice(0, 120).replace(/\s+/g, ' ')})`);
    else console.log(`ok   ${name}: ${res.status}`);
    return { res, body };
  } catch (e) {
    fail(`${name}: ${e.name}`);
    return {};
  }
}

async function live() {
  const until = Date.now() + WAIT_MS;
  let streak = 0;
  while (Date.now() < until) {
    try {
      const h = await (await call('/health')).json();
      streak = h.ok === true && h.version === version ? streak + 1 : 0;
      if (streak >= IN_A_ROW) { console.log(`ok   live: version ${h.version}, commit ${h.commit}`); return true; }
    } catch { streak = 0; /* not up yet */ }
    await sleep(1000);
  }
  fail(`/health never showed version ${version} with ok true ${IN_A_ROW} times in a row within ${WAIT_MS / 1000} s`);
  return false;
}

async function routes() {
  const key = randomBytes(32).toString('base64url');
  const auth = { authorization: `Bearer ${key}` };
  await expect('guest save PUT', '/save', { method: 'PUT', headers: { ...auth, 'x-save-version': '3' }, body: 'smoke' }, 201);
  const got = await expect('guest save GET', '/save', { headers: auth }, 200);
  if (got.body !== undefined && got.body !== 'smoke') fail('guest save GET: different bytes came back');
  await expect('guest save DELETE', '/save', { method: 'DELETE', headers: auth }, 204);
  await expect('guest save GET after DELETE', '/save', { headers: auth }, 404);
  await expect('me with a made-up token', '/auth/me', { headers: { authorization: `Bearer s1.${randomBytes(32).toString('base64url')}` } }, 401);
  const reg = await expect('register with an invalid nickname', '/auth/register', {
    method: 'POST', headers: { 'content-type': 'application/json' },
    body: JSON.stringify({ nickname: 'no spaces allowed', password: randomBytes(12).toString('base64url') }), // a space is not allowed: refused before anything is written
  }, [400, 503]);
  if (reg.res?.status === 503) console.log('note accounts are closed: PEPPER is not set on GitHub');
  else if (reg.res && !reg.body?.includes('bad_nickname')) fail('register with an invalid nickname: the answer is not bad_nickname');
  await expect('CORS preflight from the game', '/save', { method: 'OPTIONS', headers: { origin: GAME, 'access-control-request-method': 'PUT' } }, 204);
  await expect('CORS from another site', '/save', { method: 'OPTIONS', headers: { origin: 'https://example.com', 'access-control-request-method': 'PUT' } }, 403);
}

(async () => {
  if (phase === 'wait') await live();
  if (phase === 'routes') await routes();
  console.log(failed ? `smoke: ${failed} failure(s)` : 'smoke: all good');
  process.exit(failed ? 1 : 0);
})();
