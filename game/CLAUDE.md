# game/ — rules for working in the Unity project

How the code is built: `docs/architecture.md`. How to test and look: `docs/testing.md`. Sessions, `tools/unity.js` commands, pipelines: `docs/operations.md`.

## Where
- Our code lives only in `Assets/_Game/`. Other folders in `Assets/` (`Settings/`) are generated or third party: do not put our code there.
- The Sim (rules) is plain C# with no Unity reference. If logic can live there, it lives there; the View only draws, plays sound and turns input into commands.
- Files at most 300 lines. New content is data in `data/`, not code.
- Engine-free code (`Core/Sim`, `Data`, later `Features/*/Sim`) is built and tested outside Unity too: `node tools/dotnet.js test` (NUnit 4 tests in `Tests~/`, which Unity ignores).

## What belongs to a thing in the world lives in the world
- A label, bracket, bar, marker or warning that follows a ship, rock, station or place is a 3D object (a world-space canvas or a mesh, parented to it or put at its world position), never a screen-space canvas moved every frame from `WorldToScreenPoint` / `WorldToViewportPoint`: that flickers against the thing it marks (user rule 2026-12-21). `tools/check.js` fails a new use outside its allow-list (`tools/check/world.js`).
- Screen space is for the HUD and the screens only. Core/View `ShipLabels` is the model: one shared 3D label class, drawn through the camera at one size on screen.

## Never hand-edit Unity's files
- Scenes (`.unity`), prefabs, `.asset`, `.mat`, `ProjectSettings/`, `Packages/packages-lock.json` and the other YAML Unity writes: they hold GUIDs and file ids that a text edit breaks silently.
- **Packages:** add, remove or change one package line in `Packages/manifest.json`; a PC session then runs Unity `compile`, which writes `packages-lock.json`; commit both. Never hand-edit the lock.
- Change them with an Editor method in `Assets/_Game/Editor/` (for example `ProjectSetup`), run it with `tools/unity.js run <method>`, then commit **what Unity wrote**. Make the method safe to run again.
- **Id churn:** when Unity rewrites a file only to renumber ids or reorder lines, it is not a change. Agents cannot touch git: **list those files in your report**, and the orchestrator reverts them.
  GitHub's Unity check fails when Unity changes or creates a tracked file.
- Scenes: `Boot.unity` (the game) and the Debug menu's `ModelViewer.unity` (a tool, decisions 2026-12-10), both made by Editor methods. Everything else is spawned from code and data. No Shader Graph; shaders are hand-written HLSL.

## `.meta` files
- Every file and folder under `Assets/` has a `.meta` next to it, and no `.meta` is left without its file. Commit them together with the file; move or delete both together.
- A new asset gets its `.meta` from Unity (`tools/unity.js compile` in a PC session), never from a copy: a copied GUID is a bug that shows up much later.
- **Cloud sessions:** a hook (`.claude/settings.json`) runs `tools/unity-meta.js` after every Write: a new file or folder under `Assets/` gets a `.meta` with a fresh GUID, in Unity's own form.
  Files made another way (shell `mv`, `cp`, `mkdir`) do not: run `npm run fix`. `node tools/check.js` fails on any file without its `.meta`. Do not make scenes, prefabs or `.asset` files there: they need Unity.

## Running Unity (PC sessions only)
- Cloud sessions never run Unity. Commands and the project lock: `docs/operations.md`. Never run two Unity commands at once.
- After a visible change take a picture (`tools/unity.js shot`, or build and `node tools/play.js`) and look at it: tests can pass while nothing is drawn (`docs/quality.md`).
- `Library/`, `Temp/`, `Logs/`, `UserSettings/` and `*.csproj` are not committed.

## Before you say done
`node tools/check.js` (it runs the dotnet tests), then Unity `compile` and `test`.
