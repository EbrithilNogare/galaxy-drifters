/* Smoke test of the live server after a deploy (a step of .github/workflows/deploy-server.yml; docs/operations.md → Deploy).
     node tools/smoke.js wait <base url> <version>     until /health shows that version, then 20 s more
     node tools/smoke.js routes <base url>             every kind of route once
     node tools/smoke.js cpu <base url>                bulk calls, then the CPU check
   Three phases, three workflow steps, so GitHub shows which one is slow.
   1. Waits until /health shows that version.
   2. Calls every kind of route once and checks the answer: guest save PUT, GET, DELETE with a throwaway device key (nothing is left behind),
      /auth/me with a made-up token, register with an invalid nickname (refused: 400 bad_nickname, or 503 while accounts are closed; it never makes an account), CORS from the game and from elsewhere.
   3. Calls the cheap routes 50 times each, then reads their CPU time from Cloudflare's analytics (needs CLOUDFLARE_API_TOKEN, CLOUDFLARE_ACCOUNT_ID):
      p99 over 8 ms is a red run. The bcrypt routes are not called in bulk (they would need real sign-ins); see docs/operations.md.
   Never prints a key, a token or a secret. No dependencies. */
const { randomBytes } = require('node:crypto');

const [phase, base, version] = process.argv.slice(2);
if (!['wait', 'routes', 'cpu'].includes(phase) || !base || (phase === 'wait' && !version)) {
  console.error('usage: node tools/smoke.js wait <base url> <version> | routes <base url> | cpu <base url>');
  process.exit(2);
}
const GAME = 'https://ebrithilnogare.github.io';
const SCRIPT = 'galaxy-drifters';
const CPU_LIMIT_US = 8000;
let failed = 0;
const fail = msg => { failed++; console.log(`::error::smoke: ${msg}`); };
const sleep = ms => new Promise(r => setTimeout(r, ms));
const call = (path, init = {}) => fetch(base + path, { ...init, signal: AbortSignal.timeout(15000) });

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
  for (let i = 0; i < 12; i++) {
    try {
      const h = await (await call('/health')).json();
      if (h.ok === true && h.version === version) {
        console.log(`ok   live: version ${h.version}, commit ${h.commit}; waiting 20 s until every Cloudflare location runs it`);
        await sleep(20000); // seen 2026-12-12: right after the first answer with the new version, other requests still reached the old code
        return true;
      }
    } catch { /* not up yet */ }
    await sleep(5000);
  }
  fail(`/health never showed version ${version} with ok true`);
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
    body: JSON.stringify({ nickname: 'x', password: randomBytes(12).toString('base64url') }), // too short: refused before anything is written
  }, [400, 503]);
  if (reg.res?.status === 503) console.log('note accounts are closed: PEPPER is not set on GitHub');
  else if (reg.res && !reg.body?.includes('bad_nickname')) fail('register with an invalid nickname: the answer is not bad_nickname');
  await expect('CORS preflight from the game', '/save', { method: 'OPTIONS', headers: { origin: GAME, 'access-control-request-method': 'PUT' } }, 204);
  await expect('CORS from another site', '/save', { method: 'OPTIONS', headers: { origin: 'https://example.com', 'access-control-request-method': 'PUT' } }, 403);
  return key;
}

async function bulk() {
  const since = new Date(Date.now() - 60000).toISOString();
  const key = randomBytes(32).toString('base64url');
  const token = `s1.${randomBytes(32).toString('base64url')}`;
  for (let i = 0; i < 50; i++) {
    await Promise.all([
      call('/health').then(r => r.arrayBuffer()),
      call('/save', { headers: { authorization: `Bearer ${key}` } }).then(r => r.arrayBuffer()),
      call('/auth/me', { headers: { authorization: `Bearer ${token}` } }).then(r => r.arrayBuffer()),
    ]).catch(e => fail(`bulk calls: ${e.name}`));
  }
  return since;
}

/* Cloudflare's analytics lag a few minutes: ask until the 150 calls are counted, at most 6 minutes. */
async function cpu(since) {
  const { CLOUDFLARE_API_TOKEN: token, CLOUDFLARE_ACCOUNT_ID: account } = process.env;
  if (!token || !account) { console.log('note CPU check skipped: no Cloudflare token in this run'); return; }
  const query = `query($a: String!, $s: Time!) { viewer { accounts(filter: { accountTag: $a }) {
    workersInvocationsAdaptive(limit: 1, filter: { scriptName: "${SCRIPT}", datetime_geq: $s }) { sum { requests } quantiles { cpuTimeP50 cpuTimeP99 } } } } }`;
  for (let i = 0; i < 24; i++) {
    await sleep(15000);
    try {
      const res = await fetch('https://api.cloudflare.com/client/v4/graphql', {
        method: 'POST', headers: { authorization: `Bearer ${token}`, 'content-type': 'application/json' },
        body: JSON.stringify({ query, variables: { a: account, s: since } }), signal: AbortSignal.timeout(15000),
      });
      const row = (await res.json())?.data?.viewer?.accounts?.[0]?.workersInvocationsAdaptive?.[0];
      if (!row || row.sum.requests < 150) continue;
      const { cpuTimeP50: p50, cpuTimeP99: p99 } = row.quantiles;
      console.log(`${p99 > CPU_LIMIT_US ? '::error::' : 'ok   '}CPU over ${row.sum.requests} requests: p50 ${(p50 / 1000).toFixed(2)} ms, p99 ${(p99 / 1000).toFixed(2)} ms (red over ${CPU_LIMIT_US / 1000} ms)`);
      if (p99 > CPU_LIMIT_US) failed++;
      return;
    } catch (e) {
      console.log(`note analytics: ${e.name}`);
    }
  }
  console.log('::warning::CPU check: the analytics did not count the calls within 6 minutes');
}

(async () => {
  if (phase === 'wait') await live();
  if (phase === 'routes') await routes();
  if (phase === 'cpu') await cpu(await bulk());
  console.log(failed ? `smoke: ${failed} failure(s)` : 'smoke: all good');
  process.exit(failed ? 1 : 0);
})();
