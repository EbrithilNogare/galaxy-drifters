---
id: ossa_fighter
name: Ossa Fighter
family: races
code: art/race_ossa.py
---
## Job
The lancer: a lean skull on a thin spine carrying long spears. Ossa weapon: the bone lance, a long sharpened spine laid in a cradle and thrown at a target on a surge of glow.

## Look in one line
A narrow skull with a long snout, a thin spine of six vertebrae, a short rib cage round a small crate and a heart, and two long lances along its flanks.

## Size
About 8 cells long, 3.2 wide, 1.1 high. About 1,100 triangles.

## Layout
1. **Skull:** 2.0 long, 1.2 wide, a long snout, eye glows, teeth.
2. **Spine:** six vertebrae from y 1.5 to -3.5, radius 0.28.
3. **Cage:** two rib pairs at y 0.4 and -0.5 reaching x +-1.1; one crate (0.7) in it and a heart (glowing octagon, radius 0.3).
4. **Weapon:** two lances 3.4 long on cradles at x +-1.4, y -1.5 to 1.9, tips glowing.

## Colour and light
As the miner.

## Anchors
`laser` x2 at the lance tips; `engine` at the tail (0, -3.8, 0.2).

## Never
Lasers.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.15 x 6.8 x 1.18 cells (across x along x height); lowest z -0.27, highest z 0.91.
- Triangles: 950.
- Materials by surface area: `ossa_3` 54%, `ossa_2` 34%, `ossa_1` 6%, `ossa_glow` 5%.
- Anchors: engine x1, laser x2.
### Top view (front = top row, one character = 0.53 x 0.57 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.27 up in steps of 0.13.
```
..77..
..55..
566665
5.77.5
..98..
678876
679876
546745
5.66.5
......
..66..
..66..
```
Paint map of what is seen from above:
```
..aa..
..ab..
a.ac.a
..bc..
..aa..
aabaaa
aaaaaa
babdab
..bb..
......
..bb..
..bb..
```
Key: `a` = `ossa_3`, `b` = `ossa_2`, `c` = `ossa_glow`, `d` = `ossa_1`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.80, 0.20)
- `laser_0` at (-1.40, 1.90, 0.40)
- `laser_1` at (1.40, 1.90, 0.40)

### Lit faces (the only glow)
- `ossa_glow`: 28 faces, e.g. (-1.4,1.9) (-0.5,1.9) (-0.4,1.9) (-0.2,1.9) (0.2,1.9) (0.4,1.9) (0.5,1.9) (1.4,1.9) (-0.4,1.8) (-0.4,1.8) ...
<!-- measured:end -->
