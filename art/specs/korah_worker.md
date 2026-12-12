---
id: korah_worker
name: Korah Worker
family: races
code: art/race_korah.py
---
## Job
The reef barge: a brain-coral dome as the hold, coral fans growing round it.

## Look in one line
A faceted brain-coral dome in the middle with three coral fans growing from its front and sides.

## Size
About 7 cells long, 6.5 wide, 1.4 high. About 1,100 triangles.

## Layout
1. **Dome:** a flattened faceted sphere, radius 1.7 and 0.9 high, patches alternating `korah_2` and `korah_3` like brain folds.
2. **Fans:** three coral trees (trunk 1.15 long, three fork levels) rooted at the dome's front edge and at 120 degrees each side, spreading outward.
3. **Polyps:** glowing beads on the tips of the front fan.

## Colour and light
Dome `korah_2`/`korah_3`, branches `korah_1` to `korah_3`; `korah_glow` on a few tips.

## Anchors
`laser` at the front fan's middle tip; `engine` at the dome's rear (0, -2.0, 0.3).

## Never
Boxes and plates.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 8.37 x 7.18 x 1.75 cells (across x along x height); lowest z -0.87, highest z 0.88.
- Triangles: 968.
- Materials by surface area: `korah_2` 41%, `korah_3` 36%, `korah_1` 17%, `korah_glow` 7%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.7 x 0.72 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.87 up in steps of 0.19.
```
....77777...
....76677...
.....66.....
....4664....
....6687....
...608986...
6..668.06..7
766.6787.666
766...6..667
767......776
```
Paint map of what is seen from above:
```
....bbbb....
....bccad...
............
......a.....
....baaa....
....aabab...
...babaaa..b
baccaabac.ca
bac...a..cab
dba......bb.
```
Key: `a` = `korah_2`, `b` = `korah_3`, `c` = `korah_1`, `d` = `korah_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -2.00, 0.30)
- `laser_0` at (-0.17, 4.04, 0.41)

### Lit faces (the only glow)
- `korah_glow`: 84 faces, e.g. (-0.7,4.2) (-0.6,4.2) (0.3,4.2) (0.4,4.2) (-0.7,4.1) (-0.6,4.1) (-0.6,4.1) (-0.6,4.1) (-0.2,4.1) (-0.1,4.1) ...
<!-- measured:end -->
