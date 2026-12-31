/* Galaxy Drifters server: accounts and cloud saves. Design: docs/architecture.md, docs/operations.md, docs/security.md.
   Built: GET /health, GET /config (the balance numbers), the guest save and the account save (/save), accounts (/auth/…, /account), the admin routes (/admin/…) and the daily cleanup. */
import { addressKey } from './address';
import { disablePlayer, editPlayer, enablePlayer, listPlayers, setPlayerPassword } from './admin';
import { deleteAccountSave, getAccountSave, putAccountSave } from './account-save';
import { getConfig } from './config';
import { changePassword, deleteAccount, login, logout, logoutAll, me, register } from './auth';
import type { Env } from './env';
import { ApiError, corsHeaders, errorResponse, json, originAllowed, preflight, type Done } from './http';
import { runCron } from './cron';
import { Logger, framesOf, sessionIdOf, type Extra, type Level } from './log';
import { deleteSave, getSave, putSave } from './save';
import { tokenOf } from './session';

export type { Env };

type Handler = (request: Request, env: Env, ip: string, logger: Logger) => Promise<Done>;

async function health(_request: Request, env: Env): Promise<Done> {
  let db = false;
  try {
    db = (await env.DB.prepare('SELECT 1 AS ok').first<{ ok: number }>())?.ok === 1;
  } catch {
    db = false;
  }
  return { response: json({ ok: db, version: env.VERSION, commit: env.COMMIT }, db ? 200 : 503), message: db ? 'health ok' : 'health: database does not answer' };
}

/* /save serves both: a sign-in token ("Bearer s1.…") reaches the account's save, anything else is a guest key. */
const bySaveOwner = (account: Handler, guest: Handler): Handler => (request, env, ip, logger) =>
  tokenOf(request) === null ? guest(request, env, ip, logger) : account(request, env, ip, logger);

const ROUTES = new Map<string, Record<string, Handler>>([
  ['/health', { GET: health }],
  ['/config', { GET: (r, env) => getConfig(r, env) }],
  ['/save', { GET: bySaveOwner(getAccountSave, (r, env) => getSave(r, env)), PUT: bySaveOwner(putAccountSave, putSave), DELETE: bySaveOwner(deleteAccountSave, deleteSave) }],
  ['/auth/register', { POST: register }],
  ['/auth/login', { POST: login }],
  ['/auth/logout', { POST: logout }],
  ['/auth/logout-all', { POST: logoutAll }],
  ['/auth/me', { GET: me }],
  ['/auth/password', { POST: changePassword }],
  ['/account', { DELETE: deleteAccount }], // the same as the next line, for games that still send it: some Android versions may drop the body of a DELETE
  ['/account/delete', { POST: deleteAccount }],
  ['/admin/players/list', { POST: listPlayers }],
  ['/admin/players/edit', { POST: editPlayer }],
  ['/admin/players/password', { POST: setPlayerPassword }],
  ['/admin/players/disable', { POST: disablePlayer }],
  ['/admin/players/enable', { POST: enablePlayer }],
]);

async function route(request: Request, env: Env, pathname: string, logger: Logger): Promise<Done> {
  const ip = addressKey(request.headers.get('cf-connecting-ip') ?? 'unknown'); // set by Cloudflare's edge, which replaces anything a client sends; IPv6 counts by its /64
  const methods = ROUTES.get(pathname);
  if (!methods) throw new ApiError(404, 'not_found', 'There is nothing at this address.');
  const handler = Object.hasOwn(methods, request.method) ? methods[request.method] : undefined;
  if (handler) return handler(request, env, ip, logger);
  const allowed = Object.keys(methods);
  throw new ApiError(405, 'wrong_method', `Use ${allowed.join(' or ')} on ${pathname}.`, { allow: [...allowed, 'OPTIONS'].join(', ') });
}

export default {
  async fetch(request, env, ctx): Promise<Response> {
    const url = new URL(request.url);
    const origin = request.headers.get('origin');
    const known = ROUTES.has(url.pathname);
    const logger = new Logger(env, {
      route: known ? url.pathname : 'other', // never the raw path: a client could put anything there
      requestId: crypto.randomUUID(),
      sessionId: sessionIdOf(request),
      environment: url.hostname === 'localhost' || url.hostname === '127.0.0.1' ? 'dev' : 'prod',
    });

    let response: Response;
    let message: string;
    let level: Level = 'info';
    let size: number | undefined;
    let stack: Extra = {};
    try {
      if (origin !== null && !originAllowed(env, origin)) throw new ApiError(403, 'origin_not_allowed', 'This web address may not use the server. Play the game from its own address.');
      if (request.method === 'OPTIONS' && origin !== null && known) {
        response = preflight(origin);
        message = 'preflight';
      } else {
        const done = await route(request, env, url.pathname, logger);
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
        const frames = framesOf(e);
        if (frames !== undefined) stack = { stack: frames };
      }
    }

    if (origin !== null && originAllowed(env, origin)) for (const [k, v] of Object.entries(corsHeaders(origin))) response.headers.set(k, v);
    logger.done(response.status >= 500 ? 'error' : level, message, response.status, { ...stack, ...(size === undefined ? {} : { bytes: size }) });
    logger.flush(ctx); // the lines go out after the answer: the console now, New Relic through waitUntil
    return response;
  },
  async scheduled(_controller, env, ctx): Promise<void> {
    await runCron(env, ctx);
  },
} satisfies ExportedHandler<Env>;
