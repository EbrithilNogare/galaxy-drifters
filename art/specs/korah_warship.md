---
id: korah_warship
name: Korah Warship
family: races
code: art/race_korah.py
---
## Job
The war reef: two great coral trees grown from a common root, every tip a gun.

## Look in one line
Two large branching trees growing forward from a shared base, five fork levels deep, with a glowing polyp gun on every front tip.

## Size
About 12 cells long, 10 wide, 1.6 high. About 1,500 triangles.

## Layout
1. **Base:** a low faceted dome, radius 1.6, at the rear.
2. **Trees:** two trunks leaving the base at +-18 degrees, 2.9 long, radius 0.4 to 0.25, forking in two five times, each level 0.7 of the length.
3. **Polyps:** glowing beads on all tips; the front six are the guns.

## Colour and light
Base `korah_2`, branches `korah_1` to `korah_3`; `korah_glow` on tips.

## Anchors
`laser` x6 at the front tips; `engine` at the base (0, -4.2, 0.2).

## Never
Human parts.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 13.78 x 10.56 x 1.45 cells (across x along x height); lowest z -0.68, highest z 0.77.
- Triangles: 2864.
- Materials by surface area: `korah_1` 46%, `korah_3` 22%, `korah_2` 21%, `korah_glow` 11%.
- Anchors: engine x1, laser x6.
### Top view (front = top row, one character = 1.15 x 1.17 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.68 up in steps of 0.16.
```
..888888888.
888888888898
888888887888
8778878.8888
....8.68...8
....8.68....
....666.....
....6886....
....6874....
```
Paint map of what is seen from above:
```
..dd.bbbbbd.
dbcbccaaccb.
baaaaaab.acb
baaa....aaab
...aa..aa..b
............
.....aa.....
....ccbb....
....bcc.....
```
Key: `a` = `korah_1`, `b` = `korah_3`, `c` = `korah_2`, `d` = `korah_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -4.20, 0.20)
- `laser_0` at (1.26, 4.92, 0.56)
- `laser_1` at (1.70, 4.77, 0.56)
- `laser_2` at (2.00, 4.68, 0.56)
- `laser_3` at (-0.21, 4.61, 0.56)
- `laser_4` at (0.42, 4.60, 0.56)
- `laser_5` at (3.76, 4.56, 0.57)

### Lit faces (the only glow)
- `korah_glow`: 384 faces, e.g. (1.2,5.0) (1.3,5.0) (1.2,4.9) (1.3,4.9) (1.3,4.9) (1.3,4.9) (1.6,4.8) (1.7,4.8) (1.7,4.8) (1.8,4.8) ...
<!-- measured:end -->
