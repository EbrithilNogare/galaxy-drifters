---
id: myrr_worker
name: Myrr Worker
family: races
code: art/race_myrr.py
---
## Job
The gatherer: shelf fungus, three half-discs stacked on a trunk, spore sacs hanging on them.

## Look in one line
A trunk with three bracket shelves, each a half-disc stepped back, with glowing spore sacs along their edges.

## Size
About 7 cells long, 4.5 wide, 1.4 high. About 700 triangles.

## Layout
1. **Trunk:** a thick lathe along the ship, y 3 to -3, radius 0.5 to 0.35.
2. **Shelves:** three half-discs, front to back, radii 2.2, 2.0, 1.7, centred at y 1.6, 0, -1.5, each 0.25 thick, stacked 0.3 higher each, flat side against the trunk, a `myrr_3` rim.
3. **Sacs:** six small ellipsoids (0.3) hanging on the outer edge of the shelves, glowing.

## Colour and light
Trunk `myrr_1`, shelves `myrr_2` with `myrr_3` rims; `myrr_glow` on the sacs.

## Anchors
`laser` at the front of the trunk (0, 3.0, 0.3); `engine` at the trunk's end (0, -3.0, 0.2).

## Never
Smooth round caps: this one is shelves.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4.4 x 6 x 1.2 cells (across x along x height); lowest z -0.2, highest z 1.
- Triangles: 320.
- Materials by surface area: `myrr_2` 44%, `myrr_1` 27%, `myrr_3` 20%, `myrr_glow` 9%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.49 x 0.5 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.20 up in steps of 0.13.
```
2.45874.2
42.....24
42.587..4
..45874..
466.4.664
64.576.46
...576...
.79.9.97.
.9.57679.
...596...
....7....
...576...
```
Paint map of what is seen from above:
```
.........
c...a...c
...dd....
.........
.c.....c.
...ba....
.........
.c.....c.
....a....
.........
.........
.........
```
Key: `a` = `myrr_3`, `b` = `myrr_1`, `c` = `myrr_glow`, `d` = `myrr_2`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.00, 0.20)
- `laser_0` at (0.00, 3.00, 0.30)

### Lit faces (the only glow)
- `myrr_glow`: 72 faces, e.g. (-1.9,2.5) (1.7,2.5) (-1.9,2.4) (-1.7,2.4) (-1.6,2.4) (1.7,2.4) (1.9,2.4) (2.0,2.4) (-1.8,2.3) (-1.8,2.3) ...
<!-- measured:end -->
