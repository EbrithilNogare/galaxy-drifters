# §art — Art style: outlined top-down pixel art

Chosen by the user for everything (`docs/decisions.md`, 2026-12-03).

## Rules
- Seen from straight above, light from the top-left, 1 px black outline, overlapping parts cut apart by black lines, 6 shades per colour, visible machinery.
- **1 grid cell = 16×16 px**, and one art pixel has the same size everywhere. Module pictures: 1×1 = 16×16, 1×2 = 16×32, 2×2 = 32×32 px.
- Designs are original: no copied ships, names or looks.

## Who makes what
PixelLab makes about 90% of the pictures (how: `pixel-art` skill). The code-drawn sprites are its style reference and stand in until they are replaced.

| PixelLab | Game code |
|---|---|
| Ships from outside (grey), alien and Hush ships | Paint colours, engine fire, guns turning, shield hits, breaking apart |
| Modules, salvage, wrecks, rocks (4 shapes × 3 sizes) | Level lamps on modules, colours of the mineral veins |
| Planets, suns, nebulas, black holes | Stars, moving background |
| | The inside of ships (the grid must fit exactly), achievements (made from other sprites) |
| | Stations (1568 px, PixelLab objects end at 400 px) and the GUI |

## Code-drawn sprites
Each function returns `{ w, h, data }` (RGBA).

| File | Draws |
|---|---|
| `design/ship-sprites.js` | Drawing kit, the 11 ships from outside |
| `design/ship-interiors.js` | Every floor of every ship |
| `design/world-sprites.js` | Modules, minerals and other resources, planets, suns, black hole, nebula, wrecks, Hush ships |
| `design/station-sprites.js` | The four stations and where their docks are |
| `design/ship-view.js` | Helpers to show these on a page |

## Ships
- **Outside layers:** grey base, paint (main + accent colour, one pair per look), guns (one per fitted laser; empty slots show a socket), engine fire (grows with thrust). Guns and fire are never in the base. In flight every gun is its own sprite (`SPRITES.gun`) that turns on its slot. `SPRITES.pixels(id, { main, accent, guns, thrust, phase })`.
- **Inside, one picture per floor:** one plain tile for the whole grid; engine slots add a blue arrow. The hull around it is decoration. `SPRITES.inner(id, floor, paint)` also returns where the grid is.
- **The Wakeful** fly the human ship classes in their own colours (`gdd-data.js` → `factions[].ships`, `pal`). Every alien species and the Hush fly their own ships (`09-world.md`).

## Modules
Every module has its own machine, a light frame, and 1–4 lamps at the bottom that show its level (colours from `marks`).

## In the game
PixiJS: sprites as textures with nearest-neighbour scaling, so pixels stay crisp.
