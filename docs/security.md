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
  - **Unsafe shortcuts** in `frontend/`, `server/` and `shared/`: `eval`, HTML from text (`innerHTML`), SQL built from text, `Access-Control-Allow-Origin: *`,
    switched-off HTTPS checks, secrets in `console.*`, `Math.random`, `localStorage` holding a token outside `session.ts`, `debugger`.
    A real exception needs `guard:allow <reason>` on that line; the reason is read in review. Secrets have no exception.
- A false alarm is fixed in the guard (with a line in `docs/decisions.md`), never by hiding the value.
- GitHub's own secret scanning and push protection are on too (free for public repositories).

## Where secrets live
| Secret | Lives in | Read by |
|---|---|---|
| Cloudflare deploy token `CLOUDFLARE_PRIVATE_KEY`, `CLOUDFLARE_ACCOUNT_ID` | GitHub → Actions secrets | The deploy action only |
| Pepper, Google and GitHub sign-in secrets, email key, New Relic licence key | GitHub → Actions secrets, copied by the deploy into Worker secrets | The Worker |
| New Relic public (browser) key `NEW_RELIC_PUBLIC_KEY` (meant to be seen in a page) | GitHub → Actions, put into the build | The game |
| Everything for localhost: test values, the New Relic keys | `.env` in the repository root (ignored by git; names in `.env.example`) | `npm run dev`: Vite (only `VITE_…` and `NEW_RELIC_PUBLIC_KEY`) and `wrangler dev` |
| AI's read-only keys (New Relic queries, Cloudflare logs and analytics) | `.env` in the repository root (ignored by git) | Claude, on this computer |

Every token gets the fewest rights that work, and read-only where reading is enough. Production changes only through a commit and the deploy action.

## Passwords: strong, and still under 1 ms on the server
The slow, deliberate work happens on the player's device; the server only does fast, keyed work. A stolen database is useless without the pepper,
and even with it every guess still costs the full slow hash.
1. `POST /auth/start` with the nickname or email returns that account's salt. An unknown name gets a made-up salt (from the pepper), so nobody can test which accounts exist.
2. The game computes **PBKDF2-SHA-256, 600 000 rounds** (OWASP's level) of the password with that salt, in the browser (Web Crypto; under a second on a phone).
   The password itself never leaves the device; what is sent works only for this game.
3. The server stores and compares **HMAC-SHA-256(pepper, sent value + server salt)**, in constant time. The pepper is a Worker secret, never in the database.

**Password rules** (NIST 800-63B): at least 12 characters, at most 128 (only so a phone hashes it quickly), any letters or spaces (normalised NFKC), no "must contain a digit" rules.
The game refuses passwords found in known leaks (Have I Been Pwned range check: only the first 5 characters of a hash leave the device).

**Wrong tries:** 5 per account, then 15 minutes of waiting; also counted per network address. Cloudflare Turnstile (free) on sign-up, sign-in and reset.

## Sessions: bearer tokens
- A successful sign-in returns a **token**: 32 random bytes from `crypto.getRandomValues`. The database keeps only its SHA-256, the user and the expiry.
- The game keeps it in `localStorage`, only through `frontend/src/…/session.ts`, and sends `Authorization: Bearer <token>`.
  Cookies cannot work: the game (github.io) and the server (workers.dev) are different sites.
- 90 days, renewed on use; one per device. Sign out deletes it; "sign out everywhere" deletes all. Changing the email or password, and deleting the account, ask for the password again.
- A token can only read and write the save. That limits what a stolen one can do.

## Rules for the server and the game
- SQL only with `?` and `.bind()`. Every input is checked for type and length before use. The server never parses a save (see `docs/architecture.md`).
- CORS allows only the game's address and local development.
- Errors tell the player what to do, never what went wrong inside. Logs never hold passwords, hashes, tokens, codes, emails or saves.
- The game page carries a strict Content-Security-Policy (`<meta>`, GitHub Pages cannot send headers): scripts only from our own address and New Relic, no inline code.
  This is the main shield for the token in `localStorage`, together with the guard's ban on HTML from text.
