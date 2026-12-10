# Testing: how the AI plays, sees and checks the game

What "good enough" means, and "looking is part of done": `docs/quality.md`. Where sessions run, the workflows and `tools/unity.js`: `docs/operations.md`.
The code split that makes this possible: `docs/architecture.md`.

## What runs where
| Where | Can run | Cannot run |
|---|---|---|
| **Cloud session** (no Unity) | `node tools/check.js`, `node tools/dotnet.js test`, the Sim runner (from `play-loop`), server tests, `tools/play.js --build <run-id>` on a dev artifact (SwiftShader) | Unity compile, tests and builds |
| **PC session** (Unity installed) | everything above, plus `tools/unity.js` (commands: `docs/operations.md`), and `tools/play.js` with the PC's graphics card | Unity while the editor has the project open |
| **GitHub** | `check.yml` on every push; `unity-check.yml` on pushes touching `game/` or `data/`; builds by hand (`docs/operations.md`) | |

## `node tools/check.js` (any session, GitHub runs it too)
One entry, one file per topic in `tools/check/`: `data` (no broken links or double ids), `docs` (length, paths that exist), `tests` (ship rules, the pace of the whole year),
`security` (the agents' hooks, the security guard, the pre-commit hook is on), `workflows` (purpose comment, actions pinned by hash), `layout` (every top-level entry in `CLAUDE.md`,
`npm` scripts named, `.meta` files match, no `bin/` or `obj/` in `game/`, to-do marks with a task id), `dependencies` (every one in `docs/dependencies.md`, one Newtonsoft version)
and `sim` (engine-free asmdefs, the Sim's bans, C# files at most 300 lines, then `node tools/dotnet.js test`; without the .NET SDK it says so and skips the tests, except on GitHub). It must pass before anything is called done.

## The Sim's tests (`node tools/dotnet.js test`, any session)
NUnit 4 tests in each engine-free folder's `Tests~/` (Unity ignores `~` folders), built by the .NET SDK from projects that `tools/dotnet.js` generates from the asmdefs into `out/dotnet/`.
They hold the determinism test (same seed and commands → the same state hash every tick, `Core/Sim/Tests~/SimTests.cs`), the save round trip and upgrade step, the random numbers against PCG32's reference,
a tick that allocates nothing, and the data loader on fixtures (`Data/Tests~/fixtures/`). Options after `test` go to `dotnet test` (e.g. `--filter Save`).

## The three runners
One scenario interpreter, written once in C# without the engine (`DevTools/Scenarios`), is used by all three. It and the Sim runner come with task `play-loop`.

| # | Runner | Where, how long | What it does |
|---|---|---|---|
| 1 | **Sim runner** (planned: `play-loop`) | any session, seconds | `npm run sim -- <scenario>` → `out/sim/<name>/`: `state-<snapshot>.json`, `events.ndjson`, `map-<snapshot>.svg` (a top-down drawing of ships, headings, rocks, zones, pick-up radii; `tools/play` turns it into a PNG so the AI can look). The Sim's unit tests run earlier, with `node tools/dotnet.js test` |
| 2 | **Unity check** | GitHub, automatic, about 10–15 min; on a PC `tools/unity.js test` | Import, compile, the editmode tests (`Editor/Tests`: the boot scene and ship parts, the ship as a Sim entity, the camera's 24°, the data bake, every data record kept in builds, the model catalog matches the Models folder, every model finds its parts, the viewer scene, the starfield), the playmode smoke test (`App/Tests`: `Boot` runs 300 frames with no error or exception in the log, the clock steps the Sim) and the "Unity changed nothing" check. On a PC: `tools/unity.js test` and `test playmode`. No build. Sim tests are not copied in: they run in dotnet (NUnit 4; Unity has 3.5) |
| 3 | **Real build** | minutes | The web build played in headless Chromium; saves PNGs, state and console log |

**Real build, in a PC session:** `tools/unity.js build-web-dev`, then `node tools/play.js` against `out/build/web`.
**In a cloud session:** the AI starts `build-web` with input `dev` (a release run is the user's); `node tools/play.js --build <run-id>` downloads the artifact with `gh run download` and serves it.

## `tools/play.js` today
The check that a build starts and draws something. Needs `playwright` (`npm ci`; the browser: `npx playwright install chromium`).
- `node tools/play.js` serves `out/build/web` with Unity's headers (`.gz` files with `Content-Encoding`, the type under the suffix) and plays it with the PC's graphics card.
  It prints the WebGL renderer name and fails when Chromium fell back to software.
- `--swiftshader`: software drawing, the way it must run without a graphics card. Chromium then needs `--use-gl=angle --use-angle=swiftshader-webgl --enable-unsafe-swiftshader`
  (the tool sets them), or WebGL draws black. Without `--swiftshader` it uses `--enable-gpu --ignore-gpu-blocklist`.
- `--build <run-id>`: serves the web artifact of a GitHub run (cached in `out/build/run-<id>/`).
- **Output** in `out/play/spike/<gpu|swiftshader>[-run-<id>]/`: `phone.png` (844×390 at 3×, touch), `desktop.png` (1920×1080), `console.log`, `result.json`. Exit 1 on a black shot or a page error.
- **Waits** for `window.gd.ready` and 10 frames when the build has the TestBridge (dev), then saves `<shot>-state.json` (`gd.state()`, also printed) and `<shot>-log.json`; a release build has none, so it waits until the picture is calm.
  Either way the game must log `data_ok` (the data loaded, and a record topic came back whole under IL2CPP: `App/Sim/DataProbe`), or the run fails.
- **Black** means under 1% of the canvas has a pixel brighter than 40 of 255. The tool waits until our page loader (`#loader`) is gone and the picture has stopped changing, so the loader is not taken for the game.
- **Always open the PNGs** (Read tool): a green run proves little. Dev builds have no MSAA; anti-aliasing has been reported to give black screenshots in headless Chromium.

`npm run play -- <scenario>` replaces it in task `play-loop`: the same, driven by a scenario through the TestBridge, PNGs into `out/play/<name>/`.

## Scenarios and replays (planned: task `play-loop`)
A **scenario** is JSON: what it starts from (seed, data overrides, a save or a small fixture) and a timeline of steps at given ticks: commands,
expectations on the state (with tolerances) and snapshots (camera, name). A feature's scenarios live in its `Tests~/`; whole-game runs in `tests/scenarios/`.
A **replay** is a scenario recorded from real play: dev builds record seed + data hash + commands, and `exportReplay()` saves it. A playtester's "it broke" becomes a scenario.
Runners compare events and values with tolerances, never exact floats (`docs/architecture.md`).

## TestBridge API (dev builds only)
**Built** (`DevTools/Bridge`): `ready` · `state()` (tick, the Sim's hash, frozen, entities with `pos` and `vel`, the commands the last tick ran) · `command(json)` (`{type, entity, point:[x,y]}`, queued for the next tick) ·
`step(ticks)` (stops the clock for good, runs the ticks, returns the state) · `frames(n)` (a promise, after n frames Unity drew) · `log()` (the last 300 log lines). Every call throws on an error. **Planned** (task `play-loop`): `runScenario(json)` · `camera(json)` · `exportReplay()` · `perf()`.
Unity web renders on the browser's frame clock, so a scenario freezes time with its first `step` and drives it from there; the View animates by Sim time.
