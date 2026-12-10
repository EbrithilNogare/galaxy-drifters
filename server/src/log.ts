/* One JSON line per request, with the fields of docs/operations.md → Logs. Never a key, a hash, a save or a password. */
import type { Env } from './env';

export interface Line {
  level: 'info' | 'warn' | 'error';
  message: string;
  route: string;
  status: number;
  ms: number;
  requestId: string;
  sessionId?: string;
  environment: 'prod' | 'dev';
  bytes?: number;
}

export function log(env: Env, line: Line): void {
  console.log(JSON.stringify({ app: 'galaxy-drifters', platform: 'server', version: env.VERSION, commit: env.COMMIT, timestamp: Date.now(), ...line }));
}

/* The game's X-Session-Id: kept only when it looks like an id, so a client cannot fill the logs with free text. */
export const sessionIdOf = (request: Request): string | undefined => {
  const id = request.headers.get('x-session-id') ?? '';
  return /^[A-Za-z0-9_-]{8,64}$/.test(id) ? id : undefined;
};
