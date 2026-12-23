---
id: wreck_fresh
name: Wreck Fresh
family: loot
code: art/loot.py
---
## Job
What a destroyed ship leaves.

## Look
Made by code from the ship it was: the hull cut by planes into 3 to 5 chunks drifting a little apart; paint turned to burnt `wreck`; the cut faces glow `wreck_burn` (fresh) or are dark (old).

## Never
Any chunk that is not from a real ship model.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 18.61 x 16.03 x 6.74 cells (across x along x height); lowest z -3.94, highest z 2.81.
- Triangles: 2748.
- Materials by surface area: `wreck` 64%, `metal_dark` 22%, `metal_mid` 7%, `wreck_burn` 5%, `metal_black` 1%.
- Anchors:  x1.
### Top view (front = top row, one character = 1.55 x 1.6 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -3.94 up in steps of 0.75.
```
.56.....34..
5664.23.555.
55552444566.
65453455566.
6545445545..
664556555676
665556566777
76565666.777
765655665557
6.....365...
```
Paint map of what is seen from above:
```
..a.........
..a..aa.baa.
baaa.aaaaaa.
aababaaabaa.
aaba.acab...
..baadaabbaa
babaacaaaaaa
aabaaaaa.baa
aabaaaaaa...
............
```
Key: `a` = `wreck`, `b` = `metal_mid`, `c` = `metal_dark`, `d` = `metal_black`.

### Anchors (x, y, z in cells)
- `` at (0.00, 0.00, 0.00)

### Lit faces (the only glow)
- `wreck_burn`: 159 faces, e.g. (-5.6,7.1) (-5.5,6.9) (-5.5,6.9) (-5.4,6.7) (-5.4,6.7) (-5.3,6.7) (-5.3,6.6) (-5.3,6.6) (-5.2,6.5) (-5.2,6.4) ...
<!-- measured:end -->
