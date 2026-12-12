/* Password tries are slowed down, never locked (docs/security.md → Accounts and passwords): at most one try per 2 seconds per subject, right or wrong.
   The database keeps only the latest try time. Checked BEFORE bcrypt, in one atomic statement, so parallel tries cannot slip through. */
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

/* New accounts per network address: at most 3 in a day (docs/security.md). One row 'r:<hash of the address key>' in the same table: last_try is the start of its day (24 hours
   from the first account), used the accounts made since. One atomic statement takes a place; the address is hashed, so no network address is stored. */
export const NEW_ACCOUNTS_PER_DAY = 8; // a school class or a carrier address shares one address (user, 2026-12-12)
const DAY_MS = 24 * 60 * 60 * 1000;
export const OLD_NEW_ACCOUNT_MS = DAY_MS; // the daily cleanup deletes these rows once their day is over

export const addressSubject = async (ip: string): Promise<string> => `r:${await hashKey(ip)}`;

/* Takes one of today's places; none left is 429 slow_down. A new day (24 hours after its start) starts again at 1. */
export async function takeNewAccount(env: Env, subject: string, now: number): Promise<void> {
  const row = await env.DB.prepare(
    `INSERT INTO tries (subject, last_try, used) VALUES (?1, ?2, 1)
     ON CONFLICT (subject) DO UPDATE SET
       last_try = CASE WHEN tries.last_try <= ?2 - ${DAY_MS} THEN ?2 ELSE tries.last_try END,
       used = CASE WHEN tries.last_try <= ?2 - ${DAY_MS} THEN 1 ELSE tries.used + 1 END
     WHERE tries.last_try <= ?2 - ${DAY_MS} OR tries.used < ${NEW_ACCOUNTS_PER_DAY}
     RETURNING used`,
  )
    .bind(subject, now)
    .first();
  if (!row) throw new ApiError(429, 'slow_down', `This network has made ${NEW_ACCOUNTS_PER_DAY} new accounts today. Try again tomorrow, or sign in to an account you already have.`);
}

/* The account was not made after all (another request took the nickname first): the place is free again. */
export async function giveBackNewAccount(env: Env, subject: string): Promise<void> {
  await env.DB.prepare('UPDATE tries SET used = used - 1 WHERE subject = ?1 AND used > 0').bind(subject).run();
}
