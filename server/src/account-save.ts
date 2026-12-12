/* The account's save (Authorization: Bearer s1.…): one save per account with a revision, so two devices cannot overwrite each other unseen.
   A PUT names the revision it replaces (X-Base-Revision, 0 = never saw a server copy); another device saved in between → 409 conflict, the game GETs the
   server copy, asks the player which to keep and PUTs again with that revision. A new row (first PUT, after DELETE /save, adoption) starts at the current time in ms,
   so a revision never repeats: a base from before a delete cannot match the new row. The server never parses the save. */
import type { Env } from './env';
import { ApiError, bytes, json, noContent, type Done } from './http';
import type { Logger } from './log';
import { guardStorage, readSave, saveVersionOf, slow } from './save';
import { signedIn } from './session';
import type { SavesRow } from './db/types';

const userKey = (userId: number): string => `u:${userId}`; // the per-account save limit shares RL_KEY with the device keys (their hashes never hold ":")

function baseRevisionOf(request: Request): number {
  const raw = request.headers.get('x-base-revision');
  if (raw === null || !/^\d{1,15}$/.test(raw))
    throw new ApiError(400, 'bad_revision', 'Send X-Base-Revision: the revision of the server copy this save replaces, or 0 when this device never got one.');
  return Number(raw);
}

export async function getAccountSave(request: Request, env: Env, _ip: string, logger: Logger): Promise<Done> {
  const { userId } = await signedIn(request, env, logger);
  const row = await env.DB.prepare('SELECT save, save_version, revision, updated FROM saves WHERE user_id = ?1')
    .bind(userId)
    .first<Pick<SavesRow, 'save' | 'save_version' | 'revision' | 'updated'>>();
  if (!row) throw new ApiError(404, 'no_save', 'Nothing is saved for this account yet. Keep playing: the game uploads the device copy.');
  const save = new Uint8Array(row.save);
  const headers: Record<string, string> = { 'x-updated': String(row.updated), 'x-revision': String(row.revision) };
  if (row.save_version !== null) headers['x-save-version'] = String(row.save_version);
  return { response: bytes(save, headers), message: 'save sent', bytes: save.byteLength };
}

export async function putAccountSave(request: Request, env: Env, ip: string, logger: Logger): Promise<Done> {
  if (!(await env.RL_IP.limit({ key: ip })).success) throw slow();
  const { userId } = await signedIn(request, env, logger);
  const version = saveVersionOf(request);
  const base = baseRevisionOf(request);
  const body = await readSave(request);
  if (!(await env.RL_KEY.limit({ key: userKey(userId) })).success) throw slow();
  guardStorage(env, await env.DB.prepare('SELECT 1 AS found FROM saves WHERE user_id = ?1').bind(userId).all<{ found: number }>());

  // One statement, so two devices with the same base cannot both win. It writes when the base matches the stored revision, or when the base is 0 and no row exists.
  // A base above 0 with no row selects nothing (the copy that device saw is gone): a conflict too. A new row's revision is now (?5).
  const now = Date.now();
  const stored = await env.DB.prepare(
    `INSERT INTO saves (user_id, save, save_length, save_version, revision, updated)
     SELECT ?1, ?2, ?3, ?4, ?5, ?5 WHERE ?6 = 0 OR EXISTS (SELECT 1 FROM saves WHERE user_id = ?1)
     ON CONFLICT (user_id) DO UPDATE SET save = excluded.save, save_length = excluded.save_length, save_version = excluded.save_version,
       revision = saves.revision + 1, updated = excluded.updated
     WHERE saves.revision = ?6
     RETURNING revision`,
  )
    .bind(userId, body, body.byteLength, version, now, base)
    .first<Pick<SavesRow, 'revision'>>();
  if (!stored) {
    const current = await env.DB.prepare('SELECT revision, updated FROM saves WHERE user_id = ?1').bind(userId).first<Pick<SavesRow, 'revision' | 'updated'>>();
    logger.event('warn', 'save conflict', { reason: 'conflict' });
    throw new ApiError(409, 'conflict', 'Another device saved first. Load the server copy, choose which to keep, then save again with its revision.', {}, {
      revision: current?.revision ?? 0,
      updated: current?.updated ?? null,
    });
  }
  const created = base === 0; // base 0 can only insert (no stored revision is 0), a base above 0 can only update
  return { response: json({ ok: true, updated: now, revision: stored.revision }, created ? 201 : 200), message: created ? 'save created' : 'save stored', bytes: body.byteLength };
}

export async function deleteAccountSave(request: Request, env: Env, ip: string, logger: Logger): Promise<Done> {
  if (!(await env.RL_IP.limit({ key: ip })).success) throw slow();
  const { userId } = await signedIn(request, env, logger);
  if (!(await env.RL_KEY.limit({ key: userKey(userId) })).success) throw slow();
  await env.DB.prepare('DELETE FROM saves WHERE user_id = ?1').bind(userId).run();
  return { response: noContent(), message: 'save deleted' };
}
