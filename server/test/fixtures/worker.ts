/* Test only. GET /events writes event lines the routes cannot write yet; GET /override?u= answers which URL a test-only override gives; /crash runs the real Worker with a database that throws an error whose message holds the device key;
   scheduled runs the cron with one step that throws and two that work. */
import { runCron } from '../../src/cron';
import type { Env } from '../../src/env';
import real from '../../src/index';
import { localOverride } from '../../src/http';
import { Logger } from '../../src/log';

const allow = { limit: async () => ({ success: true }) } as unknown as RateLimit;

export default {
  async fetch(request, env, ctx): Promise<Response> {
    const url = new URL(request.url);
    if (url.pathname === '/override') return new Response(localOverride(url.searchParams.get('u') ?? undefined, 'REAL'));
    if (url.pathname === '/crash') {
      const key = (request.headers.get('authorization') ?? '').slice(7);
      const DB = { prepare: () => { throw new TypeError(`no table for ${key}`); } } as unknown as D1Database;
      return real.fetch(new Request(new URL('/save', url), request), { ...env, DB, RL_IP: allow, RL_KEY: allow, RL_AUTH: allow }, ctx);
    }
    const logger = new Logger(env, { route: 'other', requestId: 'request-1', sessionId: 'session-abc12345', environment: url.searchParams.has('dev') ? 'dev' : 'prod' });
    logger.event('debug', 'debug line');
    logger.event('warn', 'login refused: wrong password', { reason: 'wrong_password', stack: '    at frame (worker.ts:1:1)' }); // a stack on a non-error line is dropped
    logger.setUser(42); // after the first event: it must still carry the user
    // Everything below is free text a caller could pass by mistake: none of it may reach a line.
    const bad = { reason: 'Secret Value With Spaces', bytes: -1, count: 1.5, userId: 'abc', password: 'hunter2', token: 'abc.def' } as never;
    logger.event('info', 'bad extras', bad);
    logger.event('info', 'good extras', { bytes: 10, count: 3, userId: 7, reason: 'ok_1' });
    logger.done('info', 'events', 200);
    logger.flush(ctx);
    return new Response('ok');
  },
  async scheduled(_controller, env, ctx): Promise<void> {
    await runCron(env, ctx, [
      { name: 'first', run: async () => 2 },
      { name: 'broken', run: async () => { throw new TypeError('the secret value in the text'); } },
      { name: 'last', run: async () => {} },
    ]);
  },
} satisfies ExportedHandler<Env>;
