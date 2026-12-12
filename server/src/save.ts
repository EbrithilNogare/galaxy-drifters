/* Guest saves: one save per device, found by the SHA-256 of a random key the device made (task guest-save-server, docs/architecture.md → Server).
   The server never parses the save: it checks the size and stores the bytes. The account save (account-save.ts) shares the checks below. */
import type { Env } from './env';
import type { GuestsRow } from './db/types';
import { ApiError, bytes, json, noContent, readCapped, type Done } from './http';

export const MAX_SAVE_BYTES = 16 * 1024; // the player state is about 4 KB at worst in the compact format; the tables check this limit too (0001_guests.sql, 0002_accounts.sql)

/* The device key: 32 random bytes written as base64url (43 characters) or hex (64). Up to 128 characters so the game may use more. A key that is all hex digits must have 64.
   The distinct-character count only refuses keys like "aaaa…" or "abababab…": it is a sanity check, not a measure of randomness (the game makes the key with a cryptographic generator).
   "." is outside this alphabet, so a sign-in token ("s1.…", session.ts) can never pass as a key. */
const KEY_SHAPE = /^[A-Za-z0-9_-]{43,128}$/;
const MIN_DISTINCT = 10;

export function checkKey(key: string): string {
  const shortHex = /^[0-9a-f]+$/i.test(key) && key.length < 64; // hex carries 4 bits a character: 32 bytes need 64 of them
  if (!KEY_SHAPE.test(key) || shortHex || new Set(key).size < MIN_DISTINCT)
    throw new ApiError(400, 'weak_key', 'The device key must be 32 random bytes written as base64url or hex (43 to 128 characters of A-Z a-z 0-9 - _). Make a new key with the crypto random generator.');
  return key;
}

export function readKey(request: Request): string {
  const match = /^Bearer ([^\s]+)$/i.exec(request.headers.get('authorization') ?? '');
  if (!match) throw new ApiError(401, 'missing_key', 'Send the device key as "Authorization: Bearer <key>".');
  return checkKey(match[1]!);
}

/* The database finds the guest by this hash with an index, so the key itself is never compared here: there is no timing to hide. Sign-in tokens are found the same way. */
export async function hashKey(key: string): Promise<string> {
  const digest = new Uint8Array(await crypto.subtle.digest('SHA-256', new TextEncoder().encode(key)));
  return Array.from(digest, b => b.toString(16).padStart(2, '0')).join('');
}

const tooBig = () => new ApiError(413, 'too_big', `The save is over ${MAX_SAVE_BYTES} bytes (${MAX_SAVE_BYTES / 1024} KB). Keep playing: it stays on this device.`);
export const slow = () => new ApiError(429, 'slow_down', 'Too many saves. Wait a minute, then save again.', { 'retry-after': '60' });

export function saveVersionOf(request: Request): number | null {
  const raw = request.headers.get('x-save-version');
  if (raw === null) return null;
  if (!/^\d{1,5}$/.test(raw) || Number(raw) > 65535) throw new ApiError(400, 'bad_version', 'X-Save-Version must be a whole number from 0 to 65535, or left out.');
  return Number(raw);
}

/* The save bytes of a PUT: 1 to 16 KB, refused without reading more than the cap. */
export async function readSave(request: Request): Promise<Uint8Array> {
  const declared = request.headers.get('content-length');
  if (declared !== null && /^\d+$/.test(declared) && Number(declared) > MAX_SAVE_BYTES) throw tooBig();
  const body = await readCapped(request.body, MAX_SAVE_BYTES);
  if (!body) throw tooBig();
  if (body.byteLength === 0) throw new ApiError(400, 'empty_save', 'Send the save as the request body; an empty body is not a save.');
  return body;
}

/* Storage guard: a new row is refused when the database is near D1's limit. `known` is a read of the row; its answer carries the database size. */
export const overStorageLimit = (env: Env, known: D1Result<unknown>): boolean => known.results.length === 0 && known.meta.size_after > Number(env.NEW_GUEST_DB_LIMIT_BYTES);

export function guardStorage(env: Env, known: D1Result<unknown>): void {
  if (overStorageLimit(env, known)) throw new ApiError(503, 'storage_full', 'Cloud save is full. Keep playing: your game stays saved on this device.');
}

export const noSave = () => new ApiError(404, 'no_save', 'Nothing is saved for this device yet. Keep playing: the game uploads the device copy.');

export async function putSave(request: Request, env: Env, ip: string): Promise<Done> {
  // Cheapest checks first: the address limit needs no work, the key limit needs the hash.
  if (!(await env.RL_IP.limit({ key: ip })).success) throw slow();
  const key = readKey(request);
  const version = saveVersionOf(request);
  const body = await readSave(request);

  const hash = await hashKey(key);
  if (!(await env.RL_KEY.limit({ key: hash })).success) throw slow();

  guardStorage(env, await env.DB.prepare('SELECT 1 AS found FROM guests WHERE secret_hash = ?1').bind(hash).all<{ found: number }>());

  const now = Date.now();
  const row = await env.DB.prepare(
    `INSERT INTO guests (secret_hash, save, save_length, save_version, created, updated) VALUES (?1, ?2, ?3, ?4, ?5, ?5)
     ON CONFLICT (secret_hash) DO UPDATE SET save = excluded.save, save_length = excluded.save_length, save_version = excluded.save_version, updated = excluded.updated
     RETURNING created`,
  )
    .bind(hash, body, body.byteLength, version, now)
    .first<Pick<GuestsRow, 'created'>>();
  const created = row?.created === now;
  return { response: json({ ok: true, updated: now }, created ? 201 : 200), message: created ? 'save created' : 'save stored', bytes: body.byteLength };
}

export async function getSave(request: Request, env: Env): Promise<Done> {
  const hash = await hashKey(readKey(request));
  const row = await env.DB.prepare('SELECT save, save_version, updated FROM guests WHERE secret_hash = ?1')
    .bind(hash)
    .first<Pick<GuestsRow, 'save' | 'save_version' | 'updated'>>();
  if (!row) throw noSave();
  const save = new Uint8Array(row.save);
  const headers: Record<string, string> = { 'x-updated': String(row.updated) };
  if (row.save_version !== null) headers['x-save-version'] = String(row.save_version);
  return { response: bytes(save, headers), message: 'save sent', bytes: save.byteLength };
}

/* Deletes this device's guest save (the player chose "delete cloud copy"). Limited like a PUT. */
export async function deleteSave(request: Request, env: Env, ip: string): Promise<Done> {
  if (!(await env.RL_IP.limit({ key: ip })).success) throw slow();
  const hash = await hashKey(readKey(request));
  if (!(await env.RL_KEY.limit({ key: hash })).success) throw slow();
  const result = await env.DB.prepare('DELETE FROM guests WHERE secret_hash = ?1').bind(hash).run();
  if (result.meta.changes === 0) throw noSave();
  return { response: noContent(), message: 'save deleted' };
}
