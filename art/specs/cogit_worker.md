---
id: cogit_worker
name: Cogit Worker
family: races
code: art/race_cogit.py
---
## Job
The geared hauler: a gear train carrying a cargo drum.

## Look in one line
Three meshed gears in an L, the big one carrying a round cargo drum on its hub.

## Size
About 7 cells long, 6 wide, 1.2 high. About 1,200 triangles.

## Layout
1. **Gears:** a big one (radius 2.2, 15 teeth) at the rear, a middle one (radius 1.5, 12 teeth) meshed to its front, a small one (radius 0.9, 7 teeth) meshed to the side of the middle one.
2. **Drum:** a cylinder (radius 1.1, 0.9 high) on the big gear's hub with two `cogit_3` bands.
3. **Hubs:** glowing discs on the hubs of the middle and the small gear.

## Colour and light
As the scout; drum `cogit_1`/`cogit_2`.

## Anchors
`laser` at the small gear; `engine` at the big gear's rear.

## Never
Boxes.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 5.83 x 7.19 x 1.2 cells (across x along x height); lowest z 0, highest z 1.2.
- Triangles: 1496.
- Materials by surface area: `cogit_2` 41%, `cogit_3` 33%, `cogit_1` 26%, `cogit_glow` 1%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.58 x 0.6 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.13.
```
.111111...
.11..11111
.1122.1221
.112211121
.111111111
11111111..
11.999111.
119229811.
119229.11.
11999.111.
11111111..
.111111...
```
Paint map of what is seen from above:
```
..aaaa....
..ab.aaaaa
.a..bbabba
.ab.b.aaaa
..aaaa.aa.
.aaa..a...
aa..b..a..
a.b.a.ba..
a......a..
aa..b..a..
.aa...a...
..aaaa....
```
Key: `a` = `cogit_3`, `b` = `cogit_2`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.90, 0.20)
- `laser_0` at (2.40, 1.55, 0.30)

### Lit faces (the only glow)
- `cogit_glow`: 30 faces, e.g. (-0.1,1.7) (0.1,1.7) (2.4,1.7) (2.5,1.7) (-0.2,1.6) (-0.0,1.6) (0.2,1.6) (2.3,1.6) (2.6,1.6) (-0.2,1.5) ...
<!-- measured:end -->
