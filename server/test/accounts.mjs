/* Shared by the account tests: a Worker with a test pepper and request helpers. Every request uses its own network address unless a test passes one. */
import { newIp, start } from './helpers.mjs';

export const TEST_PEPPER = 'test-only-pepper-0123456789abcdefghij';
export const PASSWORD = 'correct horse battery staple';

let nickCounter = 0;
export const newNick = (base = 'pilot') => `${base}${process.pid % 1000}_${++nickCounter}`;

/* A Worker with accounts open. `secrets` override the test values (null removes one). */
export async function startAccounts(secrets = {}) {
  const all = { PEPPER: TEST_PEPPER, ...secrets };
  for (const [k, v] of Object.entries(all)) if (v === null) delete all[k];
  const server = await start(all);
  const send = (method, path, { body, token, ip = newIp(), headers = {} } = {}) =>
    server.harness.fetch(path, {
      method,
      body: body === undefined ? undefined : typeof body === 'string' || body instanceof Uint8Array ? body : JSON.stringify(body),
      headers: { 'cf-connecting-ip': ip, ...(token ? { authorization: `Bearer ${token}` } : {}), ...headers },
    });
  const register = (fields = {}, opts = {}) => send('POST', '/auth/register', { body: { nickname: newNick(), password: PASSWORD, ...fields }, ...opts });
  /* Forgets every try time, so the next try is not within 2 seconds of an earlier one (tests of other rules sign in several times in a row). */
  const forgetTries = () => server.env.DB.prepare('DELETE FROM tries').run();
  /* Sign-in; forgets the try times first unless keepTries (the tests of the 2-second rule). */
  const login = async (nickname, fields = {}, { keepTries = false, ...opts } = {}) => {
    if (!keepTries) await forgetTries();
    return send('POST', '/auth/login', { body: { nickname, password: PASSWORD, ...fields }, ...opts });
  };
  /* A new account: its nickname and the register answer's body. */
  const account = async (fields = {}) => {
    const nickname = fields.nickname ?? newNick();
    const res = await register({ nickname, ...fields });
    if (res.status !== 201) throw new Error(`register ${res.status} ${await res.text()}`);
    return { nickname, ...(await res.json()) };
  };
  const close = () => server.harness.close();
  return { ...server, send, register, login, forgetTries, account, close };
}

export const errorOf = async res => (await res.json()).error;

/* A body read once, with what came back when it cannot be read (card flaky-auth-test: now and then 'Body has already been read'). */
export async function bodyOf(res) {
  let text;
  try { text = await res.text(); }
  catch (e) { throw new Error(`${e.message}: status ${res.status}, bodyUsed ${res.bodyUsed}, headers ${JSON.stringify([...res.headers])}`); }
  return JSON.parse(text);
}
