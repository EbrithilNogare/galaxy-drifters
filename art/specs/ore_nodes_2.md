---
id: ore_nodes_2
name: Ore Crack Nodes 2
family: rocks
code: art/rocks.py
---
## Job
The tier 2 ores (Copper, Rose Quartz, Titanium): a step up from Iron's blocks, still plain; the ore reads by colour.

## Look
A faceted stone lump cut flat a little under its middle, split by four thin branching cracks of ore (`vein`, edged `vein_dark`, never hot), with eight-sided ore crystals (`vein`, `vein_hot` tops) bulging where the cracks meet (the chosen "Crack nodes" look). Told from tier 5 by shape, since the colour belongs to the mineral: up to six big crystals stand up from the cracks. Size 1 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Hot cracks (that is tier 5), round nuggets, symmetry, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.08 x 2.06 x 0.93 cells (across x along x height); lowest z -0.03, highest z 0.9.
- Triangles: 862.
- Materials by surface area: `rock` 36%, `rock_dark` 34%, `vein` 15%, `rock_light` 7%, `vein_dark` 4%, `vein_hot` 4%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.17 x 0.17 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.03 up in steps of 0.10.
```
.1111121....
233333333...
33333444443.
234444554421
234455555531
134556666521
134556696531
124557665451
013456655323
.0234455431.
..112344410.
...001332...
```
Paint map of what is seen from above:
```
.abbbaa.....
.aaabacaa...
abbbaadcaaa.
.aabaacaaaaa
aaacaacbaaaa
aaaaadcbaaaa
aaaaaacaaaba
aaaaaaedcabb
aaabaaaaaced
.aaaaaaeaaa.
..bbbaacaa..
....baad....
```
Key: `a` = `rock`, `b` = `rock_light`, `c` = `vein`, `d` = `vein_dark`, `e` = `vein_hot`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.00)

### Lit faces (the only glow)
- `vein`: 70 faces, e.g. (0.2,0.8) (0.2,0.8) (0.2,0.8) (0.2,0.8) (0.2,0.8) (0.2,0.7) (0.5,0.7) (0.5,0.7) (0.2,0.6) (0.4,0.6) ...
- `vein_dark`: 53 faces, e.g. (0.1,0.8) (0.3,0.8) (0.3,0.8) (0.3,0.8) (0.3,0.8) (0.2,0.7) (0.5,0.7) (0.5,0.7) (0.4,0.6) (0.5,0.6) ...
- `vein_hot`: 6 faces, e.g. (0.2,-0.0) (0.2,-0.3) (0.7,-0.3) (0.8,-0.5) (0.4,-0.7) (0.2,-0.8)
<!-- measured:end -->
