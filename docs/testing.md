# Testing: how the AI plays, sees and checks the game

What "good enough" means, and "looking is part of done": `docs/quality.md`. Where sessions run, the workflows and `tools/unity.js`: `docs/operations.md`.
The code split that makes this possible: `docs/architecture.md`.

## What runs where
| Where | Can run | Cannot run |
|---|---|---|
| **Cloud session** (no Unity) | `node tools/check.js`, `node tools/dotnet.js test`, the Sim runner (`npm run sim`), the playthrough (`npm run playthrough`), server tests, `tools/play.js --build <run-id>` on a dev artifact (SwiftShader) | Unity compile, tests and builds |
| **PC session** (Unity installed) | everything above, plus `tools/unity.js` (commands: `docs/operations.md`), and `tools/play.js` with the PC's graphics card | Unity while the editor has the project open |
| **GitHub** | `check.yml` on every push; `unity-check.yml` on pushes touching `game/` or `data/`; builds by hand (`docs/operations.md`) | |

## `node tools/check.js` (any session, GitHub runs it too)
One entry, one file per topic in `tools/check/`: `quick` (lengths: memories 60 lines, CLAUDE.md 100, docs 150; no doc copies a data number; `--fast` runs only this, the pre-commit hook does), `data` (no broken links or double ids), `docs` (length, paths that exist), `tests` (ship rules, the pace of the whole year),
`security` (the agents' hooks, the security guard, the pre-commit hook is on), `game` (planted faults for the guard's C# and `.jslib` rules; every feature folder has a test), `workflows` (purpose comment, actions pinned by hash), `names` (every Sim event and command named in `data/` is in the code, every rock look has its three models), `layout` (every top-level entry in `CLAUDE.md`,
`npm` scripts named, `.meta` files match, no `bin/` or `obj/` in `game/`, to-do marks with a task id), `dependencies` (every one in `docs/dependencies.md`, the one-version rule)
`world` (no file of a View folder, `App/` or `UI/` calls `WorldToScreenPoint` / `WorldToViewportPoint` or uses the camera's matrices outside its allow-list: what follows a thing in the world is a world-space object, `game/CLAUDE.md`) `comments` (a file a code comment names exists), `topics` (a Core data topic links only to Core topics), `unused` (every model, texture and data file is used, or listed with its reason in `tools/check/unused.js`)
and `sim` (engine-free asmdefs, the Sim's bans, C# files at most 300 lines, then `node tools/dotnet.js test`; without the .NET SDK it says so and skips the tests, except on GitHub). It must pass before anything is called done.
The `ui-order` topic fails on a `UiRoot` drawn above the HUD's menu screens (it would take their presses) unless it is on the allow-list in `tools/check/ui-order.js`, and on an order it cannot read.

## The Sim's tests (`node tools/dotnet.js test`, any session)
NUnit 4 tests in each engine-free folder's `Tests~/` (Unity ignores `~` folders), built by the .NET SDK from projects that `tools/dotnet.js` generates from the asmdefs into `out/dotnet/`.
They hold the determinism test (same seed and commands → the same state hash every tick, `Core/Sim/Tests~/SimTests.cs`), the save round trip and upgrade step, the random numbers against PCG32's reference,
a tick that allocates nothing, and the data loader on fixtures (`Data/Tests~/fixtures/`). Options after `test` go to `dotnet test` (e.g. `--filter Save`).
The Sim's tick time: `node tools/dotnet.js run bench [--minutes 10] [--load 8]` (a new game standing still, flown round the system, and under the Debug menu's load test; ticks per second, mean and worst second's time per tick).

## The three runners
One scenario interpreter, written once in C# without the engine (`DevTools/Scenarios`), is used by the Sim runner, the real build and the tests (format below).

| # | Runner | Where, how long | What it does |
|---|---|---|---|
| 1 | **Sim runner** | any session, seconds | `npm run sim -- <scenario> [--png]` → `out/sim/<name>/`: `state-<snapshot>.json`, `events.ndjson`, `result.json`, `map-<snapshot>.svg` (top-down: every body as a dot with its number, a heading line, a dashed arrow for where its velocity takes it in a second, a grid in metres; it draws what the state holds, so it grows with the Sim). `--png` (or `node tools/play.js --svg <files>`) turns the maps into PNGs so the AI can look. Exit 1 when an expectation failed (the step, the values), 2 when the scenario cannot be read. `tools/sim.js` → `tools/dotnet.js run` builds and starts the C# runner (`DevTools/Scenarios/Runner~`); only the .NET SDK is needed. The Sim's unit tests run with `node tools/dotnet.js test` |
| 2 | **Unity check** | GitHub, automatic, about 25 min; on a PC `tools/unity.js test` | Import, compile, the editmode tests (`Editor/Tests`: the boot scene and ship parts, the ship as a Sim entity, the camera's 24°, the data bake, every data record kept in builds, the model catalog matches the Models folder, every model finds its parts, the viewer scene, the starfield, the player's model is the Nano with a thruster on each engine slot, every ship's lab drawn once; a feature's own in `Features/<F>/View/Tests/`: flight's every ship's nose at the heading, Sol's model list is current, the station is 150 cells across, the game builds with Sol and without its Sim, pilots are drawn and turn to their headings, the background drifts at its layer's parallax), the playmode smoke test (`App/Tests`: `Boot` runs 300 frames with no error or exception in the log, the clock steps the Sim; a feature's own in `View/PlayTests/`: flight's tap flies the ship and the camera follows) and the "Unity changed nothing" check. On a PC: `tools/unity.js test` and `test playmode`. No build. Sim tests are not copied in: they run in dotnet (NUnit 4; Unity has 3.5) |
| 3 | **Real build** | minutes | The web build played in headless Chromium; saves PNGs, state and console log |

**Real build, in a PC session:** `tools/unity.js build-web-dev`, then `node tools/play.js` against `out/build/web`.
**In a cloud session:** the AI starts `build-web` with input `dev` (a release run starts on every push to `main` that touches `game/`; by hand, only the user starts one); `node tools/play.js --build <run-id>` downloads the artifact with `gh run download` and serves it. The session's network must allow the artifact host `productionresultssa*.blob.core.windows.net` (the exact name is in the error). The repo's Playwright may want a Chromium build the session does not have (`/opt/pw-browsers/chromium-*`): run with `NODE_OPTIONS="--require <a file that sets chromium.launch's executablePath and --no-sandbox>"` instead of changing `tools/play.js`. A cloud session can start the dev build on its own branch with `gh api -X POST repos/<owner>/<repo>/actions/workflows/build-web.yml/dispatches -f ref=<branch> -F 'inputs[dev]=true'`.

## `tools/play.js` today
The check that a build starts and draws something. Needs `playwright` (`npm ci`; the browser: `npx playwright install chromium`).
- `node tools/play.js` serves `out/build/web` with Unity's headers (`.gz` files with `Content-Encoding`, the type under the suffix) and plays it with the PC's graphics card.
  It prints the WebGL renderer name and fails when Chromium fell back to software.
- `--swiftshader`: software drawing, the way it must run without a graphics card. Chromium then needs `--use-gl=angle --use-angle=swiftshader-webgl --enable-unsafe-swiftshader`
  (the tool sets them), or WebGL draws black. Without `--swiftshader` it uses `--enable-gpu --ignore-gpu-blocklist`.
- `--build <run-id>`: serves the web artifact of a GitHub run (cached in `out/build/run-<id>/`).
- **Output** in `out/play/spike/<gpu|swiftshader>[-run-<id>]/`: `phone.png` (844×390 at 3×, touch), `desktop.png` (1920×1080), `console.log`, `result.json`. Exit 1 on a black shot or a page error.
- **Waits** for `window.gd.ready` and 10 frames when the build has the TestBridge (dev), then saves `<shot>-state.json` (`gd.state()`, also printed) and `<shot>-log.json`; a release build has none, so it waits until the picture is calm.
  Either way the game must log `data_ok` (the bundle was read and every topic checked: `App/View/GameData`), or the run fails.
- **Black** means under 1% of the canvas (0.2% once `gd.ready` said the game runs: the small Nano and the stars light about 0.6%) has a pixel brighter than 40 of 255. The tool waits until our page loader (`#loader`) is gone and the picture has stopped changing, so the loader is not taken for the game.
- **Always open the PNGs** (Read tool): a green run proves little. Dev builds have no MSAA; anti-aliasing has been reported to give black screenshots in headless Chromium.

`npm run play -- <scenario.json> [--swiftshader] [--build <run-id>]` is the same plus the scenario: after `gd.ready` it runs it through `gd.runScenario` (the C# interpreter inside the dev build), once per shot (phone, desktop).
At each snapshot the page draws two frames, then the tool saves `out/play/<name>/<shot>-<snapshot>.png`; the first shot also writes `state-<snapshot>.json`; `console.log` and `result.json` (per-run hash, failures, frame times from `gd.perf()`) come as before.
Exit 1 on a failed expectation, an invalid scenario, a page error, phone and desktop ending in different Sim hashes, or a `differs` snapshot that looks like its earlier one. It also fails when a snapshot in flight (after a command that flies the ship, no screen open) is dark in the middle, because the camera lost the ship; `result.json` names the thresholds and the content id of `play.js`, so evidence from a changed tool shows. The scenario's Sim replaces the game's (the bridge restarted the game from its seed when it became ready, to record commands) and the clock stops; a feature's View draws what the new Sim holds (Sol's station and pilots), but extra `start.bodies` have no view: they show in the state and the Sim map, not the picture.
Same scenario, same Sim hash in dotnet (CoreCLR) and in the Unity web build (checked 2026-12-10 for `drift`, `move-to` and a recorded replay), but compare values with tolerances, never hashes across runtimes.

## The GUI at every size
`npm run play -- tests/scenarios/ui-sizes.json --sizes ui` (a dev build first: `tools/unity.js build-web-dev`) plays the scenario at 3840×2160, 2560×1440, 1920×1080, a phone in landscape (844×390 at 3×, the target) and in portrait (390×844 at 3×, accepted for now),
opening every screen (the HUD, Settings with each section, Fit, the Lab and a machine selected, the Map's three levels, Trade, Garage) and writes `out/play/ui-sizes/sheet-<size>.png`, one contact sheet per size. Look at each sheet: nothing cut off or overlapping,
nothing too big, and on the phone every key a finger taps at least `data/hud.json` `phoneTapMin` high (the editmode tests also measure that). `--sizes` takes any list (`--sizes 1280x720,844x390@3`).

## Scenarios and replays
A **scenario** is JSON (`Scenario.Parse`): what it starts from, and steps at ticks. Whole-game scenarios live in `tests/scenarios/`, a feature's in its `Tests~/scenarios/`;
both are read and run by `node tools/dotnet.js test` (`ScenarioFilesTests`, so `node tools/check.js` too). The reader is strict: an unknown key, a wrong kind or steps out of time order is an error naming the place (`steps[3].at: ...`).
Limits: 1 MB, 10000 steps, tick at most 1048576, 1000 start bodies, 200000 events.
```
{ "version": 1,                         optional, only 1 is known
  "name": "move-to",                    optional (1-40 of letters, digits, - _); default: the file name
  "note": "free text for people",       optional
  "start": { "seed": 1,                 required (0 or more); a new game of that seed, every feature on
             "system": "narrows",       optional: starts in that system of data/systems.json (the start kit's ship, modules and fitting); `narrows-fight.json`
             "dataHash": "08f4...",     optional: refused when the host's data differs (replays set it)
             "bodies": [ { "pos": [x, y], "vel": [x, y] } ],   optional extra bodies, entities 2, 3, ... (vel optional)
             "save": ..., "fixture": ... },                    not yet: an error says so
  "steps": [ { "at": 0, "command": { "type": "move.to", "entity": 1, "point": [10, 0] } },
             { "at": 60, "expect": { "path": "entities[id=1].pos[0]", "value": 10, "tolerance": 0.5 } },
             { "at": 60, "expect": { "event": "ship.arrived", "entity": 1, "count": 1 } },
             { "at": 60, "snapshot": "arrived" } ] }
```
- `at` is a tick: the step runs after the Sim has done that many ticks; steps are in time order. A `command` (the TestBridge's command JSON: `type`, `entity`, `point`) is queued, so it runs in tick `at` + 1. `entity` may be a state path looked up when the step runs, e.g. `entities[wreck=midt]`.
- `expect` a **path** into the state document (`tick`, `hash`, `entities[id=1].pos[0]`, `entities[id=3].pilot`, `commands[0].type`; `[n]` by position, `[key=value]` by member): a `value` (a number is met within `tolerance`, default 0.001, absolute) or `min` and/or `max`.
  Or an **event** seen so far: `count`, or `min`/`max` (default: at least 1), optionally of one `entity`. Failures are collected, the run goes on; each says the step, the tick and the values.
- `snapshot` names a picture (1-40 of letters, digits, - _; unique): the Sim runner writes its state and map, the build also draws it. `"differs": "<earlier snapshot>"`: in the build the two pictures must differ in at least 0.1% of the pixels, in every shot (the View drew what the Sim did). A snapshot has no `camera` yet: giving one is an error ("not yet") until the View has a camera API.
- The **state document** (`StateJson`): `tick`, `hash`, `entities` (`id` and what each store writes: `pos`, `vel`, `ship`; flight's `heading`, radians from east toward north, and `dest`, null when it has arrived; Sol's `station` model and `cells`, for a ship of the cast `pilot` (its class), `kind` (pilot, traffic, crew), `heading`, `dest`, `wait` ticks and `far` while it only drifts, and the roster's `cast` and `away` (killed, waiting to come back)), `commands` (those the last tick ran). It grows with the Sim; so does the map.
  Same scenario twice gives the same hash (tested). Whole-game scenarios use a new game with Sol on: entity 1 is the player, extra `start.bodies` follow (2, 3...), and Sol adds its station and pilots in tick 1 after them, so a scenario that needs them looks from tick 1 on (`sol.json`: station 2, pilots 3 to 7 and then the ore field rocks, 8 on, when there are no `start.bodies`); `NewGame.Bare` is the player alone, for tests of the interpreter. Mining and Combat add to the state: a rock (`rock`, `left`, `cells`), the ship's `cargo`/`cargoMax`, `salvage`, a fighter's `hp`, `shield`, `target`, `firing`, `angry`, a pilot's `follow`, a wreck (`wreck`, `pieces`), a thing being picked up (`taken`), the queue (`queue`); their entities come after Sol's (rocks from 8, then Sol's traffic, the rest of its cast and its roster in tick 2; the first wreck of `combat.json` is 87). Examples: `tests/scenarios/mining.json` (a new click replaces the old one, the cargo cap), `combat.json` (focus, fire, anger, wreck, loot), `loss.json` (where Mining and Combat meet: the ship is lost with its cargo, wakes at the station, and a walk-up queued the same tick does not fly it away; features' own tests never use each other), `tests/scenarios/sol.json` (two minutes of the start system: the pilots stay in their circle, four maps; its first snapshot is at tick 1), `tests/scenarios/trade-fit.json` (the first hour in one go: mine two rocks, dock, sell, buy, fit a module over another, take one out, fly: Lode, XP, `stats`, `fitted` (cell → module), `modules` (the locker) are in the state; commands `trade.sell`, `trade.sell:<resource>`, `trade.buy:<module>:<mark>`, `fit.place:<module>:<mark>` (point = cell, turned), `fit.take` (point = cell), `fit.move` (point = from, to)), `tests/scenarios/move-to.json` (a tap: the Nano turns, flies, arrives; its `arrived` picture must differ from `start`) `drift.json` (the Core's Motion), `lab-screen.json` (the Lab screen and the cell row of Trade as pictures: a snapshot may carry `screen` (a menu screen's id to open before the picture, "" closes it), `screenAt` (seconds into a screen's own animation, held there; the Lab has none) and `screenTab` (the Lab: `Room` chooses nothing, `Pick-<id>` chooses a machine); only the real build reads them, the Sim runner ignores them; the HUD opens it through Core.View's `ScreenRemote`) and `lab.json` (the lab in hours: `lab.away:<seconds>` runs time the game was closed, `lab.craft:cell`, `lab.study:krett`; the state has `lab` (levels, `gas` in whole units, `queue`, `research`, `done`, `gather`, `note`), `cells`, `parts` and `zone`).

Commands a system sends itself while a tick runs (Core's Errands walking the ship to a rock) are marked `Command.Internal`: the recorder and the state's `commands` skip them, because the rules send them again on replay.
A **replay** is a scenario recorded from real play: in a dev build the bridge records every command the Sim runs, and `gd.exportReplay()` answers the run so far (seed, `dataHash`, the commands at their ticks, a snapshot `end` at the tick now) as a scenario.
A playtester's "it broke" becomes a scenario that `npm run sim` and `npm run play` run again. Runners compare events and values with tolerances, never exact floats (`docs/architecture.md`).

### Which scenario covers which feature (`npm run sim -- <file>`, each with `expect`s on that feature's state)
Every system of `App/Sim/FeatureList.cs` is played by at least one scenario; a feature's own scenario that must vanish with it lives in its `Tests~/scenarios/`.
| Feature | Scenario (`tests/scenarios/` unless named) | Expects on |
|---|---|---|
| Flight, Core Motion | `move-to`, `drift` | `pos`, `vel`, `dest`, `heading`, `ship.arrived` |
| Core Errands | `mining`, `missions` (`pickup.take` walks the ship up) | `cargo`, `cargoUsed` |
| Core Treasury (Antimatter) | `treasury` | `antimatter` |
| Sol | `sol`, `world-life` | `station`, `cells`, `pilot`, `trips`, `friendly` |
| Mining | `mining` | `rock`, `left`, `cargo`, `ore.taken` |
| Combat | `combat`, `loss` | `target`, `angry`, `wreck`, `salvage`, `hp`, `ship.lost` |
| Rim | `rim`, `rim-loss` | `outside`, `beyond`, `landed`, `hp`, `ship.lost` |
| Lairs | `lairs` | `lair`, `mines`, `blown`, `alarmed`, `silent`, `storm`, `drones`, `back`, `lives`, `boss.killed`, `lair.fell`; pictures: `GD_SHOTS=LairsShot node tools/unity.js shot` |
| Hush | `hush` | `hush` (star, phase `calm`, `waking`, `out`…), `hushShip`, `hush.star`, `hush.waking`, `hush.out`, `hush.home`, `hush.gone`; scenario `hollow`; pictures: `GD_SHOTS=HushShot node tools/unity.js shot` |
| Fit | `fit-3d`, `trade-fit` | `stats`, `fitted` |
| Trade | `trade-fit`, `lab-screen` (`trade.cell`) | `lode`, `modules`, `cells` |
| Garage | `garage` | `ships`, `garageRefused`, `ship`, `ship.bought`, `ship.boarded` |
| Missions | `missions` | `missions.progress`, `missions.refused`, `lode` |
| Levels | `levels`, `trade-fit` (XP from events) | `level`, `xp`, `level.up` |
| Lab | `lab`, `lab-gauge`, `lab-screen` | `lab.*`, `cells`, `lab.finished` |
| Achievements | `Features/Achievements/Tests~/scenarios/achievements-mining` | `ach.counts`, `ach.total`, `achievement.unlocked` |
No system, so no scenario (data and pure functions only, covered by their unit tests): **Hud** (`data/hud.json`; HudViewTests), **Settings** (`data/graphics.json`; SettingsTests), **Sound** (`data/sounds.json`; SoundTests, SoundViewTests),
**CloudSave** (the sync, upload and account planners, run by the View's HTTP; the tests of `Features/CloudSave/Tests~`), **Intro** (`data/intro.json`; IntroTests, IntroViewTests; a run driven by a tool starts without the film, `intro=1` in the page's address asks for it), **Map** (the galaxy layout and words as functions of `data/`; MapDataTests, MapWordsTests; its screen is `map.json` / `ui-sizes`).

## The playthrough (`npm run playthrough -- --hours 3 [--skill 0.8] [--seed 1]`, any session, about 1 minute for 3 game hours)
An AI player plays a new game on the Sim for N game hours and says when it reached each step of the year plan (`design/gdd-data.js` → `balance.year.steps` with a `check`, and `balance.path` ships) next to the planned hour. Same seed, same skill: same times.
- **The bot** (`DevTools/Bot`, engine-free; `AiPlayer`) sees only the state document (`StateJson`) and the data files like a shop window, and acts only through commands the TestBridge knows (`pickup.take`, `move.to`, `trade.sell:<res>`, `trade.buy`, `fit.place`, `missions.*`, `garage.buy/board`, `lab.craft/upgrade/study`, `combat.fire`, `jump.charge`, `trade.cell`); no `debug.*`. For a jump it also asks what the Map gives a player (`IBotGalaxy`: the course to an arc, and the next system).
  It mines the nearest rocks, docks when the hold is nearly full, follows the Night shift tutorial order (sell, buy a Shield and fit it over Cargo, then the mission, then Past Mars: it loads the parts at the dock and flies to the place), fights the weakest foe (the lone Wakeful) right after with `Beats` (shield regen counted, wins when it takes less than all its HP and shield), puts Cargo back, takes the best-paying contracts, buys the plan's ships in order (saving for the first it cannot pay), fills free cells with Mark 1 modules, runs the lab (it studies any book or drop it holds), and shoots a Mining crew ship when its numbers say it wins (with the 80 % margin of tools/balance.js). Over the dock it first fits for that (`AiPlayer.Kit.cs`): the best laser per slot and shields over its Repair Bot, Pickup Booster and spare Cargo, bought only when that costs at most 10 % of the next planned ship and the same test then passes; the mining fit goes back after the fight.
  With the jump drive it goes to a neighbour system for the ore a main mission asks there, from the mission's recommended level (Copper from the Narrows), and for a Mark 2 Thruster or Cargo that a neighbour's station sells, when it costs at most 12 % of the next planned ship. It buys its fuel cells first, fights only at home and comes back when done.
- **`--skill`** (above 0, at most 1): the bot rests (1 / skill - 1) of the time each action took and, (1 - skill) of the time, clicks the second or third nearest rock; its random numbers are seeded.
- **The report** (`out/playthrough/report.md`, printed; `milestones.json` has every first time in ticks): one row per step up to the hours run: plan, bot, bot ÷ plan, verdict **ok** (within 25 %), **slow**, **fast**, **missed in the hours run**, **not built** (the step has no `check` yet).
  A step's `check` names what counts: `{has, n}`, `{sold}`, `{bought}`, `{lab: "job"}`, `{lab: "collectors", level, gases}` (all collectors, or only the gases listed), `{mission}`, `{contracts}`, `{kill}`, `{level}`.
  The bot clicks without reading or hesitating, so its times are a floor for a human, not a human's time. A misspelled `check` shows **check not understood**.
  Slow or fast is information, not a failure; exit 1 only on a crash or **stuck** (30 game minutes with no XP, lode or milestone). Long runs: Nightly, below.
- **Where the time went:** the share of the run spent mining, flying to the dock, resting and so on, with pieces and Lode an hour, seconds a rock and the cells between two rocks: the numbers the year plan only guesses (`balance.guess`).
- **Meetings:** the report also says how often the start kit's ship meets somebody, near the station, far out and on the way to a jump arc, in Sol and the Narrows: a pilot or foe coming onto a 16:9 screen at the start zoom (`Runner~/Encounters.cs`; the player is healed, nothing is changed).
- **Baseline:** `tools/playthrough-baseline.json` holds the headline numbers of one run with seed 1 (when each step was reached, where the bot ended). Every run lists what differs from it, over the hours both ran, so a change of the balance shows as a diff; `--write-baseline` writes it anew from the run.
- **Not playable yet** (the bot cannot, so the report cannot check): Mark 3 and 4 modules, jumps beyond a neighbour, the main missions after Copper from the Narrows, daily reward, Raiders, the intro film; contract offers show only their count in the state, so it takes the last (best paid).

## Nightly (`nightly.yml`: every night, or `node tools/ci.js start nightly.yml -f hours=24`)
The heavy end-to-end tests run only on GitHub: a long playthrough (input `hours`, a year is 365), and every scenario played in a dev web build with software drawing, on phone and desktop size. The tables are in the run summary, the pictures in the artifact `play`. A red night is fixed first.

## TestBridge API (dev builds only)
`DevTools/Bridge` (`TestBridge.cs`, `TestBridge.Scenario.cs`, `.jslib`): `ready` · `state()` (`StateJson` plus `frozen`) · `command(json)` (`{type, entity, point:[x,y]}`, queued for the next tick) · `step(ticks)` (stops the clock for good, runs the ticks, returns the state) · `frames(n)` (a promise, after n frames Unity drew) · `log()` (the last 300 log lines) ·
`runScenario(json, onSnapshot)` (a promise: runs the scenario in the game, awaits `onSnapshot({name, tick, state})` after two drawn frames at each snapshot, resolves with `{name, ticks, hash, checked, failures, events, snapshots}`) · `exportReplay()` (scenario JSON) · `perf()` (`{frames, avgMs, maxMs}` of the last 120 frames). Every call throws on an error. **Planned:** `camera(json)` (needs a camera API in the View).
Unity web renders on the browser's frame clock, so a scenario (or a `step`) freezes time for good and drives it from there; the View animates by Sim time.
