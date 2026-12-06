# Galaxy Drifters

Single-player 2D top-down space game (flat play plane, parallax depth, PixiJS). You own ships from 11 classes and fit them: inner grid for modules, engine slots below it, laser slots outside;
fly it across star systems, collect minerals / salvage, trade for coins and modules at stations and fight NPCs in danger zones.
Web first (phone + desktop, landscape). No deadline: built galaxy by galaxy (`design/gdd-data.js` → `roadmap`) by one person with Claude Pro.

**Do not start game code until the user says so.** `garage.html`, `gdd.html` and `ship-rules.js` are design mock-ups, not game code.

## Every session

1. Use the `work` skill: it reads the task board (https://claude.ai/artifact/RwWtGSg5qbeAt8imvCogNK) and says how tasks are done.
2. Read only the files the task needs (table below).
3. Work on one task. Before saying "done": `node tools/check.js` passes, and `docs/quality.md` is met. Then tell the user to start a new session for the next one.
4. Commit and push straight to `main`, no feature branches or pull requests. Turn the guard on first: `git config core.hooksPath .githooks`.

**Save tokens** (Claude Pro has tight limits):
- Never read these whole, search them instead: `design/gdd.html`, `design/*-sprites.js`, `design/ship-interiors.js`, `docs/decisions.md`.
- Send agents only as the `work` skill says: for larger, separate tasks.
- Check numbers with a script, not by reasoning.

## Answering the user
Think as long as needed, but the final answer is short:
- Each thing done: one bullet, at most one sentence, starting with ⚒️.
- Each thing the user should do or decide: one bullet starting with 👀.
- No other prose unless asked. The user adds more rules here over time.

## Where knowledge lives

Each fact has one home. Link to it, never copy it.

| Kind of knowledge | Home |
|---|---|
| Tasks, ideas, questions for the user, known problems | The board |
| When something is good enough | `docs/quality.md` |
| Numbers and lists: modules, ships, loot, zones, roadmap, open questions | `design/gdd-data.js` |
| How a mechanic works | `docs/design/*.md` |
| What was decided, when and why | `docs/decisions.md` (append one line, never rewrite) |
| How the GUI looks and why | `docs/design-system.md` |
| Work by other people that we must credit | `docs/credits.md` |
| The world, its secret, how texts sound | `docs/design/09-world.md`, `design/story-data.js` |
| How the code is built | `docs/architecture.md` |
| Deploy, logs, limits, AI access to production | `docs/operations.md` |
| Security rules, where secrets live | `docs/security.md` |
| How to do a repeated job | `.claude/skills/<name>/SKILL.md` (add one only when a job repeats) |
| Rules for every session | this file (max 100 lines) |
| What the user likes, across projects | Claude's own memory, never project facts |

## Files

| Path | What |
|---|---|
| `design/gdd.html` | Visual design document and playable space view (https://claude.ai/artifact/5tKRTxe46hnQH1cAGTz7zX) |
| `design/garage.html` | Playable garage (https://claude.ai/artifact/ScEJ4v25MAtJmpHmnx47ak) |
| `design/fleet.html` | Fleet page (https://claude.ai/artifact/CHRVDcqafoTpWjnCqeBvtL) |
| `design/ship-rules.js` | Ship rules as pure code. Test: `node design/ship-rules.test.js` |
| `design/ship-sprites.js`, `ship-interiors.js`, `world-sprites.js`, `station-sprites.js` | Sprites drawn by code. PixelLab replaces most of them, see `docs/design/06-art-style.md` |
| `design/ship-view.js`, `hud.js` | Helpers to show sprites; the parts of the GUI and the locked pixel size |
| `assets/sprites/` | Finished PixelLab pictures (none yet) |
| `design/board.html` | The page of the board. Its tasks live in its database |
| `tools/check.js`, `tools/balance.js` | All automatic checks (GitHub runs them too); plays the whole year in numbers |
| `tools/guard.js`, `tools/version.js` | Security guard before every commit (`docs/security.md`); the version `0.1.N` from git tags |
| `frontend/` | The game: Vite app, code in `frontend/src/`. Empty until M1 |
| `shared/` | Types both sides use: the save format, the server API. Empty until M1 |
| `server/` | Login and save server: Cloudflare Worker, D1 migrations, settings. Planned in `docs/architecture.md`, empty until M6 |
| GitHub | https://github.com/EbrithilNogare/galaxy-drifters (public; CC BY-NC-ND 4.0: `LICENSE`). The Check action runs `tools/check.js` on every push |

## Rules

- **Keep the project minimal.** When something is out of date and not needed, delete it (files, data, styles, text). No "old" leftovers, no duplicates.
- **Grill the user.** Ask sharp questions often, whenever a choice is not already in `docs/decisions.md`. Say it when an idea costs too much, hurts the balance or contradicts a decision.
- **Balance:** after changing any price, stat, reward or enemy, run `node tools/balance.js` (`docs/design/08-progress.md`).
- The user reads **visuals**, the AI reads **text**. When design changes:
  1. update `design/gdd-data.js` (numbers/lists) and/or `docs/design/*.md` (rules),
  2. log it in `docs/decisions.md`,
  3. make sure `design/gdd.html` still renders it, then republish the artifact (same link).
- **The game must not look made by AI.** Think like an art director first: what is this for, what in the world would answer it? Then build it only from the design system, which the user chose. Never restyle what the user already likes.
- **Pictures:** use the `pixel-art` skill. PixelLab draws, the AI gives direction and checks. Only 2000 generations a month.
- Section ids are shared: `§ship`, `§build`, `§modules`… appear in the artifact, in `gdd-data.js` `sections`, and as doc headings.
- Controls: point-to-move (hold = steer toward pointer, tap = fly to spot). No stick.
- Invented names are fine; keep real names for common tier 1–2 stuff, invented for tier 3+.
- No React. UI is plain DOM + CSS (see `docs/architecture.md`).
- Every gameplay mechanic is a **feature plugin** that can be removed without breaking the core. New content is data, not code (`docs/architecture.md` → How to add things).

## Glossary

- **Tile** — 1 grid cell = 16×16 art pixels.
- **Module** — a part you own and fit (shield, generator, laser…). Levels M1–M4; Shield, Generator and Cargo grow from 1×1 to 2×2.
- **Ship class** — Nano, Micro, Mili, Mid/Big/Max variants. **Look** — how it looks outside.
- **Setup** — the modules fitted to one ship class. Kept even when the ship is lost.
- **Coins** — the currency.
- **Zone** — Haven (safe), Frontier (neutral NPCs), Badlands (hostile), Deep Void (hostile, no sun).
- **Station** — at a planet, named after it, built by whoever owns the system (human ones are round and white). Has a safe zone; the last one you docked at is the respawn point. At most one per star system.
- **Lab** — on every ship, not a module: collects gas, crafts fuel cells and module parts, researches.
- **Fuel cell** — one edge jump to the next star system.
- **Sunlighters** — the oldest civilization. Never met; known only by what they left.
