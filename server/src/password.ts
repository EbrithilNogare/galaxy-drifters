/* Nicknames and passwords (docs/security.md → Accounts and passwords). Stored: bcrypt cost 5 of base64(HMAC-SHA-256(pepper, NFKC password)).
   The pre-hash adds the pepper (a Worker secret) and keeps every password under bcrypt's 72-byte limit. */
import bcrypt from 'bcryptjs';
import type { Env } from './env';
import { ApiError } from './http';

const COST = 5; // about 2.5 ms of CPU per hash or compare (docs/operations.md → CPU budget)
const MIN_PEPPER = 32;
const NICKNAME = /^[A-Za-z0-9_-]{3,20}$/;

/* Compared against when the nickname is unknown, so that answer costs the same time as a wrong password. Not a secret: no password opens it. */
const DUMMY_HASH = '$2b$05$a5eAjPYQ0Uf.nidiHXGdLe.itasrz3vbsutoPccqQ2SD2xiRmZptS';

/* Warm-up when the isolate starts (no randomness needed), so the first request of a new isolate does not pay bcryptjs's start-up (docs/operations.md → CPU budget). */
bcrypt.compareSync('warm-up', DUMMY_HASH);

/* Fail closed: without the pepper or the Turnstile secret no account route works (existing tokens still read and write the save).
   The request line ("refused: accounts_closed", level error) is the one log line. */
export function requireAccountsOpen(env: Env): { pepper: string; turnstileSecret: string } {
  if (!env.PEPPER || env.PEPPER.length < MIN_PEPPER || !env.TURNSTILE_SECRET)
    throw new ApiError(503, 'accounts_closed', 'Accounts are not open yet. Keep playing: your game saves on this device.');
  return { pepper: env.PEPPER, turnstileSecret: env.TURNSTILE_SECRET };
}

/* A field that must be text, else 400 with the field's code. */
export function text(body: Record<string, unknown>, field: string, code: string): string {
  const value = body[field];
  if (typeof value !== 'string') throw new ApiError(400, code, `Send "${field}" as text.`);
  return value;
}

export function checkNickname(nickname: string): string {
  if (!NICKNAME.test(nickname)) throw new ApiError(400, 'bad_nickname', 'A nickname has 3 to 20 characters: letters A-Z, digits, _ and -. Pick another.');
  return nickname;
}

export const normalise = (password: string): string => password.normalize('NFKC');

/* The rules for a new password: 12 to 128 characters (code points, after NFKC), any characters. */
export function checkNewPassword(password: string): string {
  const length = [...normalise(password)].length;
  if (length < 12 || length > 128) throw new ApiError(400, 'bad_password', 'A password has 12 to 128 characters; any letters, digits, spaces or symbols. A short sentence works well.');
  return password;
}

async function preHash(pepper: string, password: string): Promise<string> {
  const encoder = new TextEncoder();
  const key = await crypto.subtle.importKey('raw', encoder.encode(pepper), { name: 'HMAC', hash: 'SHA-256' }, false, ['sign']);
  const mac = new Uint8Array(await crypto.subtle.sign('HMAC', key, encoder.encode(normalise(password))));
  return btoa(String.fromCharCode(...mac));
}

export async function hashPassword(pepper: string, password: string): Promise<string> {
  return bcrypt.hashSync(await preHash(pepper, password), COST);
}

/* True when the password matches. `stored` null (unknown nickname) still runs one compare, against the dummy hash, and answers false. */
export async function checkPassword(pepper: string, password: string, stored: string | null): Promise<boolean> {
  const ok = bcrypt.compareSync(await preHash(pepper, password), stored ?? DUMMY_HASH);
  return stored !== null && ok;
}
