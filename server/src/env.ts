/* What the Worker gets from Cloudflare: bindings from wrangler.jsonc, and the values the deploy sets. */
export interface Env {
  DB: D1Database;
  RL_IP: RateLimit; // saves per network address, wrangler.jsonc → ratelimits
  RL_KEY: RateLimit; // saves per device key (its hash), wrangler.jsonc → ratelimits
  ALLOWED_ORIGINS: string; // comma separated game addresses, e.g. https://ebrithilnogare.github.io; "http://127.0.0.1:*" = any port (local development only, in .dev.vars)
  NEW_GUEST_DB_LIMIT_BYTES: string; // above this database size new guests are refused (existing ones keep saving); D1's hard limit is 500 MB
  NEW_RELIC_LICENSE_KEY?: string; // Worker secret (the deploy copies it from GitHub, docs/security.md). Not set: server lines stay in Workers Logs
  NEW_RELIC_LOG_URL?: string; // tests only (a local receiver); production never sets it: the default is New Relic's EU Log API
  VERSION: string; // 0.1.6 from tools/version.js, set by the deploy
  COMMIT: string; // the short id of the built change, set by the deploy
}
