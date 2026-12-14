# §space — Flight

Power rules: see `01-ship.md`.

## §space — Flight view
- Gameplay is 2D on one flat **play plane**, drawn as low poly 3D (`06-art-style.md`); the camera follows the ship.
- On the plane (move 1:1 with the world): ship, NPCs, rocks, wrecks, stations.
- Behind it, deeper layers drift slower: grit ×0.8 and ×0.5 and dark scrap (debris) ×0.75 and ×0.45, nebula ×0.25, planets ×0.06, stars ×0.01 (`data/layers.json`). Stars stay a picture behind everything; the grit and the debris are real things standing still at the depth their parallax gives at the start zoom (68 × (1/parallax − 1) cells down), so the camera's flight alone moves them and the drift is true at every zoom (user, 2026-12-13: "moved by code, it stutters"); grit is one art pixel at the start zoom, never under one real pixel; the debris is dark, low poly and still; grit and debris take palette greys a step darker than the ships' dark paints (`steel`, `metal`, `iron`; decisions 2026-12-14) so they never compete with what you can touch. Behind a thruster burns its engine fire (`06-art-style.md`).
- Ship is small on screen (a Micro ≈ 3 grid cells, ~10% of height) so you see lots of space to search.
- Rocks: one small size. Click one to pick it up (see `02-resources.md`).
- Wrecks are rare: 1 for every 100 living ships (`spaceView.wrecksPerShip`), plus the ships you destroy.
- The background is dim and low in contrast, so rocks and ships stand out.

## Flight
- Top-down, arcade-Newtonian: thrust adds velocity, light drag so the ship drifts but settles.
- speed = ship base speed + thrust ÷ ship mass (less when the battery is empty). Ships fly without engines too. Built (task m1-fly): the base speed only; thrust ÷ mass joins with fitting (M3).
- Point to move, in numbers (`data/flight.json`, which the design doc's playable space view reads too): the velocity eases toward the wanted one (`steer` per second); the wanted speed is the top speed, or the distance × `approach` near the point, so the ship slows down; closer than `arrive` px it has arrived (`ship.arrived`) and light `drag` settles it a few pixels short of the point (`approach` 0.55 brakes without overshoot, user 2026-12-10). The nose follows the velocity (`turn` per second) once faster than `turnFrom` px a second. Distances and speeds are Full HD pixels; 20 px = one grid cell, the Sim's unit.
- Camera: follows ship, **fixed north-up**; the ship model turns freely. Looks almost straight down, about 24° tilted, fixed height, zoom by wheel or pinch (07-ui-controls.md) (`gdd-data.js` → `art.camera`).
- No heat to manage on the ship in v1. System effects (heat, dark, radiation): `03-universe-zones.md`.

## Jumps
- Every system is a **hexagon** (`universe.systems`). Fly out through one of its six sides, jump (10 s, one fuel cell) and arrive at the matching side of the neighbour on that side. Then fly across, about 60 s in a Nano, to jump again. A side with no neighbour is the edge of the galaxy.
- One cell takes you one system. Cells are yours, not the ship's: they sit in the lab's **cell store**, which holds 4 at the start and up to 100 when upgraded (`10-lab.md`). Cells are bought at stations or made in the lab (`10-lab.md`). Gas is everywhere, so you can never get stuck.
- Cargo stays when you jump.
- One hexagon of each galaxy is its **black hole**; it leads to the next galaxy's black hole and back. Only your ship can cross, after the Sunlighter base (`09-world.md`). The black-hole hexagon is a normal system you fly through: the hole in the middle (fly into it to cross), no station, few rocks, enemies around.

## Saving
At any station, or after 30 s out of combat. You get home only by flying or dying.
