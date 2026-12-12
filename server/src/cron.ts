/* The daily run (wrangler.jsonc → triggers, 03:17 UTC): housekeeping and one line "cron done". It never deletes a guest save (docs/decisions.md). */
import type { Env } from './env';
import { Logger } from './log';

/* A named cleanup. `run` returns how many rows it removed. The accounts task adds "delete expired sessions" and "delete old tries" here. */
export interface CleanupStep {
  name: string;
  run(env: Env): Promise<number | void>;
}

export const CLEANUP_STEPS: CleanupStep[] = [];

export async function runCron(env: Env, ctx: ExecutionContext, steps: CleanupStep[] = CLEANUP_STEPS): Promise<void> {
  const logger = new Logger(env, { route: 'cron', requestId: crypto.randomUUID(), environment: 'prod' }); // a run has no address, so no localhost: never dev
  for (const step of steps) {
    try {
      const removed = await step.run(env);
      logger.event('info', `cleanup: ${step.name}`, typeof removed === 'number' ? { count: removed } : {});
    } catch (e) {
      logger.event('error', `cleanup failed: ${step.name}: ${e instanceof Error ? e.name : 'unknown'}`); // never the error text: it could carry a value
    }
  }
  try {
    const { meta } = await env.DB.prepare('SELECT 1 AS ok').all();
    if (meta.size_after > Number(env.NEW_GUEST_DB_LIMIT_BYTES)) logger.event('error', 'database is over the new-guest limit', { bytes: meta.size_after, reason: 'db_size_over_limit' });
  } catch (e) {
    logger.event('error', `database size not read: ${e instanceof Error ? e.name : 'unknown'}`);
  }
  logger.done('info', 'cron done');
  logger.flush(ctx);
}
