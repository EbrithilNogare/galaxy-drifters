---
id: echin_warship
name: Echin Warship
family: races
code: art/race_echin.py
---
## Job
The war urchin: a heavy armoured ball with spikes forty long-short and six cannon spikes.

## Look in one line
A large spiked ball with a crown of long spikes at the front, six thick cannon spikes with a glowing bead (radius 0.4) on each mouth.

## Size
About 12 cells across, 8 high. About 1,800 triangles.

## Layout
1. **Core:** a faceted sphere of radius 3.0 with a belt of darker plates.
2. **Spikes:** forty cones 2.0 to 3.0 long.
3. **Cannons:** six thick cones (base radius 0.35, 3.4 long) in the front hemisphere with a glowing bead (radius 0.4) on each mouth.

## Colour and light
Core `echin_1`/`echin_2`, spikes `echin_3`; `echin_glow` on the cannon mouths.

## Anchors
`laser` x6 at the cannon mouths; `engine` behind (0, -3.4, 0).

## Never
Human parts.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 9.92 x 11.99 x 10.69 cells (across x along x height); lowest z -1.37, highest z 9.32.
- Triangles: 752.
- Materials by surface area: `echin_3` 39%, `echin_2` 30%, `echin_1` 27%, `echin_glow` 4%.
- Anchors: engine x1, laser x6.
### Top view (front = top row, one character = 0.99 x 1 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -1.37 up in steps of 1.19.
```
..2.4.63..
662.41733.
.62..16...
...74...5.
4445658.2.
265866547.
5366698514
.866666516
35566657.3
.145884...
.472..6.4.
....53....
```
Paint map of what is seen from above:
```
....d.....
ddd..dddd.
...aaa.a..
..ab.bb...
.b..aabb..
.baccbabb.
.bbc.ccbb.
.babcca.b.
.bbaacbbb.
..bbb.bb..
..b.bb....
..........
```
Key: `a` = `echin_2`, `b` = `echin_3`, `c` = `echin_1`, `d` = `echin_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.40, 4.00)
- `laser_0` at (-0.30, 6.39, 4.16)
- `laser_1` at (1.73, 5.53, 6.72)
- `laser_2` at (-2.29, 5.47, 1.60)
- `laser_3` at (3.10, 5.41, 2.56)
- `laser_4` at (-3.54, 5.03, 5.76)
- `laser_5` at (0.85, 4.92, 0.00)

### Lit faces (the only glow)
- `echin_glow`: 120 faces, e.g. (-0.4,6.7) (-0.2,6.7) (-0.5,6.6) (-0.4,6.6) (-0.2,6.6) (-0.0,6.6) (-0.5,6.5) (-0.1,6.5) (-0.6,6.4) (-0.5,6.4) ...
<!-- measured:end -->
