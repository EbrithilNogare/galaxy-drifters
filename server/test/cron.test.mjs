/* Tests of the daily run and of the logger's event lines (task server-logs).
   The real Worker's scheduled handler is run through the harness. Input no route can give (events, bad extras, a step that throws) goes through a test-only Worker, test/fixtures/. */
import { test, after } from 'node:test';
import assert from 'node:assert/strict';
import { consoleLines, newKey, receiver, start, until } from './helpers.mjs';

const FIXTURE = './test/fixtures/wrangler.jsonc';
const harnesses = [];
after(async () => { for (const h of harnesses) await h.close(); });
const open = async (...args) => { const s = await start(...args); harnesses.push(s.harness); return s; };

test('the daily run logs "cron done" with its time, and no error on a small database', async () => {
  const { harness } = await open();
  harness.clearLogs();
  const result = await harness.getWorker().scheduled({ cron: '17 3 * * *', scheduledTime: new Date() });
  assert.equal(result.outcome, 'ok');
  const lines = consoleLines(harness);
  const done = lines.filter(l => l.message === 'cron done');
  assert.equal(done.length, 1);
  assert.equal(done[0].app, 'galaxy-drifters');
  assert.equal(done[0].platform, 'server');
  assert.equal(done[0].route, 'cron');
  assert.equal(done[0].level, 'info');
  assert.equal(typeof done[0].ms, 'number');
  assert.equal(lines.filter(l => l.level === 'error').length, 0);
});

test('a database over NEW_GUEST_DB_LIMIT_BYTES makes the run write an error line with the size', async () => {
  const { harness } = await open({ NEW_GUEST_DB_LIMIT_BYTES: '1' });
  harness.clearLogs();
  await harness.getWorker().scheduled({ cron: '17 3 * * *', scheduledTime: new Date() });
  const lines = consoleLines(harness);
  const error = lines.find(l => l.level === 'error');
  assert.ok(error, JSON.stringify(lines));
  assert.equal(error.reason, 'db_size_over_limit');
  assert.ok(error.bytes > 1);
  assert.ok(lines.some(l => l.message === 'cron done'), 'the run still ends');
});

test('a step that throws is logged with its error name only, and the steps around it still run', async () => {
  const { harness } = await open({}, FIXTURE);
  harness.clearLogs();
  await harness.getWorker().scheduled({ cron: '17 3 * * *', scheduledTime: new Date() });
  const text = JSON.stringify(harness.getLogs());
  assert.ok(!text.includes('the secret value in the text'), 'the error text never reaches a line');
  const lines = consoleLines(harness);
  const messages = lines.map(l => l.message);
  assert.deepEqual(messages, ['cleanup: first', 'cleanup failed: broken: TypeError', 'cleanup: last', 'cron done']);
  assert.equal(lines[0].count, 2);
  assert.equal(lines[1].level, 'error');
  assert.match(lines[1].stack, /^\s*at /, 'the failed step carries its stack frames');
  assert.ok(lines[1].stack.split('\n').every(l => /^\s*at /.test(l)), 'frames only, no message line');
  assert.ok(lines.filter(l => l !== lines[1]).every(l => l.stack === undefined));
});

test('event lines: debug is dropped outside dev, setUser reaches every line, extra fields are a closed set', async () => {
  const { rx, harness } = await (async () => { const rx = await receiver(); const s = await open({ NEW_RELIC_PUBLIC_KEY: 'NRJS-test-browser-key', NEW_RELIC_LOG_URL: rx.url }, FIXTURE); return { rx, ...s }; })();
  try {
    harness.clearLogs();
    assert.equal((await harness.fetch('/events')).status, 200);
    const lines = consoleLines(harness);
    assert.deepEqual(lines.map(l => l.message), ['login refused: wrong password', 'bad extras', 'good extras', 'events'], 'no debug line in prod');
    assert.ok(lines.every(l => l.userId === 42 || l.message === 'good extras'), 'every line carries the user, a line with its own userId keeps it');
    assert.equal(lines.find(l => l.message === 'good extras').userId, 7);
    const bad = lines.find(l => l.message === 'bad extras');
    for (const field of ['reason', 'bytes', 'count', 'password', 'token']) assert.equal(bad[field], undefined, field);
    assert.ok(lines.every(l => l.stack === undefined), 'a stack never rides on a non-error line');
    assert.deepEqual(lines.find(l => l.message === 'good extras').reason, 'ok_1');
    assert.ok(lines.every(l => l.requestId === 'request-1' && l.sessionId === 'session-abc12345' && l.route === 'other'));
    assert.ok(!JSON.stringify(lines).includes('hunter2'));

    assert.ok(await until(() => rx.posts.length === 1));
    const [batch] = JSON.parse(rx.posts[0].body);
    assert.equal(batch.logs.length, 4, 'all lines of the request in one POST');
    assert.ok(batch.logs.every(l => typeof l.timestamp === 'number' && l.attributes.userId !== undefined && l.level === l.attributes.level));

    harness.clearLogs();
    await harness.fetch('/events?dev');
    const dev = consoleLines(harness);
    assert.equal(dev[0].message, 'debug line');
    assert.equal(dev[0].environment, 'dev');
    assert.equal(dev[0].userId, 42);
  } finally {
    await rx.close();
  }
});

test('a test-only URL override counts only when its host is 127.0.0.1 or localhost; anything else gives the real URL', async () => {
  const { harness } = await open({}, FIXTURE);
  const pick = async u => (await harness.fetch(`/override?u=${encodeURIComponent(u)}`)).text();
  assert.equal(await pick('http://127.0.0.1:8787/siteverify'), 'http://127.0.0.1:8787/siteverify');
  assert.equal(await pick('http://localhost:9000/log/v1'), 'http://localhost:9000/log/v1');
  for (const u of ['https://evil.example/siteverify', 'http://127.0.0.2/x', 'http://localhost.evil.example/x', 'http://127.0.0.1@evil.example/x', 'not a url', ''])
    assert.equal(await pick(u), 'REAL', u);
});

test('an unexpected error: the request line carries the stack frames, and the error text (here the device key) reaches no line and no New Relic body', async () => {
  const rx = await receiver();
  try {
    const { harness } = await open({ NEW_RELIC_PUBLIC_KEY: 'NRJS-test-browser-key', NEW_RELIC_LOG_URL: rx.url }, FIXTURE);
    harness.clearLogs();
    const key = newKey();
    const res = await harness.fetch('/crash', { method: 'PUT', body: 'x', headers: { authorization: `Bearer ${key}` } });
    assert.equal(res.status, 500);
    const [line] = consoleLines(harness).filter(l => l.level === 'error');
    assert.equal(line.message, 'failed: TypeError');
    assert.match(line.stack, /^\s*at /);
    assert.ok(line.stack.split('\n').every(l => /^\s*at /.test(l)) && line.stack.length <= 2000);
    assert.ok(await until(() => rx.posts.length === 1));
    assert.ok(JSON.parse(rx.posts[0].body)[0].logs[0].attributes.stack, 'the stack goes to New Relic too');
    const text = JSON.stringify(harness.getLogs()) + rx.posts[0].body + (await res.text());
    assert.ok(text.includes('TypeError') && !text.includes(key), 'the key is nowhere');
  } finally {
    await rx.close();
  }
});
