---
id: module_ledger_3x2
name: Ledger
family: gear
code: art/gear.py
---
## Job
The Tesk book of accounts: it sells your cargo from anywhere, for less than a station pays. Seen on the Fit screen from nearly straight above, in the shop on its pedestal, and as a small picture in the module list. It is a U of five cells.

## Look
The shared skid of every module (a plate with its sides and edge in the category's colour, dark locks, the desk with the four large level lamps), cut to the U. On its two arms stand stacks of square tablets, every second one turned on its corner: a high one for what you have, a low one for what you owe, each closed by a square of light. Between them lies the board of accounts, a grid of small squares, some lit: a page that is not full yet. Over the board a steel beam joins both sides, with one square weight on it nearer to the low stack.

## Never
Two stacks of one height. Paper, coins, letters or numbers. Round shapes. More than 0.65 cell tall. More than 800 triangles.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.94 x 1.94 x 0.54 cells (across x along x height); lowest z 0, highest z 0.54.
- Triangles: 600.
- Materials by surface area: `tesk_1` 37%, `mod_boost` 22%, `deck_plate` 17%, `tesk_2` 13%, `tesk_3` 8%, `metal_mid` 2%, `tesk_glow` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.25 x 0.24 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.06.
```
18.1....1.31
6996....4554
8998....3553
68.6....4.34
35.322223.53
.5522226655.
35.322223.53
0..1.2221..0
```
Paint map of what is seen from above:
```
hd.h....h.dh
............
.b.d....d.b.
d.....a....d
......d.....
.b.cfbebc.b.
....bfbb....
h....idl...h
```
Key: `a` = `deck_plate`, `b` = `tesk_2`, `c` = `tesk_3`, `d` = `mod_boost`, `e` = `tesk_1`, `f` = `tesk_glow`, `h` = `metal_black`, `i` = `level_1`, `l` = `level_4`.

### Lit faces (the only glow)
- `tesk_glow`: 8 faces, e.g. (-1.0,0.4) (1.0,0.4) (-0.5,-0.3) (0.0,-0.3) (-0.3,-0.4) (0.0,-0.4) (-0.2,-0.6) (0.2,-0.6)
- `level_1`: 1 faces, e.g. (-0.1,-0.9)
- `level_2`: 1 faces, e.g. (0.0,-0.9)
- `level_3`: 1 faces, e.g. (0.2,-0.9)
- `level_4`: 1 faces, e.g. (0.3,-0.9)
<!-- measured:end -->
