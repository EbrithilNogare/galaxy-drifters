---
id: salvage_crate
name: Salvage Crate
family: loot
code: art/loot.py
---
## Job
Salvage you pick up.

## Look
A sealed hexagonal canister, 0.4 cell, a band in the tier colour (`vein`) and a gold ring (`salvage_glow`).

## Never
Human lights other than the gold ring.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.4 x 0.29 x 0.29 cells (across x along x height); lowest z -0.14, highest z 0.14.
- Triangles: 92.
- Materials by surface area: `metal_mid` 54%, `salvage_glow` 29%, `vein` 17%.
- Anchors: none.
### Top view (front = top row, one character = 0.05 x 0.05 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.14 up in steps of 0.03.
```
5.555.55
5......5
8.988.98
2.000.02
6......6
7.777.77
```
Paint map of what is seen from above:
```
........
.ba.cab.
........
aba.caba
........
........
```
Key: `a` = `metal_mid`, `b` = `salvage_glow`, `c` = `vein`.

### Lit faces (the only glow)
- `salvage_glow`: 12 faces, e.g. (-0.1,0.1) (-0.1,0.1) (0.1,0.1) (0.1,0.1) (-0.1,-0.0) (-0.1,0.0) (0.1,-0.0) (0.1,0.0) (-0.1,-0.1) (-0.1,-0.1) ...
- `vein`: 6 faces, e.g. (0.0,0.1) (0.0,0.1) (0.0,-0.0) (0.0,0.0) (0.0,-0.1) (0.0,-0.1)
<!-- measured:end -->
