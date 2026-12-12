/* Test only. GET /events writes event lines the routes cannot write yet; scheduled runs the cron with one step that throws and two that work. */
import { runCron } from '../../src/cron';
import type { Env } from '../../src/env';
import { Logger } from '../../src/log';

export default {
  async fetch(request, env, ctx): Promise<Response> {
    const url = new URL(request.url);
    const logger = new Logger(env, { route: 'other', requestId: 'request-1', sessionId: 'session-abc12345', environment: url.searchParams.has('dev') ? 'dev' : 'prod' });
    logger.event('debug', 'debug line');
    logger.event('warn', 'login refused: wrong password', { reason: 'wrong_password' });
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
