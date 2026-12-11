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

- Size: 18.63 x 16.15 x 6.74 cells (across x along x height); lowest z -3.97, highest z 2.77.
- Triangles: 2912.
- Materials by surface area: `wreck` 57%, `metal_dark` 21%, `wreck_burn` 14%, `metal_mid` 7%, `metal_black` 1%.
- Anchors:  x1.
### Top view (front = top row, one character = 1.55 x 1.62 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -3.97 up in steps of 0.75.
```
.56.....34..
5365.23.555.
6555.444566.
65453445566.
65455455453.
664556555676
665556566777
765655664777
765655665557
6.....36....
```
Paint map of what is seen from above:
```
..a.........
..a..aa.baa.
baba.aaaaaa.
aababaaabaa.
aaba.aaab...
..baaaaabbaa
babaaaaaaaaa
aabaa.ab.baa
aabaaaaaa...
............
```
Key: `a` = `wreck`, `b` = `metal_mid`.

### Anchors (x, y, z in cells)
- `` at (0.00, 0.00, 0.00)

### Lit faces (the only glow)
- `wreck_burn`: 320 faces, e.g. (-5.5,7.1) (-5.5,7.1) (-5.5,7.0) (-5.4,6.9) (-5.3,6.8) (-5.2,6.7) (-5.2,6.6) (-5.1,6.4) (-5.1,6.4) (-5.0,6.1) ...
<!-- measured:end -->
