/* Answers, errors, request bodies and CORS. Every error says what the client should do, never what went wrong inside (docs/security.md). */
import type { Env } from './env';

export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly code: string,
    message: string,
    readonly headers: Record<string, string> = {},
    readonly extra: Record<string, unknown> = {}, // more fields of the error body, e.g. the stored revision of a 409
  ) {
    super(message);
  }
}

/* What a route hands back: the answer, the request line's message, and the save size when one moved. */
export interface Done {
  response: Response;
  message: string;
  bytes?: number;
}

const BASE = { 'cache-control': 'no-store', 'x-content-type-options': 'nosniff' };

export const json = (body: unknown, status = 200, headers: Record<string, string> = {}): Response =>
  new Response(JSON.stringify(body), { status, headers: { ...BASE, 'content-type': 'application/json; charset=utf-8', ...headers } });

export const bytes = (body: Uint8Array, headers: Record<string, string>): Response =>
  new Response(body, { status: 200, headers: { ...BASE, 'content-type': 'application/octet-stream', ...headers } });

export const noContent = (): Response => new Response(null, { status: 204, headers: BASE });

export const errorResponse = (e: ApiError): Response => json({ error: e.code, message: e.message, ...e.extra }, e.status, e.headers);

/* The body, at most `max` bytes. Returns null when it is bigger, without reading the rest. */
export async function readCapped(body: ReadableStream<Uint8Array> | null, max: number): Promise<Uint8Array | null> {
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

/* A test-only URL override (TURNSTILE_VERIFY_URL, NEW_RELIC_LOG_URL) counts only when it points at this computer; anything else falls back to the real URL. */
export function localOverride(override: string | undefined, real: string): string {
  let host = '';
  try {
    host = override ? new URL(override).hostname : '';
  } catch {
    host = '';
  }
  return host === '127.0.0.1' || host === 'localhost' ? override! : real;
}

export const MAX_JSON_BYTES = 4 * 1024;

/* A JSON object body of at most 4 KB (the account routes). Anything else is 413 or 400 with what to send. */
export async function readJson(request: Request): Promise<Record<string, unknown>> {
  const tooBig = () => new ApiError(413, 'too_big', `The request is over ${MAX_JSON_BYTES / 1024} KB. Send only the fields this address asks for.`);
  const declared = request.headers.get('content-length');
  if (declared !== null && /^\d+$/.test(declared) && Number(declared) > MAX_JSON_BYTES) throw tooBig();
  const raw = await readCapped(request.body, MAX_JSON_BYTES);
  if (!raw) throw tooBig();
  let value: unknown;
  try {
    value = JSON.parse(new TextDecoder('utf-8', { fatal: true, ignoreBOM: false }).decode(raw));
  } catch {
    value = undefined;
  }
  if (typeof value !== 'object' || value === null || Array.isArray(value)) throw new ApiError(400, 'bad_json', 'Send a JSON object as the request body, in UTF-8.');
  return value as Record<string, unknown>;
}

/* CORS: only the game's address (ALLOWED_ORIGINS). Calls without an Origin header (the apps, curl) are not browsers: the device key or the token protects them.
   No cookies exist, so no Access-Control-Allow-Credentials either. */
export function originAllowed(env: Env, origin: string): boolean {
  for (const entry of env.ALLOWED_ORIGINS.split(',').map(s => s.trim()).filter(Boolean)) {
    if (entry === origin) return true;
    if (entry.endsWith(':*') && origin.startsWith(entry.slice(0, -1)) && /^\d{1,5}$/.test(origin.slice(entry.length - 1))) return true;
  }
  return false;
}

export const corsHeaders = (origin: string): Record<string, string> => ({
  'access-control-allow-origin': origin,
  'access-control-expose-headers': 'x-updated, x-save-version, x-revision, retry-after',
  vary: 'Origin',
});

export const preflight = (origin: string): Response =>
  new Response(null, {
    status: 204,
    headers: {
      ...corsHeaders(origin),
      'access-control-allow-methods': 'GET, PUT, POST, DELETE, OPTIONS',
      'access-control-allow-headers': 'authorization, content-type, x-save-version, x-base-revision, x-session-id',
      'access-control-max-age': '600',
    },
  });
