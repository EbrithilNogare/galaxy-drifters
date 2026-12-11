---
id: astation_tesk
name: Tesk Station
family: aliens
code: art/aliens.py
---
## Job
The station of one species: sell, buy, save, respawn.

## Look
The species' shape rule at station size (150 cells) with a dock in the middle: a stepped market, squares inside squares turned on a corner: diamonds stepped up like a pyramid, perfectly symmetric, a grid of small square accent windows.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 144 x 144 x 4.59 cells (across x along x height); lowest z -6.75, highest z -2.16.
- Triangles: 1716.
- Materials by surface area: `tesk_1` 69%, `tesk_3` 18%, `tesk_2` 13%.
- Anchors: dock x1.
### Top view (front = top row, one character = 12 x 12 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -6.75 up in steps of 0.51.
```
.....22.....
..3.1341.3..
.342.55.243.
..21.67.12..
.1...88...1.
245789987542
23568.986532
.1...88...1.
..21.67.12..
.342.55.243.
..3.1341.3..
.....22.....
```
Paint map of what is seen from above:
```
......b.....
..b.d.bd.b..
.bab..b.bab.
..bc..b.cb..
.d..c.bc..d.
bbbbbcabbbbb
.....cc.....
.d..c.bc..d.
..bc..b.cb..
.bab..b.bab.
..b.d.bd.b..
......b.....
```
Key: `a` = `tesk_1`, `b` = `tesk_3`, `c` = `tesk_2`, `d` = `tesk_glow`.

### Anchors (x, y, z in cells)
- `dock_0` at (0.00, 0.00, -2.25)

### Lit faces (the only glow)
- `tesk_glow`: 96 faces, e.g. (-0.1,66.6) (0.1,66.6) (0.0,66.5) (0.0,66.5) (-0.1,66.3) (0.1,66.3) (-16.7,50.0) (-16.5,50.0) (16.5,50.0) (16.7,50.0) ...
<!-- measured:end -->
