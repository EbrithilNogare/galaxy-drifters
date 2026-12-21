/* One logger per request (and per cron run). It collects the lines, then sends them once, after the answer: to the console (Workers Logs) and, when the Worker secret
   NEW_RELIC_PUBLIC_KEY (the browser key, as the web game uses) is set, to New Relic's browser logs endpoint.
   Fields: docs/operations.md → Logs. A line can only hold the fields below, with the types below: no key, hash, save, password, nickname, token or raw path can enter it. */
import type { Env } from './env';
import { localOverride } from './http';

export type Level = 'debug' | 'info' | 'warn' | 'error';
export type Environment = 'prod' | 'dev';

/* The only free fields a caller may add to a line. `reason` is a short code, like the error codes of the API. */
export interface Extra {
  userId?: number;
  bytes?: number;
  count?: number;
  reason?: string;
  stack?: string; // error lines only: the stack frames from framesOf, never the message
}

interface Line extends Extra {
  level: Level;
  message: string;
  timestamp: number;
  requestId: string;
  route: string;
  sessionId?: string;
  status?: number;
  ms?: number;
}

export interface Context {
  route: string; // 'other' for an unknown path, 'cron' for the daily run: never the raw path
  requestId: string;
  sessionId?: string;
  environment: Environment;
}

const NEW_RELIC_URL = 'https://bam.eu01.nr-data.net/browser/logs'; // the browser agent's own raw logs endpoint, EU; the key goes in the query
const SENT_LEVELS: ReadonlySet<Level> = new Set(['info', 'warn', 'error']); // debug never leaves the console
const REASON = /^[a-z0-9_]{1,40}$/;
const MESSAGE_MAX = 200;
const STACK_MAX = 2000;
const FRAME = /^\s*at /;

/* The stack frames of an error ("    at fn (file.ts:1:2)" lines), without the first lines that hold its name and message (they could carry a value), at most 2000 characters. */
export function framesOf(e: unknown): string | undefined {
  if (!(e instanceof Error) || typeof e.stack !== 'string') return undefined;
  const headerLines = String(e.message).split('\n').length; // V8 starts the stack with "Name: message", which can span lines
  const frames = e.stack.split('\n').slice(headerLines).filter(l => FRAME.test(l));
  return frames.length === 0 ? undefined : frames.join('\n').slice(0, STACK_MAX);
}

const count = (n: unknown): n is number => typeof n === 'number' && Number.isSafeInteger(n) && n >= 0;

/* Keeps only the fields that have the right shape; anything else is dropped, never written. */
function clean(level: Level, extra: Extra): Extra {
  const out: Extra = {};
  if (level === 'error' && typeof extra.stack === 'string') {
    const frames = extra.stack.split('\n').filter(l => FRAME.test(l)).join('\n').slice(0, STACK_MAX); // only frame lines, whatever a caller passed
    if (frames) out.stack = frames;
  }
  if (count(extra.userId)) out.userId = extra.userId;
  if (count(extra.bytes)) out.bytes = extra.bytes;
  if (count(extra.count)) out.count = extra.count;
  if (typeof extra.reason === 'string' && REASON.test(extra.reason)) out.reason = extra.reason;
  return out;
}

/* A short lowercase code from an error name or a status ("TimeoutError" → "timeouterror"), for the one warning a failed send writes. */
const code = (text: string): string => text.toLowerCase().replace(/[^a-z0-9_]/g, '').slice(0, 40) || 'unknown';

export class Logger {
  private lines: Line[] = [];
  private user: number | undefined;
  private started = Date.now();

  constructor(
    private env: Env,
    private context: Context,
  ) {}

  /* An event inside the request, for example "login refused: wrong password". `debug` is dropped unless the environment is dev. */
  event(level: Level, message: string, extra: Extra = {}): void {
    if (level === 'debug' && this.context.environment !== 'dev') return;
    this.add(level, message, extra, {});
  }

  /* The signed-in account: every line of this request carries it, also the ones written before the sign-in was known. */
  setUser(id: number): void {
    if (count(id)) this.user = id;
  }

  /* The request line (or the one line of a cron run): what happened, how it ended, how long it took. Call once, last. */
  done(level: Level, message: string, status?: number, extra: Extra = {}): void {
    this.add(level, message, extra, { ...(status === undefined ? {} : { status }), ms: Date.now() - this.started });
  }

  private add(level: Level, message: string, extra: Extra, more: { status?: number; ms?: number }): void {
    const { route, requestId, sessionId } = this.context;
    this.lines.push({ level, message: message.slice(0, MESSAGE_MAX), timestamp: Date.now(), requestId, route, ...(sessionId === undefined ? {} : { sessionId }), ...more, ...clean(level, extra) });
  }

  /* Call after the response is ready: writes every line to the console, then hands one send (info, warn and error lines) to the runtime, which finishes it after the answer left. */
  flush(ctx: ExecutionContext): void {
    const { env, context } = this;
    const common = { app: 'galaxy-drifters', platform: 'server', version: env.VERSION, commit: env.COMMIT, environment: context.environment };
    const lines = this.lines.map(l => (this.user === undefined || l.userId !== undefined ? l : { ...l, userId: this.user }));
    this.lines = [];
    for (const line of lines) console.log(JSON.stringify({ ...common, ...line }));
    const sent = lines.filter(l => SENT_LEVELS.has(l.level));
    if (!env.NEW_RELIC_PUBLIC_KEY || sent.length === 0) return;
    const logs = sent.map(({ timestamp, message, ...attributes }) => ({ timestamp, message, level: attributes.level, attributes }));
    const url = `${localOverride(env.NEW_RELIC_LOG_URL, NEW_RELIC_URL)}?browser_monitoring_key=${encodeURIComponent(env.NEW_RELIC_PUBLIC_KEY)}`;
    ctx.waitUntil(send(url, JSON.stringify([{ common: { attributes: common }, logs }]), common));
  }
}

/* One try, five seconds at most, never repeated. A failure writes one console line with the status or the error name: never the key (it is in the URL), never the answer's text. */
async function send(url: string, body: string, common: Record<string, string>): Promise<void> {
  let reason: string | undefined;
  try {
    const res = await fetch(url, { method: 'POST', headers: { 'content-type': 'text/plain' }, body, signal: AbortSignal.timeout(5000) });
    if (!res.ok) reason = `http_${res.status}`;
    await res.body?.cancel();
  } catch (e) {
    reason = code(e instanceof Error ? e.name : 'unknown');
  }
  if (reason !== undefined) console.warn(JSON.stringify({ ...common, level: 'warn', message: 'sending logs to New Relic failed', reason, timestamp: Date.now() }));
}

/* The game's X-Session-Id: kept only when it looks like an id, so a client cannot fill the logs with free text. */
export const sessionIdOf = (request: Request): string | undefined => {
  const id = request.headers.get('x-session-id') ?? '';
  return /^[A-Za-z0-9_-]{8,64}$/.test(id) ? id : undefined;
};
