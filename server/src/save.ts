/* Guest saves: one save per device, found by the SHA-256 of a random key the device made (task guest-save-server, docs/architecture.md → Server).
   The server never parses the save: it checks the size and stores the bytes. */
import type { Env } from './env';
import type { GuestsRow } from './db/types';
import { ApiError, bytes, json } from './http';

export const MAX_SAVE_BYTES = 16 * 1024; // the player state is about 4 KB at worst in the compact format; the table checks this limit too (0001_guests.sql)

/* The device key: 32 random bytes written as base64url (43 characters) or hex (64). Up to 128 characters so the game may use more. A key that is all hex digits must have 64.
   The distinct-character count only refuses keys like "aaaa…" or "abababab…": it is a sanity check, not a measure of randomness (the game makes the key with a cryptographic generator). */
const KEY_SHAPE = /^[A-Za-z0-9_-]{43,128}$/;
const MIN_DISTINCT = 10;

export function readKey(request: Request): string {
  const match = /^Bearer ([^\s]+)$/i.exec(request.headers.get('authorization') ?? '');
  if (!match) throw new ApiError(401, 'missing_key', 'Send the device key as "Authorization: Bearer <key>".');
  const key = match[1]!;
  const shortHex = /^[0-9a-f]+$/i.test(key) && key.length < 64; // hex carries 4 bits a character: 32 bytes need 64 of them
  if (!KEY_SHAPE.test(key) || shortHex || new Set(key).size < MIN_DISTINCT)
    throw new ApiError(400, 'weak_key', 'The device key must be 32 random bytes written as base64url or hex (43 to 128 characters of A-Z a-z 0-9 - _). Make a new key with the crypto random generator.');
  return key;
}

/* The database finds the guest by this hash with an index, so the key itself is never compared here: there is no timing to hide. */
export async function hashKey(key: string): Promise<string> {
  const digest = new Uint8Array(await crypto.subtle.digest('SHA-256', new TextEncoder().encode(key)));
  return Array.from(digest, b => b.toString(16).padStart(2, '0')).join('');
}

/* The body, at most `max` bytes. Returns null when it is bigger, without reading the rest. */
async function readCapped(body: ReadableStream<Uint8Array> | null, max: number): Promise<Uint8Array | null> {
  if (!body) return new Uint8Array(0);
  const reader = body.getReader();
  const chunks: Uint8Array[] = [];
  let total = 0;
  for (;;) {
    const { done, value } = await reader.read();
    if (done) break;
    total += value.byteLength;
    if (total > max) {
      await reader.cancel();
      return null;
    }
    chunks.push(value);
  }
  const out = new Uint8Array(total);
  let at = 0;
  for (const c of chunks) {
    out.set(c, at);
    at += c.byteLength;
  }
  return out;
}

const tooBig = () => new ApiError(413, 'too_big', `The save is over ${MAX_SAVE_BYTES} bytes (${MAX_SAVE_BYTES / 1024} KB). Keep playing: it stays on this device.`);

function saveVersionOf(request: Request): number | null {
  const raw = request.headers.get('x-save-version');
  if (raw === null) return null;
  if (!/^\d{1,5}$/.test(raw) || Number(raw) > 65535) throw new ApiError(400, 'bad_version', 'X-Save-Version must be a whole number from 0 to 65535, or left out.');
  return Number(raw);
}

export interface Done {
  response: Response;
  message: string;
  bytes?: number;
}

export async function putSave(request: Request, env: Env, ip: string): Promise<Done> {
  const slow = () => new ApiError(429, 'slow_down', 'Too many saves. Wait a minute, then save again.', { 'retry-after': '60' });
  // Cheapest checks first: the address limit needs no work, the key limit needs the hash.
  if (!(await env.RL_IP.limit({ key: ip })).success) throw slow();
  const key = readKey(request);
  const version = saveVersionOf(request);

  const declared = request.headers.get('content-length');
  if (declared !== null && /^\d+$/.test(declared) && Number(declared) > MAX_SAVE_BYTES) throw tooBig();
  const body = await readCapped(request.body, MAX_SAVE_BYTES);
  if (!body) throw tooBig();
  if (body.byteLength === 0) throw new ApiError(400, 'empty_save', 'Send the save as the request body; an empty body is not a save.');

  const hash = await hashKey(key);
  if (!(await env.RL_KEY.limit({ key: hash })).success) throw slow();

  // Storage guard: a device that has no row yet is refused when the database is near D1's limit. Reads only; the answer carries the database size.
  const known = await env.DB.prepare('SELECT 1 AS found FROM guests WHERE secret_hash = ?1').bind(hash).all<{ found: number }>();
  if (known.results.length === 0 && known.meta.size_after > Number(env.NEW_GUEST_DB_LIMIT_BYTES))
    throw new ApiError(503, 'storage_full', 'Cloud save is full. Keep playing: your game stays saved on this device.');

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
  if (!row) throw new ApiError(404, 'no_save', 'Nothing is saved for this device yet. Keep playing: the game uploads the device copy.');
  const save = new Uint8Array(row.save);
  const headers: Record<string, string> = { 'x-updated': String(row.updated) };
  if (row.save_version !== null) headers['x-save-version'] = String(row.save_version);
  return { response: bytes(save, headers), message: 'save sent', bytes: save.byteLength };
}
