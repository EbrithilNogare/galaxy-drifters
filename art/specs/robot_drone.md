---
id: robot_drone
name: Repair drone
family: places
code: art/places.py
---
## Job
A small flying repair drone that hovers round a docked ship (Garage, stations): the busy, alive part of a repair. Seen from above, so the top tells it.

## Look
A flat hexagonal body (the GUI's hexagon) in hazard yellow and dark steel, four ducted fans on short struts, a welding arm folded under it, a cyan sensor eye at the front and a small amber lamp on top.

## Size
About 5 m across (0.7 cells). Triangles: `art.budget` robot.

## Objects
`robot_drone` one mesh; anchors `light_lamp_0` (the top lamp), `weld` (the arm's tip).

## Never
Rotor blades thinner than 0.3 m, glow brighter than the ship's.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.74 x 0.74 x 0.35 cells (across x along x height); lowest z -0.07, highest z 0.28.
- Triangles: 654.
- Materials by surface area: `metal_black` 34%, `metal_dark` 28%, `hazard` 22%, `metal_mid` 9%, `metal` 5%, `light_orange` 1%.
- Anchors:  x1, light_lamp x1, weld x1.
### Top view (front = top row, one character = 0.06 x 0.06 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.07 up in steps of 0.04.
```
.666....666.
65566..66556
65656..65656
66.67..76.66
.6666996666.
..67....76..
.....99.....
.6666336666.
66.67..76566
656.6666.656
655661166556
5666....666.
```
Paint map of what is seen from above:
```
bbbb....bbbb
b.c.b..b.c.b
bcd.b..b.dcb
b.ca....ac.b
.bb......bb.
.....ab.....
............
.bb...d..bb.
bc.a.dd.a.cb
b.dcb.ebcd.b
bc..bddb..cb
bbbb....bbbb
```
Key: `a` = `metal_dark`, `b` = `hazard`, `c` = `metal_mid`, `d` = `metal`, `e` = `metal_black`.

### Anchors (x, y, z in cells)
- `light_lamp_0` at (0.00, 0.03, 0.29)
- `` at (0.00, 0.00, 0.00)
- `weld` at (0.00, -0.32, -0.03)

### Lit faces (the only glow)
- `light_blue`: 5 faces, e.g. (-0.0,-0.2) (0.0,-0.2) (0.0,-0.2) (0.0,-0.2) (0.0,-0.2)
- `light_orange`: 5 faces, e.g. (0.0,0.1) (-0.0,0.0) (0.0,0.0) (0.0,-0.0) (0.0,0.0)
<!-- measured:end -->
