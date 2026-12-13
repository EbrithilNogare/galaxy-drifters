---
id: crew_miner
name: Earth Mining miner
family: crew
code: art/crew.py -> miner()
source: the brief of 2026-12-13 (humans outside the player's company fly their own models) and the ship recipe's human language (06-art-style.md)
---
## Job
The Mining Operation's crew in Sol (`data/foes.json` midt, "Mining crew"): a working ore ship of another company, the only human NPC you may fight. From above it must read as "a miner, not one of mine" at a glance: an ore head in front, open bins behind, khaki and yellow instead of the player's grey and rust.

## Look in one line
A broad, flat armoured hull with a drill drum and two yellow grab jaws at the nose, three open ore bins in a row on its back, and a cab set off to the left side with a dark glass bridge.

## Size
10.3 cells long (y, the jaw tips at +5.9 to the stern at -4.4; about the Mid Transporter's 10.5, the class it stands in for), 5.5 across the jaws (the hull 4.2), about 1.6 high to the cab roof. Within the `crew` budget (2,600 triangles).

## Layout (cells; nose +y, deck 0 at z 0)
1. **Hull**: lofted over a plan of 4.2 x 8.6 (y -4.4 to 4.2) with chamfered corners: keel at z -.25, chine .1, shoulder .55, roof .8, the roof .35 narrower than the plan each side. Bottom and keel `metal_dark`, flanks `paint_base_dark`, the shoulder slopes `crew_1_dark`, the roof `paint_base`.
2. **Ore head**: a drill drum across the nose (y 4.7, z .3, radius .45, x -1.5 to 1.5, 8 sides) in `metal` with three `crew_2` bands; two grab jaws as blades from the hull's front corners forward to y 5.9 (x +-2.0 to +-2.7), `metal_mid` with a `crew_2` ridge.
3. **Cab**: on the left (x -1.0, y 2.2 to 3.6), a chamfered block from the roof to z 1.35, `crew_1_dark` walls, a `crew_1` roof; dark glass (`window_glass`) across its front, on its right flank and as a skylight band along the roof's front edge (what the camera, above and behind, sees): the bridge. A laser mount on its roof (x -1.0, y 2.6).
4. **Ore bins**: three open bins in a row on the roof (centred y 1.1, -.7, -2.5; 2.6 x 1.5 each, walls .12 thick up to z 1.15), `crew_1_dark` walls with a `crew_1` rim, `metal_black` ore in them.
5. **Conveyor**: a pipe from the drum up the right shoulder to the first bin (`metal`, radius .1).
6. **Portholes**: four dark glass portholes on each shoulder slope (y 1.8 to -3.0).
7. **Livery**: a `crew_2` band across the roof behind the head (y 3.9) and a yellow chevron on the stern roof; navigation lamps on the front corners (`lamp_g` right, `lamp_r` left).
8. **Stern**: two engine slots (x +-.9, z .3) on the stern face, dark hexagonal sockets.

## Colour and light
The player's dark base hull (`paint_base`), but the company's own livery: khaki panels (`crew_1`, `crew_1_dark`, palette `sand` and `umber`) and hazard-yellow bands (`crew_2`, palette `yellow`) where the player's ships wear colours 1 and 2. Gunmetal for the head and frames. Glow only on the navigation lamps; the windows are dark glass.

## Anchors
`laser_0` on the cab's mount; `engine_0`, `engine_1` on the stern. No `lab`, no floors, no detail layer.

## Never
The player's paint channels (`paint_1`, `paint_2`), a centred spine like the player's ships, lit windows, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 5.5 x 10.31 x 1.86 cells (across x along x height); lowest z -0.25, highest z 1.61.
- Triangles: 644.
- Materials by surface area: `metal_dark` 30%, `crew_1_dark` 20%, `paint_base` 19%, `metal` 7%, `metal_black` 6%, `crew_2` 6%, `paint_base_dark` 6%, `crew_1` 3%.
- Anchors: engine x2, laser x1.
### Top view (front = top row, one character = 0.92 x 0.86 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.25 up in steps of 0.21.
```
133331
.5445.
477.64
.99.6.
.9966.
4....4
46..64
46..64
46..64
46..64
.6..6.
355553
```
Paint map of what is seen from above:
```
......
.f.ef.
.cdac.
.dd.e.
.dddd.
gd.bdg
cd.adc
.d.bd.
gd.ddg
gd.bdg
.d.dd.
.cfac.
```
Key: `a` = `paint_base`, `b` = `metal_black`, `c` = `crew_1_dark`, `d` = `crew_1`, `e` = `metal`, `f` = `crew_2`, `g` = `window_glass`.

### Anchors (x, y, z in cells)
- `engine_0` at (-0.90, -4.41, 0.30)
- `engine_1` at (0.90, -4.41, 0.30)
- `laser_0` at (-1.00, 2.60, 1.60)

### Lit faces (the only glow)
- `lamp_g`: 6 faces, e.g. (1.3,3.7) (1.3,3.7) (1.3,3.7) (1.3,3.7) (1.3,3.7) (1.4,3.7)
- `lamp_r`: 6 faces, e.g. (-1.4,3.7) (-1.3,3.7) (-1.3,3.7) (-1.3,3.7) (-1.3,3.7) (-1.3,3.7)
<!-- measured:end -->
