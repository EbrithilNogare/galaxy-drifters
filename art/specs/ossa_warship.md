---
id: ossa_warship
name: Ossa Warship
family: races
code: art/race_ossa.py
---
## Job
The war skeleton: a huge skull prow, a long spine, a rib cage round a red core.

## Look in one line
A great skull with an open toothed jaw in front, a spine of twelve vertebrae, five pairs of ribs closed round a glowing red core, a spiked tail.

## Size
About 12 cells long, 4.6 wide, 1.8 high. About 1,800 triangles.

## Layout
1. **Skull:** 3.2 long, 2.4 wide, 0.9 high at the front of the ship, a jaw below it opened 0.4, teeth along both, two eye glows and a crest.
2. **Spine:** twelve vertebrae from y 1.8 to -5.2, radius 0.5 in the middle to 0.25 at the tail.
3. **Ribs:** five pairs from y 0.8 to -3.0, each of seven segments, reaching x +-2.3, 1.5 high, the rear ones shorter.
4. **Core:** a glowing octagonal prism (radius 0.7) in the cage between the ribs.
5. **Tail:** a long spike of three tapering vertebrae and a bone blade.

## Colour and light
Bone `ossa_3`, `ossa_2`, shadows `ossa_1`; `ossa_glow` for the core, the eyes and the fang tips.

## Anchors
`laser` x2 at the lower fangs; `engine` at the tail (0, -5.4, 0.3).

## Never
Plates, windows, any human part.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4.77 x 13.6 x 2.07 cells (across x along x height); lowest z -0.67, highest z 1.4.
- Triangles: 2124.
- Materials by surface area: `ossa_3` 55%, `ossa_2` 29%, `ossa_glow` 9%, `ossa_1` 8%.
- Anchors: engine x1, laser x2.
### Top view (front = top row, one character = 1.19 x 1.13 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.67 up in steps of 0.23.
```
.77.
.77.
2772
....
.77.
8988
7887
7887
7887
.66.
.66.
.54.
```
Paint map of what is seen from above:
```
.aa.
.ac.
.aa.
....
.bb.
aaaa
acaa
aaaa
abba
.bb.
.bb.
.a..
```
Key: `a` = `ossa_3`, `b` = `ossa_2`, `c` = `ossa_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -5.40, 0.30)
- `laser_0` at (-0.80, 5.80, -0.40)
- `laser_1` at (0.80, 5.80, -0.40)

### Lit faces (the only glow)
- `ossa_glow`: 26 faces, e.g. (-0.7,4.5) (0.7,4.5) (-0.8,4.4) (-0.7,4.4) (-0.7,4.4) (-0.6,4.4) (0.6,4.4) (0.7,4.4) (0.7,4.4) (0.8,4.4) ...
<!-- measured:end -->
