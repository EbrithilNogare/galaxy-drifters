/* Accounts: register, sign in and out, who am I, change the password, deactivate the account (POST /account/delete, or DELETE /account; docs/architecture.md → Server, docs/security.md).
   No bot check (docs/security.md): the cheap limits come first (RL_AUTH, closed, body, then the one try per 2 seconds or the storage guard and 8 new accounts a day), bcrypt last. */
import type { Env } from './env';
import { ApiError, json, noContent, readJson, type Done } from './http';
import type { Logger } from './log';
import { checkNewPassword, checkNickname, checkPassword, hashPassword, requireAccountsOpen, text } from './password';
import { checkKey, hashKey, overStorageLimit } from './save';
import { newSession, signedIn, type Signed } from './session';
import { accountSubject, addressSubject, giveBackNewAccount, nicknameSubject, takeNewAccount, takeTry } from './tries';
import type { SavesRow, UsersRow } from './db/types';

export const slowDown = () => new ApiError(429, 'slow_down', 'Too many tries from this network. Wait a minute, then try again.', { 'retry-after': '60' });
const wrongLogin = () => new ApiError(401, 'wrong_login', 'The nickname or the password is wrong. Check both and try again.');
const wrongPassword = () => new ApiError(403, 'wrong_password', 'The password is wrong. Type your current password again.');

/* Runs a check of the sign-in; a refusal also writes the event line "sign-in refused" with its code. */
async function refusedSignIn(logger: Logger, check: () => Promise<void>): Promise<void> {
  try {
    await check();
  } catch (e) {
    if (e instanceof ApiError) logger.event('warn', 'sign-in refused', { reason: e.code });
    throw e;
  }
}

export async function limitAuth(env: Env, ip: string): Promise<void> {
  if (!(await env.RL_AUTH.limit({ key: ip })).success) throw slowDown();
}

/* The optional deviceKey: the guest save to take over. Same rules as the guest key (save.ts). */
function deviceKeyOf(body: Record<string, unknown>): string | null {
  const key = body.deviceKey;
  if (key === undefined || key === null) return null;
  if (typeof key !== 'string') throw new ApiError(400, 'weak_key', 'Send "deviceKey" as text, or leave it out.');
  return checkKey(key);
}

/* Moves the guest row of that key into the account's save (a new revision: now in ms; same bytes, version and time) and deletes it, in the caller's batch.
   The account must have no save: ON CONFLICT DO NOTHING keeps an existing one, and then changes() = 0 keeps the guest row too. */
function adoptStatements(env: Env, userId: number, keyHash: string, now: number): D1PreparedStatement[] {
  return [
    env.DB.prepare(
      `INSERT INTO saves (user_id, save, save_length, save_version, revision, updated)
       SELECT ?1, save, save_length, save_version, ?3, updated FROM guests WHERE secret_hash = ?2
       ON CONFLICT (user_id) DO NOTHING RETURNING revision, updated, save_length`,
    ).bind(userId, keyHash, now),
    env.DB.prepare('DELETE FROM guests WHERE secret_hash = ?1 AND changes() = 1').bind(keyHash),
  ];
}

type SaveInfo = { revision: number; updated: number } | null;

/* A new session (plus the adoption when asked) in one batch, and the answer register and login share. */
async function signIn(env: Env, logger: Logger, user: Pick<UsersRow, 'id' | 'nickname' | 'role'>, deviceKey: string | null, save: SaveInfo, status: number): Promise<Response> {
  const now = Date.now();
  const session = await newSession(env, user.id, now);
  const adopt = deviceKey !== null && save === null ? adoptStatements(env, user.id, await hashKey(deviceKey), now) : [];
  const results = await env.DB.batch([...session.statements, ...adopt]);
  const moved = adopt.length > 0 ? (results[2]?.results[0] as Pick<SavesRow, 'revision' | 'updated' | 'save_length'> | undefined) : undefined;
  if (moved) logger.event('info', 'guest save adopted', { bytes: moved.save_length });
  const pruned = results[1]?.meta.changes ?? 0;
  if (pruned > 0) logger.event('info', 'oldest sessions removed', { count: pruned });
  const saveInfo = moved ? { revision: moved.revision, updated: moved.updated } : save;
  return json({ token: session.token, userId: user.id, nickname: user.nickname, role: user.role, expires: session.expires, save: saveInfo, adopted: moved !== undefined }, status);
}

export async function register(request: Request, env: Env, ip: string, logger: Logger): Promise<Done> {
  await limitAuth(env, ip);
  const { pepper } = requireAccountsOpen(env);
  const body = await readJson(request);
  const nickname = checkNickname(text(body, 'nickname', 'bad_nickname'));
  const password = checkNewPassword(text(body, 'password', 'bad_password'));
  const deviceKey = deviceKeyOf(body);
  const taken = () => new ApiError(409, 'nickname_taken', 'This nickname is taken. Pick another.');
  // One read: a taken nickname is 409; a free one with the database over NEW_GUEST_DB_LIMIT_BYTES is 503 (the free database must not fill up with accounts; the request line is the error line).
  const known = await env.DB.prepare('SELECT 1 AS found FROM users WHERE nickname = ?1').bind(nickname).all<{ found: number }>();
  if (known.results.length > 0) throw taken();
  if (overStorageLimit(env, known)) throw new ApiError(503, 'storage_full', 'New accounts are paused. Keep playing: your game saves on this device.');
  const address = await addressSubject(ip);
  await takeNewAccount(env, address, Date.now()); // at most 8 new accounts per address a day, before the costly bcrypt
  const passwordHash = await hashPassword(pepper, password);
  const row = await env.DB.prepare('INSERT INTO users (nickname, password_hash, created) VALUES (?1, ?2, ?3) ON CONFLICT (nickname) DO NOTHING RETURNING id, role')
    .bind(nickname, passwordHash, Date.now())
    .first<Pick<UsersRow, 'id' | 'role'>>();
  if (!row) {
    await giveBackNewAccount(env, address); // another request took it a moment ago
    throw taken();
  }
  logger.setUser(row.id);
  return { response: await signIn(env, logger, { id: row.id, nickname, role: row.role }, deviceKey, null, 201), message: 'account created' };
}

export async function login(request: Request, env: Env, ip: string, logger: Logger): Promise<Done> {
  await limitAuth(env, ip);
  const { pepper } = requireAccountsOpen(env);
  const body = await readJson(request);
  const nickname = text(body, 'nickname', 'bad_nickname');
  const password = text(body, 'password', 'bad_password');
  const deviceKey = deviceKeyOf(body);
  const subject = await nicknameSubject(nickname); // known or unknown nickname: the same check
  await refusedSignIn(logger, () => takeTry(env, subject, Date.now()));
  const user = await env.DB.prepare(
    `SELECT u.id, u.nickname, u.role, u.password_hash, s.revision, s.updated FROM users u LEFT JOIN saves s ON s.user_id = u.id WHERE u.nickname = ?1 AND u.deactivated IS NULL AND u.disabled IS NULL`, // deactivated or disabled = unknown
  )
    .bind(nickname)
    .first<Pick<UsersRow, 'id' | 'nickname' | 'role' | 'password_hash'> & { revision: number | null; updated: number | null }>();
  if (!(await checkPassword(pepper, password, user?.password_hash ?? null))) {
    logger.event('warn', 'sign-in refused', { reason: 'wrong_login' });
    throw wrongLogin();
  }
  logger.setUser(user!.id);
  const save = user!.revision === null || user!.updated === null ? null : { revision: user!.revision, updated: user!.updated };
  return { response: await signIn(env, logger, user!, deviceKey, save, 200), message: 'signed in' };
}

export async function logout(request: Request, env: Env, _ip: string, logger: Logger): Promise<Done> {
  const { tokenHash } = await signedIn(request, env, logger);
  await env.DB.prepare('DELETE FROM sessions WHERE token_hash = ?1').bind(tokenHash).run();
  return { response: noContent(), message: 'signed out' };
}

export async function logoutAll(request: Request, env: Env, _ip: string, logger: Logger): Promise<Done> {
  const { userId } = await signedIn(request, env, logger);
  const result = await env.DB.prepare('DELETE FROM sessions WHERE user_id = ?1').bind(userId).run();
  logger.event('info', 'signed out everywhere', { count: result.meta.changes });
  return { response: noContent(), message: 'signed out' };
}

export async function me(request: Request, env: Env, _ip: string, logger: Logger): Promise<Done> {
  const { userId } = await signedIn(request, env, logger);
  const row = await env.DB.prepare(
    'SELECT u.nickname, u.role, u.created, s.revision, s.updated, s.save_length FROM users u LEFT JOIN saves s ON s.user_id = u.id WHERE u.id = ?1',
  )
    .bind(userId)
    .first<Pick<UsersRow, 'nickname' | 'role' | 'created'> & { revision: number | null; updated: number | null; save_length: number | null }>();
  if (!row) throw new ApiError(401, 'signed_out', 'You are signed out. Sign in again; your game keeps saving on this device.');
  const save = row.revision === null ? null : { revision: row.revision, updated: row.updated, bytes: row.save_length };
  return { response: json({ userId, nickname: row.nickname, role: row.role, created: row.created, save }), message: 'account sent' };
}

/* The routes that ask for the password again: one try per 2 seconds per account, then the compare. */
async function confirmPassword(env: Env, logger: Logger, signed: Signed, body: Record<string, unknown>, pepper: string): Promise<void> {
  const password = text(body, 'password', 'bad_password');
  await takeTry(env, accountSubject(signed.userId), Date.now());
  const row = await env.DB.prepare('SELECT password_hash FROM users WHERE id = ?1').bind(signed.userId).first<Pick<UsersRow, 'password_hash'>>();
  if (!row || !(await checkPassword(pepper, password, row.password_hash))) {
    logger.event('warn', 'password check refused', { reason: 'wrong_password' });
    throw wrongPassword();
  }
}

export async function changePassword(request: Request, env: Env, ip: string, logger: Logger): Promise<Done> {
  await limitAuth(env, ip);
  const { pepper } = requireAccountsOpen(env);
  const body = await readJson(request);
  const signed = await signedIn(request, env, logger);
  const newPassword = checkNewPassword(text(body, 'newPassword', 'bad_password'));
  await confirmPassword(env, logger, signed, body, pepper);
  const { userId, tokenHash } = signed;
  const passwordHash = await hashPassword(pepper, newPassword);
  const results = await env.DB.batch([
    env.DB.prepare('UPDATE users SET password_hash = ?2 WHERE id = ?1').bind(userId, passwordHash),
    env.DB.prepare('DELETE FROM sessions WHERE user_id = ?1 AND token_hash <> ?2').bind(userId, tokenHash),
  ]);
  logger.event('info', 'other sessions signed out', { count: results[1]?.meta.changes ?? 0 });
  return { response: json({ ok: true }), message: 'password changed' };
}

export async function deleteAccount(request: Request, env: Env, ip: string, logger: Logger): Promise<Done> {
  await limitAuth(env, ip);
  const { pepper } = requireAccountsOpen(env);
  const body = await readJson(request);
  const signed = await signedIn(request, env, logger);
  await confirmPassword(env, logger, signed, body, pepper);
  // Deactivate only (docs/decisions.md): the user, its save, sessions and tries stay; its tokens and sign-in stop working, the nickname stays taken.
  await env.DB.prepare('UPDATE users SET deactivated = ?2 WHERE id = ?1').bind(signed.userId, Date.now()).run();
  return { response: noContent(), message: 'account deactivated' };
}
