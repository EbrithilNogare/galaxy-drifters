---
id: verm_warship
name: Verm Warship
family: races
code: art/race_verm.py
---
## Job
The war worm: fourteen armoured segments, spiked legs, huge jaws.

## Look in one line
Fourteen segments with a dorsal armour plate on each, a pair of spiked legs on every second segment, and two big curved jaws.

## Size
About 12 cells long, 4.4 wide, 1.8 high. About 1,500 triangles.

## Layout
1. **Segments:** fourteen barrels 0.85 long, radius 1.1 at the head to 0.45 at the tail, swelling at the sixth.
2. **Armour:** a flat plate 0.9 wide on top of every segment, `verm_3`.
3. **Legs:** a pair of short spikes (1.0 long) on every second segment, pointing out and back.
4. **Jaws:** two curved blades 2.4 long at the head, with a glowing line along each; between them the guns.

## Colour and light
Segments `verm_2`/`verm_3`, plates `verm_3`, jaws and legs `verm_1`; `verm_glow` in joints and on the jaws.

## Anchors
`laser` x2 at the jaw tips; `engine` at the tail (0, -5.9, 0.3).

## Never
Human parts.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4.02 x 14.38 x 2.2 cells (across x along x height); lowest z -0.3, highest z 1.9.
- Triangles: 1816.
- Materials by surface area: `verm_3` 39%, `verm_2` 29%, `verm_glow` 26%, `verm_1` 6%.
- Anchors: engine x1, laser x2.
### Top view (front = top row, one character = 1.34 x 1.2 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.30 up in steps of 0.24.
```
444
444
797
787
787
797
797
787
474
474
464
.6.
```
Paint map of what is seen from above:
```
...
a.a
.b.
cac
cac
.a.
cbc
cac
.a.
cac
cac
.a.
```
Key: `a` = `verm_3`, `b` = `verm_2`, `c` = `verm_1`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -6.90, 0.80)
- `laser_0` at (-1.00, 6.90, 0.80)
- `laser_1` at (1.00, 6.90, 0.80)

### Lit faces (the only glow)
- `verm_glow`: 152 faces, e.g. (-0.9,6.6) (0.9,6.6) (-0.9,5.8) (-0.9,5.8) (-0.9,5.8) (-0.9,5.8) (0.9,5.8) (0.9,5.8) (0.9,5.8) (0.9,5.8) ...
<!-- measured:end -->
