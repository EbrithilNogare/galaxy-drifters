# 3D low poly art prototype

An art test: the game from the design docs redone as flat-coloured low poly 3D (Blender + three.js).
Not game code. The user chose this look (`docs/design/06-art-style.md`); its colours come from `design/gdd-data.js` → `art.materials`.

## Play
Open `index.html` (double-click works). three.js loads from the jsDelivr CDN, so it needs internet.

## Files
| Path | What |
|---|---|
| `blender/kit.py` | Materials and the mesh builder: bevelled hulls, lathed tanks and nozzles, plates, vents, hazard stripes, pipes, sockets; the part library |
| `blender/shipkit.py`, `fleet.py`, `check.py` | Ships by the recipe (`docs/design/06-art-style.md`, skill `ship-model`) |
| `blender/catalog.py` + `gear.py rocks.py loot.py stations.py space.py aliens.py hush.py` | Every other model, one file per family (`docs/design/11-models.md`); `review.py` renders their check sheets |
| `blender/ore_options.py`, `ore_sheet.py` | Ore rock looks for the user to pick (`design/renders/variants/ore-best-colors.webp`, the ranking page `design/ore-rank/`); deleted once the pick is in `rocks.py` |
| `blender/export.py` | glTF for the game: `models/<family>/<id>.glb`, `models/ships/`, shared `models/parts.glb` |
| `blender/ships.py` | The 11 ship classes, each after its pixel-art look in `design/ship-sprites.js`, and every floor's inside view |
| `blender/props.py` | The art test's first modules, turrets, bolts, station, rocks, wreck, salvage, Hush, planets (replaced by the catalog families; kept for `game.js` until it loads the new files) |
| `blender/build_models.py` | Builds everything and exports `models/models.glb` + `models.blend` |
| `blender/preview.py` | Renders one model (two views) to check it while modelling |
| `blender/pack.js` | Packs `models.glb` into `models.js` so the page runs from `file://` |
| `game.js` | The prototype (three.js) |

Paint (`kit.py` reads the colours from `gdd-data.js`, so Blender needs `node`): `paint_main` / `paint_accent` and their shades are swapped per look and faction in the game; `vein` per mineral; `lamp` per module level; `laser_glow` per side.

## Rebuild the models
```
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --factory-startup -P blender/build_models.py -- models
node blender/pack.js
```
Check one model: `blender -b --factory-startup -P blender/preview.py -- micro out/micro` (also `interior_max_1`, `station_wheel`, `modules`, `rocks`, `hush`, `planets`).
