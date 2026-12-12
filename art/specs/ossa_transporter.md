---
id: ossa_transporter
name: Ossa Transporter
family: races
code: art/race_ossa.py
---
## Job
The long bone: a spine of sixteen vertebrae with five rib pairs forming a ribbed hall for cargo and passengers. Ossa weapon: the bone lance, a long sharpened spine laid in a cradle and thrown at a target on a surge of glow.

## Look in one line
A small skull, a very long spine, five pairs of tall ribs closed round six crates in a row and two glowing heart chambers for passengers, two lance cradles at the skull.

## Size
About 15 cells long, 4.4 wide, 1.8 high. About 2,300 triangles.

## Layout
1. **Skull:** 1.8 long, 1.4 wide.
2. **Spine:** sixteen vertebrae from y 6 to -7.5, radius 0.4.
3. **Cage:** five rib pairs at y 3, 1.5, 0, -1.5, -3, reaching x +-2.1, 1.5 high; six crates (0.8) in two rows of three between the ribs.
4. **Passengers:** two glowing hearts (octagons, radius 0.5) at y 4.2 and -4.5.
5. **Weapon:** two lances 2.6 long at x +-0.9, y 6.5.

## Colour and light
As the miner.

## Anchors
`laser` x2 at the lance tips; `engine` at the tail (0, -8.0, 0.2).

## Never
Lasers.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4.34 x 16.7 x 1.96 cells (across x along x height); lowest z -0.67, highest z 1.29.
- Triangles: 2294.
- Materials by surface area: `ossa_3` 44%, `ossa_2` 42%, `ossa_1` 8%, `ossa_glow` 7%.
- Anchors: engine x1, laser x2.
### Top view (front = top row, one character = 1.45 x 1.39 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.67 up in steps of 0.22.
```
555
565
.7.
.7.
898
898
898
898
898
.6.
.6.
.6.
```
Paint map of what is seen from above:
```
b.b
aba
.b.
.c.
aba
aaa
aba
aaa
aaa
.c.
.b.
.b.
```
Key: `a` = `ossa_3`, `b` = `ossa_2`, `c` = `ossa_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -8.00, 0.20)
- `laser_0` at (-0.90, 9.10, 0.50)
- `laser_1` at (0.90, 9.10, 0.50)

### Lit faces (the only glow)
- `ossa_glow`: 38 faces, e.g. (-0.9,9.1) (0.9,9.1) (-0.4,6.7) (0.4,6.7) (-0.5,6.6) (-0.3,6.6) (0.3,6.6) (0.5,6.6) (-0.5,6.5) (-0.4,6.5) ...
<!-- measured:end -->
