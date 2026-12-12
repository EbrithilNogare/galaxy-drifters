/* What the Worker gets from Cloudflare: bindings from wrangler.jsonc, and the values the deploy sets. */
export interface Env {
  DB: D1Database;
  RL_IP: RateLimit; // saves per network address, wrangler.jsonc → ratelimits
  RL_KEY: RateLimit; // saves per device key (its hash) or per account (u:<id>), wrangler.jsonc → ratelimits
  RL_AUTH: RateLimit; // register, login, password change and account delete per network address, wrangler.jsonc → ratelimits
  ALLOWED_ORIGINS: string; // comma separated game addresses, e.g. https://ebrithilnogare.github.io; "http://127.0.0.1:*" = any port (local development only, in .dev.vars)
  NEW_GUEST_DB_LIMIT_BYTES: string; // above this database size new guests and new account saves are refused (existing ones keep saving); D1's hard limit is 500 MB
  PEPPER?: string; // Worker secret (the deploy copies it from GitHub, docs/security.md), at least 32 characters. Missing or shorter: accounts are closed (503)
  TURNSTILE_SECRET?: string; // Worker secret for Cloudflare Turnstile's siteverify (docs/security.md). Missing: accounts are closed (503)
  TURNSTILE_VERIFY_URL?: string; // tests only (a local stand-in); used only when its host is 127.0.0.1 or localhost, else Cloudflare's siteverify (http.ts → localOverride)
  NEW_RELIC_PUBLIC_KEY?: string; // the New Relic browser key (NRJS-…), a Worker secret the deploy copies from GitHub (docs/security.md); never in a line. Not set: server lines stay in Workers Logs
  NEW_RELIC_LOG_URL?: string; // tests only (a local receiver; replaces the base URL, the key stays in the query); used only when its host is 127.0.0.1 or localhost, else New Relic's EU browser logs endpoint
  VERSION: string; // 0.1.6 from tools/version.js, set by the deploy
  COMMIT: string; // the short id of the built change, set by the deploy
}
