# Galaxy Drifters

Single-player top-down space game (flat play plane, dark industrial low poly 3D models, pixel-art GUI). You own ships from 11 classes and fit them: inner grid for modules, engine slots below it, laser slots outside;
fly it across star systems, collect minerals / salvage, trade for coins and modules at stations and fight NPCs in danger zones.
Web first (phone + desktop, landscape). No deadline: built galaxy by galaxy (`design/gdd-data.js` → `roadmap`) by one person with Claude Pro.

**The game** is Unity in `game/`, built task by task from the board. Into the code: `docs/architecture.md`, then `game/Assets/_Game/App/Sim/FeatureList.cs` (every feature, its data, tick order). `design/gdd.html` (the design document) is a page, not game code.

## Every session

The main session is the **orchestrator** of the AI team (`docs/agents.md`). **Subagents** (coder, reviewer, playtester) skip this section and "Answering the user": they do their brief and report.
1. Use the `work` skill: epics and stories on the board (https://claude.ai/artifact/RwWtGSg5qbeAt8imvCogNK), who builds, where tests run, when to stop.
2. Read only the files the task needs (table below).
3. One story at a time; the loop (`.claude/loop.md`) may run many. Before saying "done": `node tools/gate.js` passed and you looked at what the player sees. Heavy tests run on GitHub, never on this PC.
4. Commit and push straight to `main`, no feature branches or pull requests, and never Git LFS (plain git only). Turn the guard on first: `git config core.hooksPath .githooks`.

**Save tokens** (Claude Pro has tight limits):
- Never read these whole, search them instead: `design/design.gen.js`, `design/data.gen.js`, `docs/decisions.md`, `art/ships.py` (never `*.glb`, `*.blend`).
- Agents, models and effort: only as the `work` skill's table says (coders default to Sonnet; models are built by the main session itself with the `modeler` skill, no agent).
- Check numbers with a script, not by reasoning.
- **Short files:** docs say what is true now, once per story, in a few full, plain sentences. Shorten by saying fewer things, not by clipping the words. No history, no reasons, no AI diary.

## Answering the user
Think as long as needed, but answer briefly, in full, plain sentences the user understands without reading the code (no clipped notes, arrows or unexplained names):
- At most one short paragraph of talk first (optional).
- Then the list, nothing after it: ⚒️ each thing done, 👀 each thing the user should do, ❔ each question. One sentence each.
- A question is numbered (❔ 1) …) and makes sense without the text above it. Its options go one per line, lettered A), B), C), the recommended one marked **recommended**.
- The user adds more rules here over time.

## Where knowledge lives

Each fact has one home. Link to it, never copy it.

| Kind of knowledge | Home |
|---|---|
| Tasks, ideas, known problems | The board |
| Open design questions with options | `design/gdd-data.js` → `openQuestions`, answered on the Questions page |
| Words of the game (tile, module, zone…) | `docs/glossary.md` |
| When something is good enough | `docs/quality.md` |
| Numbers and lists: modules, ships, loot, zones, roadmap, open questions | `design/gdd-data.js` |
| How a mechanic works | `docs/design/*.md` |
| What the user decided, and choices that are hard to undo | `docs/decisions.md` (by topic, one short line; a new decision replaces the old line) |
| How the GUI looks and why | `docs/design-system.md` |
| Work by other people that we must credit | `docs/credits.md` |
| The world, its secret, how texts sound | `docs/design/09-world.md`, `design/story-data.js` |
| How the code is built | `docs/architecture.md` (Unity rules for AI: `game/CLAUDE.md`) |
| How the AI plays, sees and tests the game; what runs where | `docs/testing.md` |
| What we depend on, pinned how, how to add one | `docs/dependencies.md` |
| Sessions (PC, cloud), pipelines, deploy, logs, limits, AI access to production | `docs/operations.md` |
| Security rules, where secrets live | `docs/security.md` |
| How to do a repeated job | `.claude/skills/<name>/SKILL.md` (add one only when a job repeats) |
| The AI team: roles, loop, guardrails, how to use it | `docs/agents.md`; each agent in `.claude/agents/<name>.md` |
| What one agent learned about working here | `.claude/agent-memory/<agent>/MEMORY.md` (never project facts) |
| Rules for every session | this file (max 100 lines) |
| What the user likes, across projects | Claude's own memory, never project facts |

## Files

| Path | What |
|---|---|
| `design/gdd.html`, `design/design.gen.js` | The design document (https://claude.ai/artifact/5tKRTxe46hnQH1cAGTz7zX): a small page with no text of its own; it draws `docs/design/*.md` (pictures, Built, Planned), the 11 ship classes, the roadmap and the open questions. `node tools/docs.js` writes `design.gen.js` from the docs |
| `art/` | Blender kit (Python) that builds every 3D model by code and exports it into `game/Assets/_Game/Art/Models/`. Art rules: `docs/design/06-art-style.md`; how: skill `ship-model` |
| `data/` | All game data the game reads, one JSON file per topic (`ships`, `flight`, `layers`; the rest moves out of `design/gdd-data.js` when the game first needs it). `node tools/data.js` copies it into `design/data.gen.js` for the design pages |
| `design/renders/` | Pictures of the design doc: Blender renders of the models (`spec/`) and screens of the game (`gdd/`) |
| `CLAUDE.md`, `.github/`, `.githooks/`, `.claude/`, `.gitattributes`, `.gitignore`, `.env.example`, `global.json`, `package.json`, `package-lock.json`, `LICENSE`, `README.md` | Workflows (each starts with its purpose), the pre-commit guard, the AI team's setup (a hook writes missing `.meta` files in cloud sessions), repo settings, the .NET SDK pin, npm commands, licence, readme |
| `design/board.html` | The page of the board. Its tasks live in its database |
| `design/proposals.html` | Design proposals page (https://claude.ai/artifact/7npVTihTCPDjDigSSrpuL9): ideas per screen, the user's ★ picks in its database (`picks`); a topic's ideas are deleted once built |
| `design/playplan.html` | Play plan page (https://claude.ai/artifact/ELcKs5LNGL9SkoWBEPzTuB): the year step by step (`balance.year`, `balance.path`) plus a cheat sheet of ships, ores, modules, species, systems, bosses; republish with `gdd-data.js`, `data.gen.js`, `story-data.js` and the renders it shows |
| `design/choices.html` | Design choices page (https://claude.ai/artifact/6rZYgjeTfVtG4gYrzn89bo): variants with real renders per open design question, the user's picks in its database (`picks`); a topic's variants are deleted once the pick is built. Pictures are published beside it, not committed |
| `design/questions.html` | Questions page (https://claude.ai/artifact/RBBttCXnKD2aciTcdrkNd4): open questions, the user's picks in its database |
| `design/styles.html`, `design/two-looks.html`, `art/styles/` | Proposals for a new look, delete all once one is chosen and built: twenty styles (https://claude.ai/artifact/C7wTb1XH98B9JbE3UZGRxd, painted by `art/styles/looks.py`, needs numpy, Pillow, OpenEXR) and the painted look lit by each system's star (https://claude.ai/artifact/EK8aG4odtBCz4CXM9Qme8r: `art/styles/pack.py <dir>` packs the models and star colours, `design/two-looks.js` draws them live in WebGL 2). The user's picks are in each page's database (`picks`) |
| `tools/check.js`, `tools/check/`, `tools/balance.js`, `tools/playthrough.js`, `tools/ship-rules.js`, `tools/docs.js`, `tools/dotnet.js`, `tools/db.js` | All automatic checks, `npm run check`, one file per topic in `check/` (GitHub runs them too); plays the whole year in numbers with the ship rules as code (`node tools/ship-rules.test.js`); an AI player plays the built game on the Sim and times it against the year plan, `npm run playthrough` (long runs: `nightly.yml` on GitHub); writes `design/design.gen.js`; builds and tests the Sim with dotnet, `npm run test`; writes the server's `schema.sql` and `types.ts` from its migrations |
| `tools/agent-guard.js` | The agents' hook: no git writes, no secret files, read-only agents write only their memory |
| `tools/gate.js`, `tools/ci.js`, `tools/smoke.js` | Every machine check on a change before review (the `work` skill's gate); waits for GitHub runs without burning the API limit; the live server's smoke test after a deploy |
| `tools/guard.js`, `tools/version.js`, `tools/android-key.js` | Security guard before every commit (`docs/security.md`); the version `0.1.N` from git tags; makes the Android signing key once (the user runs it) |
| `tools/unity.js`, `tools/play.js`, `tools/sim.js`, `tools/unity-meta.js`, `tools/cloud-setup.sh` | Unity command line on the PC: `node tools/unity.js` (commands: `docs/operations.md`); `npm run play -- <scenario>` plays the web build in headless Chromium, `npm run sim -- <scenario>` plays it on the Sim in seconds (`docs/testing.md`); writes missing `.meta` files, `npm run fix`; what a cloud session installs |
| `game/` | The game: Unity 6.7 LTS project, our code in `game/Assets/_Game/`; rules for working in it: `game/CLAUDE.md`. Unity only on the PC (`node tools/unity.js`) and on GitHub |
| `tests/` | Tests across features: `saves/` holds old saves that must keep loading (a dotnet test reads every file); `scenarios/` holds whole-game scenarios (`npm run sim`, `npm run play`) |
| `server/` | Cloudflare Worker + D1 (`npm run server`, `npm run typecheck`). `GET /health` and the guest save (`GET`/`PUT /save`, `npm run test -w server`); accounts in M6; the plan is in `docs/architecture.md` |
| GitHub | https://github.com/EbrithilNogare/galaxy-drifters (public; CC BY-NC-ND 4.0: `LICENSE`). The Check action runs `tools/check.js` on every push |

## Rules

- **Keep the project minimal.** When something is out of date and not needed, delete it (files, data, styles, text). No "old" leftovers, no duplicates.
- **Grill the user.** Ask sharp questions often, whenever a choice is not already in `docs/decisions.md`. Say it when an idea costs too much, hurts the balance or contradicts a decision.
- **Balance:** after changing any price, stat, reward or enemy, run `node tools/balance.js` (`docs/design/08-progress.md`).
- The user reads **visuals**, the AI reads **text**. When design changes:
  1. update `design/gdd-data.js` (numbers/lists) and/or `docs/design/*.md` (rules),
  2. log the user's decision in `docs/decisions.md`,
  3. make sure `design/gdd.html` still renders it, then run `node tools/docs.js` and republish the artifact with `gdd-data.js`, `data.gen.js` and `design.gen.js` (same link).
- **The game must not look made by AI.** Never build the first, intuitive take: think like an art director and a player first (what is this for, what in the world would answer it, what would players enjoy?), weigh a few variants, then build it only from the design system, which the user chose. It is a game, not a web form. The first version that works usually looks too plain: before showing it, make it richer and more polished, within the design system and the phone's limits. Never restyle what the user already likes.
- **3D models:** Blender builds them by code (the kit in `art/`); the AI renders a check picture and shows it (`docs/design/06-art-style.md` → Check a model; how: skill `modeler`). No PixelLab for game pictures. Every model has a text spec `art/specs/<id>.md` above its code: change spec → code → export → render (`06-art-style.md` → Model spec); the user steers on `design/models.html` (https://claude.ai/artifact/M3wB6NvSt8TaLpQTS64aUH; `node tools/models.js pack <dir>`).
- Section ids are shared: `§ship`, `§build`, `§modules`… are the headings of `docs/design/*.md`; the page makes each one an anchor (`gdd.html#ship`).
- Controls: point-to-move (hold = steer toward pointer, tap = fly to spot). No stick.
- Invented names are fine; keep real names for common tier 1–2 stuff, invented for tier 3+.
- No React. UI is uGUI built from C# (see `docs/architecture.md`).
- Every gameplay mechanic is a **feature plugin** that can be removed without breaking the core. New content is data, not code (`docs/architecture.md` → How to add things).
