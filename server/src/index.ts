/* Galaxy Drifters server: accounts and cloud saves. Design: docs/architecture.md, docs/operations.md, docs/security.md. */
import { auth } from './proto-auth'; // PROTOTYPE

export interface Env {
  DB: D1Database;
  VERSION: string; // 0.1.6 from tools/version.js, set by the deploy
  COMMIT: string; // short git commit
  PEPPER: string; // Worker secret
  ALLOWED_ORIGINS: string; // comma-separated pages that may call this server
}

function replier(request: Request, env: Env) {
  const origin = request.headers.get('origin') ?? '';
  const allowed = env.ALLOWED_ORIGINS.split(',').includes(origin);
  const headers: Record<string, string> = {
    'content-type': 'application/json; charset=utf-8',
    'cache-control': 'no-store',
    'x-content-type-options': 'nosniff',
  };
  if (allowed) Object.assign(headers, { 'access-control-allow-origin': origin, vary: 'Origin' });
  return {
    allowed,
    reply: (body: unknown, status = 200): Response => new Response(JSON.stringify(body), { status, headers }),
    preflight: (): Response =>
      new Response(null, {
        status: allowed ? 204 : 403,
        headers: allowed
          ? { ...headers, 'access-control-allow-methods': 'GET, POST', 'access-control-allow-headers': 'authorization, content-type', 'access-control-max-age': '600' }
          : {},
      }),
  };
}

async function health(env: Env, reply: (b: unknown, s?: number) => Response): Promise<Response> {
  let db = false;
  try {
    db = (await env.DB.prepare('SELECT 1 AS ok').first<{ ok: number }>())?.ok === 1;
  } catch {
    db = false;
  }
  return reply({ ok: db, version: env.VERSION, commit: env.COMMIT }, db ? 200 : 503);
}

export default {
  async fetch(request, env): Promise<Response> {
    const { pathname } = new URL(request.url);
    const { reply, preflight } = replier(request, env);
    if (request.method === 'OPTIONS') return preflight();
    if (request.method === 'GET' && pathname === '/health') return health(env, reply);
    return (await auth(request, env, pathname, reply)) ?? reply({ error: 'not found' }, 404);
  },
} satisfies ExportedHandler<Env>;
