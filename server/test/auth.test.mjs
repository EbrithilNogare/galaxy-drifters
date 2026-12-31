/* Tests of register and login (tasks accounts-server, accounts-no-turnstile): shapes, NFKC, one try per 2 seconds, 8 new accounts per address a day, the storage guard, fail closed. The real Worker and a local D1 (accounts.mjs). */
import { test, before, after } from 'node:test';
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { consoleLines, newIp, roomInMinute } from './helpers.mjs';
import { PASSWORD, errorOf, newNick, startAccounts } from './accounts.mjs';

let s;
before(async () => { s = await startAccounts(); });
after(() => s.close());
const sha = text => createHash('sha256').update(text).digest('hex');

test('register answers 201 with a token; login answers 200 with the same shape; only hashes are stored', async () => {
  const nickname = newNick('Ace');
  const res = await s.register({ nickname });
  assert.equal(res.status, 201);
  const body = await res.json();
  assert.match(body.token, /^s1\.[A-Za-z0-9_-]{43}$/);
  assert.equal(body.nickname, nickname);
  assert.equal(body.save, null);
  assert.equal(body.adopted, false);
  assert.ok(Math.abs(body.expires - (Date.now() + 90 * 864e5)) < 60_000, '90 days');
  const user = await s.env.DB.prepare('SELECT * FROM users WHERE id = ?').bind(body.userId).first();
  assert.equal(user.nickname, nickname, 'stored as typed');
  assert.match(user.password_hash, /^\$2[aby]\$05\$/, 'bcrypt cost 5');
  assert.ok(!JSON.stringify(user).includes(PASSWORD));
  const session = await s.env.DB.prepare('SELECT * FROM sessions WHERE token_hash = ?').bind(sha(body.token)).first();
  assert.equal(session.user_id, body.userId);

  const again = await s.login(nickname.toUpperCase());
  assert.equal(again.status, 200, 'the nickname is found ignoring case');
  const second = await again.json();
  assert.deepEqual(Object.keys(second).sort(), ['adopted', 'expires', 'nickname', 'role', 'save', 'token', 'userId']);
  assert.equal(second.nickname, nickname);
  assert.notEqual(second.token, body.token);
});

test('a nickname taken in another case is 409 nickname_taken', async () => {
  const nickname = newNick('Case');
  assert.equal((await s.register({ nickname })).status, 201);
  const res = await s.register({ nickname: nickname.toUpperCase() });
  assert.equal(res.status, 409);
  assert.equal(await errorOf(res), 'nickname_taken');
});

test('bad nicknames, passwords and bodies are 400 (or 413) with a code', async () => {
  for (const nickname of ['', 'a'.repeat(33), 'with space', 'pilotä', 'slash/name', 42, null])
    assert.equal(await errorOf(await s.register({ nickname })), 'bad_nickname', String(nickname));
  for (const password of ['abc', 'x'.repeat(65), '', 12345678901234, undefined])
    assert.equal(await errorOf(await s.register({ password })), 'bad_password', String(password).slice(0, 20));
  assert.equal((await s.register({ password: '🚀'.repeat(4) })).status, 201, '4 code points are enough, whatever they are');
  assert.equal((await s.register({ password: 'é'.repeat(64) })).status, 201, '64 is the most');
  assert.equal((await s.register({ nickname: 'a' })).status, 201, 'a nickname of 1 character');
  assert.equal((await s.register({ nickname: 'n'.repeat(32) })).status, 201, 'and of 32');
  for (const body of ['not json', '[1,2]', 'null', '"text"']) {
    const res = await s.send('POST', '/auth/register', { body });
    assert.equal(res.status, 400);
    assert.equal(await errorOf(res), 'bad_json');
  }
  const big = await s.send('POST', '/auth/register', { body: JSON.stringify({ nickname: 'abc', pad: 'x'.repeat(5000) }) });
  assert.equal(big.status, 413);
  assert.equal(await errorOf(await s.register({ deviceKey: 'weak' })), 'weak_key');
  assert.equal(await errorOf(await s.login('abc', { password: 7 })), 'bad_password');
});

test('NFKC: a password typed in another Unicode form signs in', async () => {
  const { nickname } = await s.account({ password: 'ｆｕｌｌｗｉｄｔｈ ｃａｆé ｐａｓｓ' }); // fullwidth letters, é composed
  const res = await s.login(nickname, { password: 'fullwidth café pass' }); // ASCII letters, e + combining accent
  assert.equal(res.status, 200);
});

test('a wrong password and an unknown nickname get the same 401 wrong_login', async () => {
  const { nickname } = await s.account();
  const wrong = await s.login(nickname, { password: 'not the right password' });
  const unknown = await s.login(newNick('Nobody'));
  assert.equal(wrong.status, 401);
  assert.equal(unknown.status, 401);
  const [a, b] = [await wrong.json(), await unknown.json()];
  assert.equal(a.error, 'wrong_login');
  assert.deepEqual(a, b, 'one message for both');
});

test('one try per 2 seconds per nickname, right or wrong: of 5 parallel tries exactly one reaches bcrypt (one 200, four 429)', async () => {
  const { nickname } = await s.account();
  await s.forgetTries();
  const results = await Promise.all(Array.from({ length: 5 }, () => s.login(nickname, {}, { keepTries: true })));
  assert.deepEqual(results.map(r => r.status).sort(), [200, 429, 429, 429, 429]);
  const slow = results.find(r => r.status === 429);
  assert.equal(slow.headers.get('retry-after'), '2');
  assert.deepEqual(await slow.json(), { error: 'slow_down', message: 'Wait 2 seconds, then try again.' });
  const row = await s.env.DB.prepare('SELECT * FROM tries WHERE subject = ?').bind(`n:${sha(nickname.toLowerCase())}`).first();
  assert.ok(row && row.used === 0 && row.last_try > 0, 'only the subject (a hash, not the nickname) and the latest try time; the new-account count stays 0');
});

test('known and unknown nicknames answer alike: 401 wrong_login, then 429 within 2 s; a try 2 s later is allowed', async () => {
  const { nickname } = await s.account();
  await s.forgetTries();
  const answers = [];
  for (const nick of [nickname, newNick('Nobody')]) {
    const first = await s.login(nick, { password: 'not the right password' }, { keepTries: true });
    await s.env.DB.prepare('UPDATE tries SET last_try = ?').bind(Date.now()).run(); // the next try is within 2 s however slow this computer is
    const second = await s.login(nick.toUpperCase(), { password: 'not the right password' }, { keepTries: true }); // same nickname in another case
    answers.push([first.status, await first.json(), second.status, await second.json()]);
  }
  assert.deepEqual(answers[0], answers[1]);
  assert.equal(answers[0][0], 401);
  assert.equal(answers[0][1].error, 'wrong_login');
  assert.equal(answers[0][2], 429);
  await s.env.DB.prepare('UPDATE tries SET last_try = last_try - 2000').run(); // instead of sleeping 2 s
  assert.equal((await s.login(nickname, {}, { keepTries: true })).status, 200);
});

test('RL_AUTH: 10 account requests a minute from one address, then 429 slow_down', async () => {
  const ip = newIp();
  await roomInMinute();
  for (let i = 0; i < 10; i++) assert.equal((await s.register({ nickname: 'no spaces' }, { ip })).status, 400, `request ${i}`);
  const res = await s.register({ nickname: 'no spaces' }, { ip });
  assert.equal(res.status, 429);
  assert.equal(await errorOf(res), 'slow_down');
});

test('fail closed: without PEPPER (or a short one) the account routes are 503 accounts_closed; existing tokens keep working', async () => {
  for (const secrets of [{ PEPPER: null }, { PEPPER: 'too-short-pepper' }]) {
    const closed = await startAccounts(secrets);
    try {
      const token = 's1.' + 'A1b2C3d4'.repeat(5) + 'xyz';
      await closed.env.DB.batch([
        closed.env.DB.prepare("INSERT INTO users (id, nickname, password_hash, created) VALUES (1, 'Early', 'x', 1)"),
        closed.env.DB.prepare('INSERT INTO sessions (token_hash, user_id, created, expires) VALUES (?, 1, 1, ?)').bind(sha(token), Date.now() + 864e5 * 89),
      ]);
      for (const [method, path, opts] of [['POST', '/auth/register', {}], ['POST', '/auth/login', {}], ['POST', '/auth/password', { token }], ['DELETE', '/account', { token }], ['POST', '/account/delete', { token }]]) {
        closed.harness.clearLogs();
        const res = await closed.send(method, path, { body: { nickname: 'Early', password: PASSWORD, newPassword: PASSWORD }, ...opts });
        assert.equal(res.status, 503, `${path} ${JSON.stringify(secrets)}`);
        const body = await res.json();
        assert.equal(body.error, 'accounts_closed');
        assert.equal(body.message, 'Accounts are not open yet. Keep playing: your game saves on this device.');
        assert.equal(consoleLines(closed.harness).filter(l => l.level === 'error').length, 1, 'one error line');
      }
      assert.equal((await closed.send('GET', '/auth/me', { token })).status, 200);
      assert.equal((await closed.send('PUT', '/save', { token, body: 'abc', headers: { 'x-base-revision': '0' } })).status, 201);
      assert.equal(await (await closed.send('GET', '/save', { token })).text(), 'abc');
    } finally {
      await closed.close();
    }
  }
});

test('a "turnstile" field from an old client is ignored: register and login work, nothing is stored of it', async () => {
  const { nickname } = await s.account({ turnstile: 'whatever' });
  const res = await s.login(nickname, { turnstile: 'whatever' });
  assert.equal(res.status, 200);
  assert.equal((await s.register({ turnstile: 5 })).status, 201);
});

test('at most 8 new accounts per address a day: the 9th is 429 slow_down, another address and the next day are fine', async () => {
  const ip = newIp();
  for (let i = 0; i < 8; i++) assert.equal((await s.register({}, { ip })).status, 201, `account ${i + 1}`);
  const res = await s.register({}, { ip });
  assert.equal(res.status, 429);
  const body = await res.json();
  assert.equal(body.error, 'slow_down');
  assert.match(body.message, /tomorrow/);
  assert.equal((await s.register({}, { ip: newIp() })).status, 201, 'another address');
  const users = (await s.env.DB.prepare('SELECT COUNT(*) AS n FROM users WHERE nickname LIKE ?').bind('%').first()).n;
  const row = await s.env.DB.prepare("SELECT * FROM tries WHERE subject LIKE 'r:%' AND used = 8").first();
  assert.ok(row && /^r:[0-9a-f]{64}$/.test(row.subject), 'one row per address, the address hashed');
  assert.ok(users >= 9);
  assert.equal((await s.env.DB.prepare('SELECT COUNT(*) AS n FROM tries WHERE subject = ?').bind(row.subject).first()).n, 1);
  await s.env.DB.prepare('UPDATE tries SET last_try = last_try - ? WHERE subject = ?').bind(24 * 3600 * 1000, row.subject).run(); // instead of waiting a day
  assert.equal((await s.register({}, { ip })).status, 201, 'a new day starts again');
  assert.equal((await s.env.DB.prepare('SELECT used FROM tries WHERE subject = ?').bind(row.subject).first()).used, 1);
});

test('refusals before the account is made use no place: a taken nickname leaves the 8 places of the day alone', async () => {
  const ip = newIp();
  const { nickname } = await s.account();
  assert.equal((await s.register({ nickname }, { ip })).status, 409);
  for (let i = 0; i < 8; i++) assert.equal((await s.register({}, { ip })).status, 201, `account ${i + 1}`);
  const res = await s.register({}, { ip }); // the 10th request: RL_AUTH still lets it in, the daily limit does not
  assert.equal(res.status, 429);
  assert.match((await res.json()).message, /tomorrow/);
});

test('parallel registers: of 9 from one address 8 get an account and one is 429 (one atomic place each)', async () => {
  const ip = newIp();
  const results = await Promise.all(Array.from({ length: 9 }, () => s.register({}, { ip })));
  assert.deepEqual(results.map(r => r.status).sort(), [201, 201, 201, 201, 201, 201, 201, 201, 429]);
});

test('parallel registers of one nickname: one account, the others 409, and the places they took are given back', async () => {
  const ip = newIp();
  const nickname = newNick('Race');
  const results = await Promise.all(Array.from({ length: 3 }, () => s.register({ nickname }, { ip })));
  assert.deepEqual(results.map(r => r.status).sort(), [201, 409, 409]);
  assert.equal((await s.env.DB.prepare('SELECT COUNT(*) AS n FROM users WHERE nickname = ?').bind(nickname).first()).n, 1);
  assert.equal((await s.env.DB.prepare('SELECT used FROM tries WHERE subject = ?').bind(`r:${sha(ip)}`).first()).used, 1, 'only the winner keeps its place');
  for (let i = 0; i < 2; i++) assert.equal((await s.register({}, { ip })).status, 201, 'two places are left');
});

test('storage guard: over NEW_GUEST_DB_LIMIT_BYTES register is 503 storage_full with one error line and no place used; a taken nickname is still 409; sessions keep working', async () => {
  const full = await startAccounts({ NEW_GUEST_DB_LIMIT_BYTES: '1' }); // "over the limit": any database with a table
  try {
    const token = 's1.' + 'A1b2C3d4'.repeat(5) + 'xyz';
    await full.env.DB.batch([
      full.env.DB.prepare("INSERT INTO users (id, nickname, password_hash, created) VALUES (1, 'Early', 'x', 1)"),
      full.env.DB.prepare('INSERT INTO sessions (token_hash, user_id, created, expires) VALUES (?, 1, 1, ?)').bind(sha(token), Date.now() + 864e5 * 89),
    ]);
    full.harness.clearLogs();
    const res = await full.register();
    assert.equal(res.status, 503);
    assert.deepEqual(await res.json(), { error: 'storage_full', message: 'New accounts are paused. Keep playing: your game saves on this device.' });
    assert.equal(consoleLines(full.harness).filter(l => l.level === 'error').length, 1, 'one error line');
    assert.equal((await full.env.DB.prepare('SELECT COUNT(*) AS n FROM users').first()).n, 1, 'no account was made');
    assert.equal((await full.env.DB.prepare('SELECT COUNT(*) AS n FROM tries').first()).n, 0, 'no place of the day was used');
    assert.equal(await errorOf(await full.register({ nickname: 'early' })), 'nickname_taken', 'a taken nickname is still 409');
    assert.equal(await errorOf(await full.register({ nickname: 'x'.repeat(33) })), 'bad_nickname');
    assert.equal((await full.send('GET', '/auth/me', { token })).status, 200);
  } finally {
    await full.close();
  }
});
