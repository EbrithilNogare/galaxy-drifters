/* Galaxy Drifters server: accounts and cloud saves. Design: docs/architecture.md, docs/operations.md, docs/security.md.
   Built so far: GET /health and the guest save (GET and PUT /save). */
import { addressKey } from './address';
import type { Env } from './env';
import { ApiError, corsHeaders, errorResponse, json, originAllowed, preflight } from './http';
import { runCron } from './cron';
import { Logger, sessionIdOf, type Level } from './log';
import { getSave, putSave, type Done } from './save';

export type { Env };

async function health(env: Env): Promise<Done> {
  let db = false;
  try {
    db = (await env.DB.prepare('SELECT 1 AS ok').first<{ ok: number }>())?.ok === 1;
  } catch {
    db = false;
  }
  return { response: json({ ok: db, version: env.VERSION, commit: env.COMMIT }, db ? 200 : 503), message: db ? 'health ok' : 'health: database does not answer' };
}

const ROUTES = ['/health', '/save'];

async function route(request: Request, env: Env, pathname: string): Promise<Done> {
  const ip = addressKey(request.headers.get('cf-connecting-ip') ?? 'unknown'); // set by Cloudflare's edge, which replaces anything a client sends; IPv6 counts by its /64
  if (pathname === '/health' && request.method === 'GET') return health(env);
  if (pathname === '/save' && request.method === 'GET') return getSave(request, env);
  if (pathname === '/save' && request.method === 'PUT') return putSave(request, env, ip);
  if (ROUTES.includes(pathname)) throw new ApiError(405, 'wrong_method', 'Use GET or PUT on /save, GET on /health.', { allow: pathname === '/save' ? 'GET, PUT, OPTIONS' : 'GET' });
  throw new ApiError(404, 'not_found', 'There is nothing at this address.');
}

export default {
  async fetch(request, env, ctx): Promise<Response> {
    const url = new URL(request.url);
    const origin = request.headers.get('origin');
    const logger = new Logger(env, {
      route: ROUTES.includes(url.pathname) ? url.pathname : 'other', // never the raw path: a client could put anything there
      requestId: crypto.randomUUID(),
      sessionId: sessionIdOf(request),
      environment: url.hostname === 'localhost' || url.hostname === '127.0.0.1' ? 'dev' : 'prod',
    });

    let response: Response;
    let message: string;
    let level: Level = 'info';
    let size: number | undefined;
    try {
      if (origin !== null && !originAllowed(env, origin)) throw new ApiError(403, 'origin_not_allowed', 'This web address may not use the server. Play the game from its own address.');
      if (request.method === 'OPTIONS' && origin !== null && ROUTES.includes(url.pathname)) {
        response = preflight(origin);
        message = 'preflight';
      } else {
        const done = await route(request, env, url.pathname);
        response = done.response;
        message = done.message;
        size = done.bytes;
      }
    } catch (e) {
      if (e instanceof ApiError) {
        response = errorResponse(e);
        message = `refused: ${e.code}`;
        level = e.status >= 500 ? 'error' : 'warn';
      } else {
        response = errorResponse(new ApiError(500, 'server_error', 'The server had a problem. Keep playing; the game tries again later.'));
        message = `failed: ${e instanceof Error ? e.name : 'unknown'}`; // never the error text: it could carry a value
        level = 'error';
      }
    }

    if (origin !== null && originAllowed(env, origin)) for (const [k, v] of Object.entries(corsHeaders(origin))) response.headers.set(k, v);
    logger.done(response.status >= 500 ? 'error' : level, message, response.status, size === undefined ? {} : { bytes: size });
    logger.flush(ctx); // the lines go out after the answer: the console now, New Relic through waitUntil
    return response;
  },
  async scheduled(_controller, env, ctx): Promise<void> {
    await runCron(env, ctx);
  },
} satisfies ExportedHandler<Env>;
