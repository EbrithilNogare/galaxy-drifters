# Security

The repository is public: anyone can read every line. So no secret is ever committed, and no code takes a shortcut that opens a hole.
Security comes first, even before speed of development.

## The guard (`tools/guard.js`)
- **Before every commit** (`.githooks/pre-commit`) it checks what is staged, after the quick checks (`node tools/check.js --fast`). Switch it on once per clone: `git config core.hooksPath .githooks`.
  `node tools/check.js` fails while it is off. Never skip it with `--no-verify`.
- **On every push** GitHub runs it on every file and on every line in the history, so a skipped hook is still caught.
- It stops:
  - **Secret files:** `.env`, `.dev.vars`, keys and certificates, credential JSON, `.npmrc`, local settings, database copies, `.wrangler/`, logs.
    Copies named `*.example` with placeholders are fine.
  - **Secrets by their shape:** private keys, GitHub, Google, New Relic, AWS, Slack, Stripe and Resend keys, JWTs, passwords inside URLs,
    and any long value given to a name like `password`, `token`, `apiKey`, `secret`.
  - **Big files:** over 5 MB.
  - **Unsafe shortcuts** in `server/` code and the game's web code (`.jslib` bridges, the WebGL template): `eval`, HTML from text (`innerHTML`), SQL built from text, `Access-Control-Allow-Origin: *`,
    switched-off HTTPS checks, secrets in `console.*`, a token, password, secret or device key in `localStorage`, `Math.random`, `debugger`.
    A real exception needs `guard:allow <reason>` on that line; the reason is read in review. Secrets have no exception.
  - **For the Unity project**: secret files `*.keystore`, `*.jks`, `*.p12`, `*.p8`, `*.mobileprovision`, `*.ulf`, `*.alf` (Unity licence files); and in every `.cs` file of `game/`:
    - no certificate bypass (`certificateHandler`, `CertificateHandler` subclasses, `ServerCertificateValidationCallback`), no `BinaryFormatter` (or its unsafe kin), no token, password, secret or device key in `PlayerPrefs` outside `SessionStore`, no `Debug.Log` of secrets.
      Each rule has a bad sample in `tools/check/security.js` or `tools/check/game.js`; the rules read one line at a time.
    - The Sim's bans of `docs/architecture.md` (threads, file IO, `DateTime.Now`, unseeded random, mutable statics, reflection) are a check, not the guard: `tools/check/sim.js`.
  - **The web build** is scanned by `tools/check/release.js` (a step of `build-web.yml`, and by hand after a local `tools/unity.js build-web`): the guard's secret patterns (the New Relic licence key among them)
    over every file, unpacked; a release must not contain the names of DevTools and the TestBridge, and a dev build must (`--dev`: proves the scan sees them).
    DevTools compile only with the `GD_DEV` define, which `Editor/Build.cs` gives dev builds alone; the bridge's `.jslib` functions are linked only when C# calls them.
- A false alarm is fixed in the guard (with a line in `docs/decisions.md`), never by hiding the value.
- GitHub's own secret scanning and push protection are on too (free for public repositories).
- **`main` is protected by a GitHub ruleset** ("Protect main", Settings → Rules): no force push, no deleting the branch. Normal pushes are unchanged. `check.yml` turns red when one of the two rules is gone.
- **GitHub Actions are pinned to a full commit hash**, with the version as a comment (`actions/checkout@11d5960… # v4.4.0`): a moved or hijacked tag cannot change what runs. `node tools/check.js` fails on any `uses:` without a hash. To update: take the new tag's commit (`git ls-remote --tags https://github.com/actions/<name>`) and change hash and comment together.
- **Workflows:** the Unity workflows (the only ones with Unity secrets) are triggered only by `push` and `workflow_dispatch`; nobody uses `pull_request_target`;
  GitHub gives no secrets to pull requests from forks anyway. Jobs get `permissions: contents: read`;
  only the Pages deploy job also gets `pages: write` and `id-token: write`. Dependabot **alerts** are on (security only, no update pull requests).

## Where secrets live
| Secret | Lives in | Read by |
|---|---|---|
| Cloudflare deploy token `CLOUDFLARE_API_TOKEN`, `CLOUDFLARE_ACCOUNT_ID` | GitHub → Actions secrets | The deploy action only |
| `PEPPER` (at least 32 characters); later the Google sign-in secret | GitHub → Actions secrets, copied by the deploy into Worker secrets (that deploy step comes with the first accounts deploy) | The Worker. Missing or too short: accounts answer `503 accounts_closed` |
| New Relic browser key `NEW_RELIC_PUBLIC_KEY` (`NRJS-…`, `NRBR-…` or `…NRJB`, meant to be seen in a page) | GitHub → Actions secret (or variable), put into the web build and copied by the deploy into the Worker secret of that name | The game and the Worker (log sending; never in a line, error or answer). The build holds it on purpose: `tools/check/release.js` lets this one key through and still fails on the licence and user keys. The licence key is not used |
| **Unity licence** `UNITY_LICENSE` (contents of `Unity_lic.ulf`), `UNITY_EMAIL`, `UNITY_PASSWORD` | GitHub → Actions secrets | **Only the Unity workflows** (`unity-check`, `build-*`); the guard blocks `*.ulf` so the licence never lands in the repository |
| Everything for localhost: test values, the New Relic keys | `.env` in the repository root (ignored by git; names in `.env.example`) | `wrangler dev` (`--env-file`) |
| AI's read-only keys (New Relic queries, Cloudflare logs and analytics) | `.env` in the repository root (ignored by git); in cloud sessions a network secret | Claude |

Every token gets the fewest rights that work, and read-only where reading is enough. Production changes only through a commit and the deploy action.

## Accounts and passwords (built ✓, not deployed; Google planned)
An account is a **nickname and a password**, or **Google** (planned, board card `google-signin`). No email: no email codes, no password reset. A forgotten password loses the account's game: a device keeps it only while it is signed in.
1. `POST /auth/register` and `POST /auth/login` send the nickname and the password over HTTPS. The password is never stored or logged.
2. The server stores **bcrypt, cost 5 (32 rounds, about 2.5 ms of CPU, `docs/operations.md`)** of HMAC-SHA-256(pepper, password) in base64. The pre-hash adds the pepper and
   keeps every password under bcrypt's 72-byte limit. bcrypt comes from `bcryptjs` (plain JavaScript, runs in a Worker). The pepper is a Worker secret,
   never in the database, so a stolen database alone is useless. Cost 5 is far below the usual 10 or more: once the pepper leaks too, guesses are cheap. Chosen to fit the free plan's 10 ms limit.
3. Compared in constant time. An unknown nickname (or a deactivated or disabled account) runs the same try check and one bcrypt compare against a fixed dummy hash, so it costs the same work as a wrong password; both answer `401 wrong_login`.

**Nicknames:** 1 to 32 characters of `A-Z a-z 0-9 _ - .`, unique ignoring case, stored as typed. Taken: `409 nickname_taken` (so a script can ask which names exist, at 10 requests a minute per address).
**Password rules** (user, 2026-12-12, **looser than NIST 800-63B**, which asks for 8 or more and a leak check): 4 to 64 characters (code points after NFKC normalisation), any letters or spaces, no "must contain a digit" rules. A short password is guessable, so the limits below (one try per 2 seconds, bcrypt, the pepper) are what protect an account; there is no leak check in the game (it was planned, and a 4-character password is in every leak list anyway).

**The form on the web:** password managers cannot see fields drawn in the canvas, so the web build lays a real HTML form over the game's fields (`PageForm.jslib`), with the autocomplete words `username`, `current-password` and `new-password`. The page's script never sends, logs or stores what is typed: the game reads it when the form is sent, and the page empties the passwords when the server has answered or the form goes. The form cannot leave the page (`form-action 'none'`).

**Wrong passwords never lock an account.** Every password try, right or wrong, is slowed down instead: **one try per 2 seconds** per nickname on sign-in (keyed by the SHA-256 of the lowercased nickname, so known and unknown nicknames behave alike and no nickname is stored)
and per account on password change and account delete; a faster try is `429 slow_down` with `Retry-After: 2`. The check runs before bcrypt, in one atomic statement, and `tries` keeps only the latest try time (the daily cleanup drops rows older than 15 minutes).
**No bot check** (user, 2026-12-12): the account form shows no Turnstile widget. These limits replace it: `RL_AUTH` (below), the 2-second try, **at most 8 new accounts per network address a day** (`429 slow_down` "try again tomorrow"; one `tries` row `r:<SHA-256 of the address key>` with the start of its day and a count, taken atomically before bcrypt and given back when the nickname was taken a moment before; only an account that is really made counts), and the **storage guard on register**: above `NEW_GUEST_DB_LIMIT_BYTES` a new nickname is `503 storage_full` "New accounts are paused. Keep playing: your game saves on this device." and one error line (reads only; same limit as the guest save, below). Sign-in order: `RL_AUTH` → body → the try → one `SELECT` → bcrypt. Register: `RL_AUTH` → body → nickname rules → storage guard → the daily limit → bcrypt → insert (`409` if taken).
**Rate limit** `RL_AUTH`: 10 requests a minute per address on register, login, password change, account delete and an admin's setting of a password → `429 slow_down`.
**Fail closed:** without `PEPPER` (or shorter than 32 characters) those five routes answer `503 accounts_closed` "Accounts are not open yet. Keep playing: your game saves on this device." and write one error line; existing tokens keep working.

## Sessions: bearer tokens (built ✓)
- A successful sign-in returns a **token**: `s1.` + base64url of 32 random bytes from `crypto.getRandomValues`. The database keeps only its SHA-256, the user and the expiry. `/save` tells a token from a guest key by the `s1.` prefix ("." is outside the key alphabet).
- The game keeps it only in `SessionStore` (`Core/View/SessionStore.cs`, with its expiry, user id, nickname and role) → PlayerPrefs → IndexedDB on web, behind the CSP (below); cleared on sign-out, on `401` and at expiry (by this device's clock only: 80 days after the sign-in and after each answer that accepted it, as the server renews it), never logged; the Keychain on iOS and the Keystore on Android when accounts reach the apps.
  When the sign-in ends, the account's game leaves play on this device and the device's own game comes back (`docs/design/12-save.md` → Sync). Changes the server did not get stay in PlayerPrefs under the account's number, unencrypted, until its next sign-in there.
  It sends `Authorization: Bearer <token>`. Cookies cannot work: the game (github.io) and the server (workers.dev) are different sites.
- 90 days; renewed to 90 on use only when fewer than 80 are left (at most one write per ~10 days per device); expired → `401 signed_out`. At most 20 per account: a sign-in deletes the oldest beyond 20.
  Sign out deletes it; "sign out everywhere" deletes all. Changing the password (ends every other session) and deleting the account ask for the password again (wrong: `403 wrong_password`).
  **Deleting the account only deactivates it** (`users.deactivated` = the time): nothing is removed; its tokens answer `401 signed_out` everywhere, sign-in answers like an unknown nickname, its save is never served or written, the nickname stays taken. No reactivation.
- A player's token can only read and write the save. That limits what a stolen one can do. An admin's token also opens the admin routes (below). The daily cleanup deletes expired sessions and old try times, never a guest, a user or a save.

## Admins (built ✓)
Every account has a role, `player` or `admin` (`users.role`). A new account is always a player, and no route makes the first admin: only a migration can.
- **The check:** every admin route (`docs/architecture.md` → Server) finds the account by its session token and reads the role from the database on each request; nothing the client says about itself counts. Without a valid token the answer is `401 signed_out`, for a player `403 not_admin`. The role that sign-in and `GET /auth/me` return is only for showing the right menu: the game keeps it with the sign-in, asks again at each start, and forgets it on sign-out, on `401` and on `403 not_admin`.
- **In the game** an admin gets the sections Admin and Debug in Settings; release builds hide both from everyone else. Hiding is not protection: anyone can change the game on their own device, and then Debug changes their own save. Players' data is protected by the server's check alone.
- **What an admin can do:** list players, change a nickname or a role, set a password, disable and enable an account. A new password, a disable and a changed role end all sessions of that player. A disabled account (`users.disabled` = the time) behaves like a deactivated one until an admin enables it. An account that its player deleted stays deleted.
- **What an admin cannot do:** disable or demote itself, or set its own password here, because that would skip the question for the current password (`403 own_account`). No route returns a password, hash, token or device key.
- **Limits:** `RL_IP` (30 requests a minute per address, shared with saves) on every admin route, and `RL_AUTH` too on setting a password; bodies are at most 4 KB.
- **Logs:** each action writes one line with the `userId` of the player it changed, and the request line with the same `requestId` holds the `userId` of the admin. The list takes its search in the body, so no nickname gets into the address and Cloudflare's request logs.

## Guest saves: the device key
Before an account exists, a device's save is found by a **device key**: 32 random bytes from the crypto generator, written as base64url (43 characters) or hex (64), made once by the game.
- It goes in `Authorization: Bearer <key>`. The server checks the alphabet (`A-Z a-z 0-9 - _`), the length (43 to 128; all-hex keys 64) and that it is not one repeated pattern (at least 10 different characters), and answers `400` to anything weaker.
  That check cannot prove randomness; the game's generator does.
- The database keeps only its **SHA-256** (`guests.secret_hash`). The row is found by an index on that hash, so the key is never compared to anything and there is no timing to hide: constant-time compare is not needed.
  A stolen database cannot give back a key, and 256 random bits cannot be guessed, so `GET` is not rate limited (every try is also a `404`).
- Whoever has the key has the save: it can read and write this one save and nothing else. A lost key loses the server's copy; the device copy stays.
- On the device the key lives only in `SessionStore` (`Core/View/SessionStore.cs`; `tools/guard.js` refuses a key in PlayerPrefs anywhere else): made once from the system's crypto generator (`RandomNumberGenerator`, 32 bytes, base64url, 43 characters), kept in PlayerPrefs, which on web is IndexedDB of the page's origin (not `localStorage`). It goes only in the `Authorization` header: never in a log line, a message or the save. `CloudSaveView` sends `X-Session-Id` (the log session, not a secret) with it.
- **Shared origin, accepted for now (user decision 2026-12-12):** the web build runs on `ebrithilnogare.github.io`, shared with the user's other Pages sites, so a script of any of them could read this IndexedDB (and the key). The key opens one guest save and nothing else; revisit with a custom domain before the game goes public.
- **Rate limit** on `PUT` and `DELETE /save` (the account save counts per account instead of per key hash), Cloudflare's Rate Limiting binding (free on every plan; the counting itself writes nothing to D1): **10 per minute per key hash**, **30 per minute per network address**
  (`CF-Connecting-IP`, which Cloudflare sets itself; IPv6 counts by its /64). Over it: `429` and `Retry-After: 60`. Per location and approximate by design: it stops loops and slows abuse, it does **not** stop a determined attacker. The arithmetic:
  - **Writes** (free: 100 000 rows a day; a new guest writes 2 rows, the table and its index): one address at the limit is 30 × 60 × 24 = 43 200 saves a day, up to about 86 000 rows, most of the day. A second address uses up the rest.
    Then every save fails until midnight UTC, and the game keeps playing and saving on the device. Real players: about 15 saves a day each.
  - **Space** (free: 500 MB a database): a new key per save at the 16 KB cap is 30 × 16 KB ≈ 0.5 MB a minute from one address, about 0.7 GB a day: the limit alone would fill the database in about 14 hours (faster from many addresses). Real players: about 4 KB each at worst, 100 players under 1 MB.
  - So there is a **storage guard**: above `NEW_GUEST_DB_LIMIT_BYTES` (400 MB, `wrangler.jsonc`) the server refuses **new** devices with `503` "Cloud save is full. Keep playing: your game stays saved on this device." (it reads the database size from D1 and checks that the row does not exist yet: reads only).
    Devices that already have a row keep saving, and 100 MB stay free under D1's hard limit. A full database is a log line at level `error`: someone has to look. There is no automatic cleanup yet (idea: delete guests whose save was written once and never read).
- **CORS:** `ALLOWED_ORIGINS` in `wrangler.jsonc` is the game's address (`https://ebrithilnogare.github.io`). A browser call from any other address gets `403` (preflight included) and changes nothing; no cookies, no `Allow-Credentials`.
  Local development adds `http://127.0.0.1:*` (any port) only in `server/.dev.vars`, never in production. Calls without an `Origin` (the apps, tools) are allowed: the key protects them.

## Balance config: `GET /config` (built ✓)
- Public and read-only, no sign-in, no database, no secret: `data/` is in the public repository anyway. It is built into the Worker at deploy (`server/src/config.gen.ts`), so the Worker has nothing to read or write for it; the same CORS and `Origin` rule applies, and `ETag` gives `304`.
- The trust is the Worker's own deploy: the game checks the answer as it checks the bake (`RemoteData`: values only, never an id, topic or field added or removed), takes none older than its build, never waits for it, and never takes the `cloud` topic (the server's own address) from the server. Before a kept copy runs, the game tries to start a new game with it and, when the player has a save that starts with the bundled numbers, that save too; any failure means the bundled numbers (the save is never moved or changed because of a config). It runs only on the next start, never mid-game. It sets no cookie and sends nothing about the player.

## Rules for the server and the game
- SQL only with `?` and `.bind()`. Every input is checked for type and length before use. The server never parses a save (see `docs/architecture.md`).
- CORS allows only the game's address and local development.
- Errors tell the player what to do, never what went wrong inside. Logs never hold passwords, hashes, keys, tokens or saves: the Worker writes one line per request (route name, status, time, size; `app: "galaxy-drifters"` on every line), a test reads the lines to prove it.
- **CSP (in the template):** our own template (`game/Assets/WebGLTemplates/GD/index.html`) has no inline script and no inline handler (a non-run JSON block holds the build's file names, `boot.js` starts Unity) and a strict Content-Security-Policy as a `<meta http-equiv>` (GitHub Pages cannot send headers, so `frame-ancestors` cannot be set):
  `default-src 'self'; script-src 'self' 'wasm-unsafe-eval' blob:; connect-src 'self' blob: https://galaxy-drifters.d-3fa.workers.dev https://bam.eu01.nr-data.net; img-src 'self' data: blob:; style-src 'self'; worker-src 'self' blob:; object-src 'none'; base-uri 'none'; form-action 'none'`.
  No New Relic script is loaded (the game sends its own log lines: `docs/operations.md` → Logs), so the only outside hosts are the Worker and New Relic's log endpoint, both in `connect-src`.
  `'wasm-unsafe-eval'` lets Unity compile its WebAssembly (not JavaScript `eval`). `blob:` in `script-src` is there because the build uses gzip with Unity's decompression fallback (Pages sends no `Content-Encoding`), where the loader unpacks the framework in JavaScript and runs it from a blob address; a blob address can only be made by script that already runs, so it opens nothing for an injected tag. `worker-src` and `img-src` list `blob:` for the loader too, `data:` is for the empty icon.
  This is the main shield for the token in IndexedDB. Seen in a headless Chromium check of the live page on 2026-12-12 (no CSP error in the console).
- Sign-in rules stay as above. iOS apps that offer Google sign-in may need Sign in with Apple (App Store guideline 4.8): decide at M6.
