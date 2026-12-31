/* Tests of the account save and the guest adoption (task accounts-server): revisions, the 409 conflict, two racing PUTs, DELETE /save, tokens vs guest keys, CORS. */
import { test, before, after } from 'node:test';
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { GAME, newKey } from './helpers.mjs';
import { PASSWORD, errorOf, startAccounts } from './accounts.mjs';

let s;
before(async () => { s = await startAccounts(); });
after(() => s.close());
const sha = text => createHash('sha256').update(text).digest('hex');
const putAs = (token, body, base, headers = {}) => s.send('PUT', '/save', { token, body, headers: base === null ? headers : { 'x-base-revision': String(base), ...headers } });
const guestRow = key => s.env.DB.prepare('SELECT * FROM guests WHERE secret_hash = ?').bind(sha(key)).first();

test('account save: base 0 → 201 with a new revision (the time in ms), matching base → 200 revision +1, GET gives bytes, X-Revision, X-Updated, X-Save-Version', async () => {
  const { token } = await s.account();
  assert.equal((await s.send('GET', '/save', { token })).status, 404);
  const first = await putAs(token, 'one', 0, { 'x-save-version': '7' });
  assert.equal(first.status, 201);
  const a = await first.json();
  assert.equal(a.ok, true);
  assert.equal(a.revision, a.updated, 'a new row starts at its time in ms');
  const second = await putAs(token, Uint8Array.from([0, 255, 1]), a.revision);
  assert.equal(second.status, 200);
  const b = await second.json();
  assert.equal(b.revision, a.revision + 1);
  const read = await s.send('GET', '/save', { token });
  assert.deepEqual(new Uint8Array(await read.arrayBuffer()), Uint8Array.from([0, 255, 1]));
  assert.equal(read.headers.get('x-revision'), String(b.revision));
  assert.equal(read.headers.get('x-updated'), String(b.updated));
  assert.equal(read.headers.get('x-save-version'), null, 'the second PUT sent none');
});

test('a stale or wrong base is 409 conflict with the stored revision and time; nothing changes', async () => {
  const { token } = await s.account();
  const none = await putAs(token, 'x', 5);
  assert.equal(none.status, 409, 'a base above 0 with no server copy');
  assert.deepEqual(await none.json(), { error: 'conflict', message: (await (await putAs(token, 'x', 3)).json()).message, revision: 0, updated: null });
  const one = await (await putAs(token, 'one', 0)).json();
  const { updated, revision } = await (await putAs(token, 'two', one.revision)).json();
  for (const base of [0, one.revision, revision + 1]) {
    const res = await putAs(token, 'stale', base);
    assert.equal(res.status, 409, `base ${base}`);
    const body = await res.json();
    assert.equal(body.error, 'conflict');
    assert.equal(body.revision, revision);
    assert.equal(body.updated, updated);
    assert.match(body.message, /choose which to keep/);
  }
  assert.equal(await (await s.send('GET', '/save', { token })).text(), 'two');
  for (const base of [null, '', '-1', '1.5', 'abc', '1234567890123456'])
    assert.equal(await errorOf(await putAs(token, 'x', null, base === null ? {} : { 'x-base-revision': base })), 'bad_revision', String(base));
  assert.equal((await putAs(token, new Uint8Array(16 * 1024 + 1), revision)).status, 413);
  assert.equal(await errorOf(await putAs(token, '', revision)), 'empty_save');
});

test('revisions never repeat: after DELETE /save (and after an adoption into the empty account) a base from before is 409', async () => {
  const { token, nickname } = await s.account();
  const old = await (await putAs(token, 'old copy', 0)).json();
  assert.equal((await s.send('DELETE', '/save', { token })).status, 204);
  assert.equal((await putAs(token, 'stale', old.revision)).status, 409, 'no row: the copy that device saw is gone');
  const fresh = await (await putAs(token, 'new copy', 0)).json();
  assert.ok(fresh.revision > old.revision);
  const stale = await putAs(token, 'stale', old.revision);
  assert.equal(stale.status, 409);
  assert.equal((await stale.json()).revision, fresh.revision);

  assert.equal((await s.send('DELETE', '/save', { token })).status, 204);
  const key = newKey();
  await s.send('PUT', '/save', { token: key, body: 'guest copy' });
  const signed = await (await s.login(nickname, { deviceKey: key })).json();
  assert.equal(signed.adopted, true);
  assert.ok(signed.save.revision > fresh.revision, 'the adopted row has a new revision');
  for (const base of [old.revision, fresh.revision]) assert.equal((await putAs(signed.token, 'stale', base)).status, 409, `base ${base}`);
  assert.equal(await (await s.send('GET', '/save', { token })).text(), 'guest copy');
});

test('two PUTs with the same base at the same time: exactly one wins', async () => {
  const { token } = await s.account();
  const { revision } = await (await putAs(token, 'base', 0)).json();
  const results = await Promise.all([putAs(token, 'left', revision), putAs(token, 'right', revision)]);
  const statuses = results.map(r => r.status).sort();
  assert.deepEqual(statuses, [200, 409]);
  const winner = results[0].status === 200 ? 'left' : 'right';
  const read = await s.send('GET', '/save', { token });
  assert.equal(await read.text(), winner);
  assert.equal(read.headers.get('x-revision'), String(revision + 1));
});

test('register with a deviceKey adopts that guest save (a new revision, same bytes, version, time) and deletes the guest row', async () => {
  const key = newKey();
  const guest = await (await s.send('PUT', '/save', { token: key, body: 'guest progress', headers: { 'x-save-version': '4' } })).json();
  const body = await s.account({ deviceKey: key });
  assert.equal(body.adopted, true);
  assert.equal(body.save.updated, guest.updated);
  assert.ok(Math.abs(body.save.revision - Date.now()) < 60_000, 'a new row: its revision is the time in ms');
  assert.equal(await guestRow(key), null);
  const read = await s.send('GET', '/save', { token: body.token });
  assert.equal(await read.text(), 'guest progress');
  assert.equal(read.headers.get('x-save-version'), '4');
  assert.equal(read.headers.get('x-updated'), String(guest.updated));
  const nothing = await s.account({ deviceKey: newKey() });
  assert.equal(nothing.adopted, false, 'a key without a guest row adopts nothing');
  assert.equal(nothing.save, null);
});

test('login with a deviceKey adopts only when the account has no save; otherwise the guest row stays', async () => {
  const { nickname } = await s.account();
  const key = newKey();
  await s.send('PUT', '/save', { token: key, body: 'from the phone' });
  const signed = await (await s.login(nickname, { deviceKey: key })).json();
  assert.equal(signed.adopted, true);
  assert.ok(signed.save.revision > 1);
  assert.equal(await guestRow(key), null);

  const other = newKey();
  await s.send('PUT', '/save', { token: other, body: 'from the laptop' });
  const again = await (await s.login(nickname, { deviceKey: other })).json();
  assert.equal(again.adopted, false);
  assert.equal(again.save.revision, signed.save.revision, 'the account save is reported');
  assert.ok(await guestRow(other), 'the guest row is left alone');
  assert.equal(await (await s.send('GET', '/save', { token: again.token })).text(), 'from the phone');
});

test('DELETE /save: a guest key deletes its row (404 when none); a token deletes the account save', async () => {
  const key = newKey();
  await s.send('PUT', '/save', { token: key, body: 'x' });
  assert.equal((await s.send('DELETE', '/save', { token: key })).status, 204);
  assert.equal((await s.send('GET', '/save', { token: key })).status, 404);
  const again = await s.send('DELETE', '/save', { token: key });
  assert.equal(again.status, 404);
  assert.equal(await errorOf(again), 'no_save');
  assert.equal(await errorOf(await s.send('DELETE', '/save', { token: 'weak' })), 'weak_key');

  const { token } = await s.account();
  await putAs(token, 'mine', 0);
  assert.equal((await s.send('DELETE', '/save', { token })).status, 204);
  assert.equal((await s.send('GET', '/save', { token })).status, 404);
  assert.equal((await putAs(token, 'fresh', 0)).status, 201, 'base 0 starts again');
});

test('a token is never a guest key and a guest key is never a token', async () => {
  const { token } = await s.account();
  const put = await s.send('PUT', '/save', { token, body: 'x' });
  assert.equal(await errorOf(put), 'bad_revision', 'a token reaches the account save, which asks for a revision');
  assert.equal(await guestRow(token), null);
  const madeUp = ['s1', 'notarealtoken'].join('.'); // a token no sign-in made
  assert.equal(await errorOf(await s.send('GET', '/save', { token: madeUp })), 'signed_out');
  const key = newKey();
  await s.send('PUT', '/save', { token: key, body: 'guest' });
  for (const [method, path] of [['GET', '/auth/me'], ['POST', '/auth/logout'], ['POST', '/auth/logout-all']])
    assert.equal(await errorOf(await s.send(method, path, { token: key })), 'signed_out', path);
});

test('CORS: preflight on every account route; X-Revision is exposed; a wrong method is 405 with Allow', async () => {
  for (const path of ['/auth/register', '/auth/login', '/auth/logout', '/auth/logout-all', '/auth/me', '/auth/password', '/account', '/account/delete', '/save']) {
    const pre = await s.harness.fetch(path, { method: 'OPTIONS', headers: { origin: GAME, 'access-control-request-method': 'POST' } });
    assert.equal(pre.status, 204, path);
    assert.match(pre.headers.get('access-control-allow-methods'), /POST/);
    assert.match(pre.headers.get('access-control-allow-methods'), /DELETE/);
    assert.match(pre.headers.get('access-control-allow-headers'), /x-base-revision/);
  }
  const { token } = await s.account();
  const res = await putAs(token, 'x', 0, { origin: GAME });
  assert.match(res.headers.get('access-control-expose-headers'), /x-revision/);
  for (const [method, path, allow] of [['GET', '/auth/login', 'POST, OPTIONS'], ['POST', '/account', 'DELETE, OPTIONS'], ['DELETE', '/account/delete', 'POST, OPTIONS'], ['PUT', '/auth/me', 'GET, OPTIONS'], ['POST', '/save', 'GET, PUT, DELETE, OPTIONS']]) {
    const r = await s.harness.fetch(path, { method });
    assert.equal(r.status, 405, path);
    assert.equal(r.headers.get('allow'), allow);
  }
});

test('another web page cannot delete an account, even with the token and the password', async () => {
  const { token } = await s.account();
  const res = await s.send('POST', '/account/delete', { token, body: { password: PASSWORD }, headers: { origin: 'https://elsewhere.example' } });
  assert.equal(res.status, 403);
  assert.equal(await errorOf(res), 'origin_not_allowed');
  assert.equal((await s.send('GET', '/auth/me', { token })).status, 200, 'the account is still active');
});

test('a full database refuses a new account save with 503 storage_full; an existing one keeps saving', async () => {
  const full = await startAccounts({ NEW_GUEST_DB_LIMIT_BYTES: '1' });
  try {
    const token = 's1.' + 'A1b2C3d4'.repeat(5) + 'xyz'; // register is refused too while the database is full: make the account by hand
    const userId = 1;
    await full.env.DB.batch([
      full.env.DB.prepare("INSERT INTO users (id, nickname, password_hash, created) VALUES (1, 'Early', 'x', 1)"),
      full.env.DB.prepare('INSERT INTO sessions (token_hash, user_id, created, expires) VALUES (?, 1, 1, ?)').bind(createHash('sha256').update(token).digest('hex'), Date.now() + 864e5 * 89),
    ]);
    const res = await full.send('PUT', '/save', { token, body: 'x', headers: { 'x-base-revision': '0' } });
    assert.equal(res.status, 503);
    assert.equal(await errorOf(res), 'storage_full');
    await full.env.DB.prepare('INSERT INTO saves (user_id, save, save_length, revision, updated) VALUES (?, ?, 1, 1, 1)').bind(userId, new Uint8Array([1])).run();
    assert.equal((await full.send('PUT', '/save', { token, body: 'y', headers: { 'x-base-revision': '1' } })).status, 200);
  } finally {
    await full.close();
  }
});
