# §ops — Running the game: deploy, budget, logs, AI access

How the code is built: `docs/architecture.md`. Secrets and sign-in: `docs/security.md`. Below "Live now" and "Runbook" is the plan.

## Live now (2026-12-06)
| Part | State |
|---|---|
| Repository | https://github.com/EbrithilNogare/galaxy-drifters, public, CC BY-NC-ND 4.0, commits straight to `main`, tag `v0.1` on the first commit |
| Worker | `galaxy-drifters` at https://galaxy-drifters.d-3fa.workers.dev (account subdomain `d-3fa`), free plan, Workers Logs on. Only `GET /health` → `{"ok","version","commit"}` |
| Database | D1 `galaxy-drifters`, id `3a50c52b-a1d9-4182-8628-83e50ab3a917`, region EEUR, binding `DB`. Empty: no tables, no applied migrations |
| Worker secrets | None (the prototype's `PEPPER` was deleted) |
| GitHub Actions | `check.yml` on every push (check, guard over all history). `deploy.yml` only when a version tag `vX.Y` is pushed, or when the user runs it by hand on `main` (Actions → Deploy server → Run workflow) |
| GitHub secrets | `CLOUDFLARE_API_TOKEN`, `CLOUDFLARE_ACCOUNT_ID`, `NEW_RELIC_PUBLIC_KEY` |
| Cloudflare token | One token for GitHub and the local `.env`: Workers Editor, Workers Admin, D1 Edit; Account Analytics read works. To lower later (`docs/decisions.md`) |
| Local `.env` | `CLOUDFLARE_API_TOKEN`, `CLOUDFLARE_ACCOUNT_ID`, `NEW_RELIC_PUBLIC_KEY`; `.env.example` lists the same names |
| Web build | GitHub Pages at https://ebrithilnogare.github.io/galaxy-drifters/, published by `build-web.yml`, run by hand |
| Not set up yet | The game (`frontend/`, `shared/`), New Relic sending (keys only), accounts and saves |

`deploy.yml` today: settings present (names only) → checkout with tags → `npm ci` → check → guard `--history` → type-check → migrations
(skipped while `server/migrations/` is empty) → version → `wrangler deploy --var VERSION --var COMMIT` → wait until `/health` shows that version.
A failed deploy writes its first error line as a public annotation.

## Runbook for Claude
- **Load `.env` in bash** (it has Windows line endings; never print values):
  `while IFS='=' read -r k v; do case "$k" in ''|\#*) continue;; esac; export "$k=${v%$'\r'}"; done < .env`
- **Run locally:** `.claude/launch.json` → `server` (Wrangler dev on 8787, local D1 in `server/.wrangler/`) and `design-doc` (127.0.0.1:8765).
  Local secrets go in `server/.dev.vars` (ignored). Local tables: `npx wrangler d1 migrations apply DB --local` in `server/`.
- **Live:** `curl https://galaxy-drifters.d-3fa.workers.dev/health`. Per-request CPU and wall time: `npx wrangler tail --format json` (fields `cpuTime`, `wallTime`).
  CPU percentiles: GraphQL `https://api.cloudflare.com/client/v4/graphql`, `workersInvocationsAdaptive` filtered by `scriptName`, `quantiles { cpuTimeP50 cpuTimeP99 }` in µs.
  Database: `npx wrangler d1 execute DB --remote --command "…"` (read-only queries; changes only through migrations and the deploy).
- **GitHub runs without signing in** (public repository): `api.github.com/repos/EbrithilNogare/galaxy-drifters/actions/runs?head_sha=…`, then `…/runs/<id>/jobs`
  for the failed step and `…/check-runs/<job id>/annotations` for its error. Full logs need a signed-in user.
- **Secrets:** `… | npx wrangler secret put NAME` with the value piped from a generator, never typed or shown; `wrangler secret list` to check.
- **Traps we hit:** a literal carriage return inside a workflow makes GitHub reject the file (escape it as `\r`); `wrangler d1 create` needs D1 permission
  on the token; GitHub secrets must be under Actions (the workflow reads secrets or variables); Python's `http.server` serves every network
  unless `--bind 127.0.0.1`; `wrangler d1 create` answers "no" to its own question in a script, so the id goes into `wrangler.jsonc` by hand.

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

**Deploy, planned in full** (what runs today: "Live now" above)
1. `node tools/check.js`, the security guard, game tests, server tests.
2. Build the game with Vite; check that the build has no `window.gd` and no secret; publish it to GitHub Pages.
3. `wrangler d1 migrations apply --remote`, then `wrangler deploy`.
4. Smoke test on production: `/health`, sign in with the test account, save, load, then the CPU check. A failure is a red run on GitHub.

GitHub keeps `CLOUDFLARE_API_TOKEN` and `CLOUDFLARE_ACCOUNT_ID` as Actions secrets, with the same names as the local `.env`, which are the names Wrangler reads.
The token should need only: Workers Scripts edit, D1 edit, Account Analytics read (for the CPU check). The Worker keeps its own secrets, set by the deploy.


## Versions
`X.Y.N`: **X.Y** from the newest git tag `vX.Y`, **N** = commits since that tag. `node tools/version.js` prints it.
- The tagged commit is `X.Y.0`, the next commit `X.Y.1`. To start 0.2: `git tag -a v0.2 -m "…"` and `git push origin v0.2`; the user decides when. Pushing the tag deploys the server. Then update the two `v0.1` badges in `README.md` (the tag name, and its time in seconds: `git log -1 --format=%ct vX.Y`).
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
