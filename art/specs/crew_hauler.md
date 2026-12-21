---
id: crew_hauler
name: Earth Mining hauler
family: crew
code: art/crew.py -> hauler()
source: the brief of 2026-12-13 (humans outside the player's company fly their own models) and the ship recipe's human language (06-art-style.md)
---
## Job
Earth traffic in Sol (the pilots that fly the Micro and the Mili classes today): a small freighter of the same company, passive, never fought. From above: "a truck", a cab in front and containers on racks along a spine.

## Look in one line
A narrow spine with a raised cab at the nose and a rack of six containers along it, three each side, one big engine at the back.

## Size
6.9 cells long (y 3.4 to -3.5), 4.1 across the racks (the spine 2.6), about 1.3 high to the cab roof. Within the `crew` budget (2,600 triangles).

## Layout (cells; nose +y, deck 0 at z 0)
1. **Spine**: lofted over a plan 2.6 wide (y 3.4 to -3.5) with chamfered corners: keel -.2, chine .1, shoulder .45, roof .65, roof .3 narrower each side; `metal_dark` below, `paint_base_dark` flanks, `crew_1_dark` slopes, `paint_base` roof.
2. **Cab**: a chamfered block over the nose (y 1.8 to 3.3, 2.0 wide) up to z 1.15, `crew_1_dark` walls, a `crew_1` roof; dark glass (`window_glass`) across its front, on both flanks and as a skylight band along the roof's front edge: the cockpit. A `crew_2` band round its back edge.
3. **Racks**: a `metal_dark` beam along each flank (x +-1.55, y 1.6 to -2.6, z .05 to .2) with two cross ties each.
4. **Containers**: three a side on the racks (y 1.0, -.4, -1.8; 1.0 x 1.25 x .8), `crew_1` and `steel` grey alternating (`crew_1`, `metal_light`), a `crew_2` stripe on the outer end of each, a dark seam across each lid. Two `crew_1` hatch plates on the spine's roof (y .6 and -1.6, 1.6 x 1.8).
5. **Stern**: one engine slot (x 0, z .25) on the stern face.
6. **Lamps**: `lamp_g` right and `lamp_r` left on the cab's front corners, a `lamp_y` beacon on the cab roof.

## Colour and light
The dark base hull, the company's khaki (`crew_1`) and hazard yellow (`crew_2`), gunmetal racks. Glow only on the lamps; the cockpit glass is dark.

## Anchors
`engine_0` on the stern. No guns, no floors, no detail layer.

## Never
Guns, the player's paint channels, lit windows, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4.12 x 6.9 x 1.52 cells (across x along x height); lowest z -0.29, highest z 1.23.
- Triangles: 506.
- Materials by surface area: `metal_dark` 26%, `crew_1` 23%, `metal_light` 16%, `crew_1_dark` 15%, `paint_base` 12%, `paint_base_dark` 4%, `crew_2` 3%, `window_glass` 1%.
- Anchors: engine x1.
### Top view (front = top row, one character = 0.59 x 0.58 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.29 up in steps of 0.17.
```
.99.99.
.50907.
.88888.
775.577
77...77
77...77
775.577
775.577
77...77
77...77
775.577
.55655.
```
Paint map of what is seen from above:
```
.ceaec.
.b.b.b.
.b.g.b.
.e.b.e.
d.bbb.b
.......
bc.a.cd
...b...
..bbb..
de...eb
...b...
.c.a.c.
```
Key: `a` = `paint_base`, `b` = `crew_1`, `c` = `crew_1_dark`, `d` = `metal_light`, `e` = `metal_dark`, `g` = `crew_2`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.51, 0.25)

### Lit faces (the only glow)
- `lamp_g`: 6 faces, e.g. (0.8,3.2) (0.9,3.2) (0.9,3.2) (0.9,3.1) (0.9,3.1) (0.9,3.1)
- `lamp_r`: 6 faces, e.g. (-0.9,3.2) (-0.9,3.2) (-0.9,3.2) (-0.9,3.1) (-0.9,3.1) (-0.8,3.1)
- `lamp_y`: 6 faces, e.g. (-0.0,2.3) (0.0,2.3) (0.0,2.3) (0.0,2.3) (0.0,2.3) (0.0,2.3)
<!-- measured:end -->
