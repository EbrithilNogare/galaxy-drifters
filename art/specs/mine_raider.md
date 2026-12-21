---
id: mine_raider
name: Raider mine
family: loot
code: art/loot.py
---
## Job
Oru's mine field in the Fence: it hangs still, goes off when you fly close. The player must read "do not touch" from the game camera at the furthest zoom, before the ship is near.

## Look
Scavenged, as everything of the Wakeful: a dented fuel drum standing upright, hexagonal, banded in worn hazard yellow, six thick contact spikes welded out of its sides, not quite even, each with a blunt steel head; on the lid a clamp ring round one big red warning lamp. From above: a dark six-pointed star with a red eye.

## Anchors
`light_red_0` over the lamp (the game blinks it, faster when a ship is near).

## Never
A clean sphere with even spikes, blue or cyan light, loot colours (gold ring, tier bands): it must never look like something to collect.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.65 x 1.77 x 1.06 cells (across x along x height); lowest z -0.52, highest z 0.54.
- Triangles: 528.
- Materials by surface area: `metal_dark` 24%, `hazard` 24%, `metal_black` 23%, `metal_mid` 19%, `metal_light` 7%, `lamp_r` 3%.
- Anchors:  x1, light_red x1.
### Top view (front = top row, one character = 0.15 x 0.15 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.52 up in steps of 0.12.
```
....55.....
4...44.....
44..55...44
3..46564..4
...48983...
...89.98...
...589945..
.5.58484555
55..44...45
4...33.....
....3......
....44.....
```
Paint map of what is seen from above:
```
....ee.....
...........
e...cc....e
..c..b..c.e
...baaabc..
.....a.....
...ba.ab...
..c..b..c.e
ee...b....e
....cc.....
...........
....ee.....
```
Key: `a` = `hazard`, `b` = `metal_black`, `c` = `metal_mid`, `e` = `metal_light`.

### Anchors (x, y, z in cells)
- `light_red_0` at (0.00, 0.00, 0.75)
- `` at (0.00, 0.00, 0.00)

### Lit faces (the only glow)
- `lamp_r`: 12 faces, e.g. (-0.1,0.1) (-0.0,0.1) (0.1,0.1) (0.1,0.1) (-0.1,0.0) (-0.0,0.0) (0.0,-0.0) (0.1,-0.0) (-0.1,-0.1) (-0.1,-0.1) ...
<!-- measured:end -->
