/* Shared by the account tests: a Worker with a test pepper and Cloudflare's always-pass Turnstile test secret, a local stand-in for Turnstile's siteverify
   (answers success only for the answer "pass"), and request helpers. Every request uses its own network address unless a test passes one. */
import { createServer } from 'node:http';
import { newIp, start } from './helpers.mjs';

export const TEST_PEPPER = 'test-only-pepper-0123456789abcdefghij';
export const TEST_TURNSTILE = '1x0000000000000000000000000000000AA'; // Cloudflare's documented always-pass test secret
export const PASSWORD = 'correct horse battery staple';

let nickCounter = 0;
export const newNick = (base = 'pilot') => `${base}${process.pid % 1000}_${++nickCounter}`;

/* The stand-in for siteverify: keeps every form it got. */
export async function siteverify() {
  const forms = [];
  const server = createServer((req, res) => {
    const chunks = [];
    req.on('data', c => chunks.push(c));
    req.on('end', () => {
      const form = new URLSearchParams(Buffer.concat(chunks).toString('utf8'));
      forms.push(form);
      res.setHeader('content-type', 'application/json');
      res.end(JSON.stringify({ success: form.get('response') === 'pass' && form.get('secret') === TEST_TURNSTILE }));
    });
  });
  await new Promise(done => server.listen(0, '127.0.0.1', done));
  return { forms, url: `http://127.0.0.1:${server.address().port}/siteverify`, close: () => new Promise(done => server.close(done)) };
}

/* A Worker with accounts open. `secrets` override the test values (null removes one). */
export async function startAccounts(secrets = {}) {
  const sv = await siteverify();
  const all = { PEPPER: TEST_PEPPER, TURNSTILE_SECRET: TEST_TURNSTILE, TURNSTILE_VERIFY_URL: sv.url, ...secrets };
  for (const [k, v] of Object.entries(all)) if (v === null) delete all[k];
  const server = await start(all);
  const send = (method, path, { body, token, ip = newIp(), headers = {} } = {}) =>
    server.harness.fetch(path, {
      method,
      body: body === undefined ? undefined : typeof body === 'string' || body instanceof Uint8Array ? body : JSON.stringify(body),
      headers: { 'cf-connecting-ip': ip, ...(token ? { authorization: `Bearer ${token}` } : {}), ...headers },
    });
  const register = (fields = {}, opts = {}) => send('POST', '/auth/register', { body: { nickname: newNick(), password: PASSWORD, turnstile: 'pass', ...fields }, ...opts });
  /* Forgets every try time, so the next try is not within 2 seconds of an earlier one (tests of other rules sign in several times in a row). */
  const forgetTries = () => server.env.DB.prepare('DELETE FROM tries').run();
  /* Sign-in; forgets the try times first unless keepTries (the tests of the 2-second rule). */
  const login = async (nickname, fields = {}, { keepTries = false, ...opts } = {}) => {
    if (!keepTries) await forgetTries();
    return send('POST', '/auth/login', { body: { nickname, password: PASSWORD, turnstile: 'pass', ...fields }, ...opts });
  };
  /* A new account: its nickname and the register answer's body. */
  const account = async (fields = {}) => {
    const nickname = fields.nickname ?? newNick();
    const res = await register({ nickname, ...fields });
    if (res.status !== 201) throw new Error(`register ${res.status} ${await res.text()}`);
    return { nickname, ...(await res.json()) };
  };
  const close = async () => { await server.harness.close(); await sv.close(); };
  return { ...server, sv, send, register, login, forgetTries, account, close };
}

export const errorOf = async res => (await res.json()).error;
