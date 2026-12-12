/* Cloudflare Turnstile (free bot check) on register and login: the game sends the widget's answer as "turnstile", the server asks siteverify once, 3 s at most. */
import type { Env } from './env';
import { ApiError, localOverride } from './http';

const SITEVERIFY_URL = 'https://challenges.cloudflare.com/turnstile/v0/siteverify';
const MAX_ANSWER = 2048; // Cloudflare's answers are far shorter

export async function verifyTurnstile(env: Env, secret: string, answer: unknown, request: Request): Promise<void> {
  const failed = () => new ApiError(400, 'turnstile_failed', 'The robot check did not pass. Solve it again, then send the form again.');
  if (typeof answer !== 'string' || answer.length === 0 || answer.length > MAX_ANSWER) throw failed();
  const form = new URLSearchParams({ secret, response: answer });
  const ip = request.headers.get('cf-connecting-ip');
  if (ip) form.set('remoteip', ip);
  let success = false;
  try {
    const res = await fetch(localOverride(env.TURNSTILE_VERIFY_URL, SITEVERIFY_URL), { method: 'POST', body: form, signal: AbortSignal.timeout(3000) });
    if (!res.ok) throw new Error('status');
    success = ((await res.json()) as { success?: unknown }).success === true;
  } catch {
    throw new ApiError(503, 'try_later', 'The robot check cannot be reached right now. Wait a minute, then try again.', { 'retry-after': '60' });
  }
  if (!success) throw failed();
}
