/* Tests of the roles and the admin routes (story admin-roles): who may call them, what each one does, what an admin may not do to itself, the limits, and that nothing secret leaves or is logged. */
import { test, before, after } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync } from 'node:fs';
import { GAME, applyMigrations, consoleLines, newIp, newKey, roomInMinute, start } from './helpers.mjs';
import { PASSWORD, errorOf, newNick, startAccounts } from './accounts.mjs';

let s;
before(async () => { s = await startAccounts(); });
after(() => s.close());

const NEW_PASSWORD = 'set by an admin just now';
const ROUTES = ['list', 'edit', 'password', 'disable', 'enable'];
const PLAYER_FIELDS = ['created', 'deactivated', 'disabled', 'nickname', 'role', 'userId'];
const post = (route, token, body = {}, opts = {}) => s.send('POST', `/admin/players/${route}`, { token, body, ...opts });
const me = token => s.send('GET', '/auth/me', { token });
const setRole = (userId, role) => s.env.DB.prepare('UPDATE users SET role = ? WHERE id = ?').bind(role, userId).run();
const rowOf = userId => s.env.DB.prepare('SELECT * FROM users WHERE id = ?').bind(userId).first();
async function admin() {
  const a = await s.account({ nickname: newNick('Boss') });
  await setRole(a.userId, 'admin');
  return a;
}
async function refused(res, status, code) {
  assert.equal(res.status, status);
  assert.equal(await errorOf(res), code);
}

test('register, sign-in and /auth/me tell the role; a role in the request is ignored', async () => {
  const a = await s.account({ role: 'admin' });
  assert.equal(a.role, 'player');
  assert.equal((await (await me(a.token)).json()).role, 'player');
  await setRole(a.userId, 'admin');
  assert.equal((await (await me(a.token)).json()).role, 'admin');
  assert.equal((await (await s.login(a.nickname)).json()).role, 'admin');
});

test('every admin route: 401 without a valid token, 403 for a player whatever it claims, and nothing changes', async () => {
  const player = await s.account();
  const target = await s.account();
  const before = await rowOf(target.userId);
  const body = { userId: target.userId, nickname: newNick('Hacked'), role: 'admin', newPassword: NEW_PASSWORD };
  for (const route of ROUTES) {
    for (const token of [undefined, newKey(), `s1.${newKey()}`]) await refused(await post(route, token, body), 401, 'signed_out');
    await refused(await post(route, player.token, body), 403, 'not_admin');
    await refused(await post(route, player.token, { ...body, adminId: 1, isAdmin: true }, { headers: { 'x-role': 'admin' } }), 403, 'not_admin');
    assert.equal((await s.send('GET', `/admin/players/${route}`)).status, 405);
  }
  assert.deepEqual(await rowOf(target.userId), before);
  assert.equal((await me(target.token)).status, 200);
});

test('a disabled, demoted or expired admin is no admin any more', async () => {
  const a = await admin();
  await setRole(a.userId, 'player');
  await refused(await post('list', a.token), 403, 'not_admin');
  await setRole(a.userId, 'admin');
  await s.env.DB.prepare('UPDATE users SET disabled = 1 WHERE id = ?').bind(a.userId).run();
  await refused(await post('list', a.token), 401, 'signed_out');
  await s.env.DB.batch([s.env.DB.prepare('UPDATE users SET disabled = NULL WHERE id = ?').bind(a.userId), s.env.DB.prepare('UPDATE sessions SET expires = 1 WHERE user_id = ?').bind(a.userId)]);
  await refused(await post('list', a.token), 401, 'signed_out');
});

test('list: pages of 20 by nickname, searched by a part of it ignoring case, "_" and "%" are plain characters', async () => {
  const { token } = await admin();
  await s.env.DB.batch(Array.from({ length: 23 }, (_, i) =>
    s.env.DB.prepare("INSERT INTO users (nickname, password_hash, created) VALUES (?, 'never-shown', 5)").bind(`Page.Me${String(i).padStart(2, '0')}`)));
  const list = async body => { const r = await post('list', token, body); assert.equal(r.status, 200); return r.json(); };
  const first = await list({ search: 'page.me' });
  assert.deepEqual([first.page, first.pageSize, first.total, first.players.length], [1, 20, 23, 20]);
  assert.equal(first.players[0].nickname, 'Page.Me00');
  assert.deepEqual(Object.keys(first.players[0]).sort(), PLAYER_FIELDS, 'no hash, nothing else');
  const second = await list({ search: 'PAGE.ME', page: 2 });
  assert.deepEqual(second.players.map(p => p.nickname), ['Page.Me20', 'Page.Me21', 'Page.Me22']);
  assert.deepEqual((await list({ search: 'page.me', page: 3 })).players, []);
  for (const search of ['page_me', 'page%', "' OR 1=1 --"]) assert.equal((await list({ search })).total, 0, search);
  assert.ok((await list({})).total > 23, 'no search lists everyone');
  for (const search of [5, null, 'x'.repeat(33)]) await refused(await post('list', token, { search }), 400, 'bad_search');
  for (const page of [0, -1, 1.5, '1', null, 1e9]) await refused(await post('list', token, { page }), 400, 'bad_page');
});

test('edit: a nickname change keeps the sessions, a role change ends them; the rules of a nickname hold', async () => {
  const { token } = await admin();
  const p = await s.account();
  const other = await s.account();
  const nickname = newNick('Renamed');
  const renamed = await post('edit', token, { userId: p.userId, nickname });
  assert.equal(renamed.status, 200);
  const { player } = await renamed.json();
  assert.deepEqual(Object.keys(player).sort(), PLAYER_FIELDS);
  assert.deepEqual([player.userId, player.nickname, player.role], [p.userId, nickname, 'player']);
  assert.equal((await post('edit', token, { userId: p.userId, role: 'player' })).status, 200, 'the role it has: no change');
  assert.equal((await me(p.token)).status, 200, 'still signed in');
  assert.equal((await s.login(p.nickname)).status, 401);
  assert.equal((await s.login(nickname)).status, 200);

  await refused(await post('edit', token, { userId: p.userId, nickname: other.nickname.toUpperCase(), role: 'admin' }), 409, 'nickname_taken');
  assert.equal((await rowOf(p.userId)).role, 'player', 'all or nothing');
  assert.equal((await me(p.token)).status, 200, 'and the sessions stay');

  const promoted = await post('edit', token, { userId: p.userId, role: 'admin' });
  assert.equal((await promoted.json()).player.role, 'admin');
  assert.equal((await me(p.token)).status, 401, 'a role change signs out');
  assert.equal((await me(other.token)).status, 200, 'only that player');

  await refused(await post('edit', token, { userId: p.userId, nickname: 'no spaces' }), 400, 'bad_nickname');
  for (const role of ['owner', '', 7, null]) await refused(await post('edit', token, { userId: p.userId, role }), 400, 'bad_role');
  await refused(await post('edit', token, { userId: p.userId }), 400, 'nothing_to_change');
});

test('password: the new one works, the old one and every session end; the rules of a password hold', async () => {
  const { token } = await admin();
  const p = await s.account();
  const res = await post('password', token, { userId: p.userId, newPassword: NEW_PASSWORD });
  assert.equal(res.status, 200);
  assert.deepEqual(await res.json(), { ok: true });
  assert.equal((await me(p.token)).status, 401);
  assert.equal((await s.login(p.nickname)).status, 401);
  assert.equal((await s.login(p.nickname, { password: NEW_PASSWORD })).status, 200);
  await refused(await post('password', token, { userId: p.userId, newPassword: 'abc' }), 400, 'bad_password');
  await refused(await post('password', token, { userId: p.userId }), 400, 'bad_password');
});

test('disable ends the sessions and sign-in answers like an unknown nickname; enable opens the account again with its save', async () => {
  const { token } = await admin();
  const p = await s.account();
  await s.send('PUT', '/save', { token: p.token, body: 'kept', headers: { 'x-base-revision': '0' } });
  const off = await (await post('disable', token, { userId: p.userId })).json();
  assert.ok(Math.abs(off.player.disabled - Date.now()) < 60_000);
  assert.equal((await (await post('disable', token, { userId: p.userId })).json()).player.disabled, off.player.disabled, 'a second time keeps the time');
  await refused(await me(p.token), 401, 'signed_out');
  await refused(await s.send('GET', '/save', { token: p.token }), 401, 'signed_out');
  await refused(await s.login(p.nickname), 401, 'wrong_login');
  const on = await (await post('enable', token, { userId: p.userId })).json();
  assert.equal(on.player.disabled, null);
  await refused(await me(p.token), 401, 'signed_out');
  const again = await (await s.login(p.nickname)).json();
  assert.equal(await (await s.send('GET', '/save', { token: again.token })).text(), 'kept');
});

test('enable does not bring back an account its player deleted', async () => {
  const { token } = await admin();
  const p = await s.account();
  await s.forgetTries();
  assert.equal((await s.send('DELETE', '/account', { token: p.token, body: { password: PASSWORD } })).status, 204);
  const { player } = await (await post('enable', token, { userId: p.userId })).json();
  assert.equal(typeof player.deactivated, 'number');
  assert.equal((await s.login(p.nickname)).status, 401);
});

test('an admin cannot disable or demote itself, nor set its own password here (that would skip the current one)', async () => {
  const a = await admin();
  const before = await rowOf(a.userId);
  await refused(await post('disable', a.token, { userId: a.userId }), 403, 'own_account');
  await refused(await post('edit', a.token, { userId: a.userId, role: 'player', nickname: newNick() }), 403, 'own_account');
  await refused(await post('password', a.token, { userId: a.userId, newPassword: NEW_PASSWORD }), 403, 'own_account');
  assert.deepEqual(await rowOf(a.userId), before);
  assert.equal((await post('edit', a.token, { userId: a.userId, nickname: newNick('Boss') })).status, 200, 'its own nickname is fine');
  assert.equal((await me(a.token)).status, 200);
});

test('a player number that does not exist is 404, one of the wrong shape 400', async () => {
  const { token } = await admin();
  const fields = { nickname: newNick(), newPassword: NEW_PASSWORD };
  for (const route of ROUTES.slice(1)) {
    await refused(await post(route, token, { ...fields, userId: 987654321 }), 404, 'no_player');
    for (const userId of [undefined, null, '1', 0, 1.5, [1]]) await refused(await post(route, token, { ...fields, userId }), 400, 'bad_user');
  }
});

test('the limits hold: 4 KB bodies, JSON only, the game\'s address only, 30 requests a minute per address and 10 for passwords; no pepper closes the password route', async () => {
  const { token } = await admin();
  for (const route of ROUTES) {
    await refused(await post(route, token, { userId: 1, pad: 'x'.repeat(5000) }), 413, 'too_big');
    await refused(await post(route, token, 'not json'), 400, 'bad_json');
    await refused(await post(route, token, {}, { headers: { origin: 'https://evil.example' } }), 403, 'origin_not_allowed');
    const pre = await s.send('OPTIONS', `/admin/players/${route}`, { headers: { origin: GAME } });
    assert.equal(pre.status, 204);
    assert.equal(pre.headers.get('access-control-allow-origin'), GAME);
  }
  await roomInMinute(15_000);
  for (const [route, limit] of [['password', 10], ['list', 30]]) {
    const ip = newIp();
    for (let i = 0; i < limit; i++) assert.equal((await post(route, undefined, {}, { ip })).status, 401);
    await refused(await post(route, token, {}, { ip }), 429, 'slow_down');
  }
  const closed = await startAccounts({ PEPPER: null });
  try {
    const t = `s1.${newKey()}`;
    const { createHash } = await import('node:crypto');
    await closed.env.DB.batch([
      closed.env.DB.prepare("INSERT INTO users (id, nickname, password_hash, created, role) VALUES (1, 'Boss', 'x', 1, 'admin'), (2, 'Pilot', 'x', 1, 'player')"),
      closed.env.DB.prepare('INSERT INTO sessions (token_hash, user_id, created, expires) VALUES (?, 1, 1, ?)').bind(createHash('sha256').update(t).digest('hex'), Date.now() + 864e5 * 89),
    ]);
    await refused(await closed.send('POST', '/admin/players/password', { token: t, body: { userId: 2, newPassword: NEW_PASSWORD } }), 503, 'accounts_closed');
  } finally { await closed.close(); }
});

test('each action is one event line with the player\'s number beside the request line with the admin\'s; no nickname, password, hash or token', async () => {
  const a = await admin();
  const p = await s.account();
  const nickname = newNick('Quux');
  const { password_hash: oldHash } = await rowOf(p.userId);
  s.harness.clearLogs();
  await post('list', a.token, { search: p.nickname });
  await post('edit', a.token, { userId: p.userId, nickname, role: 'admin' });
  await post('password', a.token, { userId: p.userId, newPassword: NEW_PASSWORD });
  await post('disable', a.token, { userId: p.userId });
  await post('enable', a.token, { userId: p.userId });
  await post('disable', a.token, { userId: a.userId });
  const lines = consoleLines(s.harness);
  for (const [event, request, extra] of [
    ['admin: nickname changed', 'admin: player edited', {}], ['admin: role changed', 'admin: player edited', { reason: 'admin', count: 1 }],
    ['admin: password set', 'admin: player password set', { count: 0 }], ['admin: disabled', 'admin: player disabled', { count: 0 }], ['admin: enabled', 'admin: player enabled', {}],
  ]) {
    const line = lines.find(l => l.message === event);
    assert.equal(line?.userId, p.userId, event);
    for (const [k, v] of Object.entries(extra)) assert.equal(line[k], v, `${event} ${k}`);
    assert.equal(lines.find(l => l.message === request && l.requestId === line.requestId)?.userId, a.userId, request);
  }
  assert.equal(lines.find(l => l.message === 'refused: own_account').userId, a.userId);
  const text = JSON.stringify(s.harness.getLogs());
  for (const secret of [a.token, p.token, a.nickname, p.nickname, nickname, NEW_PASSWORD, oldHash, (await rowOf(p.userId)).password_hash]) assert.ok(!text.includes(secret));
});

test('0005 makes everyone a player; the first-admin migration only promotes its one account and never creates it', async t => {
  if (!existsSync(new URL('../migrations/0006_first_admin.sql', import.meta.url))) return t.skip('the first-admin migration is not here');
  const m = await start({}, './wrangler.jsonc', { migrate: false });
  try {
    await applyMigrations(m.env, { to: '0004' });
    await m.env.DB.prepare("INSERT INTO users (nickname, password_hash, created) VALUES ('Anna', 'h', 1)").run();
    await applyMigrations(m.env, { from: '0005', to: '0005' });
    const users = async () => (await m.env.DB.prepare('SELECT nickname, role, disabled FROM users ORDER BY id').all()).results;
    const anna = { nickname: 'Anna', role: 'player', disabled: null };
    assert.deepEqual(await users(), [anna]);
    await applyMigrations(m.env, { from: '0006', to: '0006' });
    assert.deepEqual(await users(), [anna], 'no such account: nothing happens');
    await m.env.DB.prepare("INSERT INTO users (nickname, password_hash, created) VALUES ('NOGARE_ADMIN', 'h', 1)").run();
    await applyMigrations(m.env, { from: '0006', to: '0006' });
    assert.deepEqual(await users(), [anna, { nickname: 'NOGARE_ADMIN', role: 'admin', disabled: null }]);
  } finally { await m.harness.close(); }
});
