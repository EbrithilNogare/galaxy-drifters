/* Tests of the account logs and the daily cleanup (task accounts-server): no line and no New Relic body holds a nickname, password, token, its hash, a device key
   or a save; the cleanup deletes expired sessions and tries older than 15 minutes, and never a guest, a user or a save. */
import { test, after } from 'node:test';
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { consoleLines, newKey, receiver, until } from './helpers.mjs';
import { PASSWORD, startAccounts } from './accounts.mjs';

const closers = [];
after(async () => { for (const close of closers) await close(); });
const sha = text => createHash('sha256').update(text).digest('hex');

test('account requests write plain event lines with reason codes and userId, and nothing personal, also in the New Relic body', async () => {
  const rx = await receiver();
  const s = await startAccounts({ NEW_RELIC_PUBLIC_KEY: 'NRJS-test-browser-key', NEW_RELIC_LOG_URL: rx.url });
  closers.push(s.close, rx.close);
  s.harness.clearLogs();
  const nickname = 'Zorblax_Q9';
  const key = newKey();
  const save = 'my secret save text';
  const newPassword = 'a completely new passphrase';
  await s.send('PUT', '/save', { token: key, body: save });
  const reg = await (await s.register({ nickname, deviceKey: key })).json();
  assert.equal(reg.adopted, true);
  assert.equal((await s.login(nickname, { password: 'the wrong password here' })).status, 401);
  const { token, userId } = await (await s.login(nickname)).json();
  await s.send('PUT', '/save', { token, body: save, headers: { 'x-base-revision': String(reg.save.revision) } });
  await s.send('PUT', '/save', { token, body: save, headers: { 'x-base-revision': String(reg.save.revision) } }); // a conflict
  await s.send('GET', '/save', { token });
  await s.send('POST', '/auth/password', { token, body: { password: PASSWORD, newPassword } });
  await s.forgetTries(); // the delete comes within 2 s of the password change
  await s.send('DELETE', '/account', { token, body: { password: newPassword } });

  const lines = consoleLines(s.harness);
  const messages = lines.map(l => l.message);
  for (const m of ['account created', 'guest save adopted', 'sign-in refused', 'signed in', 'save conflict', 'password changed', 'account deactivated'])
    assert.ok(messages.includes(m), `a line "${m}": ${messages.join(' | ')}`);
  const refused = lines.find(l => l.message === 'sign-in refused');
  assert.equal(refused.level, 'warn');
  assert.equal(refused.reason, 'wrong_login');
  assert.equal(lines.find(l => l.message === 'signed in').userId, userId);
  assert.equal(lines.find(l => l.message === 'save conflict').reason, 'conflict');

  assert.ok(await until(() => rx.posts.length >= 9), `posts: ${rx.posts.length}`);
  const text = JSON.stringify(s.harness.getLogs()) + rx.posts.map(p => p.body + p.url).join('\n');
  for (const secret of [nickname, nickname.toLowerCase(), PASSWORD, newPassword, reg.token, sha(reg.token), token, sha(token), key, sha(key), save, Buffer.from(save).toString('base64')])
    assert.ok(!text.includes(secret), `nothing holds ${secret.slice(0, 8)}…`);
});

test('the daily cleanup deletes expired sessions and tries older than 15 minutes (new-account rows: a day), logs each count, and keeps guests, users and saves', async () => {
  const s = await startAccounts();
  closers.push(s.close);
  const now = Date.now();
  const { userId } = await s.account();
  const db = s.env.DB;
  await db.batch([
    ...[1, 2].map(i => db.prepare('INSERT INTO sessions (token_hash, user_id, created, expires) VALUES (?, ?, 1, ?)').bind(`old${i}`, userId, now - 1000 * i)),
    ...[1, 2, 3].map(i => db.prepare('INSERT INTO tries (subject, last_try) VALUES (?, ?)').bind(`u:old${i}`, now - 15 * 60_000 - 1000 * i)),
    db.prepare('INSERT INTO tries (subject, last_try) VALUES (?, ?)').bind('u:recent', now - 14 * 60_000),
    db.prepare('INSERT INTO tries (subject, last_try, used) VALUES (?, ?, 3)').bind('r:old', now - 24 * 3600_000 - 1000), // its day is over
    db.prepare('INSERT INTO tries (subject, last_try, used) VALUES (?, ?, 3)').bind('r:today', now - 23 * 3600_000), // older than 15 minutes, but its day goes on
    db.prepare('INSERT INTO saves (user_id, save, save_length, revision, updated) VALUES (?, ?, 1, 1, 1)').bind(userId, new Uint8Array([1])),
    db.prepare('INSERT INTO guests (secret_hash, save, save_length, created, updated) VALUES (?, ?, 1, 1, 1)').bind('never-read-guest', new Uint8Array([1])),
  ]);
  s.harness.clearLogs();
  const result = await s.harness.getWorker().scheduled({ cron: '17 3 * * *', scheduledTime: new Date() });
  assert.equal(result.outcome, 'ok');
  const lines = consoleLines(s.harness);
  assert.equal(lines.find(l => l.message === 'cleanup: delete expired sessions').count, 2);
  assert.equal(lines.find(l => l.message === 'cleanup: delete old tries').count, 4);
  assert.ok(lines.some(l => l.message === 'cron done'));
  const count = async sql => (await db.prepare(sql).first()).n;
  assert.equal(await count('SELECT COUNT(*) AS n FROM sessions'), 1, 'the live session stays');
  assert.equal(await count('SELECT COUNT(*) AS n FROM tries WHERE subject IN (\'u:recent\', \'r:today\')'), 2);
  assert.equal(await count('SELECT COUNT(*) AS n FROM tries'), 3, 'also the row of the account made above');
  assert.equal(await count('SELECT COUNT(*) AS n FROM saves'), 1);
  assert.equal(await count('SELECT COUNT(*) AS n FROM guests'), 1);
  assert.equal(await count('SELECT COUNT(*) AS n FROM users'), 1);
});
