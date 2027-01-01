---
id: module_prism_2x2
name: Prism Plate
family: gear
code: art/gear.py
---
## Job
A Krett plate that throws a part of the laser light that hits the ship back at the shooter. Seen on the Fit screen inside the ship, from nearly straight above, in the shop on its pedestal, and as a small picture in the module list. It fills three cells in an L: the cell at the front right is empty and belongs to another module.

## Look
Stands on the shared skid of every module (gunmetal plate, dark locks, the desk with the four level lamps at the front-left corner), cut to the L. Alien machine on a human plate: from a dark socket in the elbow of the L a fan of six pale crystal blades opens over all three cells, like a hand of mirrors or the Krett station seen small: long ones into the far corners, short ones between. Every blade is a ridge of two facets, one lighter than the other, so the fan sparkles from above. Mint light burns only in the thin gaps at the blades' roots and in the socket's eye. Two gunmetal clamps hold the fan to the skid: people bolted this in.

## Never
Anything over the empty cell. More than 0.65 cell tall. More than 800 triangles. A second glow colour. Rounded shapes on the crystal.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.94 x 1.94 x 0.52 cells (across x along x height); lowest z 0, highest z 0.52.
- Triangles: 360.
- Materials by surface area: `krett_1` 40%, `mod_defense` 22%, `deck_plate` 17%, `krett_2` 8%, `krett_3` 5%, `metal_dark` 3%, `metal_mid` 3%, `metal_black` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.16 x 0.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.06.
```
11..11......
21..........
00..........
...4........
...262......
.1294.......
..6770.2...1
.4799746...1
..2996924...
..42422.....
21.211...121
2222.....021
```
Paint map of what is seen from above:
```
f.c..f......
i...........
............
...edc......
............
c..edb......
..ed.a..c..f
..e.h.e.e...
..de..d.d...
...e.......c
..........i.
jfm...c....f
```
Key: `a` = `deck_plate`, `b` = `krett_1`, `c` = `mod_defense`, `d` = `krett_2`, `e` = `krett_3`, `f` = `metal_black`, `h` = `metal_mid`, `i` = `metal_light`, `j` = `level_1`, `m` = `level_4`.

### Lit faces (the only glow)
- `krett_glow`: 3 faces, e.g. (-0.2,0.4) (0.4,-0.2) (-0.3,-0.3)
- `level_1`: 1 faces, e.g. (-0.9,-0.9)
- `level_2`: 1 faces, e.g. (-0.8,-0.9)
- `level_3`: 1 faces, e.g. (-0.6,-0.9)
- `level_4`: 1 faces, e.g. (-0.5,-0.9)
<!-- measured:end -->
