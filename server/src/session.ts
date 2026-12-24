/* Sign-in tokens (docs/security.md → Sessions): "s1." + base64url of 32 random bytes. The database keeps only the SHA-256.
   90 days; renewed on use only when fewer than 80 days are left (at most one write per ~10 days per device); at most 20 per account. */
import type { Env } from './env';
import { ApiError } from './http';
import type { Logger } from './log';
import { hashKey } from './save';
import type { SessionsRow } from './db/types';

const DAY = 24 * 60 * 60 * 1000;
export const TOKEN_DAYS = 90;
const RENEW_BELOW_DAYS = 80;
export const MAX_SESSIONS = 20;
const PREFIX = 's1.';
const TOKEN_SHAPE = /^s1\.[A-Za-z0-9_-]{43}$/;

const signedOut = () => new ApiError(401, 'signed_out', 'You are signed out. Sign in again; your game keeps saving on this device.');

const base64url = (data: Uint8Array): string => btoa(String.fromCharCode(...data)).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');

/* The Authorization value when it is a sign-in token ("Bearer s1.…"), else null: the caller then treats it as a guest key. */
export function tokenOf(request: Request): string | null {
  const match = /^Bearer ([^\s]+)$/i.exec(request.headers.get('authorization') ?? '');
  return match && match[1]!.startsWith(PREFIX) ? match[1]! : null;
}

export interface NewSession {
  token: string;
  expires: number;
  statements: D1PreparedStatement[]; // run them in the caller's batch, first
}

/* A new token for the user: its insert, then the delete of the oldest sessions beyond 20. */
export async function newSession(env: Env, userId: number, now: number): Promise<NewSession> {
  const token = PREFIX + base64url(crypto.getRandomValues(new Uint8Array(32)));
  const expires = now + TOKEN_DAYS * DAY;
  const hash = await hashKey(token);
  return {
    token,
    expires,
    statements: [
      env.DB.prepare('INSERT INTO sessions (token_hash, user_id, created, expires) VALUES (?1, ?2, ?3, ?4)').bind(hash, userId, now, expires),
      env.DB.prepare(
        `DELETE FROM sessions WHERE user_id = ?1 AND token_hash NOT IN
         (SELECT token_hash FROM sessions WHERE user_id = ?1 ORDER BY created DESC, rowid DESC LIMIT ?2)`,
      ).bind(userId, MAX_SESSIONS),
    ],
  };
}

export interface Signed {
  userId: number;
  role: string;
  tokenHash: string;
}

/* The account behind the request's token, or 401 signed_out. Renews the token when fewer than 80 days are left. */
export async function signedIn(request: Request, env: Env, logger: Logger): Promise<Signed> {
  const token = tokenOf(request);
  if (token === null || !TOKEN_SHAPE.test(token)) throw signedOut();
  const tokenHash = await hashKey(token);
  const row = await env.DB.prepare('SELECT s.user_id, s.expires, u.role FROM sessions s JOIN users u ON u.id = s.user_id WHERE s.token_hash = ?1 AND u.deactivated IS NULL AND u.disabled IS NULL') // a deactivated or disabled account is signed out everywhere
    .bind(tokenHash)
    .first<Pick<SessionsRow, 'user_id' | 'expires'> & { role: string }>();
  const now = Date.now();
  if (!row || row.expires <= now) throw signedOut();
  logger.setUser(row.user_id);
  if (row.expires - now < RENEW_BELOW_DAYS * DAY)
    await env.DB.prepare('UPDATE sessions SET expires = ?2 WHERE token_hash = ?1').bind(tokenHash, now + TOKEN_DAYS * DAY).run();
  return { userId: row.user_id, role: row.role, tokenHash };
}
