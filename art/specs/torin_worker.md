---
id: torin_worker
name: Torin Worker
family: races
code: art/race_torin.py
---
## Job
The carrier: two crossed hoops with a cargo sphere held in their centre.

## Look in one line
Two hoops crossing at an angle, a rod through them, a cargo sphere in the middle.

## Size
About 7 cells across, 2.6 high. About 900 triangles.

## Layout
1. **Hoops:** two rings of radius 3.0, tube 0.18; one flat, one tilted 62 degrees about the long axis.
2. **Rod:** y -3.3 to 3.3, radius 0.14.
3. **Hold:** a faceted sphere of radius 1.3 in the middle (`torin_1` with a `torin_3` band).
4. **Brackets:** four short arms from the hold to the hoops.

## Colour and light
Hoops `torin_2`, hold `torin_1` with bands, brackets `torin_3`; `torin_glow` where the hoops cross and at the rod ends.

## Anchors
`laser` at the front rod end; `engine` at the rear rod end.

## Never
Boxes.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 6.32 x 7.3 x 5.62 cells (across x along x height); lowest z -1.81, highest z 3.81.
- Triangles: 880.
- Materials by surface area: `torin_2` 69%, `torin_1` 21%, `torin_3` 11%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.63 x 0.61 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -1.81 up in steps of 0.62.
```
....45....
..444664..
.441..744.
4411.48844
4.055688.4
4.056689.4
4.046289.4
4.055688.4
4411.48844
.441..744.
..444664..
....45....
```
Paint map of what is seen from above:
```
.....a....
..aaaaaa..
.a.a.ca.a.
a.....aa.a
a.aabb....
acacbacaca
a.abbbca.a
a.aabb....
a.....aa.a
.a.a.ca.a.
..aaaaaa..
....cc....
```
Key: `a` = `torin_2`, `b` = `torin_1`, `c` = `torin_3`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.30, 1.00)
- `laser_0` at (0.00, 3.30, 1.00)

### Lit faces (the only glow)
- `torin_glow`: 2 faces, e.g. (-0.0,3.7) (0.0,-3.7)
<!-- measured:end -->
