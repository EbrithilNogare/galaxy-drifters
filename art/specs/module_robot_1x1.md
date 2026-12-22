---
id: module_robot_1x1
name: Mining Robot
family: gear
code: art/gear.py
---
## Job
The bay the mining robot flies out of. Seen only on the Fit screen inside the ship, from nearly straight above, and as a small picture in the module list.

## Look
Stands on the shared skid (gunmetal plate, dark lock in three corners, the desk with the four level lamps at the front-left corner). An open cradle: two dark walls left and right with a violet line (`mod_boost`) on top, and between them the robot itself (`robot_miner`, folded to fit) resting on two rails, its three claws forward. The robot is the biggest shape, so the module reads as "a machine that sits here", unlike the closed eye of the Cloak.

## Never
More than 0.65 cell tall (it must fit under the deck above). More than 800 triangles. A roof over the robot.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.94 x 0.94 x 0.27 cells (across x along x height); lowest z 0, highest z 0.27.
- Triangles: 388.
- Materials by surface area: `metal_dark` 55%, `deck_plate` 21%, `metal_mid` 13%, `hazard` 4%, `mod_boost` 2%, `metal_light` 2%, `metal_black` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.08 x 0.08 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.03.
```
11..77.77.11
188.7.6.7.78
..66..6...66
..66.6664.6.
....66996...
....68886...
....68..84..
.....888....
.88..6664..8
.77.47675.77
44444...4.11
44441.....11
```
Paint map of what is seen from above:
```
e....g..g..e
....b.g..b..
......c.....
............
...c..h..c..
..b..cbc...b
......a.....
............
.....c.c....
......b.....
............
.iel.......e
```
Key: `a` = `deck_plate`, `b` = `metal_dark`, `c` = `metal_mid`, `e` = `metal_black`, `g` = `metal_light`, `h` = `mod_boost_glow`, `i` = `level_1`, `l` = `level_4`.

### Lit faces (the only glow)
- `mod_boost_glow`: 3 faces, e.g. (0.1,0.1) (-0.0,-0.3) (0.1,-0.3)
- `level_1`: 1 faces, e.g. (-0.4,-0.4)
- `level_2`: 1 faces, e.g. (-0.3,-0.4)
- `level_3`: 1 faces, e.g. (-0.3,-0.4)
- `level_4`: 1 faces, e.g. (-0.2,-0.4)
<!-- measured:end -->
