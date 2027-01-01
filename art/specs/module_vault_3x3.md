---
id: module_vault_3x3
name: Vault Cargo
family: gear
code: art/gear.py
---
## Job
Tesk cargo space: what lies in it is still yours when the ship is lost. Seen on the Fit screen from nearly straight above, in the shop on its pedestal, and as a small picture in the module list. It is a plus of five cells, their square turned on its corner laid out in the grid.

## Look
The shared skid of every module (a plate with its sides and edge in the category's colour, dark locks, the desk with the four large level lamps), cut to the plus. In the middle a sealed vault of squares inside squares: a heavy block, a door turned on its corner with a bolt at each corner, a small step, and one square of light on top that says it is locked. On each arm stands a strongbox of the same make, and two steel bolts run from it into the vault.

## Never
An open box or cargo you can see. Handles, wheels or round shapes. A second light. More than 0.65 cell tall. More than 800 triangles.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.94 x 2.94 x 0.55 cells (across x along x height); lowest z 0, highest z 0.55.
- Triangles: 512.
- Materials by surface area: `tesk_1` 40%, `mod_cargo` 24%, `deck_plate` 18%, `tesk_2` 10%, `metal_mid` 4%, `tesk_3` 3%, `metal_light` 1%, `metal_dark` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.25 x 0.25 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.06.
```
....4..4....
....5565....
.....66.....
....5555....
45.566765.54
.6657997566.
.5656896565.
45.566765.54
....4654....
.....66.....
....4654....
....0222....
```
Paint map of what is seen from above:
```
....g.dg....
......e.....
....debd....
.....ff.....
g.d.f.ef.d.g
debfeabefbed
..ef....fe..
g.d.f.ef.d.g
.....ff.....
....dbed....
.....e......
.....idl....
```
Key: `a` = `deck_plate`, `b` = `tesk_2`, `d` = `mod_cargo`, `e` = `tesk_3`, `f` = `metal_light`, `g` = `metal_black`, `i` = `level_1`, `l` = `level_4`.

### Lit faces (the only glow)
- `level_1`: 1 faces, e.g. (-0.1,-1.4)
- `level_2`: 1 faces, e.g. (0.0,-1.4)
- `level_3`: 1 faces, e.g. (0.2,-1.4)
- `level_4`: 1 faces, e.g. (0.3,-1.4)
- `tesk_glow`: 1 faces, e.g. (0.0,0.0)
<!-- measured:end -->
