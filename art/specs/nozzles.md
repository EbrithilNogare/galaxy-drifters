---
id: nozzles
name: Thruster nozzles
family: gear
code: art/gear.py
---
## Job
What shows of an engine outside the hull, one per mark; the game mounts it by itself.

## Look
M1 a short copper bell, M2 one flat lit slot, M3 two slots, M4 a short glowing ring. No longer than a third of a cell.

## Never
Its own flame (the game draws it).

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.37 x 0.32 x 0.75 cells (across x along x height); lowest z 0, highest z 0.75.
- Triangles: 136.
- Materials by surface area: `metal_dark` 60%, `engine_glow` 17%, `lab_copper` 13%, `metal_mid` 6%, `metal_black` 3%.
- Anchors: none.
### Top view (front = top row, one character = 0.28 x 0.32 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.08.
```
8866.6666699
```
Paint map of what is seen from above:
```
cc..a.a.abbb
```
Key: `a` = `metal_mid`, `b` = `metal_dark`, `c` = `lab_copper`.

### Lit faces (the only glow)
- `engine_glow`: 12 faces, e.g. (1.1,-0.2) (1.2,-0.2) (1.2,-0.2) (1.4,-0.2) (1.4,-0.2) (1.5,-0.2) (1.5,-0.2) (1.6,-0.2) (-1.4,-0.3) (-0.4,-0.3) ...
<!-- measured:end -->
