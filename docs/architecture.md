# §tech — Architecture (planned, no code yet)

**The idea:** a small core, data that describes everything in the game, and features that plug in. Adding a ship or a module means adding data.
Adding a mechanic means adding one folder. `node tools/check.js` enforces the rules marked ✓.

## Stack
- **TypeScript** (strict) + **Vite**, **Vitest** for game logic.
- **PixiJS**: 2D sprites on the graphics card, sprites from `assets/sprites/` (PixelLab), nearest-neighbour scaling, one locked pixel size (`HUD.pixel`), no zoom. Parallax layers for depth, additive blending for glow.
- **Hosting:** GitHub Pages serves the built game (public repository, free). The server runs on Cloudflare (below).
- **UI: plain DOM + CSS**, no React ✓. A tiny in-house `signal()` (≈50 lines) + `h()` helper. If UI grows complex: Lit.
- **PWA** (`vite-plugin-pwa`): installable, offline, landscape. **Capacitor** later for the store apps.
- Save: one `SaveStore` interface, with a version number and an upgrade step for old saves. Always saved on the device first; the `cloud-save` feature copies it to the server (below).

## Folders and who may use whom ✓

| Folder | Holds | May import |
|---|---|---|
| `frontend/src/core/` | Loop, world, event bus, save, random numbers, feature loader | `core` |
| `frontend/src/data/` | All lists and numbers. No logic | `data` |
| `frontend/src/ui/` | DOM kit, input, buttons, panels | `core`, `ui` |
| `frontend/src/render/` | PixiJS stage, camera, textures. The only place that imports `pixi.js` | `core`, `data`, `render` |
| `frontend/src/features/<name>/` | One mechanic each | everything above and itself, **never another feature** |
| `frontend/src/main.ts`, `frontend/src/features.config.ts` | Start the game, list the features that are on | everything |

Files in a feature:

| File | Holds | May touch |
|---|---|---|
| `index.ts` ✓ | `defineFeature({ id, deps, install })`: registers the rest | all of the feature |
| `rules.ts`, `system.ts` | Pure logic | `core`, `data`. No `ui`, `render` or `document` ✓ |
| `view.ts` | What the player sees | `ui`, `render` |
| `*.test.ts` ✓ | Tests for the rules | |

Features talk through the **event bus** (`ship.destroyed`, `cargo.sold`…) and shared components. Remove a line in `features.config.ts` → the mechanic is gone and the game still runs.

## How to add things

| New… | Do this |
|---|---|
| Module, ship, mineral, enemy, galaxy | One entry in the data + one picture. If it needs an `if` with its id in the code, the data is missing a field: add the field |
| Contract, boss, story chapter | One entry in the data |
| Mechanic | One folder in `frontend/src/features/`, one line in `features.config.ts`, one entry in `tech.features` |
| Screen | `view.ts` of the feature that owns it, made from `frontend/src/ui/` parts |

## Rules
- Fixed time step (30 Hz), rendering interpolates. Rendering reads the game state, never owns it.
- Random numbers come from `core/random` (seeded), never `Math.random()` ✓. The same seed places the same ores and enemies.
- Numbers about the game live in the data, not in the code.
- At most 300 lines per file ✓. Split before that.
- In M1 `design/gdd-data.js` moves to `frontend/src/data/`, split by topic, and `ship-rules.js` into its features. The design pages then read those, so each number still exists once.

## Repository: two apps
| Folder | What | Runs on |
|---|---|---|
| `frontend/` | The game (Vite, PixiJS, PWA). Code in `frontend/src/`, rules above | The player's browser |
| `server/` | Accounts and cloud saves (below) | Cloudflare |
| `shared/` | Types both use: the save format, the API's requests and answers | Both, imported as `@gd/shared` |
| `design/`, `docs/`, `tools/`, `assets/` | Design mock-ups, documents, checks, pictures | Not shipped (pictures are copied in by the build) |

One `package.json` at the root with npm workspaces. `npm run dev` starts the game and the server together; `npm test` runs every test.
Commits go straight to `main`; the checks and the security guard (`docs/security.md`) are the gate.

## Server: accounts and cloud saves (planned)
**Cloudflare Worker + D1 database** on the **free plan**, all of it code in `server/`. Play on the computer, close it, open it on the phone, same progress.
The game never needs the server to run: without a connection, or with the `cloud-save` feature removed, it plays and saves on the device.

| In `server/` | Holds |
|---|---|
| `src/` | The Worker, TypeScript. Plain `fetch` handler, no framework |
| `migrations/0001_init.sql`… | Database changes, numbered, never edited after they ran |
| `wrangler.jsonc` | Names the Worker, binds the D1 database, logs, the allowed game address. Secrets are never in it |
| `test/` | Vitest in the Workers runtime (`@cloudflare/vitest-pool-workers`), against a local database |

**Tables:** `users` (id, nickname unique ignoring case, email unique, email checked yes/no, client salt, server salt, password check value or empty, Google id or empty, created),
`sessions` (SHA-256 of the token, user, expires), `saves` (user, save, save version, revision, updated), `codes` (hash of an email or reset code, user, kind, tries, expires),
`tries` (account or network address, failed tries, until).

**Endpoints** (how sign-in and tokens work: `docs/security.md`)
| | |
|---|---|
| `POST /auth/register` | nickname, email, client salt, hashed password, Turnstile answer. Emails a 6-digit code |
| `POST /auth/verify` | The code (15 minutes, 5 tries). Until the email is checked the account cannot save to the server |
| `POST /auth/start` | nickname **or** email → the salt for the device's hash |
| `POST /auth/login` | nickname or email, hashed password → bearer token |
| `GET /auth/google`, `/auth/google/callback` | Google sign-in (OpenID Connect, code flow with PKCE). Google has already checked the email. New player: choose a nickname next |
| `POST /auth/forgot`, `/auth/reset` | A code by email, then a new password |
| `POST /auth/logout` | Ends this device's token (or all of them) |
| `GET /save` | The save, its revision and the server's time |
| `PUT /save` | The save and the revision it was based on. Another device saved in between → `409` with the server's copy, and the game asks which one to keep |
| `DELETE /account` | Deletes the player and the save (privacy law: players must be able to). Asks for the password again |
| `GET /health` | Version (git commit) and whether the database answers |

**Rules**
- The game uploads after something important (bought, docked, mission done), every 5 minutes while playing, and when the page is hidden.
- The save travels gzip-compressed (the browser's `CompressionStream`). **The server never parses it**: it checks the size (at most 256 KB) and stores the bytes.
  The game checks the format when it loads. A single-player save needs no more trust than that.
- The lab's offline time and other "while away" clocks use the server's time, not the device's.
- Email (codes) through a free sender with our own domain (open question in `gdd-data.js`).

**CPU budget: every request under 10 ms, aim for 2 ms.** The free plan stops a request after 10 ms of processor time (waiting for the database or a
fetch does not count). Nothing slow runs on the server: no slow hashing (that is on the device), no save parsing, small JSON only.
- Tests: every endpoint has a test that fails if it starts doing heavy work (for example parsing the save).
- Production is the truth: Cloudflare records the CPU time of every request. After each deploy the smoke test calls every endpoint 50 times,
  then reads the 99th percentile from Cloudflare's analytics API (`workersInvocationsAdaptive`, `cpuTimeP99`). Over 5 ms → the deploy run turns red.
  A daily run does the same for the last 24 hours.

**Free for up to 100 players a day** (each about 40 requests, 15 saves): about 4 000 of 100 000 requests, 1 500 of 100 000 database writes,
a few MB of 5 GB storage, about 4 000 of 200 000 log lines. GitHub Pages and Actions are free for a public repository. Over a limit, requests fail
until midnight UTC and the game keeps playing and saving on the device.

**Deploy (GitHub Actions, on every push to `main`)**
1. `node tools/check.js`, the security guard, game tests, server tests.
2. Build the game with Vite; check that the build has no `window.gd` and no secret; publish it to GitHub Pages.
3. `wrangler d1 migrations apply --remote`, then `wrangler deploy`.
4. Smoke test on production: `/health`, sign in with the test account, save, load, then the CPU check. A failure is a red run on GitHub.

GitHub keeps `CLOUDFLARE_API_TOKEN` and `CLOUDFLARE_ACCOUNT_ID`. The Worker keeps its own secrets, set once with `wrangler secret put`.

## AI can run everything (mandatory)
Claude must be able to find, reproduce and fix a problem in production without a person there.
- **Run it locally:** `npm run dev` gives the game and the server with a local database and seeded test accounts (`server/seed.sql`, test values only).
  `.claude/launch.json` starts it, so Claude can open it in its browser.
- **Play it:** dev builds expose `window.gd` (never in a production build; the deploy checks the built files): read the state, send player actions,
  run N ticks fast, load a save, fix the seed. `npm run play <scenario>` plays a scripted run headless (Playwright) and saves screenshots for Claude to look at.
- **See production:** every log line and error carries the version (git commit).
  - Server: Workers Logs (3 days, free). The Worker also sends its log lines to New Relic's log API itself, after answering (`waitUntil`),
    because Cloudflare's export to other services needs the paid plan. Live: `wrangler tail`.
  - Game: the New Relic browser agent sends errors, slow frames and the version from players' browsers.
  - Claude reads both with read-only keys from the root `.env` (NRQL through New Relic's API, Cloudflare's log and analytics API).
- **Reproduce:** a player's save can be loaded into the local game (read-only access to production data). The fix goes back only through a commit and the deploy.
