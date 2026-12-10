# 3D low poly art prototype

An art test: the game from the design docs redone as flat-coloured low poly 3D (three.js). Not game code.
It is deleted in task m1-fly, once the Nano flies in Unity. The user chose this look (`docs/design/06-art-style.md`); its colours come from `design/gdd-data.js` → `art.materials`.
The Blender kit that makes the real models moved to `art/` (`docs/design/11-models.md`); what is left here only feeds this page.

## Play
Open `index.html` (double-click works). three.js loads from the jsDelivr CDN, so it needs internet.

## Files
| Path | What |
|---|---|
| `game.js`, `index.html` | The prototype (three.js) |
| `blender/build_models.py` | Builds the old models with the kit in `art/` and `blender/props.py`, writes `models/models.glb` + `models.blend` |
| `blender/props.py` | The art test's first modules, turrets, bolts, station, rocks, wreck, salvage, Hush, planets (replaced by the catalog families in `art/`) |
| `blender/pack.js` | Packs `models.glb` into `models.js` so the page runs from `file://` |

## Rebuild the models (from this folder)
```
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --factory-startup -P blender/build_models.py -- models
node blender/pack.js
```
