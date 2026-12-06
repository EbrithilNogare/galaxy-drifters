# §ops — Running the game: deploy, budget, logs, AI access

How the code is built: `docs/architecture.md`. Secrets and sign-in: `docs/security.md`.

**CPU budget: every request under 10 ms, aim for 2 ms.** The free plan stops a request after 10 ms of processor time (waiting for the database or a
fetch does not count). Nothing slow runs on the server: no slow hashing (that is on the device), no save parsing, small JSON only.
- Tests: every endpoint has a test that fails if it starts doing heavy work (for example parsing the save).
- Production is the truth: Cloudflare records the CPU time of every request. After each deploy the smoke test calls every endpoint 50 times,
  then reads the 99th percentile from Cloudflare's analytics API (`workersInvocationsAdaptive`, `cpuTimeP99`). Over 5 ms → the deploy run turns red.
  A daily run does the same for the last 24 hours.
- **Measured** (sign-in prototype on the live Worker, 2026-12-06, then removed): CPU per request at most 2 ms for every endpoint (register, start,
  sign-in, who am I, health); analytics over 148 requests: median 0.78 ms, 99th percentile 3.65 ms, no errors. Time inside the Worker: about 30 ms,
  sign-in 90 ms (database round trips, not CPU). The device hash (PBKDF2, 600 000 rounds) took 70 ms on a desktop browser; a phone is still to measure.
  `wrangler tail --format json` gives `cpuTime` per request; the analytics query works with the current token.

**Free for up to 100 players a day** (each about 40 requests, 15 saves): about 4 000 of 100 000 requests, 1 500 of 100 000 database writes,
a few MB of 5 GB storage, about 4 000 of 200 000 log lines. GitHub Pages and Actions are free for a public repository. Over a limit, requests fail
until midnight UTC and the game keeps playing and saving on the device.

**Deploy (GitHub Actions, on every push to `main`)**
1. `node tools/check.js`, the security guard, game tests, server tests.
2. Build the game with Vite; check that the build has no `window.gd` and no secret; publish it to GitHub Pages.
3. `wrangler d1 migrations apply --remote`, then `wrangler deploy`.
4. Smoke test on production: `/health`, sign in with the test account, save, load, then the CPU check. A failure is a red run on GitHub.

GitHub keeps `CLOUDFLARE_API_TOKEN` and `CLOUDFLARE_ACCOUNT_ID` as Actions secrets, with the same names as the local `.env`, which are the names Wrangler reads.
The token needs only: Workers Scripts edit, D1 edit, Account Analytics read (for the CPU check). The Worker keeps its own secrets, set by the deploy.


## Versions
`X.Y.N`: **X.Y** from the newest git tag `vX.Y`, **N** = commits since that tag. `node tools/version.js` prints it.
- The tagged commit is `X.Y.0`, the next commit `X.Y.1`. To start 0.2: `git tag -a v0.2 -m "…"` and `git push origin v0.2`; the user decides when.
- Only two-part tags count (`v0.2`); others are ignored. `v0.1` sits on the first commit.
- The deploy stamps the version and the commit into the Worker; `/health` shows both, and the smoke test checks the version. The game will show it too.

## Logs: one place, New Relic
Every log line from every part ends in New Relic, so one query finds a problem from the player's tap to the database.

| Field | Values | Notes |
|---|---|---|
| `app` | `galaxy-drifters` | Always |
| `environment` | `prod`, `dev` | `dev` = on a computer (localhost) |
| `platform` | `web`, `app`, `server` | `app` = the store app (Capacitor, later); `server` = the Worker |
| `level` | `debug`, `info`, `warn`, `error` | `debug` never leaves `dev` |
| `message` | short text | What happened, in plain words |
| `sessionId` | random id | One per game start (not the sign-in token). The game sends it to the server as `X-Session-Id`, so the server's lines carry the same id |
| `version` | `0.1.6` | From `tools/version.js` (below), set by the build |
| `commit` | git commit, short | Points to the exact code |
| `userId` | account number | Only when signed in. Never the nickname, email, token or save |
| `timestamp` | milliseconds | |
Optional: `requestId`, `route`, `status`, `ms` (server); `screen`, `fps`, `device` (game).
The types live once in `shared/` and every part uses the same logger, so no line can miss a field.

**How lines get there**
- **Game (web and app):** the New Relic browser agent sends errors, slow frames and our lines (`newrelic.log`, with the fields as custom attributes). It uses the
  **browser key**, which New Relic made to be seen in a page: it can only add browser data.
- **Server:** the Worker collects the lines of one request and sends them in **one** `fetch` to New Relic's Log API after answering (`waitUntil`),
  with the **licence key**. This costs one subrequest and well under 1 ms of CPU; the CPU check (above) proves it. If it ever does not fit,
  the server lines stay in Workers Logs only and Claude reads them there; New Relic keeps the game's lines.
- **Local (`dev`):** the same, with `environment: "dev"`, so Claude debugs on the computer exactly as in production.

**Which key where**
| Key | What it can do | Production | Local |
|---|---|---|---|
| Public (browser) key `NEW_RELIC_PUBLIC_KEY` (`NRJS-…`) | Send browser data only | GitHub `NEW_RELIC_PUBLIC_KEY`, put into the build by Vite | root `.env`, same name |
| Licence key (`…NRAL`) | Send any data to the account | GitHub → Actions **secret**, copied into a Worker secret by the deploy | root `.env` |
| User key (`NRAK-…`), read-only | Query logs (NRQL) | Not used in production | root `.env`, for Claude |

`npm run dev` feeds the one root `.env` to both the game (Vite; only `VITE_…` and `NEW_RELIC_PUBLIC_KEY` reach the page, set by `envPrefix`) and the server (`wrangler dev --env-file`).
The account id and the browser app id are not secret: they go into the game's config once the New Relic app exists.
The licence key never reaches a page; the deploy checks the built files for it. Names and placeholders: `.env.example`.

## AI can run everything (mandatory)
Claude must be able to find, reproduce and fix a problem in production without a person there.
- **Run it locally:** `npm run dev` gives the game and the server with a local database and seeded test accounts (`server/seed.sql`, test values only).
  `.claude/launch.json` starts it, so Claude can open it in its browser.
- **Play it:** dev builds expose `window.gd` (never in a production build; the deploy checks the built files): read the state, send player actions,
  run N ticks fast, load a save, fix the seed. `npm run play <scenario>` plays a scripted run headless (Playwright) and saves screenshots for Claude to look at.
- **See production:** every log line is in New Relic (above). Live server lines also with `wrangler tail`; Workers Logs keep 3 days.
  Claude reads them with the read-only user key (NRQL through New Relic's API), and Cloudflare's analytics with a read-only token.
- **Reproduce:** a player's save can be loaded into the local game (read-only access to production data). The fix goes back only through a commit and the deploy.
