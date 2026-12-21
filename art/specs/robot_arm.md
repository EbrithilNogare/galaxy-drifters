---
id: robot_arm
name: Repair robot arm
family: places
code: art/places.py
---
## Job
An industrial repair arm that stands round the Garage's dock (and later works on ships at stations): it reaches up to a hull and welds. The game poses and animates it, so every joint is its own object.

## Look
A squat dark base bolted to the floor, a yellow turret, two yellow arm segments with dark joint drums and hydraulic rams, a tool head with a welding nozzle and a work lamp. Hazard stripes round the base. Industrial, chunky, readable from above.

## Size
About 24 m tall standing straight (3.3 cells), base 7 m across. Triangles: `art.budget` robot.

## Objects (a chain, each origin at its joint)
`robot_arm_base` (turns round z) > `robot_arm_upper` (shoulder, tilts) > `robot_arm_fore` (elbow, tilts) > `robot_arm_tool` (wrist). Anchor `light_lamp_0` at the work lamp, `weld` at the nozzle tip.

## Never
Thin spindly parts (they vanish from the game camera), glow except the lamp and the weld tip.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.98 x 2.78 x 2.48 cells (across x along x height); lowest z 0, highest z 2.48.
- Triangles: 560.
- Materials by surface area: `hazard` 48%, `metal_dark` 28%, `metal_black` 15%, `metal` 9%.
- Anchors:  x1, light_lamp x1, weld x1.
### Top view (front = top row, one character = 0.24 x 0.23 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.28.
```
.77.
.88.
.88.
.98.
.88.
.88.
....
7777
7777
3663
3333
0110
```
Paint map of what is seen from above:
```
.dd.
..d.
.ab.
..b.
..c.
.da.
....
.ab.
ddbd
d.ad
d.bd
.dd.
```
Key: `a` = `hazard`, `b` = `metal_dark`, `c` = `metal_black`, `d` = `metal`.

### Anchors (x, y, z in cells)
- `light_lamp_0` at (0.14, 1.93, 2.43)
- `` at (0.00, 0.00, 0.00)
- `weld` at (0.00, 2.28, 2.01)

### Lit faces (the only glow)
- `light_orange`: 5 faces, e.g. (-0.0,2.3) (0.0,2.3) (0.0,2.3) (0.0,2.3) (0.0,2.2)
- `lamp`: 5 faces, e.g. (0.1,2.0) (0.1,1.9) (0.1,1.9) (0.1,1.9) (0.2,1.9)
<!-- measured:end -->
