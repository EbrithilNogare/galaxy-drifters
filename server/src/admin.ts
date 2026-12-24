/* Admin routes (docs/architecture.md → Server, docs/security.md → Admins): list, edit, set a password, disable, enable. Every request reads the role from the database through
   the session token. All are POST with a JSON body, also the list: a nickname in the address would end up in Cloudflare's request logs. */
import { limitAuth, slowDown } from './auth';
import type { Env } from './env';
import { ApiError, json, readJson, type Done } from './http';
import type { Logger } from './log';
import { checkNewPassword, checkNickname, hashPassword, requireAccountsOpen, text } from './password';
import { signedIn } from './session';
import type { UsersRow } from './db/types';

const ROLES: readonly string[] = ['player', 'admin'];
const PAGE_SIZE = 20;
const MAX_PAGE = 100_000;

type PlayerRow = Pick<UsersRow, 'id' | 'nickname' | 'role' | 'created' | 'disabled' | 'deactivated'>;

/* The only fields of an account that leave the server here. */
const playerOf = (row: PlayerRow) => ({ userId: row.id, nickname: row.nickname, role: row.role, created: row.created, disabled: row.disabled, deactivated: row.deactivated });

const noPlayer = () => new ApiError(404, 'no_player', 'No player has this number. Load the list again.');
const ownAccount = (message: string) => new ApiError(403, 'own_account', message);

/* The signed-in admin's user id; no valid token is 401 signed_out, any other role 403 not_admin. */
async function requireAdmin(request: Request, env: Env, logger: Logger): Promise<number> {
  const { userId, role } = await signedIn(request, env, logger);
  if (role !== 'admin') throw new ApiError(403, 'not_admin', 'Only an admin may do this.');
  return userId;
}

/* The checks every admin route starts with, cheapest first: the address limit, the admin, the body. */
async function open(request: Request, env: Env, ip: string, logger: Logger): Promise<{ adminId: number; body: Record<string, unknown> }> {
  if (!(await env.RL_IP.limit({ key: ip })).success) throw slowDown();
  const adminId = await requireAdmin(request, env, logger);
  return { adminId, body: await readJson(request) };
}

function targetOf(body: Record<string, unknown>): number {
  const id = body.userId;
  if (typeof id !== 'number' || !Number.isSafeInteger(id) || id < 1) throw new ApiError(400, 'bad_user', 'Send "userId" as the player\'s number.');
  return id;
}

const endSessions = (env: Env, userId: number) => env.DB.prepare('DELETE FROM sessions WHERE user_id = ?1').bind(userId);

/* One event line per action: userId is the player it was done to; the request line of the same requestId holds the admin's. */
const logAction = (logger: Logger, message: string, userId: number, extra: { count?: number; reason?: string } = {}) => logger.event('info', message, { userId, ...extra });

export async function listPlayers(request: Request, env: Env, ip: string, logger: Logger): Promise<Done> {
  const { body } = await open(request, env, ip, logger);
  const search = body.search === undefined ? '' : text(body, 'search', 'bad_search');
  if (search.length > 32) throw new ApiError(400, 'bad_search', 'Search for at most 32 characters of a nickname.');
  const page = body.page === undefined ? 1 : body.page;
  if (typeof page !== 'number' || !Number.isSafeInteger(page) || page < 1 || page > MAX_PAGE) throw new ApiError(400, 'bad_page', 'Send "page" as a whole number from 1.');
  const [rows, count] = await env.DB.batch([
    env.DB.prepare(
      `SELECT id, nickname, role, created, disabled, deactivated FROM users WHERE instr(lower(nickname), lower(?1)) > 0
       ORDER BY nickname LIMIT ?2 OFFSET ?3`,
    ).bind(search, PAGE_SIZE, (page - 1) * PAGE_SIZE),
    env.DB.prepare('SELECT COUNT(*) AS total FROM users WHERE instr(lower(nickname), lower(?1)) > 0').bind(search),
  ]);
  const players = (rows!.results as PlayerRow[]).map(playerOf);
  const { total } = count!.results[0] as { total: number };
  return { response: json({ players, page, pageSize: PAGE_SIZE, total }), message: 'admin: players listed' };
}

export async function editPlayer(request: Request, env: Env, ip: string, logger: Logger): Promise<Done> {
  const { adminId, body } = await open(request, env, ip, logger);
  const userId = targetOf(body);
  const nickname = body.nickname === undefined ? null : checkNickname(text(body, 'nickname', 'bad_nickname'));
  const role = body.role === undefined ? null : text(body, 'role', 'bad_role');
  if (role !== null && !ROLES.includes(role)) throw new ApiError(400, 'bad_role', `Send "role" as ${ROLES.join(' or ')}.`);
  if (nickname === null && role === null) throw new ApiError(400, 'nothing_to_change', 'Send "nickname", "role" or both.');
  if (userId === adminId && role !== null && role !== 'admin') throw ownAccount('You cannot take away your own admin role. Ask another admin.');
  const before = await env.DB.prepare('SELECT nickname, role FROM users WHERE id = ?1').bind(userId).first<Pick<UsersRow, 'nickname' | 'role'>>();
  if (!before) throw noPlayer();
  const roleChanges = role !== null && role !== before.role;
  // OR IGNORE: a nickname another account has changes nothing (no row comes back), and then changes() = 0 keeps the sessions too.
  const results = await env.DB.batch([
    env.DB.prepare(
      `UPDATE OR IGNORE users SET nickname = COALESCE(?2, nickname), role = COALESCE(?3, role) WHERE id = ?1
       RETURNING id, nickname, role, created, disabled, deactivated`,
    ).bind(userId, nickname, role),
    ...(roleChanges ? [env.DB.prepare('DELETE FROM sessions WHERE user_id = ?1 AND changes() = 1').bind(userId)] : []),
  ]);
  const row = results[0]!.results[0] as PlayerRow | undefined;
  if (!row) throw new ApiError(409, 'nickname_taken', 'This nickname is taken. Pick another.');
  if (row.nickname !== before.nickname) logAction(logger, 'admin: nickname changed', userId);
  if (roleChanges) logAction(logger, 'admin: role changed', userId, { reason: row.role, count: results[1]!.meta.changes });
  return { response: json({ player: playerOf(row) }), message: 'admin: player edited' };
}

export async function setPlayerPassword(request: Request, env: Env, ip: string, logger: Logger): Promise<Done> {
  await limitAuth(env, ip); // the same limit as every other route that hashes a password
  const { adminId, body } = await open(request, env, ip, logger);
  const { pepper } = requireAccountsOpen(env);
  const userId = targetOf(body);
  const newPassword = checkNewPassword(text(body, 'newPassword', 'bad_password'));
  if (userId === adminId) throw ownAccount('Change your own password in your account: it asks for the current one.');
  const passwordHash = await hashPassword(pepper, newPassword);
  const [updated, ended] = await env.DB.batch([
    env.DB.prepare('UPDATE users SET password_hash = ?2 WHERE id = ?1').bind(userId, passwordHash),
    endSessions(env, userId),
  ]);
  if (updated!.meta.changes === 0) throw noPlayer();
  logAction(logger, 'admin: password set', userId, { count: ended!.meta.changes });
  return { response: json({ ok: true }), message: 'admin: player password set' };
}

export async function disablePlayer(request: Request, env: Env, ip: string, logger: Logger): Promise<Done> {
  const { adminId, body } = await open(request, env, ip, logger);
  const userId = targetOf(body);
  if (userId === adminId) throw ownAccount('You cannot disable your own account. Ask another admin.');
  const [updated, ended] = await env.DB.batch([
    env.DB.prepare('UPDATE users SET disabled = COALESCE(disabled, ?2) WHERE id = ?1 RETURNING id, nickname, role, created, disabled, deactivated').bind(userId, Date.now()),
    endSessions(env, userId),
  ]);
  const row = updated!.results[0] as PlayerRow | undefined;
  if (!row) throw noPlayer();
  logAction(logger, 'admin: disabled', userId, { count: ended!.meta.changes });
  return { response: json({ player: playerOf(row) }), message: 'admin: player disabled' };
}

export async function enablePlayer(request: Request, env: Env, ip: string, logger: Logger): Promise<Done> {
  const { body } = await open(request, env, ip, logger);
  const userId = targetOf(body);
  const row = await env.DB.prepare('UPDATE users SET disabled = NULL WHERE id = ?1 RETURNING id, nickname, role, created, disabled, deactivated').bind(userId).first<PlayerRow>();
  if (!row) throw noPlayer();
  logAction(logger, 'admin: enabled', userId);
  return { response: json({ player: playerOf(row) }), message: 'admin: player enabled' };
}
