/* Tests of the daily run and of the logger's event lines (task server-logs).
   The real Worker's scheduled handler is run through the harness. Input no route can give (events, bad extras, a step that throws) goes through a test-only Worker, test/fixtures/. */
import { test, after } from 'node:test';
import assert from 'node:assert/strict';
import { consoleLines, receiver, start, until } from './helpers.mjs';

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
});

test('event lines: debug is dropped outside dev, setUser reaches every line, extra fields are a closed set', async () => {
  const { rx, harness } = await (async () => { const rx = await receiver(); const s = await open({ NEW_RELIC_LICENSE_KEY: 'test-licence-key', NEW_RELIC_LOG_URL: rx.url }, FIXTURE); return { rx, ...s }; })();
  try {
    harness.clearLogs();
    assert.equal((await harness.fetch('/events')).status, 200);
    const lines = consoleLines(harness);
    assert.deepEqual(lines.map(l => l.message), ['login refused: wrong password', 'bad extras', 'good extras', 'events'], 'no debug line in prod');
    assert.ok(lines.every(l => l.userId === 42 || l.message === 'good extras'), 'every line carries the user, a line with its own userId keeps it');
    assert.equal(lines.find(l => l.message === 'good extras').userId, 7);
    const bad = lines.find(l => l.message === 'bad extras');
    for (const field of ['reason', 'bytes', 'count', 'password', 'token']) assert.equal(bad[field], undefined, field);
    assert.deepEqual(lines.find(l => l.message === 'good extras').reason, 'ok_1');
    assert.ok(lines.every(l => l.requestId === 'request-1' && l.sessionId === 'session-abc12345' && l.route === 'other'));
    assert.ok(!JSON.stringify(lines).includes('hunter2'));

    assert.ok(await until(() => rx.posts.length === 1));
    const [batch] = JSON.parse(rx.posts[0].body);
    assert.equal(batch.logs.length, 4, 'all lines of the request in one POST');
    assert.ok(batch.logs.every(l => typeof l.timestamp === 'number' && l.attributes.userId !== undefined));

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
