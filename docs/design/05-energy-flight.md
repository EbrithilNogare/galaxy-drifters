# §space — Flight

Power rules: see `01-ship.md`.

## §space — Flight view
- Gameplay is 2D on one flat **play plane**, drawn with PixiJS; the camera follows the ship.
- On the plane (move 1:1 with the world): ship, NPCs, rocks, wrecks, stations.
- Behind it, deeper layers drift slower: near motes ×0.7, nebula ×0.25, planets ×0.06, stars ×0.01 (`spaceView.layers`).
- Ship is small on screen (a Micro ≈ 48 px, ~10% of height) so you see lots of space to search.
- Rocks: one small size. Click one to pick it up (see `02-resources.md`).
- Wrecks are rare: 1 for every 100 living ships (`spaceView.wrecksPerShip`), plus the ships you destroy.
- The background is dim and low in contrast, so rocks and ships stand out.

## Flight
- Top-down, arcade-Newtonian: thrust adds velocity, light drag so the ship drifts but settles.
- speed = ship base speed + thrust ÷ ship mass (less when the battery is empty). Ships fly without engines too.
- Camera: follows ship, **fixed north-up**; the ship sprite rotates. No zoom; the pixel size is locked (`07-ui-controls.md`).
  Rotated sprites are not pixel-aligned: how they turn is decided by eye on a test page (board task).
- No heat to manage on the ship in v1. System effects (heat, dark, radiation): `03-universe-zones.md`.

## Jumps
- Every system is a **hexagon** (`universe.systems`). Fly out through one of its six sides, jump (10 s, one fuel cell) and arrive at the matching side of the neighbour on that side. Then fly across, about 60 s in a Nano, to jump again. A side with no neighbour is the edge of the galaxy.
- One cell takes you one system. Cells are yours, not the ship's: they sit in the lab's **cell store**, which holds 4 at the start and up to 100 when upgraded (`10-lab.md`). Cells are bought at stations or made in the lab (`10-lab.md`). Gas is everywhere, so you can never get stuck.
- Cargo stays when you jump.
- One hexagon of each galaxy is its **black hole**; it leads to the next galaxy's black hole and back. Only your ship can cross, after the Sunlighter base (`09-world.md`). The black-hole hexagon is a normal system you fly through: the hole in the middle (fly into it to cross), no station, few rocks, enemies around.

## Saving
At any station, or after 30 s out of combat. You get home only by flying or dying.
