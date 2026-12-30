---
id: place_tags
name: Achievements (Shift tags)
family: places
code: art/places.py
source: the user's pick "Shift tags" (Design choices, Achievements, 09; card #492)
---
## Job
The Achievements screen's room: the wall where dock workers hang their tags at the end of a shift. An earned achievement is a tag on its hook, one still to earn is the dark empty place behind it.

## Look in one line
A dark steel board on a ribbed station wall under a yellow beam, three light rails with yellow hooks, coloured tags on steel clips, and black recesses where a tag is missing; lockers and helmets at both sides, a tiled floor in front.

## Size
Metres. The game builds the board to fit its picture, so the board's parts are single pieces that it copies, stretches and places; only the wall, the floor and the lockers stand as they are. In cells (x 1/7.27). Triangles: `art.budget` place.

## Objects
| Object | What |
|---|---|
| `tags_room` | the wall with ribs and light lines, 400 m wide, its face at y 26; the floor, its top at z 0 |
| `tags_side_0`, `tags_side_1` | lockers with helmets and a bench, left and right; the game moves them to the board's edges |
| `board_panel` | the board, 10 x 10 m, stretched to the board's size |
| `board_beam` | the yellow beam over the board, 10 m long, stretched |
| `board_rail` | one rail, 10 m long, stretched |
| `tag_hook` | a yellow hook, its origin where a tag hangs |
| `tag_tall`, `tag_wide` | the two tags, 13.6 x 15.6 m and 19 x 13.2 m, hanging 2 m under their origin; colour `paint_1` |
| `tag_clip` | the clip and strap that hold a tag, colour `paint_2` (steel, gold when the whole kind is earned) |
| `slot_tall`, `slot_wide` | the empty place on the board behind each tag: a black recess in a thin frame |

## Anchors
`light_hall_<n>` (3, in front of the board).

## Never
Words or pictures in the model (the game writes them), people, the player's paint on the room, a tag that covers another.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 55.3 x 16.23 x 20.7 cells (across x along x height); lowest z -0.07, highest z 20.63.
- Triangles: 5940.
- Materials by surface area: `furn_dark` 53%, `runway` 17%, `metal_dark` 8%, `metal_black` 6%, `hull_dark` 3%, `hull_mid` 3%, `hazard` 3%, `paint_1_dark` 2%.
- Anchors:  x1, light_hall x3.
### Top view (front = top row, one character = 4.61 x 4.06 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.07 up in steps of 2.30.
```
988888888889
0000....0000
0.22111111.0
000000000000
```
Paint map of what is seen from above:
```
icdcffcfcdci
......b.....
bbbbbbabbbbb
......b.....
```
Key: `a` = `runway`, `b` = `metal_black`, `c` = `furn_dark`, `d` = `furn_mid`, `f` = `metal_mid`, `i` = `trim_yellow`.

### Anchors (x, y, z in cells)
- `light_hall_0` at (-8.53, -3.58, 10.18)
- `light_hall_1` at (0.00, -3.58, 10.18)
- `light_hall_2` at (8.53, -3.58, 10.18)
- `` at (0.00, 0.00, 0.00)

### Lit faces (the only glow)
- `glass_dark`: 54 faces, e.g. (-19.4,2.1) (-19.0,2.1) (-18.6,2.1) (-17.3,2.1) (-16.9,2.1) (-16.5,2.1) (-13.2,2.1) (-12.8,2.1) (-12.4,2.1) (12.4,2.1) ...
- `lamp_g`: 30 faces, e.g. (-19.5,1.7) (-15.4,1.7) (-13.3,1.7) (12.2,1.7) (14.3,1.7) (18.4,1.7) (-19.6,1.6) (-19.5,1.6) (-19.5,1.6) (-19.5,1.6) ...
- `trim_yellow`: 29 faces, e.g. (-27.0,0.6) (-25.0,0.6) (-23.1,0.6) (-21.2,0.6) (-19.3,0.6) (-17.3,0.6) (-15.4,0.6) (-13.5,0.6) (-11.6,0.6) (-9.6,0.6) ...
- `lamp_y`: 10 faces, e.g. (-17.5,1.7) (16.4,1.7) (-17.5,1.6) (-17.5,1.6) (-17.5,1.6) (-17.4,1.6) (16.3,1.6) (16.4,1.6) (16.4,1.6) (16.4,1.6) ...
- `trim_glow`: 5 faces, e.g. (-27.2,3.6) (0.0,3.6) (0.0,3.6) (27.2,3.6) (0.0,3.5)
<!-- measured:end -->
