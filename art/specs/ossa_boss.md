---
id: ossa_boss
name: Ossa Boss
family: races
code: art/race_ossa.py
---
## Job
The Ossuary King: a colossal skeleton, a skull with tusks and teeth, a hall of eight rib pairs round a red heart, six great lances. Ossa weapon: the bone lance, a long sharpened spine laid in a cradle and thrown at a target on a surge of glow.

## Look in one line
A great skull with two tusks and an open toothed jaw, a spine of twenty vertebrae, eight pairs of ribs round crates and a big glowing heart, six lance cradles, a bone-blade tail.

## Size
About 22 cells long, 8 wide, 3.0 high. About 4,000 triangles.

## Layout
1. **Skull:** 4.2 long, 3.2 wide, 1.2 high with a jaw opened 0.5, eight teeth a side, two tusks (2.0 long) and eye glows.
2. **Spine:** twenty vertebrae from y 4.5 to -9, radius 0.6 to 0.3.
3. **Cage:** eight rib pairs at y 3.2 to -3.8 reaching x +-3.6, 2.4 high; eight crates (1.0) in two rows of four.
4. **Heart:** a glowing octagon (radius 1.2) in the middle and two small ones (0.5) for passengers.
5. **Weapon:** six lance cradles at (+-1.4, 6.5), (+-2.4, 3.2), (+-3.2, 0.8) on the skull and the first ribs, spears 3.4 long, tips glowing.
6. **Tail:** a bone blade 2.5 long.

## Colour and light
As the miner.

## Anchors
`laser` x6 at the lance tips; `engine` at the tail (0, -10.5, 0.3).

## Never
Lasers; human parts.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 7.4 x 23.9 x 2.73 cells (across x along x height); lowest z -0.67, highest z 2.06.
- Triangles: 3846.
- Materials by surface area: `ossa_3` 55%, `ossa_2` 34%, `ossa_glow` 7%, `ossa_1` 4%.
- Anchors: engine x1, laser x6.
### Top view (front = top row, one character = 1.85 x 1.99 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.67 up in steps of 0.30.
```
.66.
.66.
4664
4664
8988
8888
8888
7887
.55.
.55.
.55.
.3..
```
Paint map of what is seen from above:
```
.aa.
.aa.
abba
abba
aaaa
acaa
aaaa
aaaa
.cb.
.bb.
.bb.
.a..
```
Key: `a` = `ossa_3`, `b` = `ossa_2`, `c` = `ossa_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -10.50, 0.30)
- `laser_0` at (-1.40, 9.90, 0.60)
- `laser_1` at (1.40, 9.90, 0.60)
- `laser_2` at (-2.40, 6.60, 0.60)
- `laser_3` at (2.40, 6.60, 0.60)
- `laser_4` at (-3.20, 4.20, 0.60)
- `laser_5` at (3.20, 4.20, 0.60)

### Lit faces (the only glow)
- `ossa_glow`: 52 faces, e.g. (-1.4,9.9) (1.4,9.9) (-1.0,7.9) (1.0,7.9) (-1.1,7.8) (-1.0,7.8) (-1.0,7.8) (-0.8,7.8) (0.8,7.8) (1.0,7.8) ...
<!-- measured:end -->
