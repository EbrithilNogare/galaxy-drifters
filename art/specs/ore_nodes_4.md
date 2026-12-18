---
id: ore_nodes_4
name: Ore Crack Nodes 4
family: rocks
code: art/rocks.py
---
## Job
The tier 2 ores (Copper, Rose Quartz, Titanium): a step up from Iron's blocks, still plain; the ore reads by colour.

## Look
A faceted stone lump cut flat a little under its middle, split by four thin branching cracks of ore (`vein`, edged `vein_dark`, never hot), with eight-sided ore crystals (`vein`, `vein_hot` tops) bulging where the cracks meet (the chosen "Crack nodes" look). Told from tier 5 by shape, since the colour belongs to the mineral: up to six big crystals stand up from the cracks. Size 3 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Hot cracks (that is tier 5), round nuggets, symmetry, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.99 x 3.89 x 1.91 cells (across x along x height); lowest z -0.07, highest z 1.84.
- Triangles: 870.
- Materials by surface area: `rock` 33%, `rock_dark` 29%, `vein` 22%, `vein_hot` 6%, `rock_light` 6%, `vein_dark` 5%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.33 x 0.32 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.07 up in steps of 0.21.
```
....1212....
...343634...
..04444435..
.1345444630.
03355557433.
245566654332
345566795433
355667664443
245667656443
.35565555443
.34545544444
..13443333..
```
Paint map of what is seen from above:
```
.....aa.....
....aaad....
..aaaaabb...
.acaaadbe...
aceaaaacee..
aacbaaaceaa.
aaaabbccaaac
aaaaaabdcbca
.aaaaacaaaaa
.aaaabaaaaa.
..aaacaaaaa.
...aaaaaa...
```
Key: `a` = `rock`, `b` = `vein`, `c` = `vein_dark`, `d` = `vein_hot`, `e` = `rock_light`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 2.03)

### Lit faces (the only glow)
- `vein`: 82 faces, e.g. (0.1,2.0) (0.1,2.0) (0.2,1.9) (0.2,1.9) (0.3,1.9) (0.3,1.9) (0.3,1.8) (0.4,1.8) (0.4,1.8) (0.4,1.8) ...
- `vein_dark`: 63 faces, e.g. (0.1,2.0) (0.3,1.9) (0.3,1.9) (0.4,1.7) (0.5,1.6) (0.7,1.5) (0.7,1.5) (0.7,1.5) (0.8,1.5) (0.8,1.5) ...
- `vein_hot`: 8 faces, e.g. (0.5,1.8) (0.1,1.6) (0.5,1.4) (0.3,1.1) (0.8,1.1) (0.8,1.0) (0.3,0.1) (0.3,-0.4)
<!-- measured:end -->
