/* Tests of sign-in tokens (task accounts-server): who am I, expiry and renewal, sign out, sign out everywhere, password change, account deactivation, 20 sessions. */
import { test, before, after } from 'node:test';
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { newKey } from './helpers.mjs';
import { PASSWORD, errorOf, startAccounts } from './accounts.mjs';

let s;
before(async () => { s = await startAccounts(); });
after(() => s.close());
const sha = text => createHash('sha256').update(text).digest('hex');
const DAY = 864e5;
const expiresOf = async token => (await s.env.DB.prepare('SELECT expires FROM sessions WHERE token_hash = ?').bind(sha(token)).first())?.expires;
const me = token => s.send('GET', '/auth/me', { token });

test('GET /auth/me tells who is signed in; without a token, with a guest key or a made-up token it is 401 signed_out', async () => {
  const { token, userId, nickname } = await s.account();
  const res = await me(token);
  assert.equal(res.status, 200);
  const body = await res.json();
  assert.equal(body.userId, userId);
  assert.equal(body.nickname, nickname);
  assert.equal(typeof body.created, 'number');
  assert.equal(body.save, null);
  await s.send('PUT', '/save', { token, body: 'four', headers: { 'x-base-revision': '0' } });
  assert.deepEqual((await (await me(token)).json()).save.bytes, 4);
  for (const t of [undefined, newKey(), `s1.${newKey()}`, 's1.short', `${token}x`]) {
    const r = await me(t);
    assert.equal(r.status, 401, String(t));
    assert.equal(await errorOf(r), 'signed_out');
  }
});

test('an expired token is 401 signed_out on /auth/me and /save', async () => {
  const { token } = await s.account();
  await s.env.DB.prepare('UPDATE sessions SET expires = ? WHERE token_hash = ?').bind(Date.now() - 1, sha(token)).run();
  assert.equal(await errorOf(await me(token)), 'signed_out');
  const put = await s.send('PUT', '/save', { token, body: 'x', headers: { 'x-base-revision': '0' } });
  assert.equal(put.status, 401);
  assert.equal(await errorOf(put), 'signed_out');
});

test('a token is renewed to 90 days on use only when fewer than 80 days are left', async () => {
  const { token } = await s.account();
  const in85 = Date.now() + 85 * DAY;
  await s.env.DB.prepare('UPDATE sessions SET expires = ? WHERE token_hash = ?').bind(in85, sha(token)).run();
  await me(token);
  assert.equal(await expiresOf(token), in85, 'not renewed with 85 days left');
  await s.env.DB.prepare('UPDATE sessions SET expires = ? WHERE token_hash = ?').bind(Date.now() + 70 * DAY, sha(token)).run();
  await me(token);
  assert.ok(Math.abs((await expiresOf(token)) - (Date.now() + 90 * DAY)) < 60_000, 'renewed to 90 days');
});

test('logout ends this session only; logout-all ends every session', async () => {
  const { token: a, nickname } = await s.account();
  const b = (await (await s.login(nickname)).json()).token;
  const c = (await (await s.login(nickname)).json()).token;
  assert.equal((await s.send('POST', '/auth/logout', { token: a })).status, 204);
  assert.equal((await me(a)).status, 401);
  assert.equal((await me(b)).status, 200);
  assert.equal((await s.send('POST', '/auth/logout-all', { token: b })).status, 204);
  assert.equal((await me(b)).status, 401);
  assert.equal((await me(c)).status, 401);
  assert.equal((await s.send('POST', '/auth/logout')).status, 401, 'needs a token');
});

test('password change: wrong current password is 403; one try per 2 s per account; success keeps this session and ends the others', async () => {
  const { token: a, nickname, userId } = await s.account();
  const b = (await (await s.login(nickname)).json()).token;
  const change = (body, token = a) => s.send('POST', '/auth/password', { token, body });
  const wrong = await change({ password: 'not my password at all', newPassword: 'a brand new password' });
  assert.equal(wrong.status, 403);
  assert.equal(await errorOf(wrong), 'wrong_password');
  await s.env.DB.prepare('UPDATE tries SET last_try = ? WHERE subject = ?').bind(Date.now(), `u:${userId}`).run(); // the next try is within 2 s however slow this computer is
  const again = await change({ password: PASSWORD, newPassword: 'a brand new password' });
  assert.equal(again.status, 429, 'the next try within 2 s, even with the right password');
  assert.equal(again.headers.get('retry-after'), '2');
  await s.env.DB.prepare('UPDATE tries SET last_try = last_try - 2000 WHERE subject = ?').bind(`u:${userId}`).run();
  assert.equal(await errorOf(await change({ password: PASSWORD, newPassword: 'abc' })), 'bad_password');
  assert.equal((await change({ password: PASSWORD, newPassword: 'a brand new password' }, newKey())).status, 401, 'needs a token');

  const ok = await change({ password: PASSWORD, newPassword: 'a brand new password' });
  assert.equal(ok.status, 200);
  assert.deepEqual(await ok.json(), { ok: true });
  assert.equal((await me(a)).status, 200, 'this session stays');
  assert.equal((await me(b)).status, 401, 'the others end');
  assert.equal((await s.login(nickname)).status, 401, 'the old password no longer works');
  assert.equal((await s.login(nickname, { password: 'a brand new password' })).status, 200);
});

for (const [method, path] of [['POST', '/account/delete'], ['DELETE', '/account']]) test(`${method} ${path} asks for the password, then only deactivates: tokens and sign-in stop, the nickname stays taken, no row is removed`, async () => {
  const { token, nickname, userId } = await s.account();
  const other = (await (await s.login(nickname)).json()).token;
  await s.send('PUT', '/save', { token, body: 'bye', headers: { 'x-base-revision': '0' } });
  const wrong = await s.send(method, path, { token, body: { password: 'not my password at all' } });
  assert.equal(wrong.status, 403);
  assert.equal((await me(token)).status, 200, 'a wrong password changes nothing');
  await s.forgetTries();
  assert.equal(await errorOf(await s.send(method, path, { body: { password: PASSWORD } })), 'signed_out', 'the password alone is not enough');
  assert.equal((await s.send(method, path, { token, body: { password: PASSWORD } })).status, 204);
  const user = await s.env.DB.prepare('SELECT * FROM users WHERE id = ?').bind(userId).first();
  assert.ok(Math.abs(user.deactivated - Date.now()) < 60_000, 'marked with its time');
  assert.ok(await s.env.DB.prepare('SELECT * FROM saves WHERE user_id = ?').bind(userId).first(), 'the save stays');
  assert.equal((await s.env.DB.prepare('SELECT COUNT(*) AS n FROM sessions WHERE user_id = ?').bind(userId).first()).n, 2, 'the sessions stay');
  for (const t of [token, other]) {
    assert.equal(await errorOf(await me(t)), 'signed_out');
    assert.equal(await errorOf(await s.send('GET', '/save', { token: t })), 'signed_out');
    assert.equal(await errorOf(await s.send('PUT', '/save', { token: t, body: 'x', headers: { 'x-base-revision': '0' } })), 'signed_out');
    assert.equal(await errorOf(await s.send('DELETE', '/save', { token: t })), 'signed_out');
  }
  const signIn = await s.login(nickname);
  assert.equal(signIn.status, 401);
  assert.deepEqual(await signIn.json(), await (await s.login('Nobody_at_all')).json(), 'like an unknown nickname');
  assert.equal(await errorOf(await s.register({ nickname })), 'nickname_taken', 'the nickname stays taken');
});

test('at most 20 sessions per account: a sign-in removes the oldest beyond 20', async () => {
  const { token: first, nickname, userId } = await s.account();
  let last;
  for (let i = 0; i < 20; i++) last = (await (await s.login(nickname)).json()).token;
  const { n } = await s.env.DB.prepare('SELECT COUNT(*) AS n FROM sessions WHERE user_id = ?').bind(userId).first();
  assert.equal(n, 20);
  assert.equal((await me(first)).status, 401, 'the oldest went');
  assert.equal((await me(last)).status, 200);
});
