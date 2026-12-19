# §ops — Running the game: sessions, pipelines, deploy, budget, logs, AI access

How the code is built: `docs/architecture.md`. Tests: `docs/testing.md`. Secrets and sign-in: `docs/security.md`. Below "Live now" and "Runbook" is the plan.

## Two kinds of AI session
- **PC session:** Claude Code on the user's Windows PC, with Unity 6.7 LTS from Unity Hub (licence active), node 22, git, the .NET SDK 10 and Playwright's Chromium (`npx playwright install chromium`).
  About half the work is here. Every tool is a node script, so no bash-only commands in npm scripts or Claude hooks.
- **Cloud session:** no Unity, ever. Sim, data, server, tools, docs and design. Environment `galaxy-drifters env`: Ubuntu, unrestricted network, node 22, Playwright + Chromium and `gh` pre-installed;
  its setup script is to be saved in the cloud environment as `bash tools/cloud-setup.sh` (untested on Linux so far; it installs the .NET SDK 10 with `apt-get install -y dotnet-sdk-10.0`, `npm ci`, Playwright's Chromium, a first dotnet build). A cloud session may touch View code a little; new files under `game/Assets` get their `.meta` from the hook (`game/CLAUDE.md`).
  GitHub's Unity check catches its other mistakes.
- A board task that needs Unity has `[PC]` at the start of its note. **A red Unity check on GitHub is fixed first by the next PC session.**
- No PC session for long → cloud tasks go on; if it becomes a habit, ask the user about the licence in cloud sessions (the editor download works there).

## `tools/unity.js` (PC sessions)
`node tools/unity.js <command>`; it finds the editor from `game/ProjectSettings/ProjectVersion.txt` (Hub's folder, or `UNITY_EXE`), runs it in batch mode, prints the errors of its log (`out/unity/<command>.log`) and exits with Unity's code.

| Command | Does |
|---|---|
| `compile` | Open the project, import and compile |
| `test [editmode\|playmode]` | Unity's tests (default editmode), results in `out/unity/tests.xml` |
| `shot` | A picture of the Boot scene drawn by the editor: `out/unity/boot.png` |
| `build-web-dev` | Dev web build into `out/build/web` (play it with `tools/play.js`) |
| `build-web` | Release web build (gzip) into `out/build/web`. Both web commands pass `-buildTarget WebGL`: `Build.Web` needs WebGL as the active target |
| `build-android` | APK into `out/build/android` |
| `run <Namespace.Class.Method>` | An Editor method, e.g. `GD.EditorTools.ProjectSetup.Run` |

Unity locks a project it has open: if the editor is open the tool says so, and the AI asks the user to close it. Never run two Unity commands at once. This table is the one list of the commands.
`npm run unity` (and `sim`, `play`, `ci:*`) as the command index come with later tasks; today call the node scripts.

## Workflows (GitHub's own machines; each file starts with a comment saying why it exists)
| Workflow | When | What |
|---|---|---|
| `check.yml` | every push | `node tools/check.js` and the guard over all history |
| `unity-check.yml` | push touching `game/` or `data/` | GameCI test runner: import, compile, tests, then fails if Unity rewrote a tracked file. No build, about 10–15 min |
| `build-web.yml` | every push to `main` that touches `game/`; by hand | GameCI builder: release web build → GitHub Pages (each finished task is deployed, decision 2026-12-10). Input `dev`: dev build as an artifact only, never on Pages. Sizes in the run summary |
| `build-android.yml` | **by hand, the user** | Android APK (debug signing) as an artifact; `versionCode` = commit count |
| `build-ios.yml` | **by hand, the user** | GameCI makes the Xcode project on Ubuntu, `xcodebuild` without signing on GitHub's macOS machine (free for a public repository) |
| `deploy-server.yml` | tag `vX.Y`; by hand | Deploys the server: migrations, Worker secrets from GitHub, deploy, smoke test (`tools/smoke.js`); the Worker then serves `data/` at `GET /config` |

A release run (`build-web` without `dev`) publishes to Pages: a push to `main` that touches `game/` starts one; by hand, **the user starts it**. The AI may start dev runs (`node tools/ci.js start build-web.yml -f dev=true`) and read their summaries. Waiting for runs goes through `tools/ci.js` only: the GitHub API allows 5,000 calls an hour for all sessions and agents together, and a polling loop used it all up (2026-12-10).
**GameCI:** `game-ci/unity-test-runner` and `unity-builder`, pinned by hash. Image pins: `docs/dependencies.md`. `game/Library` is cached (`actions/cache`, one entry per run, restored from the newest one: see "Build speed and size").
The Unity image is big and the machine has about 14 GB free, so the first step frees disk space.
**Licence:** the free Personal licence is the secrets `UNITY_LICENSE` (the contents of the PC's `Unity_lic.ulf` after Hub activation), `UNITY_EMAIL`, `UNITY_PASSWORD`; only the Unity workflows read them (`docs/security.md`).
When GameCI reports an expired licence: the user activates again in Unity Hub and updates `UNITY_LICENSE`. If GameCI cannot use the Personal licence at all: ask the user (self-hosted runner on the PC, or a Pro seat).

## GitHub Pages: the web build
`https://ebrithilnogare.github.io/galaxy-drifters/`, source "GitHub Actions". **Compression: gzip only, with Unity's decompression fallback** (decided 2026-12-09, reasons in `docs/decisions.md`).
Size and start time rules: `docs/quality.md`. The page's Content-Security-Policy: `docs/security.md`.

## Build speed and size (task build-fast, measured 2026-12-10 on the PC, one run each, about ±10 %)
Release web build, Bee cache deleted before each run (`Build WebGL` seconds from Unity; gzip bytes of `Build/`, the whole download). Each row adds one setting to the rows above it.
| Setting | Build | Download | What it does |
|---|---:|---:|---|
| Before (template packages, default stripping, "BuildTimes") | 174 s | 13.84 MB | |
| Drop unused packages (`docs/dependencies.md`) | 165 s | 13.70 MB | −0.14 MB code, fewer assemblies to import; no change in build time |
| WebGL code optimization **DiskSize** (`Build.cs`, release) | 169 s | 12.67 MB | −1.0 MB wasm at the same build time. **Release uses it** |
| DiskSize**LTO** instead | 316 s | 12.83 MB | link-time optimization: twice the build time and bigger than DiskSize here. Not used |
| Managed stripping **Medium** | 138 s | 11.29 MB | −1.4 MB, faster build |
| Managed stripping **High** (`ProjectSetup`, all three players) | 147 s | 10.88 MB | −0.4 MB more than Medium, same build time. **Used**; a `link.xml` was not needed (glTFast and the Input System load; Debug menu shows ships and rocks) |
| IL2CPP code generation **OptimizeSize** (`ProjectSetup`, web only) | 89 s | 9.59 MB | −1.3 MB and a much faster C++ step; some runtime speed is traded away (not measured). Android and iOS keep OptimizeSpeed |
Dev build (`-dev`, `Build.cs` uses code optimization **BuildTimes**, no gzip): cold build 127 s → 79 s, `web.wasm` 81 MB → 42 MB, whole download 91 MB → 49 MB; a run with nothing changed takes about 11 s (Bee's cache).
**Newtonsoft's cost (measured 2026-12-10, task unity-shell, release, gzip):** 9.59 MB → 11.80 MB (data 2.92 → 3.51, wasm 6.55 → 8.17) came with task sim-core, which installed `com.unity.nuget.newtonsoft-json`, before any game code called it. Today's game is 11.80 MB too, and so is the same code with the data load cut out: the cost is the package being installed (after stripping High `Newtonsoft.Json` 0.4 MB, `System.Xml` 1.0 MB, `System.Data` 0.6 MB stay, unpacked; its own `link.xml` keeps 25 `System.ComponentModel` converters), not our use. First load (`tools/play.js`, localhost, to a calm picture): GPU phone 1.27 s, desktop 0.70 s (without the data load 1.21, 0.67 s); SwiftShader 2.4, 2.0 s. **Trimming it (task json-reader, same day):** the package's `link.xml` is not even passed to the linker (UnityLinker's command line lists only Unity's and our own link files), so an embedded copy without it changed nothing (wasm byte for byte the same); a build whose code used only `JArray.Parse` (no serializer) was still 11.67 MB (`System.Xml` and `System.Data` stay, `Newtonsoft.Json` 0.38 MB unpacked): +2.2 MB whatever we call. So it was replaced by our own JSON reader (`GD.Data.Json`): release gzip 9.60 MB (data 2.93, wasm 6.55, framework 0.07; 9,601,657 bytes with the loader, after the float writer was made runtime-independent), first load GPU phone 1.18 s, desktop 0.64 s; SwiftShader 2.5, 1.6 s. On a real Android phone (the user, 2026-12-18, live Pages build): about 2 s to download and 1 s to load until the ship shows; iPhone not measured yet.
Already at the cheapest value, so unchanged: exception support "explicitly thrown only", debug symbols off, `stripEngineCode` on. The editor user setting for code optimization is not tracked, so `Build.cs` sets it on every web build.
**GitHub:** the build step is the Docker image pull (about 3 min, cannot be cached) plus Unity. Unity's C++ step needs `Library/Bee`: with it 98 s (run 48421495364), without a usable one 354 s (run 48426604557, though the cache was "hit": its Bee was not reusable; cause not found).
The old key hashed `Assets/**`, so an asset change used the older-cache fallback and an unchanged hash restored an old entry without ever saving a newer one. The key is now `library-<kind>-<hash of ProjectVersion.txt>-<commit>` with the restore key
`library-<kind>-<hash of ProjectVersion.txt>-`: every run starts from the newest Library of the same Unity version and saves its own (about 580 MB each; GitHub drops the oldest at 10 GB). The first run after the change starts cold. Effect on GitHub times: not measured yet (a workflow run is the orchestrator's).

## Live now (2026-12-10; web build 2026-12-12)
| Part | State |
|---|---|
| Repository | https://github.com/EbrithilNogare/galaxy-drifters, public, CC BY-NC-ND 4.0, commits straight to `main`, tag `v0.1` on the first commit |
| Worker | `galaxy-drifters` at https://galaxy-drifters.d-3fa.workers.dev (account subdomain `d-3fa`), free plan, Workers Logs on. Live: `GET /health` → `{"ok","version","commit"}`. Written, **not deployed yet** (the next tag `vX.Y` does it): the guest save, accounts and the account save (`docs/architecture.md`) |
| Database | D1 `galaxy-drifters`, id `3a50c52b-a1d9-4182-8628-83e50ab3a917`, region EEUR, binding `DB`. Empty: no tables, no applied migrations; `0001_guests.sql` and `0002_accounts.sql` are applied by the next deploy |
| Worker secrets | None yet. `NEW_RELIC_PUBLIC_KEY` is set by the deploy once the GitHub secret (or variable) of that name is there. `PEPPER` is not set yet: until it is, accounts answer `503 accounts_closed` |
| GitHub secrets | `CLOUDFLARE_API_TOKEN`, `CLOUDFLARE_ACCOUNT_ID`, `NEW_RELIC_PUBLIC_KEY`, `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` |
| Cloudflare token | One token for GitHub and the local `.env`: Workers Editor, Workers Admin, D1 Edit; Account Analytics read works. To lower later |
| Local `.env` | `CLOUDFLARE_API_TOKEN`, `CLOUDFLARE_ACCOUNT_ID`, `NEW_RELIC_PUBLIC_KEY`; `.env.example` lists the same names |
| Web build | On Pages, from `build-web.yml` on every push to `main` that touches `game/`: the first slice (fly, mine, fight, trade, fit, levels, lab) |
| Not set up yet | New Relic in the web game: written, not seen working until a build has the GitHub secret (task `nr-web`); accounts (written, not deployed: needs the GitHub secret `PEPPER`, which the deploy copies, and the account screen in the game); the guest save is written, not deployed |

`deploy-server.yml`: settings present (names only) → checkout with tags → `npm ci` → check → guard `--history` → type-check → migrations (`wrangler d1 migrations apply DB --remote`, before the new code goes live; skipped while `server/migrations/` is empty; every migration must therefore work with the code that is still live: add first, remove later)
→ version → the Worker secrets from GitHub (each only when set) → `wrangler deploy --var VERSION --var COMMIT` → smoke test (`tools/smoke.js`, below). The Worker also runs once a day at 03:17 UTC (`server/src/cron.ts`). A failed deploy writes its first error line as a public annotation.

## Runbook for Claude
- **Load `.env` in bash** (Windows line endings; never print values):
  `while IFS='=' read -r k v; do case "$k" in ''|\#*) continue;; esac; export "$k=${v%$'\r'}"; done < .env`
- **Run locally:** `.claude/launch.json` → `server` (Wrangler dev on 8787, local D1 in `server/.wrangler/`) and `design-doc` (127.0.0.1:8765). Local secrets in `server/.dev.vars` (ignored).
  Local tables: `npx wrangler d1 migrations apply DB --local` in `server/`. A game on localhost needs its address allowed: copy `server/.dev.vars.example` to `server/.dev.vars` (`http://127.0.0.1:*`). After a change to `server/migrations/`: `node tools/db.js`. Tests: `npm run test -w server` (also in `node tools/check.js`; `npm ci` once).
- **Live:** `curl https://galaxy-drifters.d-3fa.workers.dev/health`. CPU and wall time per request: `npx wrangler tail --format json` (`cpuTime`, `wallTime`).
  CPU percentiles: GraphQL `https://api.cloudflare.com/client/v4/graphql`, `workersInvocationsAdaptive` by `scriptName`, `quantiles { cpuTimeP50 cpuTimeP99 }` in µs.
  Database: `npx wrangler d1 execute DB --remote --command "…"` (read-only queries; changes only through migrations and the deploy).
- **GitHub runs without signing in** (public repository): `api.github.com/repos/EbrithilNogare/galaxy-drifters/actions/runs?head_sha=…`, then `…/runs/<id>/jobs`
  and `…/check-runs/<job id>/annotations`. Full logs need `gh` signed in (`gh run view --log-failed`, `gh run download`).
- **Secrets:** `… | npx wrangler secret put NAME` with the value piped from a generator, never typed or shown; `wrangler secret list` to check.
- **Traps:** a literal carriage return inside a workflow makes GitHub reject the file (escape it as `\r`); `wrangler d1 create` needs D1 permission on the token and answers "no"
  to its own question in a script, so the id goes into `wrangler.jsonc` by hand; GitHub secrets must be under Actions; Python's `http.server` serves every network unless `--bind 127.0.0.1`.

**CPU budget: every request under 10 ms, aim for 2 ms.** The free plan stops a request after 10 ms of processor time (waiting does not count). Nothing slow on the server:
password hashing sized to fit (`docs/security.md` has the one description), no save parsing, small JSON only. Every endpoint has a test that fails if it starts heavy work.
No load test runs against the live server (decision 2026-12-12): the CPU of the routes is held by the Worker tests and read by hand from Cloudflare's analytics (`cpuTimeP99`, the runbook below). The bcrypt routes (register, login, password change, account delete) have a p99 close to 10 ms by design (below); over 10 ms is a known problem to fix.
**Measured** (bcryptjs cost 5, node 22, cloud session, 2026-12-12). Warm isolate, 200 runs: one hash or one compare p50 2.5 ms, p99 about 5 ms; hash + compare (password change; account delete runs one compare) p50 5.2 ms, p99 9–11 ms. Cold isolate, 20 fresh processes: without warm-up the first hash costs p50 13 ms, p95 19 ms (over the limit), so `password.ts` runs one compare when the isolate starts (12–13 ms of start-up time, not request time); after it the first hash is p50 5 ms, p95 7.6 ms, and hash + compare p50 5.2 ms, worst 7–13 ms. Login and register do one bcrypt run each. Measure live after the deploy.

**Free for up to 100 players a day** (each about 40 requests, 15 saves): about 4 000 of 100 000 requests, 1 500 of 100 000 database writes, a few MB of 5 GB, about 4 000 of 200 000 log lines.
GitHub Pages and Actions are free for a public repository. Over a limit, requests fail until midnight UTC and the game keeps playing and saving on the device.

**Deploy:** (1) `node tools/check.js`, the guard, tests. (2) The web game is not part of it: `build-web` publishes it (on a push to `main` that touches `game/`, or by hand). (3) `wrangler d1 migrations apply --remote`, the Worker secrets `NEW_RELIC_PUBLIC_KEY`, `PEPPER` from the GitHub secrets of the same names (each skipped when not set; the pepper must never change once accounts exist; the step also deletes the old `TURNSTILE_SECRET` from the Worker, harmless when gone), then `wrangler deploy`. (4) Smoke test on production in two steps, `node tools/smoke.js wait|routes <url> [version]` (also by hand against the local dev server): `wait` asks `/health` every second and returns when the version has answered 3 times in a row (at most 60 s, then red); `routes` calls each kind of route once: guest save PUT, GET, DELETE with a throwaway key (nothing left behind); `/auth/me` with a made-up token; register with an invalid nickname ("no spaces allowed": `400 bad_nickname`, or 503 while accounts are closed; it never makes an account); CORS from the game and from elsewhere. No bulk calls and no CPU phase (decision 2026-12-12). No test account (8 new accounts per address a day, and nothing may be left behind), so sign-in is proven by `npm run test -w server`. A failure is a red run. The deploy token needs Workers Scripts edit and D1 edit.
**Change a number live:** edit `data/`, run `node server/gen-config.cjs` (the Worker has its own copy, `server/src/config.gen.ts`; `node tools/check.js` fails when it is old), `node tools/balance.js`, commit, then deploy the Worker by its usual tag or by hand (`deploy-server.yml`). Each player fetches it in the background at their next start (browser cache five minutes) and runs it from the start after that; no game build. Only values change: a new id, field or topic needs a game build, and a Worker that already has one is ignored by older builds until they are replaced (a build newer than the Worker ignores the Worker). `/config` shows what is live; the Debug menu shows what a player runs.

## Versions
`X.Y.N`: **X.Y** from the newest git tag `vX.Y`, **N** = commits since that tag. `node tools/version.js` prints it. Android `versionCode` and the iOS build number are the commit count.
- To start 0.2: `git tag -a v0.2 -m "…"` and `git push origin v0.2`; the user decides when. Pushing the tag deploys the server. Then update the two `v0.1` badges in `README.md` (the tag name, and its time in seconds: `git log -1 --format=%ct vX.Y`).
- Only two-part tags count. The deploy stamps version and commit into the Worker (`/health`); the game shows them too: every Unity build (`tools/unity.js`, and GitHub's builds through `-buildCommit` in `customParameters`) gets `-buildVersion` and `-buildCommit` from `tools/version.js`, `Build.cs` writes them (and the New Relic browser key, below) to a temporary `Resources/BuildInfo.txt` (deleted after the build), the `game_ready` log line carries `version=` and `commit=`, and the Debug panel shows `v0.1.N · abc1234`. In the editor both are `dev`. A check keeps `tools/version.js` the only place that reads the tags.

## Logs: one place, New Relic
Every log line from every part ends in New Relic, so one query finds a problem from the player's tap to the database.

| Field | Values | Notes |
|---|---|---|
| `app` | `galaxy-drifters` | Always |
| `environment` | `prod`, `dev` | `dev` = the editor, a development build, or a page on localhost |
| `platform` | `web`, `app`, `server` | `app` = the Android or iOS build; `server` = the Worker |
| `level` | `debug`, `info`, `warn`, `error` | `debug` never leaves the device (console only) |
| `message` | short text | What happened, in plain words |
| `sessionId` | random id | One per game start (not the sign-in token); the game sends it as `X-Session-Id` so server lines carry it |
| `version`, `commit` | `0.1.6`, short hash | From `tools/version.js`, set by the build |
| `userId` | account number | Only when signed in. Never the nickname, email, token or save |
| `timestamp` | milliseconds | |
Optional: `requestId`, `route`, `status`, `ms` (server); `stack` (server error lines only: the frames, never the message line, at most 2000 characters; the deploy uploads source maps, so Workers Logs show the TypeScript line); `screen`, `fps`, `device` (game). This table is the one home of the fields; the C# logger and the Worker's logger both follow it.

- **Web (and the apps for now):** the game sends its own lines, like the server: no browser agent, no SDK, no `.jslib`. `LogService` (`Core/View/Logs/`) starts before the first scene, listens to `Application.logMessageReceived` (`Debug.Log` → `info`, `LogWarning` → `warn`, `LogError`, asserts and exceptions → `error` with the stack frames; an exception line holds its type, never its message) and posts with `UnityWebRequest` to the endpoint below, in the same body as the Worker.   The rules are engine-free code with tests in `Core/Logs/`: `LogLine` (only the fields above plus `reason`, `count`, `bytes`; message at most 200 characters, so no key, token, save or password can enter a line), `LogBatch` (the body), `LogOutbox`.
  **Levels per build:** release (`prod`) sends `warn` and `error`, dev also `info`, `debug` never (so `game_ready`, an `info` line, comes from dev builds only). **Batches:** at 20 lines, 10 s after the first waiting line, at once after an `error`, and when the page loses focus, pauses or quits; one sender at a time (`Update` looks at it, no coroutine), 10 s timeout, one try; at most 100 lines a minute, later ones are dropped and counted in one `warn` line `log lines dropped` with `count` in the next batch. **Request:** `POST` to the Worker's endpoint with `content-type: text/plain` and no other header (a CORS "simple request": no preflight); a failed send is dropped silently (logging it would loop). **Key:** `BuildInfo.NewRelicKey` (below); none (editor, local builds) → nothing is sent. `LogService.SessionId` is the `sessionId` (new per game start); the cloud save sends it as `X-Session-Id`.
- **Mobile:** the New Relic Unity agent (Android and iOS only, crashes) comes with the first store release.
- **Server:** `server/src/log.ts`: one logger per request (and per daily run) collects the lines; after the answer they go to the console (Workers Logs) and, only when the Worker secret `NEW_RELIC_PUBLIC_KEY` (the browser key, as the web game uses; no licence key) is set, in **one** `fetch` per request (`waitUntil`, `content-type: text/plain`, five seconds at most, never retried)
  to the browser agent's raw logs endpoint `https://bam.eu01.nr-data.net/browser/logs?browser_monitoring_key=<key>`; only `info`, `warn` and `error` lines, each with its `level`; a failed send writes one console warning with the status or error name. Lines hold only the fields above plus `bytes`, `count` and a short `reason` code. If it ever does not fit the CPU budget, server lines stay in Workers Logs only.

| Key | What it can do | Production | Local |
|---|---|---|---|
| Public (browser) key `NEW_RELIC_PUBLIC_KEY` (`NRJS-…`, `NRBR-…`, or `…NRJB` from the API keys page) | Send browser data only (the game's and the server's log lines) | GitHub `NEW_RELIC_PUBLIC_KEY`: `build-web.yml` passes it to Unity as `-nrKey` in `customParameters` (unity-builder gives Unity only its own fixed list of environment variables, so a step `env` would not arrive; a secret, so GitHub masks it); `Build.cs` writes it as the third field of the temporary `Resources/BuildInfo.txt`. The deploy copies it into a Worker secret | root `.env`, same name (a build on the PC reads the variable too) |
| Licence key (`…NRAL`) | Send any data to the account | Not used | Not used |
| User key (`NRAK-…`), read-only | Query logs (NRQL) | Not used in production | `.env` on the PC; in cloud sessions a network secret (`request_credential`, host `api.newrelic.com`, header `API-Key`) |

The licence key is not used anywhere; the release build is still scanned for it, and for the user key. The scan lets the browser key through (the build must hold it); the repository guard still refuses it in a commit. Names and placeholders: `.env.example`. The runbook's NRQL queries (errors by version, server CPU) are added in task `nr-web`; `game_ready` is an `info` line, so it reaches New Relic from dev builds only.

## AI can run everything (mandatory)
Claude must be able to find, reproduce and fix a problem in production without a person there.
- **Run it:** the server with `.claude/launch.json`; the game as a dev web build (`node tools/unity.js build-web-dev`, PC session) or the `dev` artifact of `build-web` (cloud session).
- **Play it:** dev builds expose the TestBridge (never a release build; the build is scanned): state, commands, N ticks fast, scenarios, screenshots (`docs/testing.md`).
- **See production:** every log line is in New Relic. Live server lines also with `wrangler tail`; Workers Logs keep 3 days. Claude reads with the read-only user key and a read-only Cloudflare token.
- **Reproduce:** a player's save can be loaded into the local game. The fix goes back only through a commit and the deploy.
- **Later:** alert policies (error rate, 5xx) mailed to the user once there are players; a privacy policy and the store data-safety forms before the first public or store release; D1 Time Travel in the runbook for restores (M6, accounts); `knip` for unused server exports when the server grows with accounts; a scan for unused art assets once `_Game/Art` passes about 50 files (card `unused-assets`).
