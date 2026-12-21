---
id: ore_nodes_3
name: Ore Crack Nodes 3
family: rocks
code: art/rocks.py
---
## Job
The tier 2 ores (Copper, Rose Quartz, Titanium): a step up from Iron's blocks, still plain; the ore reads by colour.

## Look
A faceted stone lump cut flat a little under its middle, split by four thin branching cracks of ore (`vein`, edged `vein_dark`, never hot), with eight-sided ore crystals (`vein`, `vein_hot` tops) bulging where the cracks meet (the chosen "Crack nodes" look). Told from tier 5 by shape, since the colour belongs to the mineral: up to six big crystals stand up from the cracks. Size 2 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Hot cracks (that is tier 5), round nuggets, symmetry, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.2 x 2.9 x 1.54 cells (across x along x height); lowest z -0.13, highest z 1.41.
- Triangles: 870.
- Materials by surface area: `rock` 33%, `rock_dark` 30%, `vein` 22%, `vein_hot` 6%, `rock_light` 5%, `vein_dark` 4%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.27 x 0.26 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.13 up in steps of 0.17.
```
.123333321..
.2344444444.
.34454444432
034565655431
134569665421
13456666532.
13445666531.
03345666420.
..23458722..
...1353420..
.....215....
```
Paint map of what is seen from above:
```
..aaabaa....
.aacaaaaeb..
.accaeaeaaea
aaaaababaaaa
aaaaabbaaaaa
aaaeabccaaaa
aabaaacaaac.
.eaaadbaacc.
...aaabaac..
....ccbaac..
.....cd.....
```
Key: `a` = `rock`, `b` = `vein`, `c` = `rock_light`, `d` = `vein_hot`, `e` = `vein_dark`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.53)

### Lit faces (the only glow)
- `vein`: 94 faces, e.g. (-0.1,1.2) (-0.0,1.2) (0.0,1.2) (0.0,1.2) (-0.1,1.1) (-0.1,1.1) (0.0,1.1) (0.8,1.1) (0.8,1.1) (0.9,1.1) ...
- `vein_dark`: 54 faces, e.g. (-0.2,1.2) (-0.2,1.2) (-0.2,1.2) (-0.1,1.2) (-0.1,1.2) (-0.1,1.2) (0.1,1.2) (0.1,1.2) (0.1,1.2) (0.1,1.2) ...
- `vein_hot`: 8 faces, e.g. (-0.1,-0.0) (0.2,0.0) (0.1,-0.7) (0.4,-0.8) (0.2,-1.1) (0.3,-1.2) (0.5,-1.3) (0.2,-1.4)
<!-- measured:end -->
