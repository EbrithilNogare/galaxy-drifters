---
id: crew_patrol
name: Earth Mining patrol
family: crew
code: art/crew.py -> patrol()
source: the brief of 2026-12-13 (humans outside the player's company fly their own models) and the ship recipe's human language (06-art-style.md)
---
## Job
The company's escort in Sol (the pilots that fly the Max Fighter class today): watches the miners, passive unless you shoot. From above: a slim armed arrow with two gun sponsons, clearly a guard, clearly not one of the player's ships.

## Look in one line
A narrow arrowhead hull with a dark glass canopy, two gun sponsons on short struts either side, a yellow chevron on the nose and an amber light bar behind the canopy.

## Size
8 cells long (y 4.6 to -3.4), 5.5 across the sponsons and their fins (the hull 2.2), about 1.2 high. Within the `crew` budget (2,600 triangles).

## Layout (cells; nose +y, deck 0 at z 0)
1. **Hull**: lofted over an arrowhead plan (the point at y 4.6, 2.2 wide from y 1.0 back, the stern corners cut from y -3.0 to -3.4): keel -.2, chine .1, shoulder .5, roof .75, roof .3 narrower each side; `metal_dark` below, `paint_base_dark` flanks, `crew_1_dark` slopes, `paint_base` roof.
2. **Canopy**: dark glass panes (`window_glass`) on both nose slopes (y 3.2 to 1.6): the cockpit.
3. **Light bar**: a `metal_dark` bar across the roof at y 1.2 with three `lamp_y` lamps; behind it two `crew_1` armour plates on the roof (y -.3 and -2.1, 1.4 x 1.5).
4. **Sponsons**: a chamfered block each side (x +-2.1, y -2.4 to 1.0, 1.0 wide, z -.1 to .65), `crew_1` top and `crew_1_dark` sides, joined to the hull by two struts (`metal_mid`, y .4 and -1.6); a fin blade on each outer flank (`metal_mid`, `crew_2` ridge).
5. **Guns**: a laser mount on each sponson (x +-2.1, y .2, the mount .25 high).
6. **Livery**: a `crew_2` chevron on the nose roof, a `crew_2` stripe along each sponson.
7. **Stern**: two engine slots (x +-.5, z .3) on the hull's stern face.
8. **Lamps**: `lamp_g` on the right sponson's nose, `lamp_r` on the left.

## Colour and light
The dark base hull, the company's khaki (`crew_1`) and hazard yellow (`crew_2`), gunmetal struts. Glow only on the lamps; the canopy is dark glass.

## Anchors
`laser_0`, `laser_1` on the sponsons (front to back, left to right); `engine_0`, `engine_1` on the stern.

## Never
The player's paint channels, four sponsons (that is the Max Fighter), lit windows, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 5.5 x 8 x 1.11 cells (across x along x height); lowest z -0.2, highest z 0.91.
- Triangles: 458.
- Materials by surface area: `crew_1_dark` 33%, `metal_dark` 21%, `crew_1` 13%, `paint_base` 11%, `paint_base_dark` 9%, `metal_mid` 9%, `crew_2` 3%, `metal_black` 1%.
- Anchors: engine x2, laser x2.
### Top view (front = top row, one character = 0.69 x 0.67 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.20 up in steps of 0.12.
```
...77...
...77...
...77...
..6776..
..7887..
77788777
99777799
........
..7777..
.55..55.
76....67
..7777..
```
Paint map of what is seen from above:
```
....b...
........
...gg...
..gcbg..
........
aa.if.aa
f.d.ad.f
aaa.aaaa
e.c.bc.e
..d..d..
aaa.aaaa
..c.bc..
```
Key: `a` = `crew_1`, `b` = `paint_base`, `c` = `crew_1_dark`, `d` = `metal_mid`, `e` = `crew_2`, `f` = `metal_dark`, `g` = `window_glass`, `i` = `lamp_y`.

### Anchors (x, y, z in cells)
- `engine_0` at (-0.50, -3.41, 0.30)
- `engine_1` at (0.50, -3.41, 0.30)
- `laser_0` at (-2.10, 0.20, 0.90)
- `laser_1` at (2.10, 0.20, 0.90)

### Lit faces (the only glow)
- `lamp_y`: 18 faces, e.g. (-0.5,1.2) (-0.4,1.2) (-0.4,1.2) (-0.4,1.2) (-0.3,1.2) (-0.1,1.2) (0.0,1.2) (0.0,1.2) (0.0,1.2) (0.1,1.2) ...
- `lamp_g`: 6 faces, e.g. (2.1,0.8) (2.1,0.8) (2.1,0.8) (2.1,0.8) (2.1,0.8) (2.1,0.7)
- `lamp_r`: 6 faces, e.g. (-2.1,0.8) (-2.1,0.8) (-2.1,0.8) (-2.1,0.8) (-2.1,0.8) (-2.1,0.7)
<!-- measured:end -->
