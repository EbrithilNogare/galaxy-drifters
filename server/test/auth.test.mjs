/* Tests of register and login (task accounts-server): shapes, NFKC, one try per 2 seconds, Turnstile, fail closed. The real Worker, a local D1 and a local siteverify (accounts.mjs). */
import { test, before, after } from 'node:test';
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { consoleLines, newIp } from './helpers.mjs';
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
  assert.deepEqual(Object.keys(second).sort(), ['adopted', 'expires', 'nickname', 'save', 'token', 'userId']);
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
  for (const nickname of ['ab', 'a'.repeat(21), 'with space', 'pilotä', 'dot.name', 42, null])
    assert.equal(await errorOf(await s.register({ nickname })), 'bad_nickname', String(nickname));
  for (const password of ['short pass1', 'x'.repeat(129), 12345678901234, undefined])
    assert.equal(await errorOf(await s.register({ password })), 'bad_password', String(password).slice(0, 20));
  assert.equal((await s.register({ password: '🚀'.repeat(12) })).status, 201, '12 code points are enough, whatever they are');
  assert.equal((await s.register({ password: 'é'.repeat(128) })).status, 201, '128 is the most');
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

test('one try per 2 seconds per nickname, right or wrong: of parallel tries with solved Turnstiles exactly one reaches bcrypt', async () => {
  const { nickname } = await s.account();
  await s.forgetTries();
  const before = s.sv.forms.length;
  const results = await Promise.all(Array.from({ length: 5 }, () => s.login(nickname, {}, { keepTries: true })));
  assert.deepEqual(results.map(r => r.status).sort(), [200, 429, 429, 429, 429]);
  assert.equal(s.sv.forms.length - before, 5, 'Turnstile runs first for every try; the try check then lets one through');
  const slow = results.find(r => r.status === 429);
  assert.equal(slow.headers.get('retry-after'), '2');
  assert.deepEqual(await slow.json(), { error: 'slow_down', message: 'Wait 2 seconds, then try again.' });
  const row = await s.env.DB.prepare('SELECT * FROM tries WHERE subject = ?').bind(`n:${sha(nickname.toLowerCase())}`).first();
  assert.ok(row && Object.keys(row).length === 2, 'only the subject (a hash, not the nickname) and the latest try time');
});

test('a try without a solved Turnstile writes nothing: it can neither block a nickname nor spend database writes', async () => {
  const { nickname } = await s.account();
  await s.forgetTries();
  for (let i = 0; i < 5; i++) assert.equal(await errorOf(await s.login(nickname, { turnstile: 'fail' }, { keepTries: true })), 'turnstile_failed');
  assert.equal((await s.env.DB.prepare('SELECT COUNT(*) AS n FROM tries').first()).n, 0);
  assert.equal((await s.login(nickname, {}, { keepTries: true })).status, 200, 'the player signs in at once');
});

test('known and unknown nicknames answer alike: 401 wrong_login, then 429 within 2 s; a try 2 s later is allowed', async () => {
  const { nickname } = await s.account();
  await s.forgetTries();
  const answers = [];
  for (const nick of [nickname, newNick('Nobody')]) {
    const first = await s.login(nick, { password: 'not the right password' }, { keepTries: true });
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

test('Turnstile: a failed answer is 400 turnstile_failed; siteverify gets the secret, the answer and the address', async () => {
  const { nickname } = await s.account();
  for (const turnstile of ['fail', '', undefined, 5]) {
    assert.equal(await errorOf(await s.register({ turnstile })), 'turnstile_failed');
    assert.equal(await errorOf(await s.login(nickname, { turnstile })), 'turnstile_failed');
  }
  const ip = newIp();
  await s.login(nickname, {}, { ip });
  const form = s.sv.forms.at(-1);
  assert.equal(form.get('response'), 'pass');
  assert.equal(form.get('remoteip'), ip);
  assert.ok(form.get('secret'));
});

test('RL_AUTH: 10 account requests a minute from one address, then 429 slow_down', async () => {
  const ip = newIp();
  for (let i = 0; i < 10; i++) assert.equal((await s.register({ nickname: 'x' }, { ip })).status, 400, `request ${i}`);
  const res = await s.register({ nickname: 'x' }, { ip });
  assert.equal(res.status, 429);
  assert.equal(await errorOf(res), 'slow_down');
});

test('siteverify unreachable is 503 try_later', async () => {
  const down = await startAccounts({ TURNSTILE_VERIFY_URL: 'http://127.0.0.1:9/siteverify' });
  try {
    const res = await down.register();
    assert.equal(res.status, 503);
    assert.equal(await errorOf(res), 'try_later');
  } finally {
    await down.close();
  }
});

test('fail closed: without PEPPER (or a short one) or TURNSTILE_SECRET the account routes are 503 accounts_closed; existing tokens keep working', async () => {
  for (const secrets of [{ PEPPER: null }, { PEPPER: 'too-short-pepper' }, { TURNSTILE_SECRET: null }]) {
    const closed = await startAccounts(secrets);
    try {
      const token = 's1.' + 'A1b2C3d4'.repeat(5) + 'xyz';
      await closed.env.DB.batch([
        closed.env.DB.prepare("INSERT INTO users (id, nickname, password_hash, created) VALUES (1, 'Early', 'x', 1)"),
        closed.env.DB.prepare('INSERT INTO sessions (token_hash, user_id, created, expires) VALUES (?, 1, 1, ?)').bind(sha(token), Date.now() + 864e5 * 89),
      ]);
      for (const [method, path, opts] of [['POST', '/auth/register', {}], ['POST', '/auth/login', {}], ['POST', '/auth/password', { token }], ['DELETE', '/account', { token }]]) {
        closed.harness.clearLogs();
        const res = await closed.send(method, path, { body: { nickname: 'Early', password: PASSWORD, newPassword: PASSWORD, turnstile: 'pass' }, ...opts });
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
