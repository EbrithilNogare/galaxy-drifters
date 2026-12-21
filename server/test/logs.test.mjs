/* Tests of the log sending (task server-logs): one POST per request to New Relic's browser logs endpoint with the browser key, only when it is set, never in the player's way.
   A node:http server started here stands in for New Relic (NEW_RELIC_LOG_URL is for tests only). Run: npm run test -w server */
import { test, afterEach } from 'node:test';
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { consoleLines, newKey, receiver, start, until } from './helpers.mjs';

const BROWSER_KEY = 'NRJS-test0123456789abcdef';
const SAVE = 'my private save text';
const closers = [];
afterEach(async () => { for (const close of closers.splice(0)) await close(); });

/* A Worker that sends to a new stand-in receiver (or to none when `key` is null). */
async function setup(mode, key = BROWSER_KEY) {
  const rx = await receiver(mode);
  const server = await start(key === null ? { NEW_RELIC_LOG_URL: rx.url } : { NEW_RELIC_PUBLIC_KEY: key, NEW_RELIC_LOG_URL: rx.url });
  closers.push(() => server.harness.close(), rx.close);
  return { rx, ...server };
}

test('one request: exactly one POST with the browser key in the query and the request line, and nothing secret in it', async () => {
  const { rx, put } = await setup('ok');
  const key = newKey();
  const res = await put(key, SAVE, { 'x-session-id': 'session-abc12345', 'x-save-version': '3' });
  assert.equal(res.status, 201);
  assert.ok(await until(() => rx.posts.length > 0), 'a POST arrived');
  await new Promise(r => setTimeout(r, 400)); // a second POST would show up now
  assert.equal(rx.posts.length, 1);

  const post = rx.posts[0];
  assert.equal(post.method, 'POST');
  const url = new URL(post.url, 'http://receiver');
  assert.equal(url.pathname, '/log/v1', 'the test URL replaces the base');
  assert.equal(url.searchParams.get('browser_monitoring_key'), BROWSER_KEY);
  assert.equal(post.headers['api-key'], undefined, 'no licence-key header');
  assert.match(post.headers['content-type'], /^text\/plain/);

  const [batch, ...more] = JSON.parse(post.body);
  assert.equal(more.length, 0);
  assert.deepEqual(Object.keys(batch.common.attributes).sort(), ['app', 'commit', 'environment', 'platform', 'version']);
  assert.equal(batch.logs.length, 1, 'the request line');
  for (const log of batch.logs) {
    const line = { ...batch.common.attributes, ...log.attributes, message: log.message, timestamp: log.timestamp };
    assert.equal(line.app, 'galaxy-drifters');
    assert.equal(line.platform, 'server');
    assert.ok(['prod', 'dev'].includes(line.environment));
    assert.ok(Math.abs(line.timestamp - Date.now()) < 60_000);
  }
  const line = batch.logs[0];
  assert.equal(line.message, 'save created');
  assert.equal(line.level, 'info', 'each entry carries its level at the top');
  assert.equal(line.attributes.level, 'info');
  assert.equal(line.attributes.route, '/save');
  assert.equal(line.attributes.status, 201);
  assert.equal(line.attributes.bytes, SAVE.length);
  assert.equal(line.attributes.sessionId, 'session-abc12345');
  assert.match(line.attributes.requestId, /^[0-9a-f-]{36}$/);
  assert.equal(typeof line.attributes.ms, 'number');
  assert.equal(line.attributes.userId, undefined, 'no userId unless signed in');

  for (const secret of [key, createHash('sha256').update(key).digest('hex'), SAVE, Buffer.from(SAVE).toString('base64'), BROWSER_KEY]) assert.ok(!post.body.includes(secret), `the body holds no ${secret.slice(0, 6)}…`);
});

test('every request sends its own POST, also an answer with an error', async () => {
  const { rx, put, harness } = await setup('ok');
  await put(newKey(), 'x');
  await put('weak', 'x');
  assert.ok(await until(() => rx.posts.length >= 2));
  await new Promise(r => setTimeout(r, 300));
  assert.equal(rx.posts.length, 2);
  const messages = rx.posts.map(p => JSON.parse(p.body)[0].logs[0].message).sort();
  assert.deepEqual(messages, ['refused: weak_key', 'save created']);
  assert.ok(consoleLines(harness).length >= 2, 'the console keeps its lines too');
});

test('without the browser key nothing is sent, and the console still has the line', async () => {
  const { rx, put, harness } = await setup('ok', null);
  harness.clearLogs();
  assert.equal((await put(newKey(), 'x')).status, 201);
  await new Promise(r => setTimeout(r, 600));
  assert.equal(rx.posts.length, 0);
  assert.ok(consoleLines(harness).some(l => l.message === 'save created' && l.app === 'galaxy-drifters'));
});

test('a receiver that answers 500 changes nothing for the player, is not retried, and the warning has no key', async () => {
  const { rx, put, get, harness } = await setup(500);
  harness.clearLogs();
  const key = newKey();
  const res = await put(key, SAVE);
  assert.equal(res.status, 201);
  assert.equal((await res.json()).ok, true);
  assert.equal(await (await get(key)).text(), SAVE);
  assert.ok(await until(() => rx.posts.length >= 2 && harness.getLogs().some(l => JSON.stringify(l).includes('http_500'))));
  await new Promise(r => setTimeout(r, 400));
  assert.equal(rx.posts.length, 2, 'one POST per request, no retry');
  const text = JSON.stringify(harness.getLogs());
  assert.ok(text.includes('sending logs to New Relic failed') && !text.includes(BROWSER_KEY));
});

test('a receiver that never answers does not slow the player down; the send gives up after five seconds with the error name', async () => {
  const { rx, put, harness } = await setup('hang');
  harness.clearLogs();
  const started = Date.now();
  const res = await put(newKey(), SAVE);
  assert.equal(res.status, 201);
  assert.ok(Date.now() - started < 2500, `answered in ${Date.now() - started} ms`);
  assert.ok(await until(() => rx.posts.length === 1));
  assert.ok(await until(() => harness.getLogs().some(l => JSON.stringify(l).includes('timeouterror')), 9000), 'the warning names the error');
  assert.ok(!JSON.stringify(harness.getLogs()).includes(BROWSER_KEY));
});
