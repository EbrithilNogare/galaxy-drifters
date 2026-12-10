# Security

The repository is public: anyone can read every line. So no secret is ever committed, and no code takes a shortcut that opens a hole.
Security comes first, even before speed of development.

## The guard (`tools/guard.js`)
- **Before every commit** (`.githooks/pre-commit`) it checks what is staged. Switch it on once per clone: `git config core.hooksPath .githooks`.
  `node tools/check.js` fails while it is off. Never skip it with `--no-verify`.
- **On every push** GitHub runs it on every file and on every line in the history, so a skipped hook is still caught.
- It stops:
  - **Secret files:** `.env`, `.dev.vars`, keys and certificates, credential JSON, `.npmrc`, local settings, database copies, `.wrangler/`, logs.
    Copies named `*.example` with placeholders are fine.
  - **Secrets by their shape:** private keys, GitHub, Google, New Relic, AWS, Slack, Stripe and Resend keys, JWTs, passwords inside URLs,
    and any long value given to a name like `password`, `token`, `apiKey`, `secret`.
  - **Big files:** over 5 MB.
  - **Unsafe shortcuts** in `server/` code and the game's web code (`.jslib` bridges, the WebGL template): `eval`, HTML from text (`innerHTML`), SQL built from text, `Access-Control-Allow-Origin: *`,
    switched-off HTTPS checks, secrets in `console.*`, `Math.random`, `debugger`.
    A real exception needs `guard:allow <reason>` on that line; the reason is read in review. Secrets have no exception.
  - **For the Unity project**: secret files `*.keystore`, `*.jks`, `*.p12`, `*.p8`, `*.mobileprovision`, `*.ulf`, `*.alf` (Unity licence files); and in every `.cs` file of `game/`:
    - no certificate bypass (`certificateHandler`, `CertificateHandler` subclasses, `ServerCertificateValidationCallback`), no `BinaryFormatter` (or its unsafe kin), no token in `PlayerPrefs` outside `SessionStore`, no `Debug.Log` of secrets.
      Each rule has a bad sample in `tools/check/security.js`.
    - The Sim's bans of `docs/architecture.md` (threads, file IO, `DateTime.Now`, unseeded random, mutable statics, reflection) are a check, not the guard: `tools/check/sim.js`.
  - **The web build** is scanned by `tools/check/release.js` (a step of `build-web.yml`, and by hand after a local `tools/unity.js build-web`): the guard's secret patterns (the New Relic licence key among them)
    over every file, unpacked; a release must not contain the names of DevTools and the TestBridge, and a dev build must (`--dev`: proves the scan sees them).
    DevTools compile only with the `GD_DEV` define, which `Editor/Build.cs` gives dev builds alone; the bridge's `.jslib` functions are linked only when C# calls them.
- A false alarm is fixed in the guard (with a line in `docs/decisions.md`), never by hiding the value.
- GitHub's own secret scanning and push protection are on too (free for public repositories).
- **`main` is protected by a GitHub ruleset** ("Protect main", Settings → Rules): no force push, no deleting the branch. Normal pushes are unchanged.
- **GitHub Actions are pinned to a full commit hash**, with the version as a comment (`actions/checkout@11d5960… # v4.4.0`): a moved or hijacked tag cannot change what runs. `node tools/check.js` fails on any `uses:` without a hash. To update: take the new tag's commit (`git ls-remote --tags https://github.com/actions/<name>`) and change hash and comment together.
- **Workflows:** the Unity workflows (the only ones with Unity secrets) are triggered only by `push` and `workflow_dispatch`; nobody uses `pull_request_target`;
  GitHub gives no secrets to pull requests from forks anyway. Jobs get `permissions: contents: read`;
  only the Pages deploy job also gets `pages: write` and `id-token: write`. Dependabot **alerts** are on (security only, no update pull requests).

## Where secrets live
| Secret | Lives in | Read by |
|---|---|---|
| Cloudflare deploy token `CLOUDFLARE_API_TOKEN`, `CLOUDFLARE_ACCOUNT_ID` | GitHub → Actions secrets | The deploy action only |
| Pepper, Google sign-in secret, New Relic licence key | GitHub → Actions secrets, copied by the deploy into Worker secrets | The Worker |
| New Relic public (browser) key `NEW_RELIC_PUBLIC_KEY` (meant to be seen in a page) | GitHub → Actions, put into the web build | The game |
| **Unity licence** `UNITY_LICENSE` (contents of `Unity_lic.ulf`), `UNITY_EMAIL`, `UNITY_PASSWORD` | GitHub → Actions secrets | **Only the Unity workflows** (`unity-check`, `build-*`); the guard blocks `*.ulf` so the licence never lands in the repository |
| Everything for localhost: test values, the New Relic keys | `.env` in the repository root (ignored by git; names in `.env.example`) | `wrangler dev` (`--env-file`) |
| AI's read-only keys (New Relic queries, Cloudflare logs and analytics) | `.env` in the repository root (ignored by git); in cloud sessions a network secret | Claude |

Every token gets the fewest rights that work, and read-only where reading is enough. Production changes only through a commit and the deploy action.

## Accounts and passwords
An account is a **nickname and a password**, or **Google**. No email: no email codes, no password reset. A forgotten password loses the server's copy; the save on the device stays. Google accounts sign in with Google.
1. `POST /auth/register` and `POST /auth/login` send the nickname and the password over HTTPS. The password is never stored or logged.
2. The server stores **bcrypt, cost 5 (32 rounds, about 2 ms of CPU)** of HMAC-SHA-256(pepper, password) in base64. The pre-hash adds the pepper and
   keeps every password under bcrypt's 72-byte limit. bcrypt comes from `bcryptjs` (plain JavaScript, runs in a Worker). The pepper is a Worker secret,
   never in the database, so a stolen database alone is useless. Cost 5 is far below the usual 10 or more: once the pepper leaks too, guesses are cheap.
   Chosen to fit the free plan's 10 ms limit; measure it when accounts are built.
3. Compared in constant time. An unknown nickname costs the same time as a wrong password.

**Password rules** (NIST 800-63B): at least 12 characters, at most 128, any letters or spaces (normalised NFKC), no "must contain a digit" rules.
The game refuses passwords found in known leaks (Have I Been Pwned range check: only the first 5 characters of a hash leave the device).

**Wrong tries:** 5 per account, then 15 minutes of waiting; also counted per network address. Cloudflare Turnstile (free) on sign-up and sign-in.

## Sessions: bearer tokens
- A successful sign-in returns a **token**: 32 random bytes from `crypto.getRandomValues`. The database keeps only its SHA-256, the user and the expiry.
- The game keeps it only through `SessionStore` (a C# class, planned for M6): IndexedDB on web, behind the CSP (below); the Keychain on iOS and the Keystore on Android when accounts reach the apps.
  It sends `Authorization: Bearer <token>`. Cookies cannot work: the game (github.io) and the server (workers.dev) are different sites.
- 90 days, renewed on use; one per device. Sign out deletes it; "sign out everywhere" deletes all. Changing the password and deleting the account ask for the password again.
- A token can only read and write the save. That limits what a stolen one can do.

## Rules for the server and the game
- SQL only with `?` and `.bind()`. Every input is checked for type and length before use. The server never parses a save (see `docs/architecture.md`).
- CORS allows only the game's address and local development.
- Errors tell the player what to do, never what went wrong inside. Logs never hold passwords, hashes, tokens or saves.
- **Partly there:** our own template (`game/Assets/WebGLTemplates/GD/`) has no inline script and no inline handler (a non-run JSON block holds the build's file names, `boot.js` starts Unity), but no CSP yet.
  The CSP comes with task `nr-web`: a strict Content-Security-Policy (`<meta>`, GitHub Pages cannot send headers): scripts only from our own address and New Relic, no inline code
  (the New Relic loader is a file). Unity web needs `'wasm-unsafe-eval'` in it. This is the main shield for the token in IndexedDB, so no token is stored on web before it exists.
- Sign-in rules stay as above. iOS apps that offer Google sign-in may need Sign in with Apple (App Store guideline 4.8): decide at M6.
