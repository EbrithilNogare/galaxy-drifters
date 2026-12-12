---
id: korah_scout
name: Korah Scout
family: races
code: art/race_korah.py
---
## Job
The smallest Korah ship: a young coral branch grown into a hull.

## Look in one line
A small branching coral: one stem that forks three times, tips lit pale yellow.

## Size
About 4 cells long, 3.4 wide, 0.5 high. About 350 triangles.

## Layout
1. **Trunk:** a tapering rod from the rear (0, -1.8) forward, 1.6 long, radius 0.2 to 0.14.
2. **Forks:** every branch ends in two children, +-32 degrees off its direction (a little uneven), each 0.7 of its parent's length and 0.75 of its radius, three levels deep (8 tips).
3. **Polyps:** a small glowing bead on every tip.

## Colour and light
Trunk and thick branches `korah_1`, thin branches `korah_2`, tips `korah_3`; the only light is `korah_glow` on the tip beads.

## Anchors
`laser` at the middle front tip; `engine` at the trunk root (0, -1.8, 0.1).

## Never
Straight machined parts: it grew.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.96 x 3.89 x 0.55 cells (across x along x height); lowest z -0.1, highest z 0.46.
- Triangles: 336.
- Materials by surface area: `korah_1` 39%, `korah_3` 22%, `korah_2` 21%, `korah_glow` 18%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.33 x 0.32 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.10 up in steps of 0.06.
```
..88888888..
9..66..5688.
99.56..56.88
866.5....568
...46..66..8
............
.....46.....
.....66.....
............
............
............
.....65.....
```
Paint map of what is seen from above:
```
...dd..d.d..
...bb..bb...
db........b.
db.cc...ccbd
............
....aaaa....
............
............
............
......a.....
............
............
```
Key: `a` = `korah_1`, `b` = `korah_3`, `c` = `korah_2`, `d` = `korah_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -1.80, 0.10)
- `laser_0` at (0.38, 1.96, 0.26)

### Lit faces (the only glow)
- `korah_glow`: 48 faces, e.g. (-1.1,2.0) (-1.0,2.0) (-0.5,2.0) (-0.4,2.0) (0.3,2.0) (0.4,2.0) (0.4,2.0) (0.4,2.0) (-1.1,1.9) (-1.0,1.9) ...
<!-- measured:end -->
