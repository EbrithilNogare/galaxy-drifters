/* Tests of the guest save (task guest-save-server): the real Worker in a local Workers runtime with a local D1 (helpers.mjs).
   Run: npm run test -w server   (node tools/check.js runs it). */
import { test, before, after } from 'node:test';
import assert from 'node:assert/strict';
import { createHash, randomBytes } from 'node:crypto';
import { GAME, MAX, newIp, newKey, roomInMinute, start } from './helpers.mjs';

let harness, env, put, get;
before(async () => ({ harness, env, put, get } = await start()));
after(() => harness.close());

test('GET /health answers and the database answers', async () => {
  const res = await harness.fetch('/health');
  assert.equal(res.status, 200);
  assert.equal((await res.json()).ok, true);
});

test('PUT then GET round trip: first save is 201, a second is 200, bytes come back exactly', async () => {
  const key = newKey();
  const first = Uint8Array.from([0, 1, 2, 255, 254, 123, 125, 10, 0, 200]); // not text: the server never parses
  const a = await put(key, first, { 'x-save-version': '3' });
  assert.equal(a.status, 201);
  const { updated } = await a.json();
  assert.ok(Math.abs(updated - Date.now()) < 60_000);

  const read = await get(key);
  assert.equal(read.status, 200);
  assert.deepEqual(new Uint8Array(await read.arrayBuffer()), first);
  assert.equal(read.headers.get('x-updated'), String(updated));
  assert.equal(read.headers.get('x-save-version'), '3');
  assert.equal(read.headers.get('cache-control'), 'no-store');

  const second = new TextEncoder().encode('{"version":4,"name":"änder"}');
  const b = await put(key, second);
  assert.equal(b.status, 200);
  const again = await get(key);
  assert.deepEqual(new Uint8Array(await again.arrayBuffer()), second);
  assert.equal(again.headers.get('x-save-version'), null, 'a put without a version clears the old one');
});

test('the database keeps the hash of the key, never the key', async () => {
  const key = newKey();
  await put(key, 'abc');
  const row = await env.DB.prepare('SELECT * FROM guests WHERE secret_hash = ?').bind(createHash('sha256').update(key).digest('hex')).first();
  assert.ok(row, 'found by the SHA-256 of the key');
  assert.ok(Array.isArray(row.save) && row.save.length === 3 && row.save[0] === 97, 'D1 gives a BLOB back as an array of byte values (server/src/db/types.ts says number[])');
  assert.equal(row.save_length, 3);
  assert.ok(!JSON.stringify(row).includes(key));
});

test('two devices have two saves', async () => {
  const [k1, k2] = [newKey(), newKey()];
  await put(k1, 'one');
  await put(k2, 'two');
  assert.equal(await (await get(k1)).text(), 'one');
  assert.equal(await (await get(k2)).text(), 'two');
});

test('GET with a key that never saved is 404 with what to do', async () => {
  const res = await get(newKey());
  assert.equal(res.status, 404);
  const body = await res.json();
  assert.equal(body.error, 'no_save');
  assert.match(body.message, /device copy/);
});

test('weak keys are refused with 400 on PUT and GET', async () => {
  for (const key of ['short', 'a'.repeat(43), 'ab'.repeat(32), randomBytes(16).toString('base64url'), randomBytes(31).toString('hex'), randomBytes(21).toString('hex'), `${newKey()}!`, `${newKey()}${newKey()}${newKey()}`]) {
    for (const res of [await put(key, 'x'), await get(key)]) {
      assert.equal(res.status, 400, `key ${key.length} chars`);
      assert.equal((await res.json()).error, 'weak_key');
    }
  }
  assert.equal((await put(randomBytes(32).toString('hex'), 'x')).status, 201, 'hex of 32 bytes is fine');
  assert.equal((await put(randomBytes(64).toString('base64url'), 'x')).status, 201, '64 bytes are fine');
});

test('missing or wrong Authorization is 401', async () => {
  for (const headers of [{}, { authorization: 'Basic abc' }, { authorization: 'Bearer' }, { authorization: `Bearer ${newKey()} extra` }, { authorization: newKey() }]) {
    for (const method of ['PUT', 'GET']) {
      const res = await harness.fetch('/save', { method, body: method === 'PUT' ? 'x' : undefined, headers });
      assert.equal(res.status, 401);
      assert.equal((await res.json()).error, 'missing_key');
    }
  }
});

test('a body over 16 KB is 413 (declared length, and a stream with no length); exactly 16 KB is fine', async () => {
  const key = newKey();
  const big = new Uint8Array(MAX + 1);
  assert.equal((await put(key, big)).status, 413);
  const stream = new ReadableStream({ start(c) { c.enqueue(new Uint8Array(MAX)); c.enqueue(new Uint8Array(1)); c.close(); } });
  const streamed = await harness.fetch('/save', { method: 'PUT', body: stream, duplex: 'half', headers: { authorization: `Bearer ${key}`, 'cf-connecting-ip': newIp() } });
  assert.equal(streamed.status, 413);
  assert.equal((await streamed.json()).error, 'too_big');
  assert.equal((await get(key)).status, 404, 'nothing was stored');
  assert.equal((await put(key, new Uint8Array(MAX).fill(65))).status, 201);
  assert.equal((await (await get(key)).arrayBuffer()).byteLength, MAX);
});

test('an empty body and a bad version are 400', async () => {
  const key = newKey();
  assert.equal((await put(key, '')).status, 400);
  for (const v of ['abc', '-1', '65536', '1.5']) assert.equal((await put(key, 'x', { 'x-save-version': v })).status, 400, `version "${v}"`);
  assert.equal((await put(key, 'x', { 'x-save-version': '65535' })).status, 201);
});

test('rate limit per key: 10 saves a minute, then 429 with Retry-After; other keys are not touched', async () => {
  const key = newKey();
  await roomInMinute();
  for (let i = 0; i < 10; i++) assert.equal((await put(key, `save ${i}`)).status < 300, true, `save ${i}`);
  const blocked = await put(key, 'one too many');
  assert.equal(blocked.status, 429);
  assert.equal(blocked.headers.get('retry-after'), '60');
  assert.equal((await blocked.json()).error, 'slow_down');
  assert.equal(await (await get(key)).text(), 'save 9', 'the refused save was not stored; reading is not limited');
  assert.equal((await put(newKey(), 'fine')).status, 201);
});

test('rate limit per address: 30 saves a minute from one address, then 429', async () => {
  const ip = '203.0.113.7';
  await roomInMinute();
  for (let i = 0; i < 30; i++) assert.equal((await put(newKey(), 'x', {}, ip)).status, 201, `save ${i}`);
  assert.equal((await put(newKey(), 'x', {}, ip)).status, 429);
  assert.equal((await put(newKey(), 'x')).status, 201, 'another address is fine');
});

test('rate limit per address counts IPv6 by its /64: another address in the same /64 shares the 30, another /64 does not', async () => {
  await roomInMinute();
  for (let i = 1; i <= 29; i++) assert.equal((await put(newKey(), 'x', {}, `2001:db8:abcd:12::${i.toString(16)}`)).status, 201, `save ${i}`);
  assert.equal((await put(newKey(), 'x', {}, '2001:0db8:abcd:0012:ffff:ffff:ffff:ffff')).status, 201, 'the 30th, written in full');
  assert.equal((await put(newKey(), 'x', {}, '2001:db8:abcd:12:1:2:3:4')).status, 429, 'the 31st, same /64');
  assert.equal((await put(newKey(), 'x', {}, '2001:db8:abcd:13::1')).status, 201, 'next /64');
  assert.equal((await put(newKey(), 'x', {}, '::ffff:198.51.100.9')).status, 201, 'IPv4 in IPv6 form counts as IPv4');
});

test('CORS: the game address may call; preflight answers 204 with only what is needed', async () => {
  const pre = await harness.fetch('/save', { method: 'OPTIONS', headers: { origin: GAME, 'access-control-request-method': 'PUT', 'access-control-request-headers': 'authorization' } });
  assert.equal(pre.status, 204);
  assert.equal(pre.headers.get('access-control-allow-origin'), GAME);
  assert.match(pre.headers.get('access-control-allow-methods'), /PUT/);
  assert.match(pre.headers.get('access-control-allow-headers'), /authorization/);
  assert.equal(pre.headers.get('access-control-allow-credentials'), null, 'no cookies');

  const key = newKey();
  const res = await put(key, 'x', { origin: GAME });
  assert.equal(res.status, 201);
  assert.equal(res.headers.get('access-control-allow-origin'), GAME);
  assert.match(res.headers.get('access-control-expose-headers'), /x-updated/);
  assert.match(res.headers.get('access-control-expose-headers'), /retry-after/, 'the game reads how long to wait after a 429');
  assert.equal(res.headers.get('vary'), 'Origin');
});

test('CORS: any other address (a site, local development in production) is refused and changes nothing', async () => {
  for (const origin of ['https://evil.example', 'https://ebrithilnogare.github.io.evil.example', 'http://127.0.0.1:5000', 'null', GAME.replace('https', 'http')]) {
    const pre = await harness.fetch('/save', { method: 'OPTIONS', headers: { origin, 'access-control-request-method': 'PUT' } });
    assert.equal(pre.status, 403, origin);
    assert.equal(pre.headers.get('access-control-allow-origin'), null);
    const key = newKey();
    const res = await put(key, 'x', { origin });
    assert.equal(res.status, 403);
    assert.equal(res.headers.get('access-control-allow-origin'), null);
    assert.equal((await get(key)).status, 404, 'not stored');
  }
});

test('unknown address is 404, wrong method is 405 with what is allowed', async () => {
  assert.equal((await harness.fetch('/nothing')).status, 404);
  const res = await harness.fetch('/save', { method: 'POST' }); // DELETE /save exists since the accounts task
  assert.equal(res.status, 405);
  assert.match(res.headers.get('allow'), /PUT/);
});

test('every log line has app galaxy-drifters and holds no key, hash or save', async () => {
  harness.clearLogs();
  const key = newKey();
  await put(key, 'my private save text', { 'x-session-id': 'session-abc12345' });
  await get(newKey());
  await put('weak', 'x');
  const lines = harness.getLogs().map(l => l.message ?? l.text ?? JSON.stringify(l)).join('\n');
  const parsed = lines.split('\n').filter(l => l.startsWith('{')).map(l => JSON.parse(l));
  assert.ok(parsed.length >= 3, `request lines: ${lines}`);
  for (const line of parsed) {
    assert.equal(line.app, 'galaxy-drifters');
    assert.equal(line.platform, 'server');
    assert.ok(['info', 'warn', 'error'].includes(line.level));
  }
  assert.ok(parsed.some(l => l.sessionId === 'session-abc12345' && l.status === 201 && l.bytes === 20));
  assert.ok(!lines.includes(key) && !lines.includes('my private save text') && !lines.includes(createHash('sha256').update(key).digest('hex')));
  assert.ok(parsed.some(l => l.status === 400 && l.message === 'refused: weak_key'));
});

test('a PUT that names the revision it replaces is stored only over that revision: a newer copy answers 409 and stays', async () => {
  const key = newKey();
  const first = await put(key, 'first', { 'x-base-revision': '0' });
  assert.equal(first.status, 201);
  const { updated, revision } = await first.json();
  assert.equal(revision, updated);
  assert.equal((await get(key)).headers.get('x-revision'), String(revision));

  const second = await put(key, 'second', { 'x-base-revision': String(revision) });
  assert.equal(second.status, 200);
  const next = (await second.json()).revision;
  assert.ok(next > revision, 'a revision grows with every write');

  for (const stale of [String(revision), '0']) {
    const late = await put(key, 'stale', { 'x-base-revision': stale });
    assert.equal(late.status, 409, `base ${stale}`);
    const body = await late.json();
    assert.deepEqual([body.error, body.revision, body.updated], ['conflict', next, next]);
  }
  assert.equal(await (await get(key)).text(), 'second', 'the newer copy is not overwritten');
});

test('a base above 0 with no copy on the server is a conflict with revision 0', async () => {
  const res = await put(newKey(), 'x', { 'x-base-revision': '1234' });
  assert.equal(res.status, 409);
  const body = await res.json();
  assert.deepEqual([body.revision, body.updated], [0, null]);
});

test('an older game without X-Base-Revision still overwrites, and the revision moves on so a newer game sees it', async () => {
  const key = newKey();
  const { revision } = await (await put(key, 'new game', { 'x-base-revision': '0' })).json();
  const old = await put(key, 'old game');
  assert.equal(old.status, 200);
  assert.ok((await old.json()).revision > revision);
  assert.equal((await put(key, 'new game again', { 'x-base-revision': String(revision) })).status, 409);
  assert.equal(await (await get(key)).text(), 'old game');
});

test('two PUTs with the same base at once: exactly one is stored', async () => {
  const key = newKey();
  const { revision } = await (await put(key, 'start', { 'x-base-revision': '0' })).json();
  const both = await Promise.all(['a', 'b'].map(save => put(key, save, { 'x-base-revision': String(revision) })));
  assert.deepEqual(both.map(r => r.status).sort(), [200, 409]);
});

test('a broken X-Base-Revision is 400 and nothing is stored', async () => {
  for (const bad of ['-1', '1.5', 'x', '1'.repeat(16)]) {
    const key = newKey();
    const res = await put(key, 'x', { 'x-base-revision': bad });
    assert.equal(res.status, 400, `"${bad}"`);
    assert.equal((await res.json()).error, 'bad_revision');
    assert.equal((await get(key)).status, 404);
  }
});
