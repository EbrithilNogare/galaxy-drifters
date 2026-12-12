---
id: cogit_warship
name: Cogit Warship
family: races
code: art/race_cogit.py
---
## Job
The gear fortress: three great gears in a row and a ring cannon at the front.

## Look in one line
Three large meshed gears in a line, a ring cannon of five barrels on the front gear, glowing hubs.

## Size
About 12 cells long, 6.4 wide, 1.4 high. About 2,200 triangles.

## Layout
1. **Gears:** radius 3.0, 2.6 and 2.2 (teeth to +0.2), 22, 19 and 16 teeth, centres 5.4 and 4.6 apart down the ship, the front one at y 4.2.
2. **Ring cannon:** a ring (radius 1.5, 0.3 thick) above the front gear's hub, five barrels (0.2 radius, 1.6 long) reaching out of it forward and to the sides, `cogit_2`, glowing mouths.
3. **Hubs:** glowing discs on all three hubs.

## Colour and light
As the scout; barrels `cogit_1`.

## Anchors
`laser` x3 at the front barrels; `engine` at the rear gear (0, -5.4, 0.2).

## Never
Human parts.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 6.59 x 15.78 x 0.8 cells (across x along x height); lowest z 0, highest z 0.8.
- Triangles: 2412.
- Materials by surface area: `cogit_2` 54%, `cogit_1` 25%, `cogit_3` 19%, `cogit_glow` 2%.
- Anchors: engine x1, laser x3.
### Top view (front = top row, one character = 1.32 x 1.32 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.09.
```
69896
99999
28382
28882
22222
22322
22322
22222
22222
2.3.2
22222
22222
```
Paint map of what is seen from above:
```
.bbb.
abbaa
aabaa
.aaa.
aabaa
abbba
abbaa
aaaa.
ab.ba
abbba
ab.ba
.aaaa
```
Key: `a` = `cogit_3`, `b` = `cogit_2`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -5.40, 0.20)
- `laser_0` at (0.00, 7.10, 0.60)
- `laser_1` at (-1.45, 6.71, 0.60)
- `laser_2` at (1.45, 6.71, 0.60)

### Lit faces (the only glow)
- `cogit_glow`: 35 faces, e.g. (-0.0,7.1) (-1.5,6.7) (1.4,6.7) (-2.5,5.7) (2.5,5.7) (-0.1,4.5) (0.1,4.5) (-0.3,4.3) (0.3,4.3) (-0.0,4.2) ...
<!-- measured:end -->
