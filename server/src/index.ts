/* Galaxy Drifters server: accounts and cloud saves. Design: docs/architecture.md, docs/operations.md, docs/security.md. */
export interface Env {
  DB: D1Database;
  VERSION: string; // 0.1.6 from tools/version.js, set by the deploy
  COMMIT: string; // short git commit
}

const json = (body: unknown, status = 200): Response =>
  new Response(JSON.stringify(body), {
    status,
    headers: {
      'content-type': 'application/json; charset=utf-8',
      'cache-control': 'no-store',
      'x-content-type-options': 'nosniff',
    },
  });

async function health(env: Env): Promise<Response> {
  let db = false;
  try {
    db = (await env.DB.prepare('SELECT 1 AS ok').first<{ ok: number }>())?.ok === 1;
  } catch {
    db = false;
  }
  return json({ ok: db, version: env.VERSION, commit: env.COMMIT }, db ? 200 : 503);
}

export default {
  async fetch(request, env): Promise<Response> {
    const { pathname } = new URL(request.url);
    if (request.method === 'GET' && pathname === '/health') return health(env);
    return json({ error: 'not found' }, 404);
  },
} satisfies ExportedHandler<Env>;
