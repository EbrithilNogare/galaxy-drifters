---
name: ship-model
description: Build, change or check a 3D ship model by the ship model recipe (Blender by code, part library, check sheet, export). Use when the user asks for a ship's 3D model, its inside, its furniture, or to continue 3D ship work from an earlier session.
---

# Build a ship model

The rules are in `docs/design/06-art-style.md` → Ship model recipe. Read that first; this file is only how to do it.
Code: `art/` (run everything from there; Blender 5.2: `C:\Program Files\Blender Foundation\Blender 5.2\blender.exe`, the 4.x folders have no exe). Done: all 11 classes, inside and outside. `fleet.py` holds the Max Fighter, Nano, Micro, Mili; `fleet2.py` the other seven (shared helpers `tier_hull`, `stations`, `pod_loft`, `stern`, `detail`, the generic `deck`; a class is a rows table, a hull function, a detail list and a `cfg` for its deck).

## Files
| File | What |
|---|---|
| `plan.js` | The ship's top-down plan from `art/plans.json` (baked from the old pixel art), in grid cells |
| `kit.py` | Mesh builder, materials from `gdd-data.js`, the **part library** (`part_def`, `B.place`, `lib_mesh`, `tri_count`) |
| `shipkit.py` | The recipe as code: `Ship` (plan + scale), `Loft`, slots, roof detail (`greeble`), `Props` (furniture and rows), the lab, `deck_core` (the deck every ship starts with), the checks |
| `fleet2.py` | The Mid Speed, Mid Transporter, Big Speed, Big Transporter, Max, Max Speed, Max Transporter on shared helpers (`DESIGNS` of `fleet.py` includes it). A plan with a separate nose (Mid and Max Transporter) names one outline in `shipkit.BODY` |
| `fleet.py` | One block per ship: `<id>_hull`, `<id>_detail`, `<id>_floor`, `<id>_people`, listed in `DESIGNS` |
| `maxf_fable.py`, `max_fable.py` | Variants: a second model of a class for the Debug model viewer only ("Max Fighter Fable High", "Max Fable Medium"). It names its class in `plan.js` → `VARIANTS`, lists itself in its own `DESIGNS` (`fleet.VARIANTS`), has its own spec and `.glb`; the Hush is not built from it. It places only parts that `parts.glb` already holds, so after `export.py -- <dir> <id>` restore `parts.glb` from git. Without Unity: copy a ship's `.glb.meta` with a new GUID, add the entry to `ModelCatalog.asset` and its materials to `WorldFinishes.asset` (the file ids are the same per material name in every `.glb`) |
| `rooms.py` | Rooms to live and work in for a pod (cabin, mess, workshop, store…): `rooms.pod([(kind, y0, y1, door y), …])` in the `kinds` of a `fleet2.py` ship |
| `rooms.py`, big ships | `column` (rooms along one side of any corridor), `hall` (a pod with a corridor down its middle, `landing` for the ladder), `bridge`, `engine_hall`; a room is a function in `CELLS` (`_cabin`, `_mess`, `_magazine`…) that fills whatever size it gets. A ship names its rooms in its cfg `kinds` and its `extra`. Then `check_layout.py -- <id>` |
| `check.py` + `sheet.py` | The check pictures and the sheet for the user |
| `export.py` | `Ships/<id>.glb` (own geometry, anchors, `part:` placements), the other models (`11-models.md`) and `parts.glb` (every part once), straight into `game/Assets/_Game/Art/Models/` |
| `preview.py` | One quick render of one model |
| `spec_render.py` | The Models page pictures `design/renders/spec/<id>_q.webp`, `_top.webp` |
| `unity_match.py` | The look check: Blender beside the Unity editor's `BlenderMatchShot` pictures |
Never read `ships.py` or `props.py` (the old models) whole.

## Reuse before you model
Everything that repeats is a library part, built once and placed as copies. Before drawing something new, use what exists:
- furniture (`Props`): `locker desk console seat stool table bunk crate(s) tank pump cells fan plant hoist stairs door drone holo_table machine`;
- rows against a wall (`Props.bank`, one stretched unit per kind): `lockers cells screens racks galley charges capsules suits servers tools pipes`;
- roof detail (`greeble`): vents, hatches, pipe runs, tanks, radiators, boxes, masts, conduits;
- slots and parts: `barbette` + `gun`, `engine_mount` + `thruster`; the lab (`lab_room`, placed on the `lab` anchor).
A new piece goes into `shipkit.py` as a `@part` / `@part_norot` method or a bank kind, so the next ship has it too.

## Steps
1. `node plan.js <id>`: read the plan (body, pods, fins, struts, grid, engine slots).
2. In `fleet.py`, copy the block of the nearest ship (Nano: a body with pods; Max Fighter: two decks, fixed lab; Mili: wide with detached pods) for its hull and detail only. The floor function starts with `K = deck_core(b, S, f)` (`shipkit.py`: shells, `low_wall`, grid well, engine tiles, the lab's place; `K.lab_walls()` builds the lab's walls, door, anchors and the lab part); write only the ship's own walkways, rooms, props and shape. Options: `body=` (a narrower upper deck), `pods=` (changed pod outlines; Micro: pods flush with the body), `lab_front=` (a full-size lab at a fixed spot).
3. Check: `blender -b --factory-startup -P check.py -- <id> <dir> all` → every line must say OK (`PLAN`, `FIT`, `SWING`, `LAB`), triangles within `art.budget` (drawn), then `python3 sheet.py <dir> <out.png> outside|inside "<title>"`; look at it, then show it to the user (`design/renders/variants/<id>-*.png`). Every picture is drawn in the game's look (`kit.studio` + `kit.render`: EEVEE, `GD_Model`, no shadows, no lamps): never set up lights or Cycles in a script. Iterate in dev (the default, `GD_AO=dev`: no AO bake, the last final AO when the mesh is unchanged, else white, seconds a sheet); for the pictures you show, `GD_AO=final`.
4. Export everything (parts.glb must hold every part, AO always final; it refuses `GD_AO=dev` for the game): `blender -b --factory-startup -P export.py -- ../game/Assets/_Game/Art/Models`; then the Models page pictures: `blender -b --factory-startup -P spec_render.py -- <id>`; a new `.glb` gets its `.meta` from `node tools/unity.js compile` (Unity closed). A material a model did not have before needs its finish: `node tools/unity.js run GD.EditorTools.ProjectSetup.Run`, commit `WorldFinishes.asset` (`BootTests` fails without it). `export all` restamps every `.glb` (2 bytes of Blender version): restore the unrelated ones from git. A new model also needs the model viewer's catalog: `node tools/unity.js run GD.EditorTools.DebugMenuSetup.Run`, keep `ModelCatalog.asset`, revert the id churn in `ModelViewer.unity`.
5. `node tools/check.js` from the repo root, commit, push.

## Where things stand
Read the last lines of `docs/decisions.md` that mention ship models, and the newest `design/renders/variants/*.png`, before changing anything.
