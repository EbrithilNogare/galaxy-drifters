/* Answers, errors and CORS. Every error says what the client should do, never what went wrong inside (docs/security.md). */
import type { Env } from './env';

export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly code: string,
    message: string,
    readonly headers: Record<string, string> = {},
  ) {
    super(message);
  }
}

const BASE = { 'cache-control': 'no-store', 'x-content-type-options': 'nosniff' };

export const json = (body: unknown, status = 200, headers: Record<string, string> = {}): Response =>
  new Response(JSON.stringify(body), { status, headers: { ...BASE, 'content-type': 'application/json; charset=utf-8', ...headers } });

export const bytes = (body: Uint8Array, headers: Record<string, string>): Response =>
  new Response(body, { status: 200, headers: { ...BASE, 'content-type': 'application/octet-stream', ...headers } });

export const errorResponse = (e: ApiError): Response => json({ error: e.code, message: e.message }, e.status, e.headers);

/* CORS: only the game's address (ALLOWED_ORIGINS). Calls without an Origin header (the apps, curl) are not browsers: the device key protects them.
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
  'access-control-expose-headers': 'x-updated, x-save-version',
  vary: 'Origin',
});

export const preflight = (origin: string): Response =>
  new Response(null, {
    status: 204,
    headers: {
      ...corsHeaders(origin),
      'access-control-allow-methods': 'GET, PUT',
      'access-control-allow-headers': 'authorization, content-type, x-save-version, x-session-id',
      'access-control-max-age': '600',
    },
  });
