---
id: nano
name: Nano
family: ships
code: art/fleet.py
source: design/ship-sprites.js
---
## Job
The Small Starter you fly: Nano class.

## Look
The starter: a patched-up service pod. A short armoured body holding the 1 x 3 grid, two fuel and power pods on short struts, one gun on a mount on the centre line at the nose, one engine. The lab sits in front of the grid, scaled down to fit (S.lab_place). Body stations: y -> (keel z, chine z, roof z); the roof is as wide as the plan less a 2 m shoulder. Human ship, dark paint and gunmetal, plates on frames, hexagon sockets, a few warm window dashes, cyan engines. Inner grid 1 x 3 for modules, 1 floor(s), 1 engine slot(s) below it, 1 laser slot(s) outside. Built by the ship recipe (`06-art-style.md`). Roof machinery is light on purpose (user, 2026-12-11): a quarter of the Micro's per area, so the detail layer is a cable run on each strut, one antenna and one dish.

## Lab anchors
Floor 1 carries the `lab` anchor (its scale is the lab's scale here) and, next to it, the nine plate anchors of the lab model (`plate_collector_hydrogen|helium|neon|xenon`, `plate_crafter`, `plate_desk`, `plate_store`, `plate_rack`, `plate_specimen`, each named `<name>_0_nano_floor_0` in the glb) at the top centre of each machine, and `light_lab` x2. The lab's south wall is a 1.2 m half wall so the tilted Lab screen sees in (`art/specs/lab.md`).

## Never
Textures, round caps, smooth shading, a glowing hull.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4 x 7.95 x 1.78 cells (across x along x height); lowest z -0.4, highest z 1.38.
- Triangles: 702.
- Materials by surface area: `paint_base_dark` 36%, `metal_dark` 21%, `paint_1_dark` 15%, `paint_base` 13%, `paint_1` 5%, `metal_mid` 5%, `paint_2` 1%, `metal_black` 1%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.67 x 0.66 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.40 up in steps of 0.20.
```
..88..
.6996.
.6996.
678876
668876
577765
577775
577.45
677776
.6776.
.5775.
..55..
```
Paint map of what is seen from above:
```
..da..
.bgab.
......
bbkabb
fdccdf
ficclf
bbeabb
fdccbf
bfccfb
.bcab.
..gg..
..dd..
```
Key: `a` = `paint_base`, `b` = `paint_1_dark`, `c` = `paint_1`, `d` = `metal_mid`, `e` = `paint_2`, `f` = `window`, `g` = `metal_dark`, `i` = `window_cool`, `k` = `metal_light`, `l` = `hazard`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.20, 0.34)
- `laser_0` at (0.00, 2.60, 1.16)

### Lit faces (the only glow)
- `window`: 17 faces, e.g. (-1.9,0.9) (1.9,0.9) (1.0,0.8) (-1.9,0.3) (1.9,0.3) (1.0,0.2) (-1.9,-0.2) (1.9,-0.2) (1.0,-0.6) (-1.9,-0.7) ...
- `lamp_y`: 5 faces, e.g. (-1.3,0.7) (1.3,0.7) (0.7,-0.1) (-1.3,-0.9) (1.3,-0.9)
- `window_cool`: 3 faces, e.g. (-1.0,0.8) (-1.0,0.2) (-1.0,-0.6)
- `laser_glow`: 2 faces, e.g. (-0.1,3.8) (0.1,3.8)
- `lamp_b`: 1 faces, e.g. (0.0,1.2)
- `lamp_g`: 1 faces, e.g. (1.8,1.2)
- `lamp_r`: 1 faces, e.g. (-1.9,1.2)
- `engine_glow`: 1 faces, e.g. (0.0,-4.1)
<!-- measured:end -->
