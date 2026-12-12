/* Password tries are slowed down, never locked (docs/security.md → Accounts and passwords): at most one try per 2 seconds per subject, right or wrong.
   The database keeps only the latest try time. Checked BEFORE Turnstile and bcrypt, in one atomic statement, so parallel tries cannot slip through. */
import type { Env } from './env';
import { ApiError } from './http';
import { hashKey } from './save';

const GAP_MS = 2000;

/* Sign-in: the lowercased nickname's hash, so known and unknown nicknames behave the same and no nickname is stored. */
export const nicknameSubject = async (nickname: string): Promise<string> => `n:${await hashKey(nickname.toLowerCase())}`;
/* Password change and account delete. */
export const accountSubject = (userId: number): string => `u:${userId}`;

/* Records this try; a try within 2 seconds of the latest one is 429 slow_down (and is not recorded). */
export async function takeTry(env: Env, subject: string, now: number): Promise<void> {
  const row = await env.DB.prepare(
    `INSERT INTO tries (subject, last_try) VALUES (?1, ?2)
     ON CONFLICT (subject) DO UPDATE SET last_try = excluded.last_try WHERE tries.last_try <= ?2 - ${GAP_MS}
     RETURNING last_try`,
  )
    .bind(subject, now)
    .first();
  if (!row) throw new ApiError(429, 'slow_down', 'Wait 2 seconds, then try again.', { 'retry-after': '2' });
}

export const OLD_TRY_MS = 15 * 60 * 1000; // the daily cleanup deletes tries older than this
