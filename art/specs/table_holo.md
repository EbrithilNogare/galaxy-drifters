---
id: table_holo
name: Missions (Holo table)
family: places
code: art/places.py
source: the user's pick "Holo table" for the Missions screen (Design choices, 2026-12-21)
---
## Job
The table in the upper middle of the Missions screen: it projects the star system, and the chosen order's place, station and course stand on it. The game draws the hologram; the model is the machine under it, so it stays dark and quiet.

## Look in one line
A heavy round projector table: a wide twelve-sided console rim of separate segments with small keys and cyan light lines, a sunken black well with a ring of lenses, four thick feet on a round grating floor. Nothing stands behind it: the hologram has the dark to itself.

## Size
Metres: the table 10 m across and 1.3 m high (six people stand round it), the floor 17 m. In cells (x 1/7.27). Triangles: `art.budget` table.

## Objects
| Object | What |
|---|---|
| `table_room` | the floor |
| `table_body` | feet, rim, well, lenses |

## Anchors
`holo` (the middle of the well at the rim's height: the hologram's disc, radius 4 m, lies here), `light_cool_0` (over the well), `light_hall_0`, `light_hall_1` (behind the table: they light the floor and say which side is the back).

## Never
People, chairs, a lit screen with a picture, colours other than the dark metals, cyan lines and a little hazard yellow; nothing in front of the table that hides the disc.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.34 x 2.34 x 0.42 cells (across x along x height); lowest z -0.04, highest z 0.38.
- Triangles: 3700.
- Materials by surface area: `metal_black` 39%, `deck` 34%, `metal_dark` 18%, `metal_mid` 6%, `trim_glow` 2%, `metal` 1%.
- Anchors:  x1, holo x1, light_cool x1, light_hall x2.
### Top view (front = top row, one character = 0.19 x 0.19 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.04 up in steps of 0.05.
```
...8888991..
.0998779980.
177144441771
670444444077
104433334401
104433334401
004433334400
104433334401
100444444001
.1004444001.
.0100000010.
...1110111..
```
Paint map of what is seen from above:
```
...bbcbbb...
.bbbdcbdbbb.
.bbdbccbdbb.
bbedc.dcddcb
bddcb..bcddb
bdcd.bg.dcdb
bdc...a..cdb
bddcb..bcddb
bbddc.dcddbb
.bbddccddbb.
.bbbddddbbb.
...bbbbbb...
```
Key: `a` = `deck`, `b` = `metal_black`, `c` = `metal_dark`, `d` = `trim_glow`, `e` = `metal_mid`, `g` = `light_blue`.

### Anchors (x, y, z in cells)
- `holo` at (0.00, 0.00, 0.20)
- `light_cool_0` at (0.00, 0.00, 0.33)
- `light_hall_0` at (-0.63, 0.63, 0.47)
- `light_hall_1` at (0.63, 0.63, 0.47)
- `` at (0.00, 0.00, 0.00)

### Lit faces (the only glow)
- `trim_glow`: 293 faces, e.g. (0.0,1.0) (-0.4,0.9) (-0.2,0.9) (-0.2,0.9) (-0.2,0.9) (-0.1,0.9) (-0.1,0.9) (-0.1,0.9) (0.1,0.9) (0.1,0.9) ...
- `light_blue`: 150 faces, e.g. (0.1,1.0) (-0.3,0.9) (-0.3,0.9) (-0.3,0.9) (-0.3,0.9) (-0.3,0.9) (0.1,0.9) (0.1,0.9) (0.1,0.9) (0.1,0.9) ...
- `lamp_y`: 35 faces, e.g. (0.1,1.0) (-0.3,0.9) (-0.3,0.9) (-0.3,0.9) (-0.3,0.9) (-0.3,0.9) (0.1,0.9) (0.1,0.9) (0.1,0.9) (0.1,0.9) ...
- `lamp_g`: 20 faces, e.g. (0.1,1.0) (-0.3,0.9) (-0.3,0.9) (-0.3,0.9) (-0.3,0.9) (-0.3,0.9) (0.1,0.9) (0.1,0.9) (0.1,0.9) (0.1,0.9) ...
<!-- measured:end -->
