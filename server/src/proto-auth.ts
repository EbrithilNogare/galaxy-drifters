/* PROTOTYPE, removed after the test. Sign-up, sign-in, who am I, sign-out, as designed in docs/security.md:
   the device sends PBKDF2(password) (600 000 rounds), the server only does HMAC-SHA-256 with the secret pepper. */
export interface AuthEnv { DB: D1Database; PEPPER: string }

const enc = new TextEncoder();
const hex = (b: ArrayBuffer | Uint8Array): string => [...new Uint8Array(b)].map(x => x.toString(16).padStart(2, '0')).join('');
const random = (n: number): Uint8Array => crypto.getRandomValues(new Uint8Array(n));
const b64url = (b: Uint8Array): string => btoa(String.fromCharCode(...b)).replaceAll('+', '-').replaceAll('/', '_').replace(/=+$/, '');
const sha256 = async (s: string): Promise<string> => hex(await crypto.subtle.digest('SHA-256', enc.encode(s)));
async function hmac(key: string, msg: string): Promise<Uint8Array> {
  const k = await crypto.subtle.importKey('raw', enc.encode(key), { name: 'HMAC', hash: 'SHA-256' }, false, ['sign']);
  return new Uint8Array(await crypto.subtle.sign('HMAC', k, enc.encode(msg)));
}
const same = (a: Uint8Array, b: Uint8Array): boolean => a.length === b.length && crypto.subtle.timingSafeEqual(a, b);
const fromHex = (s: string): Uint8Array => Uint8Array.from(s.match(/../g) ?? [], h => parseInt(h, 16));

const NICK = /^[A-Za-z0-9_-]{3,20}$/;
const EMAIL = /^[^\s@]{1,64}@[^\s@]{1,190}\.[^\s@]{2,63}$/;
const HASH = /^[0-9a-f]{64}$/;
const SALT = /^[0-9a-f]{32}$/;
const DAY = 86_400_000;

type Json = Record<string, unknown>;
type Reply = (body: unknown, status?: number) => Response;

async function body(request: Request): Promise<Json | null> {
  const text = await request.text();
  if (text.length > 2048) return null;
  try { const v: unknown = JSON.parse(text); return v && typeof v === 'object' ? (v as Json) : null; } catch { return null; }
}
const str = (v: unknown): string => (typeof v === 'string' ? v : '');

async function newToken(env: AuthEnv, userId: number): Promise<string> {
  const token = b64url(random(32));
  await env.DB.prepare('INSERT INTO sessions (token_hash, user_id, expires) VALUES (?, ?, ?)').bind(await sha256(token), userId, Date.now() + 90 * DAY).run();
  return token;
}

export async function userOf(request: Request, env: AuthEnv): Promise<{ id: number; nickname: string; email: string } | null> {
  const m = /^Bearer ([A-Za-z0-9_-]{43})$/.exec(request.headers.get('authorization') ?? '');
  if (!m?.[1]) return null;
  return env.DB.prepare('SELECT u.id, u.nickname, u.email FROM sessions s JOIN users u ON u.id = s.user_id WHERE s.token_hash = ? AND s.expires > ?')
    .bind(await sha256(m[1]), Date.now()).first();
}

export async function auth(request: Request, env: AuthEnv, path: string, reply: Reply): Promise<Response | null> {
  if (request.method === 'GET' && path === '/me') {
    const user = await userOf(request, env);
    return user ? reply({ nickname: user.nickname, email: user.email }) : reply({ error: 'not signed in' }, 401);
  }
  if (request.method !== 'POST' || !path.startsWith('/auth/')) return null;
  const b = await body(request);
  if (!b) return reply({ error: 'bad request' }, 400);

  if (path === '/auth/start') {
    const login = str(b.login);
    if (!login || login.length > 254) return reply({ error: 'bad request' }, 400);
    const row = await env.DB.prepare('SELECT salt_c FROM users WHERE nickname = ?1 OR email = ?1').bind(login).first<{ salt_c: string }>();
    // Unknown names get a made-up salt that is always the same, so nobody can test which accounts exist.
    return reply({ salt: row?.salt_c ?? hex(await hmac(env.PEPPER, 'salt:' + login.toLowerCase())).slice(0, 32) });
  }

  if (path === '/auth/register') {
    const nickname = str(b.nickname), email = str(b.email).toLowerCase(), saltC = str(b.salt), hash = str(b.hash);
    if (!NICK.test(nickname) || !EMAIL.test(email) || !SALT.test(saltC) || !HASH.test(hash)) return reply({ error: 'bad request' }, 400);
    const saltS = hex(random(16));
    const check = hex(await hmac(env.PEPPER, hash + ':' + saltS));
    const done = await env.DB.prepare('INSERT INTO users (nickname, email, salt_c, salt_s, check_value, created) VALUES (?, ?, ?, ?, ?, ?) ON CONFLICT DO NOTHING RETURNING id')
      .bind(nickname, email, saltC, saltS, check, Date.now()).first<{ id: number }>();
    if (!done) return reply({ error: 'nickname or email is taken' }, 409);
    return reply({ token: await newToken(env, done.id) }, 201);
  }

  if (path === '/auth/login') {
    const login = str(b.login), hash = str(b.hash);
    if (!login || login.length > 254 || !HASH.test(hash)) return reply({ error: 'bad request' }, 400);
    const row = await env.DB.prepare('SELECT id, salt_s, check_value FROM users WHERE nickname = ?1 OR email = ?1').bind(login).first<{ id: number; salt_s: string; check_value: string }>();
    const check = await hmac(env.PEPPER, hash + ':' + (row?.salt_s ?? '0'.repeat(32))); // same work for unknown names
    if (!row || !same(check, fromHex(row.check_value))) return reply({ error: 'wrong name or password' }, 401);
    return reply({ token: await newToken(env, row.id) });
  }

  if (path === '/auth/logout') {
    const m = /^Bearer ([A-Za-z0-9_-]{43})$/.exec(request.headers.get('authorization') ?? '');
    if (m?.[1]) await env.DB.prepare('DELETE FROM sessions WHERE token_hash = ?').bind(await sha256(m[1])).run();
    return reply({ ok: true });
  }
  return null;
}
