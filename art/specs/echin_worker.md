---
id: echin_worker
name: Echin Worker
family: races
code: art/race_echin.py
---
## Job
The hauler: a spiked ball with a ring of cargo pods round its belt.

## Look in one line
A bigger spiked ball with a belt of eight round cargo pods round the middle.

## Size
About 7 cells across, 5 high. About 1,000 triangles.

## Layout
1. **Core:** a faceted sphere of radius 1.8.
2. **Spikes:** twenty-four cones 1.2 long (front four 1.6).
3. **Belt:** eight faceted pods of radius 0.65 at radius 2.8 round the equator, joined to the core by short arms, each with a glowing band.

## Colour and light
Core `echin_1`/`echin_2`, spikes `echin_3`, pods `echin_2` with `echin_glow` bands.

## Anchors
`laser` at the front spike; `engine` behind.

## Never
Boxes.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 6.91 x 6.91 x 5.76 cells (across x along x height); lowest z -0.38, highest z 5.38.
- Triangles: 784.
- Materials by surface area: `echin_2` 42%, `echin_3` 20%, `echin_1` 20%, `echin_glow` 18%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.58 x 0.58 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.38 up in steps of 0.64.
```
....6444....
.4444454444.
.454.44.454.
.4444554744.
45.586665.5.
454566785454
477662694444
.4.546665..4
.4445655474.
.454.48.454.
.4464544544.
.....444....
```
Paint map of what is seen from above:
```
.....aa.....
.....abd....
..baddc.ab..
..ac.dadda..
..d.ac.a.d..
abdadacdccba
aa.acaadcdaa
....ac.cd...
..dc..c.da..
..baddcdab..
.....ab.....
.....aa.....
```
Key: `a` = `echin_2`, `b` = `echin_glow`, `c` = `echin_1`, `d` = `echin_3`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -2.00, 2.50)
- `laser_0` at (0.00, 3.40, 2.50)

### Lit faces (the only glow)
- `echin_glow`: 64 faces, e.g. (0.2,3.4) (-0.4,3.2) (0.6,3.0) (0.0,2.8) (0.0,2.8) (-0.6,2.6) (-1.8,2.5) (2.1,2.5) (-2.4,2.4) (0.4,2.4) ...
<!-- measured:end -->
