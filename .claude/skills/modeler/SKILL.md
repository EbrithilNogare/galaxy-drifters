---
name: modeler
description: Build, change or check any 3D model - Blender by code (the kit in art/), spec first, check pictures, glTF export into the game. Use when the user asks for a model, a new look, parts, or gives model feedback. The session itself does the work, in this chat, one model at a time; never an agent.
---

# Model: build a 3D model

You build it yourself, one model at a time, and show each picture. Rules: `docs/design/06-art-style.md` (all models), `docs/design/11-models.md` (everything besides human ships). A human ship: the `ship-model` skill has the recipe and its steps; the rest of this file still holds.

## Rules
- **Think first**, like an art director and a player: what is it for, what in the world would do that job, how is it told apart from its neighbours from the game camera (nearly top-down, so the top carries the shape)? Weigh a few variants; never build the first take. Ask the user when a look is a real choice.
- **Spec first**: `art/specs/<id>.md` (Job, Look, Never) → code in the family file → export → pictures. Spec and code disagree: the spec wins. The Measured block is written by `art/specfacts.py`, never by hand.
- Code is the mesh: no hand-edited `.blend`, no PixelLab. Only palette materials (`gdd-data.js` → `art.materials`).
- Reuse before you model: what repeats is a library part (`kit.part_def`, `b.place`).
- Inside the triangle budget and size (`art.budget`, `art.models`; `art/catalog.py` prints OK or OVER).
- Judge every picture yourself before the user sees it: dark industrial low poly, readable at small size, not made by AI. Iterate at least twice.
- **Make it look better than plain.** A first model that is only correct is too simple: use the rest of the triangle budget for a stronger silhouette, layered roof detail, contrast between materials and lights that tell what the thing does. Stay readable at small size.

## Steps (a catalog model; run from the repo root)
1. Read sizes, budget and purpose: `art.models`, `art.budget`, the data file of the thing (`data/*.json`), its spec. The kit: `art/kit.py` → class `B` (prism, box, ring, lathe, cyl, decal, at, place).
2. Write the spec, then the code. Build and count: `blender -b --factory-startup -P art/catalog.py -- <family|id>` (2 s).
3. Look: `blender -b --factory-startup -P art/render_views.py -- <id> --out <scratchpad dir>` (15 s: game camera, top, side, front; `--zoom k --at x,y` for a close-up). Open it with Read.
4. Faults a picture hides: `blender -b --factory-startup -P art/check_model.py -- <family|id> --why` must end clean. A part resting on another with a lathe under it can read as clipping: make them one solid or sink it 0.01.
5. Facts and pictures: `art/specfacts.py -- <ids>`, then from `art/`: `spec_render.py -- <ids>` (final AO, minutes). One sheet for the user in `design/renders/variants/<topic>-r<n>.png`.
6. Export from `art/` into a scratchpad dir: `export.py -- <dir> all` (minutes; AO always final). Copy only your `.glb` files and `parts.glb` into `game/Assets/_Game/Art/Models`; other files differ by AO noise or a 2-byte stamp: leave them.
7. The game side, without Unity:
   - A `.glb` that now holds its own meshes needs a pair per material in `game/Assets/_Game/Core/View/Resources/WorldFinishes.asset` (imported fileID is the same per material name in every `.glb`; finished = `Art/Finishes/<name>.mat`), or the Unity check fails with "has no finish".
   - A new id needs a Unity-written `.glb.meta` and its lines in `ModelCatalog.asset` (and `FitModels.asset` for modules): a `[PC]` card. Until then keep the new `.glb` out of `game/`.
8. `node tools/docs.js` if a doc changed, `node tools/check.js`, commit, push, wait for `node tools/ci.js wait check.yml unity-check.yml` in the background.
9. The Models page (`design/models.html`): `node tools/models.js pack <dir>` and republish; its feedback collection is in the `work` skill.

## Lessons
- Check numbers by script (a plan fit, a size) before building; prove a new check with a planted fault.
- `specfacts.py` and `export.py all` also rewrite files that are not yours: restore those from HEAD. Tell a restamped `.glb` from a changed one with `cmp -l` (2 bytes = stamp).
- Use a fresh scratchpad dir for pictures; the old ones lie.
- AO is baked per vertex: a big roof or plate beside a taller block fades dark to light like smoke (and looks like wrong normals). Draw it in `b.flat()` (one AO value per face); `check_model.py` category `aograd` finds the rest.
- A kit change: run `art/check_model.py -- all` and prove no other mesh moved.
- A new key in `data/*.json` fails the C# loader until the game reads it.
