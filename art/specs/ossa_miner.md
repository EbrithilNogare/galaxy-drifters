---
id: ossa_miner
name: Ossa Miner
family: races
code: art/race_ossa.py
---
## Job
The tusker: a skull with a boring tusk, a spine and a rib cage that holds the ore crates; the crew shelter round a glowing heart. Ossa weapon: the bone lance, a long sharpened spine laid in a cradle and thrown at a target on a surge of glow.

## Look in one line
A skull with one long boring tusk, a spine of seven vertebrae, three pairs of ribs closed round four bone crates and a glowing heart chamber, two lance cradles at the jaws.

## Size
About 9 cells long, 3.8 wide, 1.4 high. About 1,500 triangles.

## Layout
1. **Skull:** 2.4 long, 1.8 wide, 0.7 high at the front, eye glows, a jaw below; a **tusk** cone 2.0 long (radius 0.3 to 0.02) forward from the snout with three `ossa_2` rings.
2. **Spine:** seven vertebrae from y 1.6 to -4, radius 0.35.
3. **Cage:** three rib pairs at y 1.0, 0, -1.0 reaching x +-1.8, 1.1 high; inside them four crates (0.7 x 0.7 x 0.55) in 2 x 2: the hold, about 45 % of the body.
4. **Heart chamber:** a glowing octagon (radius 0.4) and a ring of four small ribs at y 2.0 behind the skull: where the crew sit.
5. **Weapon:** two lance cradles at x +-0.7, y 2.6, each a spear 2.2 long with a glowing tip.
6. **Tail:** two small vertebrae and a spike behind.

## Colour and light
Bone `ossa_2`/`ossa_3`, shadows `ossa_1`; the only light is `ossa_glow` in the eyes, the heart and the lance tips.

## Anchors
`laser` x2 at the lance tips; `engine` at the tail (0, -4.4, 0.2).

## Never
Lasers; metal plates.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.67 x 12.2 x 1.7 cells (across x along x height); lowest z -0.67, highest z 1.03.
- Triangles: 1402.
- Materials by surface area: `ossa_3` 52%, `ossa_2` 39%, `ossa_1` 5%, `ossa_glow` 4%.
- Anchors: engine x1, laser x2.
### Top view (front = top row, one character = 0.92 x 1.02 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.67 up in steps of 0.19.
```
.55.
.66.
.88.
.77.
.88.
7987
7987
7987
4774
.66.
.66.
.66.
```
Paint map of what is seen from above:
```
.aa.
.bb.
.aa.
.aa.
.c..
aaba
aaaa
aaaa
.bb.
.bb.
.bb.
.ab.
```
Key: `a` = `ossa_3`, `b` = `ossa_2`, `c` = `ossa_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -4.40, 0.20)
- `laser_0` at (-0.70, 4.80, 0.50)
- `laser_1` at (0.70, 4.80, 0.50)

### Lit faces (the only glow)
- `ossa_glow`: 28 faces, e.g. (-0.7,4.8) (0.7,4.8) (-0.5,3.3) (0.5,3.3) (-0.7,3.2) (-0.4,3.2) (0.4,3.2) (0.7,3.2) (-0.5,3.1) (-0.5,3.1) ...
<!-- measured:end -->
