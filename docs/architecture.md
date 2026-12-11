# §tech — Architecture

**The idea:** a small core, data that describes everything in the game, and features that plug in. Adding a ship or a module means adding data.
Adding a mechanic means adding one folder. Rules marked ✓ get a machine check (tasks `repo-move`, `sim-core`); until then the reviewer holds them.
Decisions and their dates: `docs/decisions.md`. Tests: `docs/testing.md`. What we depend on: `docs/dependencies.md`.

## Today and planned
| Part | State |
|---|---|
| `game/` Unity project: `App/View` (`Boot.unity`, `GameRoot`), `Core/View` (`ModelParts`, `Starfield`), `DebugMenu/` (Debug button, model viewer), `Editor/` (`Build`, `ProjectSetup`, `DebugMenuSetup`, `Snapshot`, tests), `Art/Models` (`.glb`, exported by the Blender kit in `art/`: `Ships/`, `parts.glb`, one folder per other family) | Exists (the spike: one ship drawn; 83 models imported; Debug menu with the model viewer) |
| `Core/Sim`, `Data` (engine-free, NUnit 4 tests in their `Tests~/`), `tools/dotnet.js` (builds and tests them outside Unity), `tools/unity-meta.js` (`.meta` files in cloud sessions) | Exists (the core with no feature yet; `GD.Data` with no topic yet) |
| the shell: `Core/View` (tick driver, interpolation, camera, pointer input), `App/Sim` and `App/View` (feature lists, `GameRoot` making the Sim and the player's ship as an entity), the data bake, `DevTools/Bridge` (TestBridge, API in `docs/testing.md`), the PlayMode smoke test | Exists (task `unity-shell`) |
| `DevTools/Scenarios` (the interpreter, the Sim runner, replays; task `play-loop`), the TestBridge's `runScenario`, `exportReplay`, `perf` | Exists |
| `Platform/Web` | Planned: task `nr-web` |
| `UI/` (`GD.UI`: pixel scale, frames, font atlas, text, bars, buttons, icons; tests in `UI/Tests`; pictures: `tools/unity.js shot` → `out/unity/ui-*.png`) | Exists (task `ui-kit`) |
| `Features/<F>/` | `Flight` exists (task `m1-fly`: the Nano flies by point to move, the camera follows), `Sol` exists (task `slice-sol`: the start system from data, Earth Station, Earth and the Sun behind, Earth pilots); the rest come with their milestones |
| `server/` | Worker with `GET /health` and the guest save (`GET`/`PUT /save`); accounts and the account save are planned (M6) |

The sections below are the rules for the code that exists and for the code to come; the table says which is which.

## Stack
- **C#** in **Unity 6.7 LTS** (6000.7.0f1), **URP**, **IL2CPP**, for web, Android and iOS. Pins: `docs/dependencies.md`.
- **3D:** low poly `.glb` models from Blender (glTFast) on a flat play plane, perspective camera about 24° from straight down, fixed height, no zoom (`docs/design/06-art-style.md`).
- **UI: uGUI** (Canvas), the pixel look of `docs/design-system.md`: 9-sliced frames with Point filter, Departure Mono in TextMesh Pro (hinted raster atlases, Point filter, the Bitmap shader: no distance field, so every edge is a whole pixel; the em is 11 font pixels, so size 1/2/4 = 11/22/44 points = one font pixel per art pixel), whole-number Canvas scale (`Pixel.Scale`, the same as `HUD.pixel`).
  Screens are built in C# from the UI kit, never as hand-edited prefabs. No UI Toolkit, no React.
- **Assets by code:** one scene, `Boot.unity`; everything else is spawned from code and data. Shaders are hand-written HLSL, input is `.inputactions` JSON,
  project settings change only through `Editor/` methods run by `tools/unity.js` (`game/CLAUDE.md`).
- **Project settings** (by `Editor/` methods): URP, linear colour, WebGL 2, IL2CPP everywhere, managed stripping High, Input System only, splash screen off, fast Play Mode (no domain reload).
  **Set today:** URP, linear colour, Input System only, fast Play Mode, IL2CPP on Android (web is always IL2CPP), WebGL gzip with the decompression fallback, splash screen and Unity logo off, our WebGL template, managed stripping High, web IL2CPP code generation "OptimizeSize", web code optimization DiskSize (release) or BuildTimes (dev), only the packages we use (effects: `docs/operations.md` → Build speed and size).
  **Nothing reflects:** data records and the save are read by hand-written code from a JSON tree, so stripping High needs no link file for them (Newtonsoft needed one, and cost +2.2 MB: replaced in task `json-reader`).
- **Web:** our own WebGL template on GitHub Pages (`docs/operations.md`): `game/Assets/WebGLTemplates/GD/` (Unity only finds templates under `Assets/WebGLTemplates/`; `ProjectSetup` selects it).
  Plain loader, fullscreen button, no libraries. The `Platform/Web/` row below holds only the `.jslib` bridges. **Mobile:** Unity's own Android and iOS builds. **Server:** TypeScript on a Cloudflare Worker + D1 (below).

## Sim and View (functional core, imperative shell)
- **Sim:** every game rule is plain C# with no Unity reference. It is built by Unity and by `dotnet`, so cloud sessions (no Unity) run it and its tests.
- **View:** Unity code. It draws the Sim's state, plays sound and turns input into commands. If logic can live in the Sim, it lives there.
- **Loop:** a fixed 30 Hz tick, driven by `Core/View/TickDriver` from Unity's frame loop (at most 5 ticks a frame; the rest of a backlog is dropped). The View interpolates between the last two states (`Body.Prev`, `Body.Pos`) and reads them, never owns them.
  Order in a frame: pointer input (queues commands for the next tick), the tick driver, then the views (LateUpdate). A frozen driver moves only by `Step` (TestBridge, tests).
- **The Sim can be replaced while the game runs** (the TestBridge restarts it, a scenario swaps it): a view reads `driver.Sim` every frame, never keeps a `Simulation` or `World` in a field, and does not change the Sim in `Start`.
- **Commands** (input, from the View) go into the Sim; **events** (`ship.destroyed`, `cargo.sold`…) come out. Features talk through events and Core components, never directly.
- **Determinism:** same build, seed and commands → the same run. Runtimes (dotnet x64, IL2CPP on wasm, ARM) may differ in float math,
  so comparisons between runners use events and values with tolerances, never exact floats.
- **Banned in the Sim** ✓ (a check, `tools/check/sim.js`, not the guard): threads and tasks, file IO, `DateTime.Now`, `System.Random` and `UnityEngine.Random` (use the Sim's seeded random),
  mutable statics, static events and static collections (Unity's fast Play Mode skips domain reloads), reflection (nowhere in the engine-free folders, `GD.Data` included: JSON is read through `GD.Data.Json`, a tree of values, never into types by reflection).
- **Short-lived things are not entities:** shots, effects and particles live in their own system's pooled arrays. Entity numbers are never reused and every store and loop runs to `NextId`
  (at most `World.MaxIds`), so an entity per shot would grow them without end. Entities are ships, rocks, stations, loot: things that last.

## Folders under `game/Assets/_Game/` (everything of ours; other folders in `Assets` are generated or third party)
| Folder | Holds | Engine |
|---|---|---|
| `Core/Sim/` | `Simulation` (the 30 Hz tick, systems in order, `Command`s in, `Event`s out, `Hash()` of the state), `World` (entities as numbers, one `Store<T>` per component; a store refuses numbers that are not alive and registers how its component goes into the hash and the state document, so `Hash()` and `StateJson` see every feature's components; a system that owns stores implements `IHasStores`, a reader finds them with `World.Find<T>`; Core's components: `Body` (position, previous position, velocity; made with `Body.At`, so a new one does not slide in from the origin) and `Ship` (its class, an id of `data/ships.json`)), `Ships` (the `ships` topic: Core's, many features read it; `PixelsPerCell` turns the design's Full HD pixels into cells, the Sim's unit), `SpaceLayer` (the `layers` topic: the space view's depth layers and their parallax; only the View draws them), `Motion`, `Rng` (PCG32), `Save` and `SaveUpgrades` (a `GD.Data.Json` tree, field by field), `SaveData` (the player's things as records, filled by the features) with `SaveText` (the short strings) and `ModuleKinds` (module letters) | none |
| `Core/View/` | `TickDriver` (the clock, `Alpha` between ticks), `BodyViews` (an entity's object follows its body; `Of(entity)` gives it to features), `GameCamera` (fov 40, 68 cells up, 30 back: about 24°; `ToPlane` turns a screen point into Sim units) and `SimSpace` (Sim x, y → Unity x, z), `PointerInput` (point to move → `move.to` commands; a press that starts on the GUI is the GUI's), `ViewContext` (what a feature's View gets), `ModelParts` (fills a ship's `part:<name>#n` nodes from `parts.glb`, `Mount` puts a part on anchors (a thruster on each `engine_<n>`; the `lab` anchor gets nothing, its placed `part:lab` copy is the lab, so it is drawn once), and `Show(Side)` draws only the outside, hull + detail layer, or only the inside, the decks: the other side's renderers are off, never both; default outside; used by `GameRoot` and the viewer) and `Starfield` (the star background: one mesh from a seed, `Resources/Starfield.shader`, no per-frame work; `Starfield.Create()`; behind the game camera and the viewer), `Motes` (a layer of `data/layers.json` with `perScreen`: specks below the play plane, drifting at the layer's parallax round `GameCamera.Focus`, wrapped by `Resources/Motes.shader`; one mesh, part of the world's look, not of a feature) | Unity |
| `DebugMenu/` | The Debug item of the menu row and its panel (a list of tools: the model viewer today, a console later); the viewer scene `ModelViewer.unity` and `ModelCatalog.asset` (every `.glb` under `Art/Models`, written by `Editor/DebugMenuSetup`, which `ProjectSetup` runs; an editmode test fails when it is out of date). In every build, until the store release (`docs/decisions.md` 2026-12-10) | Unity |
| `Data/` | `GD.Data`: `Json` (our own small JSON tree: strict parser with depth, length and number limits, writer with stable key order; floats are printed by our own integer code, `FloatText`, because Mono's "R" prints other text than CoreCLR's and a save must not change with the runner (an edit-mode test runs the old saves and 7000 seeded floats on Unity's runtime); `JsonException` is a `FormatException`), `Topic<T>` (a `data/<name>.json` file as C# records, read by a function of the feature: `Fields`), `DataSet.Load` / `Check` (types, unknown fields, ids, links), `Bundle` (all topics in one text: the baked form); the topics the game reads are listed by `App/Sim/FeatureList.Topics()`: `ships` and `layers` (Core), `flight`, `systems` and `pilotflight` (Sol) | none |
| `UI/` | uGUI kit built from code: `Pixel` (scale, Big = phone), `Shapes` and `Frames` (plate, card), `PixelFont` and `PixelText` (TextMesh Pro; the font assets are made by `Editor/UiKitSetup`), `UiBar`, `UiButton`, `Icons`, `UiRoot` (canvas, art-pixel area), `Kit` (the factory a screen calls) | Unity |
| `Features/<F>/` | `Sim/` · `View/` · `Tests~/` (dotnet tests and scenarios; Unity ignores `~` folders). `Flight`: `Steering` (flies every ship to its last `move.to`, slows down near it, emits `ship.arrived`, turns the nose; numbers in `data/flight.json`), `FlightView` (turns the models, the camera follows the player's ship). `Sol`: `StarSystem` (`data/systems.json`: the design's planet list, the start point, the station at true size, the background bodies, the pilots), `Pilots` (neutral NPC ships that fly between seeded points round the station inside the Sim step, no commands; not Core `Ship`s, so Flight leaves them alone; numbers in `data/pilotflight.json`), `SolFeature.Begin` (called by `NewGame`: the player at the start point); the station (entity 2) and the pilots are made in the first tick, so everything made before it, the player and a scenario's `start.bodies`, keeps its number, `SolView` (draws the station and pilots from the Sim by entity, so a swapped Sim is drawn too; the planets and sun are View only, `BackdropView`: far below the plane, scaled to a size in cells, drifting at the `planets` layer's parallax, dulled by `tint`/`mute`, a stepped glow from `Resources/Glow.shader`), `SolModels` (the model list the View loads; `Editor/SolSetup` writes it from the data) | Sim none |
| `App/Sim/`, `App/View/` | `FeatureList.cs` in each (features that are on: data topics and systems in tick order · View starts), `NewGame` (the Sim and the player's ship: the class a new save flies, `SaveData.Flying`); `Boot.unity`, `GameRoot` (composition root), `GameData` (loads the bake), later platform services (storage, http, log sinks); `App/Tests` the PlayMode smoke test | Sim none |
| `DevTools/` | `Scenarios/` the scenario interpreter, the Sim runner (`Runner~`), the map drawing (engine-free; dev only like Bridge: the same asmdef constraint) · `Bridge/` TestBridge (`TestBridge.cs` + `.jslib`: `window.gd`), later a debug overlay; **dev builds only** (asmdef constraint `GD_DEV \|\| UNITY_EDITOR`) | mixed |
| `Platform/Web/` | `.jslib` bridges (the WebGL template is `Assets/WebGLTemplates/GD/`) | web |
| `Art/`, `Editor/` | `Models` (`.glb` made by the Blender kit), `Shaders`, `Fonts`, `Textures` · build entry points, data bake, import settings, setup methods | Unity |

Outside it: `data/` (all game data), `tests/` (whole-game scenarios, old saves that must still load), `tools/`, `server/`, `design/`, `docs/`. Each top-level entry is named in `CLAUDE.md`.

## Assemblies ✓ (checked on the asmdef files)
- Sim assemblies have `noEngineReferences: true` and compile under `dotnet` from projects that `tools/dotnet.js` generates from their asmdefs (one each, plus one test project with every `Tests~`) outside `game/`, in `out/dotnet/`; netstandard2.1, C# 9, like Unity.
  An engine-free asmdef may use only other engine-free ones; it lists no precompiled reference (a check): the Sim needs no package.
- `Core.Sim` uses `Data` (the JSON tree); `Data` uses nothing. `Features.X.Sim` uses only `Core.Sim` and `Data`. `Features.X.View` uses `Core.View`, `UI` and `Features.X.Sim`.
- **A feature never uses another feature** (asmdef references, and `GD.Features.<Other>` in code).
- `App` uses Core, Data, UI and every feature, never DevTools. DevTools registers itself with `[RuntimeInitializeOnLoadMethod]`; in a player it compiles only with the `GD_DEV` define (asmdef constraint `GD_DEV || UNITY_EDITOR`: the editor compiles it too, for its tests and Play mode).

## Features: plugins that can be removed
A mechanic is one folder `Features/<Name>/` (`Sim/`, `View/` with its Unity tests in `View/Tests/` (editmode) and `View/PlayTests/` (playmode), `Tests~/`). **To remove it**, delete: the folder and its `.meta`; its files in `data/` (then `node tools/data.js`); its line in `App/Sim/FeatureList.cs` (topics and systems) and in `App/View/FeatureList.cs`; its assembly names in `App/Sim/GD.App.Sim.asmdef` and `App/View/GD.App.View.asmdef`; the whole-game scenarios in `tests/scenarios/` that need it; its entry in `tech.features`. The core and its tests still run (proved for flight only, 2026-12-10: `flight.json`, `move-to.json`; dotnet, Unity editmode and playmode tests passed. Sol, Mining and Combat are built to the same rule but a removal has not been tried).
**Sol** also has: `NewGame.Begin` in `App/Sim/FeatureList.cs`, `Editor/SolSetup.cs` with its call in `ProjectSetup` and its references in `Editor/GD.EditorTools.asmdef`, `Features/Sol/View/Resources/` (`SolModels.asset`, `Glow.shader`) and `tests/scenarios/sol.json`; no other file needs a change (`NewGame.Bare` stays: it is the player alone).
**Mining** and **Combat** (task slice-fight) also have: their `Features/<F>/View/Resources/` (`MiningModels.asset`; `CombatModels.asset`, `Beam.shader`, `ShieldPatch.shader`), the classes in `Editor/ModelSetups.cs` with their calls in `ProjectSetup`, their `Features/<F>/Editor/` (an Editor assembly with their pictures for `unity.js shot`: a method marked `[SnapshotShot]` is found by `Snapshot`, which names no feature), their data (`mining`, `rocks`; `combat`, `foes`), `tests/scenarios/mining.json` and `combat.json`; `tests/scenarios/loss.json` needs both, so it goes with either. Mining's `Sim/Hold` and Combat's `Fighter` tell no one about each other: they meet only through Core and events, and no test inside one feature uses the other (the meeting is tested by that scenario).
**What Core gives them** (so no feature uses another): `Npc` (a ship that flies itself, with a `Follow` request that Sol's pilots obey), `Pickup` with the `Errands` system (click a rock or a wreck: the ship flies there, the owner reacts to `pickup.reached`), `Stock` (cargo and salvage), `ShipEvents.Lost`/`Placed` (Combat says the ship is lost, Sol puts it at the station, Flight forgets its course, Mining empties the hold), `ModelSet` and `IPointerClaim` (a View asks for presses first: Combat's focus and double click) in Core.View. System order is part of the rules: Errands, Combat, Sol, Flight, Mining, Motion.
Every feature is in both lists, in `design/gdd-data.js` → `tech.features` (with its deps), and has tests ✓.

## Data
- `data/*.json`, one file per topic, is the only source of numbers and lists. A topic moves out of `design/gdd-data.js` when the game first needs it, never copied (✓).
- **One parse path:** `GD.Data` loads a map of topic → JSON text and validates it (types, ids, links; today's data checks move here and run in `dotnet test`).
  **A topic** is a record, a `Topic<T>(name, f => new T(f.String("id"), f.Int("price"), f.Strings("needs")))` in the feature (required fields by name; `f.Has` first for an optional one; a field the function never reads is an error, so a misspelling is caught), and one line in `Topics()` of the feature: no link file, no attribute.
  The dotnet runner fills the map from `data/`. Unity fills it from `Generated/Resources/gd-data.json`, which the Editor bake (`Editor/DataBake`) writes (git-ignored) on editor load, before Play and before every build; data problems stop a build.
- Project data (sections, open questions, decided, roadmap, tech, UI mock-ups) stays in `design/gdd-data.js`: only the design pages read it.
- The design pages load `design/data.gen.js` (written from `data/` by `node tools/data.js`; the check fails when it is out of date) before `design/gdd-data.js`, which merges it into `GDD` and fails on a topic that is in both. Node tools that require `gdd-data.js` get it the same way.
- **Remote balance config** (task `remote-config`, M4): the Worker serves the numbers of `data/`; the game fetches them at start (2 s timeout, keeps the last good copy)
  and applies them over the bundled data. `GD.Data` refuses anything that adds or removes ids.
- `ship-rules.js` is deleted when the fitting feature ports it to C# (M3); `balance.js` moves into the dotnet runner when the trade formulas exist in the Sim (M4).

## Debug menu (every build)
`DebugMenu/` is a plugin like a feature: it starts itself (`RuntimeInitializeOnLoadMethod` after the first scene), nothing refers to it, so the game runs without it.
To remove it: delete `DebugMenu/`, `Editor/DebugMenuSetup.cs` and `Editor/Tests/DebugMenuTests.cs`, the one call in `ProjectSetup`, and `GD.DebugMenu` in the references of `Editor/GD.EditorTools.asmdef` and `Editor/Tests/GD.EditorTools.Tests.asmdef`; then run `ProjectSetup` again (it rewrites the build list, so the deleted scene leaves it). It is built from the UI kit (`GD.UI`, which stays: every screen uses it).
The viewer turns the model, never the sun: the camera and the one directional light never move; the Input System's pointer events give drag, wheel and pinch.

## DevTools and TestBridge (dev builds only)
DevTools holds the scenario interpreter and the TestBridge, a JavaScript object the real web build exposes so the AI can drive it (API: `docs/testing.md`).
Release builds never contain it: in a player it needs `GD_DEV` (given to `-dev` builds by `Editor/Build.cs`), and every web build is scanned for its names (`docs/security.md`). Nothing refers to it: it starts itself before the first scene.

## How to add things
| New… | Do this |
|---|---|
| Module, ship, mineral, enemy, galaxy, contract, boss, story chapter | One entry in `data/` and its model. If code needs an `if` with its id, the data lacks a field: add the field |
| Mechanic | One folder in `Features/`, one line in each feature list, one entry in `tech.features`, tests |
| Screen | `View/` of the feature that owns it, built in C# from `UI/` parts |
| Setting of the Unity project | An `Editor/` method run with `tools/unity.js run`; commit what Unity wrote |

## Rules
- Numbers about the game live in `data/`, not in the code. At most 300 lines per file ✓, C# included. A file or folder under `game/Assets` has a `.meta` and no `.meta` is left alone ✓.
- Unity's own files: GitHub's Unity check fails when Unity changed or created a tracked file (`docs/operations.md`).
- **Save:** JSON with a version number and upgrade steps (what is in it and the format: `docs/design/12-save.md`, cap 16 KB); every file in `tests/saves/` must load, and a save of today's version must be written back byte for byte, so a format change needs a new version ✓ (`Core/Sim/Tests~/OldSavesTests.cs`). Not gzipped (`GZipStream` is unreliable on web, and the save is small; revisit past 128 KB). The save holds the player's things only (`SaveData`), never the world: `Save.Write(SaveData, SaveRules)` (reads its own text back, so it never writes what the game would refuse) / `Save.Read(text, SaveRules)` (the rules say which ships exist and how big their grids are, so a cell outside a ship is refused). `Save.Read` refuses a text over `Save.MaxBytes` (16384 bytes of UTF-8, like the server) before parsing it; hostile text ends in `FormatException` only. The module letters are the table `ModuleKinds` until modules move to `data/`.
  Always saved on the device first; the `cloud-save` feature copies it to the server.
- No Git LFS, ever: plain git only (decisions 2026-12-10; a check fails on `filter=lfs` or `.lfsconfig`). Models are small, and the guard keeps every file under 5 MB.
- Commits go straight to `main`; the checks and the security guard (`docs/security.md`) are the gate.

## Server: guest saves (built), accounts and cloud saves (planned)
**Cloudflare Worker + D1** on the **free plan**, code in `server/`. Play on the computer, close it, open it on the phone, same progress.
The game never needs the server: without a connection, or without the `cloud-save` feature, it plays and saves on the device.

| In `server/` | Holds |
|---|---|
| `src/` | The Worker, TypeScript, plain `fetch` handler, no framework: `index.ts` (routes, CORS, one log line per request), `save.ts` (the guest save), `http.ts`, `log.ts`, `env.ts` |
| `migrations/0001_guests.sql`… | **The source of truth for the database:** hand-written SQL, numbered, never edited after they ran |
| `src/db/schema.sql`, `src/db/types.ts` | Generated from the migrations (all current tables; one type per table). Read, never edit |
| `wrangler.jsonc` | Worker name, D1 binding, rate limits, logs, the allowed game address. No secrets. Local overrides: `.dev.vars` (copy `.dev.vars.example`) |
| `test/` | `node:test` against the real Worker in a local Workers runtime and local D1 (wrangler's test harness, no extra package): `npm run test -w server` |

**Database as code, no ORM:** `tools/db.js` (no dependencies) applies the migrations to an empty in-memory database
(`node:sqlite`) and writes `schema.sql` and `types.ts`; the check fails when they are out of date. Queries are plain D1 with `?` and `.bind()`.
The live database changes only through `wrangler d1 migrations apply --remote` in the deploy.
**Tables:** `guests` ✓ (built: id, SHA-256 of the device key, save bytes, length, save version, created, updated). Plan: `users` (id, nickname unique ignoring case, salt, password check value, Google id, created), `sessions` (SHA-256 of the token, user, expires),
`saves` (user, save, save version, revision, updated; an account takes over its guest's row), `tries` (account or address, failed tries, until).

**Guest save ✓** (task `guest-save-server`; the device side is `guest-save-game`): one save per device, found by the SHA-256 of a random key the device made (32 bytes, base64url or hex). No account, no cookie.
`PUT /save` (`Authorization: Bearer <key>`, body = the save bytes, at most 16 KB (player state is about 4 KB at worst) → else `413`; optional `X-Save-Version`) → `201` the first time, `200` after, `{ok, updated}` (server time, ms) ·
`GET /save` → the bytes, `X-Updated`, `X-Save-Version`; `404` if none. Errors are `{error, message}` where the message says what to do: `400` weak or malformed key, bad version, empty body · `401` no `Authorization` · `403` another web address ·
`405` · `429` with `Retry-After` · `503` the database is nearly full and this device is new (`docs/security.md`). Last write wins: no revision and no `409` yet (they come with accounts). Rate limit and CORS: `docs/security.md`.
With accounts (M6) `contracts/api.yaml` (OpenAPI 3.1) becomes the one home of the API: server types are generated from it, C# DTOs are tested against its examples.

**Endpoints with accounts** (planned; `/health` and the guest `/save` above exist; sign-in and tokens: `docs/security.md`): `POST /auth/register` and `/auth/login` (nickname, password, Turnstile → bearer token) · `GET /auth/google` + `/callback` (OpenID Connect, PKCE; only the Google id is kept) ·
`POST /auth/password` · `POST /auth/logout` · `GET /save` (save, revision, server time) · `PUT /save` (save + base revision; another device saved in between → `409` with the server's copy, the game asks which to keep) ·
`DELETE /account` (asks for the password) · `GET /health` (version, commit, database answers) · `GET /config?schema=<n>` (balance numbers, task `remote-config`).

**Rules:** the game uploads after something important (bought, docked, mission done), every 5 minutes while playing, and when the page is hidden.
**The server never parses the save:** it checks the size (at most 16 KB) and stores the bytes; the game checks the format on load. "While away" clocks use the server's time.
Deploy, CPU budget, free limits, logs and AI access: `docs/operations.md`.
