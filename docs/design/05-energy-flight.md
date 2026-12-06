# §space — Flight

Power rules: see `01-ship.md`.

## §space — Flight view
- Gameplay is 2D on one flat **play plane**; rendering is 3D (three.js perspective camera looking straight down, following the ship).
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
  Rotated sprites are not pixel-aligned: use NearestFilter and accept the shimmer, or snap rotation to small steps (decide in M1).
- No heat system in v1.

## Jumps
- Systems are joined by **edge jumps**. Fly to the edge of a system, jump (10 s, one fuel cell) and arrive at the edge of the next one. Then fly across, about 60 s in a Nano, to jump again.
- One cell takes you one system. Every ship carries up to 100 cells; Fit shows the ship's cells and capacity. Cells are bought at stations or made in the lab (`10-lab.md`). Gas is everywhere, so you can never get stuck.
- Cargo stays when you jump.
- **Black holes** lead to other galaxies. Only your ship can cross them, after the Sunlighter base (`09-world.md`).

## Saving
At any station, or after 30 s out of combat. You get home only by flying or dying.
