---
id: module_generator_2x2
name: Generator M3
family: gear
code: art/gear.py
---
## Job
Makes power and stores it in its own battery. Seen only on the Fit screen inside the ship, from nearly straight above, and as a small picture in the module list.

## Look
Stands on the shared skid: a gunmetal plate of its cells (0.06 cell smaller, 0.04 tall, `deck_plate` top), a dark hexagonal lock in three corners, and at the front-left corner (-x, -y, nearest the camera) a control desk 0.3 x 0.1 x 0.09 with the four level lamps in a row (`level_1` leftmost .. `level_4`). Outline from above: a hexagon. One ring reactor 1.24 cells across, a little behind the middle: six coil housings (dark, `mod_power` yellow tops, 0.42 tall) on the corners of a hexagon, a round gunmetal tube between each two. In its well a dark hexagonal floor with the amber core (`mod_power_glow`, 0.54 across) and a pale injector post. Back corners: two coolers of 4 slats. Front right: 6 battery cells stacked 3 x 2 high on a bus bar. Front middle: three steps up to the ring, the first hazard yellow.

## Never
More than 0.65 cell tall (it must fit under the deck above). More than 800 triangles. A second glow colour. Copies of the 1x1 machine instead of one bigger machine.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.94 x 1.94 x 0.49 cells (across x along x height); lowest z 0, highest z 0.49.
- Triangles: 756.
- Materials by surface area: `metal_dark` 47%, `deck_plate` 23%, `metal_mid` 20%, `metal_light` 4%, `mod_power_glow` 2%, `metal` 2%, `mod_power` 2%.
- Anchors: none.
### Top view (front = top row, one character = 0.16 x 0.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.05.
```
2.2......2.2
2.277..772.2
...777777...
...702207...
.77..22..77.
.7702552077.
.77..22..77.
...702207...
...777777...
....7557....
.....55.9998
22...33.8888
```
Paint map of what is seen from above:
```
gf........fg
.c.bb.bbb.c.
...bd.bdb...
..bb....bb..
..b......b..
.bd..fa..db.
..bb....bb..
..b......b..
...bd.bdb...
...bb..bb...
......f..dd.
jg....i..ccg
```
Key: `a` = `deck_plate`, `b` = `metal_mid`, `c` = `metal_dark`, `d` = `mod_power`, `f` = `metal_light`, `g` = `metal_black`, `i` = `hazard`, `j` = `level_1`.

### Lit faces (the only glow)
- `mod_power_glow`: 8 faces, e.g. (0.0,0.3) (-0.2,0.2) (0.2,0.2) (0.0,0.1) (0.0,0.1) (-0.2,-0.0) (0.2,-0.0) (0.0,-0.1)
- `level_1`: 1 faces, e.g. (-0.9,-0.9)
- `level_2`: 1 faces, e.g. (-0.8,-0.9)
- `level_3`: 1 faces, e.g. (-0.8,-0.9)
- `level_4`: 1 faces, e.g. (-0.7,-0.9)
<!-- measured:end -->
