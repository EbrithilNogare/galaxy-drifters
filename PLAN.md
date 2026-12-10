# Plan: Galaxy Drifters on Unity 6

Written 2026-12-09 for the AI sessions that follow. The user asked for it and answered its questions the same day.
The plan was argued by a second agent before it was written; its corrections are already inside.
**When every task in section 13 is done, delete this file.** Its lasting facts must by then live in their homes (section 14).

## 1. How to follow this plan
- Read this file, then `CLAUDE.md`. Use the `work` skill as always: the tasks in section 13 go onto the board first (step 0, done 2026-12-09), then one task at a time by the loop (`docs/agents.md`).
- Each task says what "done" means. A Unity task is done only when Unity built it (in a PC session or on GitHub) and the AI looked at its output.
- **Two kinds of session** (section 7): on the user's PC, with Unity, and in the cloud, without Unity. Tasks marked `[PC]` need Unity: do them in a PC session. In a cloud session, take a task without `[PC]`: Sim, data, server, tools, docs or design.
- If GitHub's Unity check (section 7) is red, the next PC session fixes it first.
- Anything not in this plan that needs a choice: ask the user (CLAUDE.md, "Grill the user"). Do not invent scope; "later" items wait for their trigger.

## 2. Decisions (log each in `docs/decisions.md` in task 1, dated 2026-12-09)
| # | Decision | Who | Rejected and why |
|---|---|---|---|
| 1 | **Unity 6.7 LTS** (6000.7.0f1; GameCI images for webgl, android and ios exist since 2026-12-09), URP, IL2CPP, for web, Android, iOS. Replaces 6.3 LTS plus a later upgrade. Closes the open question `engine` and the 2026-12-08 decision "decide by a phone test". | User | three.js (better for AI and web start time, but the user wants Unity) |
| 2 | **Game code may start**: infrastructure, then M1 flight. Replaces "no game code until the user says so". | User | |
| 3 | **Commits go straight to `main`**, as today. A red main is fixed first by the next session. No PRs, no try branches. | User | try branch + CI gate (AI's recommendation), PR auto-merge |
| 4 | **Unity runs in two places**: on GitHub with **GameCI**, on GitHub's own machines, with the free Personal licence as the secrets `UNITY_LICENSE`, `UNITY_EMAIL` and `UNITY_PASSWORD`; and in **AI sessions on the user's PC** through Unity's command line (about half the work). Cloud sessions never run Unity. | User | a self-hosted runner on the PC; the licence in cloud sessions; a Unity Pro serial (costs money) |
| 5 | **Web stays on GitHub Pages.** Unity's web files then need the decompression fallback; gzip only (decided 2026-12-09: Pages sends no header, and gzip unpacks faster than brotli). The server stays on Cloudflare (bearer tokens, CORS as in `docs/security.md`). | User | Cloudflare static assets on one origin with the API |
| 6 | **Phone start: at most 15 s the first time, 5 s when cached** (was 5 s). | User | web for desktop only; back to three.js |
| 7 | **Three manual build workflows**: web (→ GitHub Pages), Android and iOS. They exist from the start, and the user runs them when the game is in good shape. Store accounts and uploads only at the first store release. | User | builds on every push; web only until fun; stores now |
| 7b | **GitHub compiles and tests Unity automatically** on every push that touches `game/` or `data/` (GameCI test runner, no build, about 10–15 min), so a cloud session's mistake in Unity code shows quickly. | User | Unity checked only in PC sessions |
| 8 | **Remote balance config**: the server serves the current balance numbers, so store apps can be tuned without a new release. `data/` stays the only source. | User | |
| 9 | **Functional core**: every game rule is plain C# with no Unity reference (the **Sim**), built by Unity and by `dotnet` in cloud sessions. Unity code (the **View**) only draws state, plays sound and turns input into commands. If logic can live in the Sim, it must. | AI | logic in MonoBehaviours (untestable without Unity); DOTS/ECS (heavy, Unity-only) |
| 10 | **Feature folders**: a mechanic is one folder `game/Assets/_Game/Features/<Name>/` with `Sim/`, `View/`, `Tests~/`. Delete the folder and two list lines, and the mechanic is gone. | AI | separate top-level `sim/` package (every feature split over two trees) |
| 11 | **Data**: game data in `data/*.json`, one file per topic, moved out of `design/gdd-data.js` topic by topic when the game first needs it. C# records are its schema and validator. | AI | ScriptableObjects (Unity-only, design pages can't read them); JSON Schema + codegen (extra tool) |
| 12 | **Flat layout by purpose** (section 3). | AI | `apps/` + `packages/` (an extra level with no Nx/Turborepo behind it); Unity project at the root (Library, Temp and Logs at the root) |
| 13 | **uGUI** (Canvas), the pixel look from `docs/design-system.md`: 9-sliced frame sprites with Point filter, Departure Mono in TextMesh Pro, whole-number Canvas scale. Screens are built in C# from the UI kit, never as hand-edited prefabs (decision 14). No UI Toolkit. | User (2026-12-09, replaces the AI's UI Toolkit) | UI Toolkit (text files close to "DOM + CSS", easier for AI to edit) |
| 14 | **Assets by code**: one scene (`Boot.unity`); everything else is spawned from code and data. Models are `.glb` from the Blender kit (glTFast). Shaders are hand-written HLSL, input is `.inputactions` JSON, project settings are changed by Editor methods run through Unity's command line in a PC session. | AI | Shader Graph and hand-edited prefabs (binary-like YAML with GUIDs that the AI can't safely edit) |
| 15 | **Server stays TypeScript** on the Cloudflare Worker + D1 free plan. | AI | ASP.NET (costs money); .NET in a Worker (does not fit 3 MB / 10 ms); Unity Gaming Services (lock-in) |
| 16 | **No Git LFS, ever** (the user, 2026-12-10): plain git only; models are small and generated, and the guard keeps every file under 5 MB. | AI | LFS now (eats the free 10 GiB of bandwidth a month through CI checkouts) |

## 3. Target layout
Folders appear when their first file is needed, never empty "for later".
```
CLAUDE.md           rules for every session (≤100 lines); its Files table names every top-level entry
PLAN.md             this file, deleted when done
README.md LICENSE
package.json        npm workspaces and THE command index (section 11)
global.json         pins the .NET SDK (10.0.x) for the dotnet side
.editorconfig       C# and TS style (dotnet format reads it)
.gitattributes      * text=auto eol=lf (the Windows PC and the Linux cloud agree), binaries marked
.github/workflows/  check, unity-check, build-web, build-android, build-ios, deploy-server — each starts with a purpose comment
.githooks/          pre-commit guard (exists)
.claude/            skills/, settings.json (hook: create missing .meta files), agents/ (playtester, from m1-fly)
data/               ALL game data as JSON, one file per topic (ships.json, modules.json …)
game/               the Unity project
  CLAUDE.md         Unity traps for AI: .meta files, never hand-edit scenes or prefabs, Unity only in PC sessions and on GitHub
  Assets/_Game/     everything of ours (other folders in Assets are generated or third-party)
    Core/Sim/       loop at 30 Hz, world, commands, events, seeded random, save + upgrade steps   [no engine]
    Core/View/      tick driver, interpolation, camera, input → commands, model lookup
    Data/           C# records for data/*.json, loader, validation                                [no engine]
    UI/             uGUI kit, built from code: pixel frames, font, controls, Canvas scale (with the first screen)
    Features/<F>/   Sim/ [no engine] · View/ · Tests~/ (dotnet tests + scenarios; Unity ignores "~" folders)
    App/Sim/        FeatureList.cs: the Sim features that are on                                  [no engine]
    App/View/       Boot.unity, GameRoot (composition root), view feature list, platform services (storage, http, log sinks)
    DevTools/       Scenarios/ [no engine] scenario interpreter · Bridge/ TestBridge, debug overlay — dev builds only
    Platform/Web/   .jslib bridges (the WebGL template must live in Assets/WebGLTemplates/GD/: Unity's rule; no PWA yet)
    Art/            Models/ (.glb exported by art/), Shaders/ (HLSL), Fonts/, Textures/
    Editor/         build entry points (GameCI and `npm run unity`), data bake, import settings, project setup methods
    Generated/      baked data (git-ignored)
  Packages/manifest.json, packages-lock.json   ProjectSettings/
server/             Cloudflare Worker + D1 (TypeScript), as today; later /config and accounts
art/                Blender kit (Python): builds every model by code, exports into game/Assets/_Game/Art/Models/
design/             the user's design pages (gdd, garage, fleet, board, questions), renders/, drafts/ (was assets/sprites)
docs/               architecture, testing, dependencies, operations, security, quality, design/*, decisions
tests/              cross-feature only: scenarios/ (whole-game runs), saves/ (old saves that must still load)
tools/              check/ (checks split by topic), guard.js, version.js, balance.js, unity.js (Unity's command line, PC), unity-meta.js, dotnet.js, play/sim (C#), play/web (Playwright)
out/                local output: dotnet build, play results (git-ignored)
```
**Left:** `prototype/` (Blender kit → `art/`; the three.js art test, `models.js`, `models.blend`, `models.glb`, `pack.js` and `props.py` deleted in `m1-fly`, 2026-12-10), `assets/` (→ `design/drafts/`).
`frontend/` and `shared/` are never created; drop every mention. `contracts/` (OpenAPI shared by game and server) comes only with accounts (M6). Until then the log-field table in `docs/operations.md` is the one home.

## 4. Game architecture rules (✓ = a check enforces it)
- **Sim assemblies**: `noEngineReferences: true` ✓; compiled by `dotnet`, one project per asmdef, outside `game/` ✓ (`tools/dotnet.js`, output in `out/dotnet/`, never inside `Assets`); netstandard2.1 and C# 9, the same as Unity ✓.
  - Banned in the Sim ✓ (check, `tools/check/sim.js`): threads and tasks, file IO, `DateTime.Now`, `System.Random` and `UnityEngine.Random` (use the Sim's seeded random), mutable statics (Unity's fast Play Mode skips domain reloads), reflection.
  - No reflection anywhere in the engine-free code ✓: GD.Data reads JSON with our own small parser (Newtonsoft was dropped for its 2.2 MB, decisions 2026-12-10). Records need an `IsExternalInit` shim in Unity.
- **Assembly graph** ✓ (checked on the asmdef files):
  - `Features.X.Sim` uses only `Core.Sim` and `Data`.
  - `Features.X.View` uses `Core.View`, `UI` and `Features.X.Sim`.
  - A feature never uses another feature ✓. This is checked on the asmdef references and on the `GD.Features.<Other>` namespaces in the code.
  - `App` uses Core, Data, UI and all features, but never DevTools.
  - DevTools registers itself through `[RuntimeInitializeOnLoadMethod]`. It compiles only with the `GD_DEV` define ✓; the release build is scanned for its names.
- **Loop**: fixed 30 Hz tick; the View interpolates between the last two states and reads them, never owns them. Input becomes commands. Features talk through Sim events and Core components, as in today's `docs/architecture.md`.
- **Feature lists**: one line per feature in `App/Sim/FeatureList.cs` and `App/View/FeatureList.cs`. Every feature folder is in both lists, in `gdd-data.js` `tech.features`, and has tests ✓.
- **Determinism**: same build, same seed, same commands → the same run, exactly. Different runtimes (dotnet x64, IL2CPP on wasm, ARM phones) may differ in float math, so comparisons between runners use events and values with tolerances, never exact floats.
- **Save**: JSON with a version number and upgrade steps. Every file in `tests/saves/` must load ✓. No gzip (`GZipStream` is unreliable on web; the server's 16 KB limit is plenty (a save is about 4 KB at worst)). Revisit only if a save passes 128 KB.
- **Files** at most 300 lines ✓, C# included. Every file and folder under `game/Assets` has a `.meta`, and no `.meta` is left without its file ✓.
  - `tools/unity-meta.js --fix` writes them with fresh GUIDs; a Claude Code hook runs it after each edit there.
- **Unity's own files**: GitHub's Unity check fails if Unity changed or created any tracked file (it prints the diff). Settings change only through `Editor/` setup methods, run in a PC session (`npm run unity -- run <Method>`); the AI then commits what Unity wrote.
- **Project settings**:
  - URP, linear colour, WebGL 2, IL2CPP everywhere, stripping High (`Data/link.xml` keeps what GD.Data needs); web IL2CPP OptimizeSize, release code optimization DiskSize (decisions 2026-12-10).
  - Input System only; splash screen off; fast Play Mode (no domain reload); text serialisation with visible `.meta` files (Unity's defaults).
- **Packages**: start with URP, Input System, glTFast and Test Framework. Remove every template package nobody named. Each one has a line in `docs/dependencies.md` ✓.

## 5. Data
- `data/*.json` is the only source. A topic moves from `gdd-data.js` when the game first needs it, starting in m1-fly with what flight needs. A topic is never in both places ✓.
- The design pages keep their synchronous `<script>` loading: `tools/data.js` writes `design/data.gen.js` (`window.GDD_DATA = …`), which `gdd-data.js` merges into `GDD`. The check fails if it is out of date ✓.
  - The node tools (`check`, `balance`) and the Blender kit (plain Python JSON, no node needed any more) read `data/` directly.
  - Republish the design artifacts with the new files (`publish_files`).
- **One parse path**: `GD.Data` loads a map of topic → JSON text and validates it (types, ids, links: today's data checks move here and run in `dotnet test`).
  - The dotnet runner fills the map from `data/`.
  - Unity fills it from `Generated/Resources/gd-data.json`, which an Editor bake writes on editor load, before Play and before every build. The file is git-ignored.
- **Remote balance config (task `remote-config`, M4)**:
  - The Worker bundles the balance numbers from `data/` at deploy and serves `GET /config?schema=<n>`.
  - At start the game fetches it (2 s timeout, keeps the last good copy) and applies it over the bundled data.
  - `GD.Data` refuses anything that adds or removes ids. Changing a number = commit + server deploy, with no store release.
- `project` data (sections, openQuestions, decided, roadmap, tech, ui mock-ups) stays in `design/gdd-data.js`.
- `ship-rules.js` is deleted when the fitting feature ports it to C# (M3), together with the garage mock-up's logic. `balance.js` moves into the dotnet runner when the trade formulas exist in the Sim (M4), so each formula exists once.

## 6. How the AI plays, sees and tests the game
**Status (2026-12-10, tasks `play-loop`, `m1-fly`):** built: the `playtester` agent, snapshots that must differ (`differs`), the scenario format and interpreter, `npm run sim`, `npm run play -- <scenario>`, `runScenario`, `exportReplay`, `perf` (details: `docs/testing.md`). Not yet: `gd.camera`, starting from a save or fixture, `ci:*` scripts, the `play` skill, `play -- <scenario> --build <run-id>` in a cloud session (not tried).
**Scenario** = JSON:
- what it starts from: seed, data overrides, a save or a small fixture;
- a timeline of steps at given ticks: commands, expectations on the state (with tolerances), and snapshots (camera, name).

A feature's scenarios live in its `Tests~/`; whole-game runs in `tests/scenarios/`. A **replay** is a scenario recorded from real play: dev builds record seed + data hash + commands, and `gd.exportReplay()` (or the debug key) saves it. A playtester's "it broke" becomes a scenario.

The interpreter is written once, in C# (`DevTools/Scenarios`, no engine), and three runners use it:
1. **Sim runner** — any session, seconds, no Unity:
   - `npm run sim -- <scenario>` → `out/sim/<name>/`: `state-<snapshot>.json`, `events.ndjson`, `map-<snapshot>.svg`.
   - The SVG is a top-down tactical drawing: ships, headings, rocks, zones, pick-up radii. `tools/play` turns it into a PNG with the pre-installed Chromium, so the AI can look at it.
2. **Unity check** — GitHub, automatic: compile, import check, one PlayMode smoke test (`Boot` runs 300 frames with no error or exception in the log). No build.
   - The Sim's tests are not copied into Unity: they run in dotnet, where NUnit 4 differs from Unity's NUnit 3.5.
3. **Real build** — minutes:
   - **In a PC session**: `npm run unity -- build-web-dev`, then `npm run play -- <scenario>` against that build, in Chromium with the PC's real graphics card.
   - **In a cloud session**: `npm run play -- <scenario> --build <run-id>` downloads a dev build (`gh run download`) that the user made with `build-web` (input `dev`), and serves it locally with the right headers. If there is none, ask the user to run it.
   - It drives the build in headless Chromium through `window.gd`. Without a graphics card Chromium needs these flags, or WebGL draws black: `--use-gl=angle --use-angle=swiftshader-webgl --enable-unsafe-swiftshader`. Dev builds also have no MSAA, because anti-aliasing has also been reported to give black screenshots in headless Chromium.
   - It saves PNGs for phone landscape (844×390 ×3) and desktop (1920×1080), plus state JSON and the console log, into `out/play/<name>/`.
   - **TestBridge API** (dev builds only):
     - `ready`, `runScenario(json)`, `step(ticks)`, `state()`, `command(json)`;
     - `frames(n)`: awaits n rendered frames. Unity web renders on the browser's frame clock, so time is frozen and driven by `step`, and the View animates by Sim time;
     - `camera(json)`, `exportReplay()`, `log()`, `perf()`.
- `build-web` records the size of the `.wasm` and `.data` files in its summary, and fails over the budget in `docs/quality.md`.
- **Looking is part of done**: the AI opens the PNGs (Read tool) and judges them against `docs/quality.md` before it says "done". From m1-fly a `playtester` agent does this run-and-judge for each task.
- **Real players**: the web build reports `game_ready` (ms since the page opened) and errors to New Relic. That is how the 15 s / 5 s start rule is measured on real phones (NRQL, section 9).

## 7. Where Unity runs, and the pipelines
**Two kinds of AI session:**
- **PC session** (about half the work): Claude Code on the user's Windows PC. Unity 6.7 LTS is installed through Unity Hub, with its licence active.
  - `npm run unity -- compile | test | build-web-dev | build-android | run <Editor method>` (`tools/unity.js`): finds Unity from `ProjectVersion.txt` (the Hub's default folder, or `UNITY_EXE`), runs it in batch mode and prints the errors from its log.
  - Unity locks a project it has open. If the editor is open, the tool says so, and the AI asks the user to close it.
  - Every tool is a node script, so it runs on Windows and Linux alike: no bash-only commands in npm scripts or Claude hooks. A PC session also needs node 22, git, the .NET SDK 10 and Playwright's Chromium (the AI installs Chromium with `npx playwright install chromium`).
- **Cloud session**: no Unity. Sim, data, server, tools, docs and design.
  - It may make small changes to View code. GitHub's Unity check catches its mistakes, and the next PC session fixes a red check first.
- A board task that needs Unity has `[PC]` at the start of its note.

**Workflows** (all on GitHub's own machines):

| Workflow | When | What |
|---|---|---|
| `check.yml` (exists) | every push | `npm run check`: repo checks, guard, data validation, `dotnet test`, server type-check and tests, docs links, dead-thing checks (section 8) |
| `unity-check.yml` | every push touching `game/` or `data/` (decision 7b) | GameCI test runner: import + compile, the "Unity changed nothing" check, the PlayMode smoke test. No build. About 10–15 min |
| `build-web.yml` | **by hand, the user** | GameCI builder: release web build (no DevTools, scanned for secrets and bridge names) → GitHub Pages; sizes in the summary, fails over budget. Input `dev`: a dev build (with DevTools) as an artifact only, never on Pages |
| `build-android.yml` | **by hand, the user** | GameCI builder: Android APK (debug signing) as an artifact. Upload to Google Play joins at the first store release |
| `build-ios.yml` | **by hand, the user** | GameCI builder makes the Xcode project on ubuntu → `xcodebuild` without signing on GitHub's macOS machine (free for a public repo). TestFlight joins at the first store release |
| `deploy-server.yml` (today's `deploy.yml`, renamed) | tag `vX.Y`; by hand | as today, plus `/config` from `data/` |

**GameCI setup**:
- Use `game-ci/unity-test-runner` and `game-ci/unity-builder`.
- Cache `game/Library` with `actions/cache`, keyed by `packages-lock.json`, `ProjectSettings` and `Assets`. The builds run on `main`, so every run can read the cache.
- Free disk space before the Unity image is pulled: the images are big, and GitHub's machines have about 14 GB free.

**Licence**:
- Secrets: `UNITY_LICENSE` holds the contents of the PC's `Unity_lic.ulf` after Hub activation; also `UNITY_EMAIL` and `UNITY_PASSWORD`. Only the Unity workflows read them.
- These workflows are triggered only by `push` and `workflow_dispatch`. GitHub never gives secrets to pull requests from forks anyway.
- Jobs get `permissions: contents: read`; Pages deploy jobs get `pages: write` and `id-token: write`.

**Other**:
- Third-party actions are pinned by commit SHA.
- Turn on Dependabot **alerts** (security only, no update PRs; Renovate was declined).
- Version numbers: `X.Y.N` stays. Android `versionCode` and iOS build number = the commit count.

## 8. Nothing dead, nothing unknown (each a check in `tools/check/`)
- Every top-level entry of the repository is in the `CLAUDE.md` Files table; an unknown one fails. Deeper structure has exactly one home, `docs/architecture.md`. No README in every folder; `art/README.md` and `game/CLAUDE.md` are the only folder guides.
- Every direct dependency (npm, NuGet, Unity package, GitHub Action) is in `docs/dependencies.md` with one line on why; else fail. It also checks the one-version rule: a package used both in Unity and as a NuGet has one version.
- Every `npm run` script is named in `CLAUDE.md`; every workflow file starts with a comment saying why it exists and when it runs.
- No `.meta` without its file and no file without a `.meta`; no `bin/` or `obj/` inside `game/`.
- `TODO` only as `TODO(<board-task-id>)`, and the task must exist.
- Every doc is reachable from the `CLAUDE.md` knowledge table; every path a doc names exists (exists today).
- Unused private C# code fails in the Sim build (IDE0051/IDE0052 as errors).
- **Later, at their trigger**:
  - a scan for unused art assets (once `_Game/Art` passes about 50 files);
  - `knip` for unused TS exports (when the server grows with accounts).

## 9. Server, observability, production
- **Server**: unchanged, as in `docs/architecture.md`, `docs/operations.md` and `docs/security.md`: Worker + D1, plain SQL migrations, bearer tokens, CPU under 10 ms.
  - New: `/config` (section 5).
  - With accounts (M6): `contracts/api.yaml` (OpenAPI 3.1) becomes the one home of the API. Server types are generated from it; C# DTOs are tested against its examples. D1 Time Travel goes into the runbook for restores.
- **New Relic stays the one place for logs** (decided). The fields are the same as in `docs/operations.md`.
  - **Web**: the browser agent is an external script in the WebGL template, and the CSP adds `'wasm-unsafe-eval'`.
  - The C# logger has sinks: Unity console in dev, and New Relic through a `.jslib` (`log`, `noticeError` from `Application.logMessageReceived`, event `game_ready`).
  - **Mobile**: the New Relic Unity agent (Android/iOS, crashes) comes with the first store release.
  - **AI access**: a read-only New Relic user key, saved as a network secret of this cloud environment (`request_credential`, host `api.newrelic.com`, header `API-Key`). The AI runs NRQL through NerdGraph, and the runbook lists the queries: errors by version, `game_ready` percentiles per device, server CPU.
- **Later**:
  - Alert policies (error rate, 5xx) mailed to the user — when there are players.
  - A privacy policy and the store data-safety forms — before the first public or store release.

## 10. Security changes (into `docs/security.md`)
- **Guard**:
  - New secret files: `*.keystore`, `*.jks`, `*.p8`, `*.p12`, `*.mobileprovision`, `*.ulf`, `*.alf`.
  - New C# rules: no certificate bypass (`certificateHandler`, `ServerCertificateValidationCallback`), no `BinaryFormatter`, no token in `PlayerPrefs` outside `SessionStore`, no `Debug.Log` of secrets, plus the Sim bans (section 4).
  - It scans the release web build for secrets and DevTools names.
- **Tokens**:
  - Web: only through `SessionStore` (IndexedDB, behind the CSP).
  - Mobile: the Keychain on iOS, the Keystore on Android, when accounts reach the apps.
  - Sign-in rules stay. iOS apps that offer Google sign-in may need Sign in with Apple (App Store guideline 4.8): decide at M6.
- **CSP**: Unity web needs `'wasm-unsafe-eval'`. The template has no inline script; the New Relic loader is a file.
- **Unity licence secrets**: only the Unity workflows read them (section 7). The guard blocks `*.ulf` files, so the licence never lands in the repository.

## 11. Commands and cloud sessions
**Commands** (root `package.json`, listed in `CLAUDE.md`):

| Command | Does |
|---|---|
| `check` | everything a cloud session can verify |
| `test` | dotnet + server tests |
| `sim` | scenario in the Sim |
| `play` | scenario in the real web build |
| `unity` | Unity's command line (PC sessions only) |
| `fix` | `.meta` files, `dotnet format` |
| `data` | regenerate `design/data.gen.js` |
| `ci:watch` | `gh run watch` |
| `ci:failed` | `gh run view --log-failed` |
| `ci:get` | `gh run download` |
| `server` | as today |

**Cloud environment** `galaxy-drifters env`:
- Measured: unrestricted network, no setup script; Ubuntu 24.04, node 22, Playwright + Chromium and `gh` pre-installed.
- `apt-get install -y dotnet-sdk-10.0` works (Ubuntu's package).
- In task `sim-core`, after the AI has run them itself, save the setup script with `update_environment`: `apt-get install -y dotnet-sdk-10.0`, then `npm ci` in the repository.
- Also offer the user to put Blender into it (as in their `Blender (headless)` environment), so art and code share one environment.

## 12. The user's jobs (the AI cannot do these)
1. Install Unity Hub and Unity **6.7 LTS** (6000.7.0f1, or the patch named in task `unity-spike-build`) with the WebGL, Android (SDK, NDK, JDK) and iOS modules, and sign in. That activates the free Personal licence.
2. Add the GitHub Actions secrets `UNITY_LICENSE` (the contents of `C:\ProgramData\Unity\Unity_lic.ulf`), `UNITY_EMAIL` and `UNITY_PASSWORD`.
3. Set up PC sessions: Claude Code on the PC, with node 22, git and the .NET SDK 10.
4. GitHub settings: Pages → source "GitHub Actions"; Dependabot alerts on.
5. **Phone gate**: run `build-web`, open the Pages link on an Android phone and an iPhone, and tell the AI the first and second start times and whether it runs smoothly.
6. Run the three build workflows when the game is in good shape. When GameCI reports an expired licence, activate again in Unity Hub and update `UNITY_LICENSE`.
7. Give the AI a read-only New Relic user key through the credential form.
8. **Later**:
   - Google Play account ($25): new personal accounts need a closed test with 12 testers for 14 days before going public.
   - Apple Developer account ($99 a year), with an App Store Connect API key.
   - The app's bundle id: the AI asks first.

## 13. Tasks, in order (put them on the board in step 0; every task ends with `node tools/check.js` passing)
| id | size | milestone | blocked by | Done when |
|---|---|---|---|---|
| `unity-spike-build` `[PC]` | M | M0 | user jobs 1–4 | The decisions in section 2 are in `docs/decisions.md`, and the `CLAUDE.md` line about no game code is replaced. `tools/unity.js` works. A minimal project (`manifest.json`, `ProjectVersion.txt`, the URP asset made by an Editor method, Boot scene, one `GameRoot` drawing one `.glb`) was opened by Unity's command line and committed with everything Unity wrote. `unity-check.yml` is green on GitHub, **which proves the Personal licence works in GameCI**. The three build workflows exist. The user ran `build-web` with three compressions (Brotli + fallback, gzip + fallback, none), and their download sizes are measured (done; gzip kept, 2026-12-09). |
| `unity-spike-play` `[PC]` | M | M0 | `unity-spike-build` | A local dev build was played by Playwright on the PC, and a `dev` artifact from `build-web` in a cloud session (SwiftShader). Both render **not black**, and the AI looked at the PNGs. The user ran `build-android` and `build-ios` green once, and did the phone gate (user job 5). If the phone gate fails even 15 s / 5 s, stop and ask the user. |
| `unity-docs` | M | M0 | `unity-spike-play` | Rewritten from this plan and the spike's numbers: `docs/architecture.md` (≤150 lines), new `docs/testing.md` and `docs/dependencies.md`, `operations.md` (PC and cloud sessions, GameCI, Pages, workflows), `security.md`, `quality.md` (15 s / 5 s, size budget), `CLAUDE.md` (Files table, commands), `gdd-data.js` `tech` (stack, features), the `work` skill (`[PC]` tasks, red Unity check first), `game/CLAUDE.md`. Design doc republished. Board cleaned (section 14). |
| `repo-move` | M | M0 | `unity-docs` | Blender kit in `art/` (export path → `game/Assets/_Game/Art/Models/`, the `ship-model` skill and `06-art-style.md` paths updated), `assets/` → `design/drafts/` (paths in pages, `story-data.js` and `check.js`), `.gitattributes` / `.gitignore` for Unity, `tools/check/` split by topic, folder-map and dependency checks. |
| `sim-core` | M | M1 | `repo-move` | `Core/Sim`, `GD.Data` (loader and validator, no topics yet), `tools/dotnet.js`, `tools/unity-meta.js` + hook, guard C# rules, `dotnet test` in check. Cloud setup script saved. |
| `unity-shell` `[PC]` | M | M1 | `sim-core` | `Core/View` (tick driver, interpolation, camera at about 24°, point-to-move input → commands), `App` (feature lists, Boot), data bake, smoke test, DevTools bridge for web. |
| `play-loop` `[PC]` | M | M1 | `unity-shell` | Scenario format + interpreter, `npm run sim` (SVG → PNG), `npm run play` (local build on the PC, `dev` artifact in the cloud), replay export, `ci:*` scripts, a `play` skill. |
| `m1-fly` (exists) `[PC]` | M | M1 | `play-loop` | Flight as a feature (Sim, View, `Tests~`, scenarios). The ship data moved into `data/`. The Nano model (`<ship>.glb` + `parts.glb`, instanced) flies; the AI looked at the screenshots. A `playtester` agent exists. The three.js art test, `props.py` and the old exports are deleted. ✓ Built 2026-12-10 (flight, `data/ships.json` and `flight.json`, playtester, `prototype/` gone). |
| `nr-web` `[PC]` | S | M1 | `unity-shell` | The New Relic browser agent and logger sinks; `game_ready` visible through NRQL by the AI; the runbook's queries. |
| `ui-kit` (was `ui-split-test`) `[PC]` | S | M1 | `unity-shell` | The pixel GUI in uGUI, built from code, pixel for pixel at phone, Full HD and 1.5× (screenshots compared). |
| `remote-config` `[PC]` | S | M4 | `m1-fly` | `/config` + game fetch + validation, with a test that an old app gets new numbers. |

Ideas for the board (status `idea`, wait for their trigger): `contracts` (M6, accounts), `store-release` (stores, New Relic mobile, signing, fastlane), `addressables` (when the web build passes its size budget), `unused-assets`, `alerts`, `privacy`.

## 14. Update and delete
- **Board**:
  - Delete `engine-test` (decided), `m1-base` (replaced by `sim-core` / `unity-shell` / `play-loop`) and `retire-props` (inside `m1-fly`).
  - Rewrite `ui-split-test` as `ui-kit`; set `m1-fly` blocked by `play-loop`; put `[PC]` in the notes of tasks that need Unity.
  - `infra-next` note: GitHub Pages stays, Dependabot alerts, New Relic in `nr-web`.
- **`gdd-data.js`**: `tech.stack` becomes C#, Unity 6.7 LTS + URP, uGUI, NUnit (dotnet), Unity's PWA template, Unity native Android/iOS (not Capacitor), GitHub Pages, Workers + D1, New Relic, GameCI on GitHub Actions. Remove TypeScript-for-the-game, Vite, Vitest, Capacitor and DOM. `openQuestions` `engine` → `decided`.
- **Docs** lose every mention of Vite, `frontend/`, `shared/`, `window.gd` in TS, `features.config.ts`, `localStorage` `session.ts`, PixiJS.
- **This file**: deleted in the last task of section 13 that is not an idea.

## 15. Risks and fallbacks
| Risk | Sign | Fallback |
|---|---|---|
| GameCI cannot use the Personal licence (Unity no longer supports manual activation of Personal; GameCI's way works for many but can break) | `unity-check` red with a licence error in the spike | ask the user: a self-hosted runner on the PC using the Hub's licence, or a Unity Pro seat |
| No PC session for a long time | `[PC]` tasks wait | cloud tasks meanwhile. If it becomes a habit, offer the user the declined option: the licence in cloud sessions (the editor download works there: 4.5 GB, measured) |
| Unity editor open on the PC | `tools/unity.js` reports the project lock | the AI asks the user to close it |
| Unity web too slow on phones | phone gate, `game_ready` in New Relic | ask the user: web for desktop only, or Addressables to shrink the first download |
| Headless WebGL black or broken | spike | the SwiftShader flags above, no MSAA; else screenshots only in PC sessions, with the real graphics card |
| `gh run download` blocked in a cloud session | spike | the network is unrestricted today; else `update_environment` for the artifact host |
| Unity rewrites files | "Unity changed nothing" check | run the `Editor/` method in a PC session and commit the result, never hand-merge |
| Personal licence expires | GameCI fails with a licence error | the user activates again in Unity Hub and updates `UNITY_LICENSE` |

## 16. What this follows
- Software Engineering at Google (Winters, Manshreck, Wright): one-version rule, small/large tests, code as a liability.
- Potvin & Levenberg, "Why Google stores billions of lines of code in a single repository" (monorepo: atomic changes, one toolchain).
- Forsgren, Humble, Kim, *Accelerate*: trunk-based development, small batches, fast feedback.
- Nygard's decision records (our `decisions.md`).
- Bernhardt's "functional core, imperative shell" (the Sim/View split).
- Nystrom, *Game Programming Patterns*: game loop with fixed step, command, event queue, component.
- Unity's guides: project organisation and version control, assembly definitions, Test Framework.
- GameCI's documentation (Unity in GitHub Actions).

**Facts checked on 2026-12-08/09**:
- Unity 6.7 LTS (6000.7.0f1) is the newest LTS; GameCI has its ubuntu webgl, android and ios images (Docker Hub `unityci/editor`, checked 2026-12-09).
- Unity Personal can't be activated from the command line (only the Hub does it), so GameCI uses the licence file.
- Unity web needs Content-Encoding headers, or the decompression fallback.
- The New Relic Unity agent covers Android and iOS only.
- GitHub LFS free tier: 10 GiB of storage and 10 GiB of bandwidth.
- Unity's MCP server needs a Unity subscription and a running editor, so it is not used here.
