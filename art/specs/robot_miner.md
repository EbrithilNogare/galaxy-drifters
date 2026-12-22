---
id: robot_miner
name: Mining robot (flying)
family: gear
code: art/gear.py
---
## Job
Flies from the player's ship to a rock and back, seen from the game camera (nearly straight above) at a third of the smallest ship's length (the game draws it 1.9 times its size). The player must find it at a glance and see which way it goes.

## Look
A crab, not a drone with fans: there is no air here. A low six-sided dark body, longer than wide, with a pale hazard-yellow shell plate on its back that carries the shape from above. Three thick claws reach forward (+y) round an open middle, one straight ahead and two bent in from the sides, their tips light metal. One violet eye (`mod_boost_glow`) on the front of the shell. Two short round nozzles at the back glow violet.

## Never
Rotors, legs, or a second glow colour. Wider than 1.6 cells. More than 300 triangles.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.37 x 1.45 x 0.29 cells (across x along x height); lowest z 0.08, highest z 0.37.
- Triangles: 232.
- Materials by surface area: `metal_dark` 52%, `metal_mid` 21%, `hazard` 18%, `metal_light` 7%, `mod_boost_glow` 1%, `metal_black` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.12 x 0.12 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.08 up in steps of 0.03.
```
..555.555..
...5.3.5...
.....3.....
44.......44
44..5.5..44
...59395...
..4798974..
...........
..57...75..
.....8.....
...27.72...
...45254...
```
Paint map of what is seen from above:
```
...d...d...
...........
..a..d..a..
.....c.....
...........
.c...e...c.
...........
.....a.....
.....a.....
...........
...........
....c.c....
```
Key: `a` = `metal_dark`, `c` = `metal_mid`, `d` = `metal_light`, `e` = `mod_boost_glow`.

### Lit faces (the only glow)
- `mod_boost_glow`: 3 faces, e.g. (0.0,0.2) (-0.1,-0.6) (0.1,-0.6)
<!-- measured:end -->
