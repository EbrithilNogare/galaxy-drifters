# Coder memory
How to work here, one short line each. Delete what no longer helps.

## Shell and hooks
- Edit code with the Edit tool; bigger replacements with a scratch `.js` file that asserts each match. `node -e` and heredocs eat backslashes and break on apostrophes; `python -` hangs.
- The hook refuses the whole call when its text holds a git write, the GitHub CLI's name, or a recursive grep (even `-r` in a string). Nothing in that call ran: check the files. Use the Grep tool, or `git grep` when the session has none. The scratchpad may be the orchestrator's: keep your scripts and crops in `out/tmp<card>/` (an ignored folder).
- A trailing `&` in a background run ends it at once.

## Unity
- An old complaint card may be fixed already: take the "before" picture first and say so.
- Tests pass while nothing is drawn: take `node tools/unity.js shot` and open the picture.
- `test` and `run` are `-nographics`: render tests and camera pictures need `shot` or the editor binary.
- A failed compile leaves `game/Temp/UnityLockfile`: delete it only when no Unity process runs.
- A new `.glb`, or a changed one with a material it had not, or a shader needs `ProjectSetup.Run` (WorldFinishes; else that material is drawn raw, nearly black); it also rewrites a last digit in `toon_bands.mat`: put the file's HEAD content back. Search for shader-name checks before adding a shader.
- A new view model id, system or race: `node tools/unity.js run GD.EditorTools.ProjectSetup.Run` (SolSetup) before `shot`, then `GD.Features.Books.Editor.BooksSetup.Run` and `GD.Features.Missions.Editor.MissionsSetup.Run`, which it does not call. The Editor asmdef cannot see View types. After placing a backdrop planet: `dotnet.js test --filter SkySeen` (else only `check.js` finds it off the screen).
- Edit mode runs no LateUpdate, OnDestroy or unscaledTime: give Views a public `Draw()`, classes a `Frame(dt)` and `Stop()`; reset static screen state in TearDown.
- Editor pictures: UiRoots show up to the HUD's sorting order; set `UiScale.Use(graphics.json desktopUi)` first; crop with `node_modules/sharp` and look at 1:1.
- `HudShot.Take` moves every Canvas to its UI layer and renders the world BEFORE its callback: make (again) world-space canvases of a 3D picture in the callback; size and place world-space marks before `Take`.
- A custom `MaskableGraphic` needs `[RequireComponent(typeof(CanvasRenderer))]`. Font sizes 1, 2 and 4 only; no U+2212. VectorArt draws only M L H V C A Z. Mono formats floats unlike CoreCLR: never compare `ToString("R")` across them.

## Sim
- A class or helper named like a feature folder or namespace (Fit, Lab, Data, Sim, System) is hidden: name it `NameFeature`, `Repo()`, `Game()`.
- Features talk through events named in `data/` or a Core component (a new `FooOf(id)` event needs its line in `tools/check/names.js` IDS). Tests of two features go in `App/Sim/Tests~`; `new SaveData()` fits no laser, so a kill test needs a fitted save.
- Events live one tick: a system earlier in the order never sees them. A real loss of the ship in a test: beyond the rim with Hp 1 (`TeskModulesTests.Lose`); `LossFlowTests.Loser` runs before Fit, so the stats are already the Nano's.
- New entities shift scenario ids and the random numbers: add them at the end or in tick 2 with their own seed. Prove "no change" by equal scenario hashes before and after. The game's seed hardly changes a fight: vary the moment the player comes, and measure with the whole cast (ids shift it).
- No `Topic()` or foreach over `IReadOnlyList` in a tick or a View's `Draw`: it allocates. No static readonly objects. C# files at most 300 lines. A scenario cannot assert "absent": expect a counter of 0. An NPC has no `Ship` (find a foe by `Npcs.Get(id).FoeId`), some no `Body`.
- A new save version: bump `"v":N` in `SaveSamples`, `SaveTests`, `SaveHostileTests` (its "unknown" case is N+1) and `ShroudThreadsTests`, and add a sample to `tests/saves/`. Test files count for the 300 lines too.
- A test ship with guns and no generator fires at 75 % once its battery is empty: set Fit's `Battery.Charge` high every tick. Features order Combat by commands named in `data/` (`combat.load`), never by its types.
- `balance.js`: gaps sit at limits, every lair counts as repeatable. Tune fights by a temp test editing `foes` in memory, printing to a file.
- A new x/y or negative-allowed number in `data/` needs its key in `DataLimitsTests.MinusOneIsValid`; a new `gives`-like link breaks tests that mutate data to an unknown id.

## Web
- Chromium needs `--enable-gpu --ignore-gpu-blocklist`; after `gd.step` the clock stays stopped, so step again to see a GUI command; click as move, down, 120 ms, up.
- Test a `.jslib` with no build: serve the last `out/build/web` of the main checkout with the new template files and a script that shims `mergeInto`/`UTF8ToString`, block other hosts, drive it with Playwright (Unity takes `keypress` on the window in the capture phase). `build-web` overwrites that dev build.

## Checks
- A new `Features/` folder needs its line in `design/gdd-data.js` `tech.features` (id = folder in lower case), else `check.js` fails.
- A new npm script must be named in CLAUDE.md. Docs at most 150 lines; a path in backticks must exist.
- `check.js` (over 3 min: run it in the background) bans `WorldToViewportPoint` in View code even for overlap tests (use `ShipLabel.Seen`).
- After a `data/` change: `node tools/data.js`, `node server/gen-config.cjs`; after a doc change: `node tools/docs.js`. `balance.js` reads `data.gen.js`: run `data.js` before every measurement, or it shows the old numbers.
- Boss fights flip on 2 % of a number (Ullo): sweep two or three values of one number with `dotnet.js test --filter` before you settle.
- Before the report compare `git status` with your own file list.
- `shot` runs every SnapshotShot in ONE game (order = number): earlier shots leave orders, hold and offers; a new shot sets what it shows by hand (`Orders.MainDone`, `Offers`, `Hold.Items`). A jump's handed-over line needs `view.Flight.Stop()` before `Refresh()`; beside a warship hold the start kit's Hp up, or the lost ship aborts the shot.
- A shot that presses a screen's key (`onClick.Invoke`) rebuilds the screen: `return` after the first press, or the loop reads destroyed buttons and the whole `shot` run aborts.
- Phone pictures at any size: `HudShot.Take(root, cam, hud, 844, 390, true, name, ...)` (1 px per unit = the tightest phone); one feature's View tests: `node tools/unity.js test editmode GD.Features.X`.
- A many-picture shot (dozens of `HudShot.Take`, 2 s each) goes behind an env var (`GD_JUMPLOOKS=1 node tools/unity.js shot` passes it), so the normal `shot` stays fast; a View type for one-off checks: a temp Editor method via `unity.js run` (then delete it and its `.meta`).
- `Kit.Icon(..., k)` with `(h - 8) / Icons.Size` is int division = 0 = invisible icon: write `(h - 8f)`. `Frames.Glow` is a hollow halo: a solid light is `Kit.Track` over `Kit.Glow`.
- `GD_SHOTS=SettingsShot,LabShot node tools/unity.js shot` runs only those (in their order); a 3D-picture screen opened by a shot needs `IScreenPose.Pose`, else it shows its unframed first render.
- URP renderScale (Settings quality 0.65/0.8) also scales cameras that draw into a RenderTexture: menu pictures smeared; Core.View `PictureStudio` forces 1 while a picture camera draws. HudShot.Crisp hides this (scale 1 in shots); to probe a scale, dump the picture's RT, not the shot (the GUI camera scales too).
- A temp Editor probe needing URP types: add the URP asmdef refs to the feature's Editor asmdef for the run, restore after. In View tests take `GameCamera`'s `.Camera` (`FindAnyObjectByType<Camera>()` may return a picture camera that dies on Close).
- A shot of another station's shop: rename every Dock (`world.Docks.Get(id).Name = ...`), the shop is found by the dock's name; no travel needed.
- GitHub's Unity window is small (4:3): a View test sets its size (`hud.DrawThrough`); to try all tests there, make `UiRoot.ApplyScreen` apply 640x480 for one run, then restore.
- Which surface owns a pixel: in a temp edit of the shot, set that submesh's material to null (magenta) or empty its triangles.
- A model's lamp material in a 3D picture: `SetColor` on the HDR glow is linear (0.16 looks pale grey, 0.035 is dim); smooth metal shows lamps as white streaks (roughness .95 on a `ModelTint.Own` copy).
- Depth as the web build has it (24 bits, near at 0): run the editor binary with `-batchmode -force-glcore`; d3d12 hides fights in flight.
- A dark or bright patch on a ship: compare each .glb triangle's winding with its stored normal in node (opposite = a hole you see through), and the material's metal (0.9 mirrors a dark sky: black in a room). A polygon's fan triangulation spills out of hollow outlines: in Blender checks use `calc_loop_triangles`.
- `unity.js test` prints the counts of the last good run when the compile fails ("344 passed" with exit 1): trust the exit code. Results are in `out/unity/tests.xml` only (other .xml there are old).
- Is a picture fault yours? Copy your files aside, `git show HEAD:<file> > <file>`, take the shot, copy yours back (15 s).
- Shader work per pixel without a phone: a temp Editor method with `ShaderUtil.GetShaderData(s)...CompileVariant(Vertex, {}, GLES3x, WebGL)` holds both stages (Fragment is empty), count `;` and `texture(` after `#ifdef FRAGMENT`; run it on HEAD's files (copied in, yours copied back) for the before.
- Blender against the game: add an id to `BlenderMatchShot`, run it with the editor binary, then `art/unity_match.py` (30 s in all). The sheet shows any drift between `kit.py` and `GDPaint.hlsl`.
