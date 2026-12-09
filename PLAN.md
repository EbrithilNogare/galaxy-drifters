# Plan: Galaxy Drifters on Unity 6

Written 2026-12-09 for the AI sessions that follow. The user asked for it and answered its questions the same day.
The plan was argued by a second agent before it was written; its corrections are already inside.
**When every task in section 13 is done, delete this file.** Its lasting facts must by then live in their homes (section 14).

## 1. How to follow this plan
- Read this file, then `CLAUDE.md`. Use the `work` skill as always: the tasks in section 13 go onto the board first (step 0), then one task per session.
- Each task says what "done" means. A Unity task is done only when the runner (section 7) built it and the AI looked at its output.
- If the runner is offline (a Unity job has waited over an hour), tell the user. Meanwhile take a task that needs no Unity: Sim, data, server, tools or docs.
- Anything not in this plan that needs a choice: ask the user (CLAUDE.md, "Grill the user"). Do not invent scope; "later" items wait for their trigger.

## 2. Decisions (log each in `docs/decisions.md` in task 1, dated 2026-12-09)
| # | Decision | Who | Rejected and why |
|---|---|---|---|
| 1 | **Unity 6.3 LTS** (newest 6000.3 patch; 6000.3.30f1 seen 2026-12-08), URP, IL2CPP, for web, Android, iOS. One planned upgrade to the next LTS (6.7, in beta in Nov 2026). Closes the open question `engine` and the 2026-12-08 decision "decide by a phone test". | User | three.js (better for AI and web start time, but the user wants Unity) |
| 2 | **Game code may start**: infrastructure, then M1 flight. Replaces "no game code until the user says so". | User | |
| 3 | **Commits go straight to `main`**, as today. A red main is fixed first by the next session. No PRs, no try branches. | User | try branch + CI gate (AI's recommendation), PR auto-merge |
| 4 | **Unity runs on a GitHub self-hosted runner on the user's Windows PC.** No Unity licence file on GitHub or in cloud sessions. Cloud sessions never run Unity. | User | licence in GitHub secrets + cloud sessions; Unity Pro serial (costs money) |
| 5 | **Web stays on GitHub Pages.** Unity's web files then need the decompression fallback; the spike measures which compression starts fastest there. The server stays on Cloudflare (bearer tokens, CORS as in `docs/security.md`). | User | Cloudflare static assets on one origin with the API |
| 6 | **Phone start: at most 15 s the first time, 5 s when cached** (was 5 s). | User | web for desktop only; back to three.js |
| 7 | **Android and iOS builds run in CI from the start** (nightly); store accounts and uploads only at the first store release. | User | web only until fun; stores now |
| 8 | **Remote balance config**: the server serves the current balance numbers, so store apps can be tuned without a new release. `data/` stays the only source. | User | |
| 9 | **Functional core**: every game rule is plain C# with no Unity reference (the **Sim**), built by Unity and by `dotnet` in cloud sessions. Unity code (the **View**) only draws state, plays sound and turns input into commands. If logic can live in the Sim, it must. | AI | logic in MonoBehaviours (untestable without Unity); DOTS/ECS (heavy, Unity-only) |
| 10 | **Feature folders**: a mechanic is one folder `game/Assets/_Game/Features/<Name>/` with `Sim/`, `View/`, `Tests~/`. Delete the folder and two list lines, and the mechanic is gone. | AI | separate top-level `sim/` package (every feature split over two trees) |
| 11 | **Data**: game data in `data/*.json`, one file per topic, moved out of `design/gdd-data.js` topic by topic when the game first needs it. C# records are its schema and validator. | AI | ScriptableObjects (Unity-only, design pages can't read them); JSON Schema + codegen (extra tool) |
| 12 | **Flat layout by purpose** (section 3). | AI | `apps/` + `packages/` (an extra level with no Nx/Turborepo behind it); Unity project at the root (Library, Temp and Logs at the root) |
| 13 | **UI Toolkit** (UXML + USS, text files close to the decided "DOM + CSS"), the pixel look from `docs/design-system.md`. No uGUI. | AI | uGUI (prefab-heavy, hard for AI to edit) |
| 14 | **Assets by code**: one scene (`Boot.unity`); everything else is spawned from code and data. Models are `.glb` from the Blender kit (glTFast). Shaders are hand-written HLSL, input is `.inputactions` JSON, project settings are changed by Editor methods the runner executes. | AI | Shader Graph and hand-edited prefabs (binary-like YAML with GUIDs that the AI can't safely edit) |
| 15 | **Server stays TypeScript** on the Cloudflare Worker + D1 free plan. | AI | ASP.NET (costs money); .NET in a Worker (does not fit 3 MB / 10 ms); Unity Gaming Services (lock-in) |
| 16 | **No Git LFS** for now: models are small and generated, and the guard keeps every file under 5 MB. Revisit when sound arrives (M7). | AI | LFS now (eats the free 10 GiB of bandwidth a month through CI checkouts) |

## 3. Target layout
Folders appear when their first file is needed, never empty "for later".
```
CLAUDE.md           rules for every session (≤100 lines); its Files table names every top-level entry
PLAN.md             this file, deleted when done
README.md LICENSE
package.json        npm workspaces and THE command index (section 11)
global.json         pins the .NET SDK (10.0.x) for the dotnet side
.editorconfig       C# and TS style (dotnet format reads it)
.gitattributes      * text=auto eol=lf (the Windows runner and the Linux cloud agree), binaries marked
.github/workflows/  check, unity, mobile, deploy-web, deploy-server — each starts with a purpose comment
.githooks/          pre-commit guard (exists)
.claude/            skills/, settings.json (hook: create missing .meta files), agents/ (playtester, from m1-fly)
data/               ALL game data as JSON, one file per topic (ships.json, modules.json …)
game/               the Unity project
  CLAUDE.md         Unity traps for AI: .meta files, never hand-edit scenes or prefabs, Unity only on the runner
  Assets/_Game/     everything of ours (other folders in Assets are generated or third-party)
    Core/Sim/       loop at 30 Hz, world, commands, events, seeded random, save + upgrade steps   [no engine]
    Core/View/      runner, interpolation, camera, input → commands, model lookup
    Data/           C# records for data/*.json, loader, validation                                [no engine]
    UI/             UI Toolkit kit: theme USS, pixel frames, font, controls (with the first screen)
    Features/<F>/   Sim/ [no engine] · View/ · Tests~/ (dotnet tests + scenarios; Unity ignores "~" folders)
    App/Sim/        FeatureList.cs: the Sim features that are on                                  [no engine]
    App/View/       Boot.unity, GameRoot (composition root), view feature list, platform services (storage, http, log sinks)
    DevTools/       Scenarios/ [no engine] scenario interpreter · Bridge/ TestBridge, debug overlay — dev builds only
    Platform/Web/   WebGL template (Unity's PWA template, no inline scripts), .jslib bridges
    Art/            Models/ (.glb exported by art/), Shaders/ (HLSL), Fonts/, Textures/
    Editor/         build entry points for the runner, data bake, import settings, project setup methods
    Generated/      baked data (git-ignored)
  Packages/manifest.json, packages-lock.json   ProjectSettings/
server/             Cloudflare Worker + D1 (TypeScript), as today; later /config and accounts
art/                Blender kit (Python): builds every model by code, exports into game/Assets/_Game/Art/Models/
design/             the user's design pages (gdd, garage, fleet, board, questions), renders/, drafts/ (was assets/sprites)
docs/               architecture, testing, dependencies, operations, security, quality, design/*, decisions
tests/              cross-feature only: scenarios/ (whole-game runs), saves/ (old saves that must still load)
tools/              check/ (checks split by topic), guard.js, version.js, balance.js, unity-meta.js, dotnet.js, play/sim (C#), play/web (Playwright)
out/                local output: dotnet build, play results (git-ignored)
```
**Leaves:** `prototype/` (Blender kit → `art/`; the three.js art test, `models.js`, `models.blend`, `models.glb`, `pack.js` and `props.py` are deleted once the Nano flies in Unity), `assets/` (→ `design/drafts/`).
`frontend/` and `shared/` are never created; drop every mention. `contracts/` (OpenAPI shared by game and server) comes only with accounts (M6). Until then the log-field table in `docs/operations.md` is the one home.

## 4. Game architecture rules (✓ = a check enforces it)
- **Sim assemblies**: `noEngineReferences: true` ✓; compiled by `dotnet` from one generated `Sim.csproj` outside `game/` ✓ (`tools/dotnet.js`, output in `out/dotnet/`, never inside `Assets`); netstandard2.1 and C# 9, the same as Unity ✓.
  - Banned in the Sim ✓ (guard): threads and tasks, file IO, `DateTime.Now`, `System.Random` and `UnityEngine.Random` (use the Sim's seeded random), mutable statics (Unity's fast Play Mode skips domain reloads), reflection.
  - Only `GD.Data` may use reflection: Newtonsoft through `com.unity.nuget.newtonsoft-json`, with the same version pinned in NuGet ✓, and a `link.xml` so IL2CPP keeps it. Records need an `IsExternalInit` shim in Unity.
- **Assembly graph** ✓ (checked on the asmdef files):
  - `Features.X.Sim` uses only `Core.Sim` and `Data`.
  - `Features.X.View` uses `Core.View`, `UI` and `Features.X.Sim`.
  - A feature never uses another feature ✓. This is checked on the asmdef references and on the `GD.Features.<Other>` namespaces in the code.
  - `App` uses Core, Data, UI and all features, but never DevTools.
  - DevTools registers itself through `[RuntimeInitializeOnLoadMethod]`. It compiles only with the `GD_DEV` define ✓; the release build is scanned for its names.
- **Loop**: fixed 30 Hz tick; the View interpolates between the last two states and reads them, never owns them. Input becomes commands. Features talk through Sim events and Core components, as in today's `docs/architecture.md`.
- **Feature lists**: one line per feature in `App/Sim/FeatureList.cs` and `App/View/FeatureList.cs`. Every feature folder is in both lists, in `gdd-data.js` `tech.features`, and has tests ✓.
- **Determinism**: same build, same seed, same commands → the same run, exactly. Different runtimes (dotnet x64, IL2CPP on wasm, ARM phones) may differ in float math, so comparisons between runners use events and values with tolerances, never exact floats.
- **Save**: JSON with a version number and upgrade steps. Every file in `tests/saves/` must load ✓. No gzip (`GZipStream` is unreliable on web; the server's 256 KB limit is plenty). Revisit only if a save passes 128 KB.
- **Files** at most 300 lines ✓, C# included. Every file and folder under `game/Assets` has a `.meta`, and no `.meta` is left without its file ✓.
  - `tools/unity-meta.js --fix` writes them with fresh GUIDs; a Claude Code hook runs it after each edit there.
- **Unity's own files**: the runner fails if Unity changed or created any tracked file (it prints the diff). Settings change only through `Editor/` setup methods that the runner's `unity-setup` job runs and commits back (section 7).
- **Project settings**:
  - URP, linear colour, WebGL 2, IL2CPP everywhere, stripping Medium with `link.xml`.
  - Input System only; splash screen off; fast Play Mode (no domain reload); text serialisation with visible `.meta` files (Unity's defaults).
- **Packages**: start with URP, Input System, glTFast, Newtonsoft and Test Framework. Remove every template package nobody named. Each one has a line in `docs/dependencies.md` ✓.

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
**Scenario** = JSON:
- what it starts from: seed, data overrides, a save or a small fixture;
- a timeline of steps at given ticks: commands, expectations on the state (with tolerances), and snapshots (camera, name).

A feature's scenarios live in its `Tests~/`; whole-game runs in `tests/scenarios/`. A **replay** is a scenario recorded from real play: dev builds record seed + data hash + commands, and `gd.exportReplay()` (or the debug key) saves it. A playtester's "it broke" becomes a scenario.

The interpreter is written once, in C# (`DevTools/Scenarios`, no engine), and three runners use it:
1. **Sim runner** — cloud, seconds, no Unity:
   - `npm run sim -- <scenario>` → `out/sim/<name>/`: `state-<snapshot>.json`, `events.ndjson`, `map-<snapshot>.svg`.
   - The SVG is a top-down tactical drawing: ships, headings, rocks, zones, pick-up radii. `tools/play` turns it into a PNG with the pre-installed Chromium, so the AI can look at it.
2. **Unity on the runner** — compile, import check, one PlayMode smoke test (`Boot` runs 300 frames with no error or exception in the log), then a **dev web build** uploaded as a CI artifact.
   - The Sim's tests are not copied into Unity: they run in dotnet, where NUnit 4 differs from Unity's NUnit 3.5.
3. **Real build** — cloud or CI, minutes:
   - `npm run play -- <scenario> [--build <path|run-id|latest>]` downloads the dev build (`gh run download`) and serves it locally with the right headers.
   - It drives the build in headless Chromium through `window.gd`. Chromium needs these flags, or WebGL draws black: `--use-gl=angle --use-angle=swiftshader-webgl --enable-unsafe-swiftshader`. Dev builds also have no MSAA, because anti-aliasing has also been reported to give black screenshots in headless Chromium.
   - It saves PNGs for phone landscape (844×390 ×3) and desktop (1920×1080), plus state JSON and the console log, into `out/play/<name>/`.
   - **TestBridge API** (dev builds only):
     - `ready`, `runScenario(json)`, `step(ticks)`, `state()`, `command(json)`;
     - `frames(n)`: awaits n rendered frames. Unity web renders on the browser's frame clock, so time is frozen and driven by `step`, and the View animates by Sim time;
     - `camera(json)`, `exportReplay()`, `log()`, `perf()`.
- CI runs every scenario on every web build (an ubuntu job, the same Chromium setup as the cloud) and keeps the screenshots as artifacts. It also records the size of the `.wasm` and `.data` files and fails over the budget in `docs/quality.md`.
- **Looking is part of done**: the AI opens the PNGs (Read tool) and judges them against `docs/quality.md` before it says "done". From m1-fly a `playtester` agent does this run-and-judge for each task.
- **Real players**: the web build reports `game_ready` (ms since the page opened) and errors to New Relic. That is how the 15 s / 5 s start rule is measured on real phones (NRQL, section 9).

## 7. Pipelines and the runner
| Workflow | Runs on | When | What |
|---|---|---|---|
| `check.yml` (exists) | GitHub ubuntu | every push | `npm run check`: repo checks, guard, data validation, `dotnet test`, server type-check and tests, docs links, dead-thing checks (section 8) |
| `unity.yml` | runner `[self-hosted, unity]`, then ubuntu | push to `main` touching `game/`, `data/`, `tests/`, `art/`; by hand | runner: import + compile, "Unity changed nothing" check, smoke test, dev web build → artifact. ubuntu: scenario suite + size budget → screenshots as artifacts |
| `unity-setup` (job in `unity.yml`, by hand only) | runner | `gh workflow run` with an Editor method name | runs the method (create the URP asset, change settings, import settings), commits Unity's result back to `main` |
| `mobile.yml` | runner, then GitHub macOS | nightly if `main` changed; by hand | Android APK (debug signing); iOS Xcode project → `xcodebuild` without signing on macOS (free for a public repo). Store uploads join at the first store release |
| `deploy-web.yml` | runner, then ubuntu | tag `vX.Y`; by hand (the AI may run it after a task, so the user can try it on a phone) | release web build (no DevTools, scanned for secrets and bridge names) → GitHub Pages |
| `deploy-server.yml` (today's `deploy.yml`, renamed) | ubuntu | tag `vX.Y`; by hand | as today, plus `/config` from `data/` |

**The runner** (the user's PC):
- Windows, Unity 6.3 LTS from Unity Hub with the WebGL, Android and iOS modules. The Personal licence is activated by the Hub; no licence file anywhere else.
- The runner runs as a Windows service under its own **standard (non-admin) local account**, with labels `self-hosted, unity`.
- Checkout uses `clean: false`, so `game/Library` stays between runs and builds are incremental.
- A job waits up to 24 h for an offline runner, then fails.

**Security** (the repository is public; GitHub warns that pull requests from forks can run code on self-hosted runners):
- A workflow with a self-hosted job may only be triggered by `push`, `schedule` or `workflow_dispatch`, never by `pull_request*` or `issue_comment` ✓ (check.js reads the workflows).
- Repository setting: fork pull request workflows need approval for all outside contributors.
- Jobs get `permissions: contents: read`, except the setup job (`contents: write`).
- The guard bans `System.Diagnostics.Process` and raw sockets in `game/` without `guard:allow <reason>`.
- Code pushed to `main` runs on the user's PC: treat every Editor script that way.

**Other**:
- Third-party actions are pinned by commit SHA.
- Turn on Dependabot **alerts** (security only, no update PRs; Renovate was declined).
- Version numbers: `X.Y.N` stays. Android `versionCode` and iOS build number = the commit count.

## 8. Nothing dead, nothing unknown (each a check in `tools/check/`)
- Every top-level entry of the repository is in the `CLAUDE.md` Files table; an unknown one fails. Deeper structure has exactly one home, `docs/architecture.md`. No README in every folder; `art/README.md` and `game/CLAUDE.md` are the only folder guides.
- Every direct dependency (npm, NuGet, Unity package, GitHub Action) is in `docs/dependencies.md` with one line on why; else fail. It also checks the one-version rule: the same Newtonsoft version in Unity and NuGet.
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
- **Runner**: the rules in section 7.

## 11. Commands and cloud sessions
**Commands** (root `package.json`, listed in `CLAUDE.md`):

| Command | Does |
|---|---|
| `check` | everything a cloud session can verify |
| `test` | dotnet + server tests |
| `sim` | scenario in the Sim |
| `play` | scenario in the real web build |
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
1. Install Unity Hub and Unity **6.3 LTS** (the exact patch named in task `unity-spike-build`) with the WebGL, Android (SDK, NDK, JDK) and iOS modules, and sign in. That activates the free Personal licence.
2. Create a standard Windows account for the runner, and register a GitHub self-hosted runner for this repository as a service under it, with labels `self-hosted, unity`. The AI writes the exact steps into `docs/operations.md` in the spike.
3. GitHub settings:
   - Actions → fork pull request workflows need approval for all outside contributors.
   - Pages → source "GitHub Actions".
   - Dependabot alerts on.
4. **Phone gate**: open the Pages link on an Android phone and an iPhone, and tell the AI the first and second start times and whether it runs smoothly.
5. Keep the PC and runner on when Unity work should happen. Open Unity Hub when a build fails with a licence error.
6. Give the AI a read-only New Relic user key through the credential form.
7. **Later**:
   - Google Play account ($25): new personal accounts need a closed test with 12 testers for 14 days before going public.
   - Apple Developer account ($99 a year), with an App Store Connect API key.
   - The app's bundle id: the AI asks first.

## 13. Tasks, in order (put them on the board in step 0; every task ends with `node tools/check.js` passing)
| id | size | milestone | blocked by | Done when |
|---|---|---|---|---|
| `unity-spike-build` | M | M0 | user jobs 1–3 | The decisions in section 2 are in `docs/decisions.md`, and the `CLAUDE.md` line about no game code is replaced. A minimal project (by hand: `manifest.json`, `ProjectVersion.txt`, Boot scene, one `GameRoot` drawing one `.glb`) was normalised by `unity-setup` and committed. `unity.yml` builds a dev web build on the runner. Release builds with three compressions (Brotli + fallback, gzip + fallback, none) are on Pages, and their download sizes are measured. |
| `unity-spike-play` | M | M0 | `unity-spike-build` | A cloud session downloaded the dev build, Playwright rendered it **not black**, and the AI looked at the PNG. Android APK and iOS `xcodebuild` are green once. User job 4 (phone gate) is done. Pick the fastest compression. If the phone gate fails even 15 s / 5 s, stop and ask the user. |
| `unity-docs` | M | M0 | `unity-spike-play` | Rewritten from this plan and the spike's numbers: `docs/architecture.md` (≤150 lines), new `docs/testing.md` and `docs/dependencies.md`, `operations.md` (runner, Pages, workflows), `security.md`, `quality.md` (15 s / 5 s, size budget), `CLAUDE.md` (Files table, commands), `gdd-data.js` `tech` (stack, features), the `work` skill (runner offline), `game/CLAUDE.md`. Design doc republished. Board cleaned (section 14). |
| `repo-move` | M | M0 | `unity-docs` | Blender kit in `art/` (export path → `game/Assets/_Game/Art/Models/`, the `ship-model` skill and `06-art-style.md` paths updated), `assets/` → `design/drafts/` (paths in pages, `story-data.js` and `check.js`), `.gitattributes` / `.gitignore` for Unity, `tools/check/` split by topic, folder-map and dependency checks. |
| `sim-core` | M | M1 | `repo-move` | `Core/Sim`, `GD.Data` (loader and validator, no topics yet), `tools/dotnet.js`, `tools/unity-meta.js` + hook, guard C# rules, `dotnet test` in check. Cloud setup script saved. |
| `unity-shell` | M | M1 | `sim-core` | `Core/View` (runner, interpolation, camera at about 24°, point-to-move input → commands), `App` (feature lists, Boot), data bake, smoke test, DevTools bridge for web. |
| `play-loop` | M | M1 | `unity-shell` | Scenario format + interpreter, `npm run sim` (SVG → PNG), `npm run play`, the scenario job in `unity.yml`, replay export, `ci:*` scripts, a `play` skill. |
| `m1-fly` (exists) | M | M1 | `play-loop` | Flight as a feature (Sim, View, `Tests~`, scenarios). The ship data moved into `data/`. The Nano model (`<ship>.glb` + `parts.glb`, instanced) flies; the AI looked at the screenshots. A `playtester` agent exists. The three.js art test, `props.py` and the old exports are deleted. |
| `nr-web` | S | M1 | `unity-shell` | The New Relic browser agent and logger sinks; `game_ready` visible through NRQL by the AI; the runbook's queries. |
| `mobile-nightly` | S | M1 | `unity-spike-play` | `mobile.yml` green, the APK kept as an artifact. |
| `ui-kit` (was `ui-split-test`) | S | M1 | `unity-shell` | The pixel GUI in UI Toolkit, pixel for pixel at phone, Full HD and 1.5× (screenshots compared). |
| `remote-config` | S | M4 | `m1-fly` | `/config` + game fetch + validation, with a test that an old app gets new numbers. |

Ideas for the board (status `idea`, wait for their trigger): `contracts` (M6, accounts), `store-release` (stores, New Relic mobile, signing, fastlane), `addressables` (when the web build passes its size budget), `unused-assets`, `alerts`, `privacy`.

## 14. Update and delete
- **Board**:
  - Delete `engine-test` (decided), `m1-base` (replaced by `sim-core` / `unity-shell` / `play-loop`) and `retire-props` (inside `m1-fly`).
  - Rewrite `ui-split-test` as `ui-kit`; set `m1-fly` blocked by `play-loop`.
  - `infra-next` note: GitHub Pages stays, Dependabot alerts, New Relic in `nr-web`.
- **`gdd-data.js`**: `tech.stack` becomes C#, Unity 6.3 LTS + URP, UI Toolkit, NUnit (dotnet), Unity's PWA template, Unity native Android/iOS (not Capacitor), GitHub Pages, Workers + D1, New Relic, self-hosted runner. Remove TypeScript-for-the-game, Vite, Vitest, Capacitor and DOM. `openQuestions` `engine` → `decided`.
- **Docs** lose every mention of Vite, `frontend/`, `shared/`, `window.gd` in TS, `features.config.ts`, `localStorage` `session.ts`, PixiJS.
- **This file**: deleted in the last task of section 13 that is not an idea.

## 15. Risks and fallbacks
| Risk | Sign | Fallback |
|---|---|---|
| PC runner offline or slow | Unity jobs queued over 1 h | Cloud-only tasks meanwhile. If it becomes a habit, offer the user the declined option: the licence file in a private repository so cloud sessions run Unity (the editor download works there: 4.5 GB, measured). |
| Unity web too slow on phones | phone gate, `game_ready` in New Relic | ask the user: web for desktop only, or Addressables to shrink the first download |
| Headless WebGL black or broken | spike | the SwiftShader flags above, no MSAA; else GPU Chrome on the runner for screenshots |
| `gh run download` blocked in a cloud session | spike | the network is unrestricted today; else `update_environment` for the artifact host |
| Unity rewrites files | "Unity changed nothing" check | run the `Editor/` method through `unity-setup` and commit the result, never hand-merge |
| Personal licence expires | licence error on the runner | the user opens Unity Hub |

## 16. What this follows
- Software Engineering at Google (Winters, Manshreck, Wright): one-version rule, small/large tests, code as a liability.
- Potvin & Levenberg, "Why Google stores billions of lines of code in a single repository" (monorepo: atomic changes, one toolchain).
- Forsgren, Humble, Kim, *Accelerate*: trunk-based development, small batches, fast feedback.
- Nygard's decision records (our `decisions.md`).
- Bernhardt's "functional core, imperative shell" (the Sim/View split).
- Nystrom, *Game Programming Patterns*: game loop with fixed step, command, event queue, component.
- Unity's guides: project organisation and version control, assembly definitions, Test Framework.
- GitHub's security guidance for self-hosted runners on public repositories.

**Facts checked on 2026-12-08/09**:
- Unity 6.3 LTS (Dec 2025) is current, and 6000.3.30f1 has GameCI images.
- Unity Personal has no command-line activation.
- Unity web needs Content-Encoding headers, or the decompression fallback.
- The New Relic Unity agent covers Android and iOS only.
- GitHub LFS free tier: 10 GiB of storage and 10 GiB of bandwidth.
- Unity's MCP server needs a Unity subscription and a running editor, so it is not used here.
