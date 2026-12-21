/* Tests of GET /config (task remote-config): the balance numbers of data/ as one JSON answer with a version, ETag and 304; public, read-only, no database.
   The real Worker in a local Workers runtime (helpers.mjs). Run: npm run test -w server */
import { test, before, after } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { GAME, newIp, start } from './helpers.mjs';

let harness;
before(async () => ({ harness } = await start({ VERSION: '0.1.7' }, './wrangler.jsonc', { migrate: false })));
after(() => harness.close());
const get = (headers = {}) => harness.fetch('/config', { headers: { 'cf-connecting-ip': newIp(), ...headers } });

const dataDir = new URL('../../data/', import.meta.url);
const files = Object.fromEntries(readdirSync(dataDir).filter(f => f.endsWith('.json')).sort().map(f => [f.slice(0, -5), readFileSync(new URL(f, dataDir), 'utf8').replace(/\r\n/g, '\n')]));

test('the answer is the text of every file of data/, by topic, with a version and the Worker release', async () => {
  const res = await get();
  assert.equal(res.status, 200);
  assert.match(res.headers.get('content-type'), /^application\/json/);
  const body = await res.json();
  assert.deepEqual(Object.keys(body).sort(), ['data', 'release', 'version']);
  assert.equal(body.release, '0.1.7');
  assert.match(body.version, /^[0-9a-f]{16}$/);
  assert.deepEqual(body.data, files, 'data/ as it is in the repository (npm run check fails when the built-in copy is out of date)');
  for (const text of Object.values(body.data)) assert.ok(Array.isArray(JSON.parse(text)), 'each topic file is a JSON array');
});

test('cache headers: an ETag of the numbers and the release, and a cache time', async () => {
  const res = await get();
  const { version } = await res.json();
  assert.equal(res.headers.get('etag'), `"${version}.0.1.7"`);
  assert.equal(res.headers.get('cache-control'), 'public, max-age=300');
  assert.equal(res.headers.get('x-content-type-options'), 'nosniff');
});

test('If-None-Match with the current ETag is 304 with no body; another ETag, a weak copy, a list and * behave as HTTP says', async () => {
  const etag = (await get()).headers.get('etag');
  const same = await get({ 'if-none-match': etag });
  assert.equal(same.status, 304);
  assert.equal(await same.text(), '');
  assert.equal(same.headers.get('etag'), etag);
  assert.equal(same.headers.get('cache-control'), 'public, max-age=300');
  assert.equal((await get({ 'if-none-match': `W/${etag}` })).status, 304, 'an edge may weaken the tag');
  assert.equal((await get({ 'if-none-match': `"old", ${etag}` })).status, 304, 'one of a list');
  assert.equal((await get({ 'if-none-match': '*' })).status, 304);
  const other = await get({ 'if-none-match': '"0000000000000000.0.1.7"' });
  assert.equal(other.status, 200);
  assert.equal((await other.json()).release, '0.1.7');
});

test('only GET: another method is 405 with Allow, an unknown address 404', async () => {
  const post = await harness.fetch('/config', { method: 'POST', headers: { 'cf-connecting-ip': newIp() } });
  assert.equal(post.status, 405);
  assert.match(post.headers.get('allow'), /GET/);
  assert.equal((await harness.fetch('/config/x', { headers: { 'cf-connecting-ip': newIp() } })).status, 404);
});

test('the game page may read it (CORS) and another page may not; no sign-in is needed', async () => {
  const ok = await get({ origin: GAME });
  assert.equal(ok.status, 200);
  assert.equal(ok.headers.get('access-control-allow-origin'), GAME);
  const no = await get({ origin: 'https://evil.example' });
  assert.equal(no.status, 403);
  assert.equal((await get()).headers.get('set-cookie'), null);
});
