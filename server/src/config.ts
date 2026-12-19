/* GET /config: the balance numbers of data/, so the game can change them without a new build (task remote-config, docs/architecture.md → Data).
   Public and read-only: the same files are in the public repository, nothing here is secret, no database is touched. The numbers are built into the Worker at deploy time
   (src/config.gen.ts, written by gen-config.cjs); changing a number live is a deploy (docs/operations.md → Change a number live).
   Body: { "version": content hash of data/, "release": the Worker's own version (0.1.N), "data": { topic: the text of data/<topic>.json } }, the form the game's own bake of data/ has.
   The game ignores a config whose release is older than its build, so a new build always wins over an old server. */
import { CONFIG_DATA, CONFIG_HASH } from './config.gen';
import type { Env } from './env';
import { json, type Done } from './http';

const CACHE = 'public, max-age=300'; // a restart within five minutes asks no one; a change reaches players within about that

let cached: { release: string; body: unknown } | null = null; // the answer for this isolate's release, made once

/* If-None-Match: a list of entity tags (weak ones count too: an edge may weaken ours while compressing), or "*". */
function matches(header: string | null, etag: string): boolean {
  if (header === null) return false;
  return header.split(',').some(part => {
    const tag = part.trim();
    return tag === '*' || tag === etag || tag === `W/${etag}`;
  });
}

export async function getConfig(request: Request, env: Env): Promise<Done> {
  const etag = `"${CONFIG_HASH}.${env.VERSION}"`; // the numbers and the release: either changing makes a new answer
  const headers = { etag, 'cache-control': CACHE };
  if (matches(request.headers.get('if-none-match'), etag))
    return { response: new Response(null, { status: 304, headers: { ...headers, 'x-content-type-options': 'nosniff' } }), message: 'config not modified' };
  if (cached === null || cached.release !== env.VERSION) cached = { release: env.VERSION, body: { version: CONFIG_HASH, release: env.VERSION, data: CONFIG_DATA } };
  return { response: json(cached.body, 200, headers), message: 'config' };
}
