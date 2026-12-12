---
id: astation_ossa
name: Ossa Station
family: races
code: art/race_ossa.py
---
## Job
The Ossuary: a harbour in a great ring of vertebrae with rib hooks, a pale landing floor, berths between the ribs, crate stacks, bone mills, skull-dome homes and lance towers.

## Look in one line
A ring of vertebrae 150 cells across with rib hooks leaning inward, a round pale landing floor, eight berth pads, crate stacks, two jaw mills, six skull domes and six lance towers.

## Size
150 cells across (drawn at 75), 5 cells high. About 9,000 triangles.

## Layout
1. **Ring:** forty vertebrae (radius 1.4, spike 1) on a circle of radius 35, each with a rib hook (an arch from the ring inward, 8 long, up to 3 high) leaning toward the middle.
2. **Dock:** a flat pale disc (radius 14) in the middle at z -1.0; a ring of glowing dashes; `dock` anchor in the centre.
3. **Berths:** eight pads (6 x 3.4) at radius 22, outlined with four dashes; `berth` anchors.
4. **Cargo:** four stacks of 3 x 3 crates (1.2) at radius 28 at 45, 135, 225, 315 degrees.
5. **Industry:** two jaw mills at (-8, 30)  and (8, 30): a skull with an open jaw, a glowing core between the jaws (the crusher).
6. **Habitat:** six skull domes (a skull scaled 1.6, hollow eyes glowing) at radius 30 between the stacks.
7. **Defence:** six lance towers (a spear 5 long on a tripod) on the ring.
8. **Left out on purpose:** an inside and anything on the dock.

## Colour and light
Bone `ossa_2`/`ossa_3`, shadows `ossa_1`; `ossa_glow` on dock dashes, berth dashes, eyes, mill cores and lance tips.

## Anchors
`dock` at (0, 0, -0.8); `berth` x8; `laser` x6.

## Never
A human station.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 153.64 x 146.62 x 7.93 cells (across x along x height); lowest z -3.23, highest z 4.7.
- Triangles: 8774.
- Materials by surface area: `ossa_1` 69%, `ossa_3` 23%, `ossa_2` 7%.
- Anchors: berth x8, dock x1, laser x6.
### Top view (front = top row, one character = 12.8 x 13.33 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -3.23 up in steps of 0.88.
```
...579875...
.2788888873.
.7872222787.
587222222785
78222..22287
78.2....2.87
78222..22297
587222222785
.7872222787.
.3788888872.
...578875...
```
Paint map of what is seen from above:
```
...cbcbbc...
..cbbbbbbc..
.cbbbddbbbb.
cbb.dddd.bbc
cbbd....dbbc
cb.d.a..d.bc
cbbd....dbbc
cbb.dddd.bbc
.cbbbddbbbb.
..cbbbbbbc..
...cbcbcc...
```
Key: `a` = `ossa_1`, `b` = `ossa_3`, `c` = `ossa_2`, `d` = `ossa_glow`.

### Anchors (x, y, z in cells)
- `berth_0` at (-16.84, 40.65, -1.50)
- `berth_1` at (16.84, 40.65, -1.50)
- `berth_2` at (-40.65, 16.84, -1.50)
- `berth_3` at (40.65, 16.84, -1.50)
- `berth_4` at (-40.65, -16.84, -1.50)
- `berth_5` at (40.65, -16.84, -1.50)
- `berth_6` at (-16.84, -40.65, -1.50)
- `berth_7` at (16.84, -40.65, -1.50)
- `dock_0` at (0.00, 0.00, -1.20)
- `laser_0` at (-26.68, 73.30, 1.50)
- `laser_1` at (26.68, 73.30, 1.50)
- `laser_2` at (-76.82, -13.54, 1.50)
- `laser_3` at (76.82, -13.54, 1.50)
- `laser_4` at (-26.68, -73.30, 1.50)
- `laser_5` at (26.68, -73.30, 1.50)

### Lit faces (the only glow)
- `ossa_glow`: 358 faces, e.g. (-26.7,73.3) (26.7,73.3) (-16.0,64.7) (16.0,64.7) (-17.5,63.9) (-14.5,63.9) (14.5,63.9) (17.5,63.9) (-16.0,63.0) (-16.0,63.0) ...
<!-- measured:end -->
