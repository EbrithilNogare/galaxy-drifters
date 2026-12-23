---
id: astation_umbra
name: Umbra Station
family: races
code: art/race_umbra.py
---
## Job
The Great Ear: the Umbra live by hearing, and this station hears their whole system. The user picked its shape on 2026-12-23: a bow like a shield on one side, the harbour at the other end.

## Look in one line
Nine giant ear fans side by side in a bow, small dark ears in front of their gaps, three bones that carry the sound to a round violet heart, and behind it a flat dock with ripples of sound on its floor.

## Size
150 cells across (drawn at 75), 9 cells high. About 10,000 triangles.

## Layout (cells as drawn, x to the bow, the heart at 0, 0)
1. **Bow:** nine ears (radius 15.5, 44 degrees, eight ribs) on an arc of radius 19.5 from -80 to 80 degrees, each on a violet drum with a glowing ring; eight dark ears (radius 8.5) between them, one step higher.
2. **Bow's ends:** two long sonic horns (8.5 long) that point back to the harbour.
3. **Bones:** three beams from the heart to the bow at -60, 0 and 60 degrees with glowing marks.
4. **Heart:** a faceted ball (radius 4.6) in a glowing ring with six foundry horns.
5. **Habitat:** two chains of three chambers beside the outer bones.
6. **Dock:** a flat disc (radius 8.5) at x -26 on a dark rim, glowing dashes and three rings of ripples; `dock` anchor in the middle.
7. **Berths:** four pads inside the bow, four round the dock (6 x 3.4); `berth` anchors.
8. **Cargo:** two nests of eight echo sacs beside the beam to the dock.
9. **Defence:** besides the two long horns, two at the dock and two at the heart.
10. **Left out on purpose:** an inside, walls.

## Colour and light
Large ears, dock and pads `umbra_2`; small ears, beams and rims `umbra_1`; ribs, drums and heart `umbra_3`; `umbra_glow` only as thin rings and dashes.

## Anchors
`dock` x1; `berth` x8; `laser` x6.

## Never
A human station. A full ring: the bow is open to the harbour.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 151.84 x 140.98 x 11.73 cells (across x along x height); lowest z -4.97, highest z 6.76.
- Triangles: 9632.
- Materials by surface area: `umbra_2` 44%, `umbra_1` 38%, `umbra_3` 13%, `umbra_glow` 5%.
- Anchors: berth x8, dock x1, laser x6.
### Top view (front = top row, one character = 12.65 x 12.82 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -4.97 up in steps of 1.30.
```
......4444..
.......5544.
....65665544
224...556554
222445645654
222446964654
222445645654
224...556554
....65665544
.......5544.
......4444..
```
Paint map of what is seen from above:
```
......caca..
......cbccc.
.....abbcbac
.aa...cbbbca
abcababaabbc
.cbdbcbbbbca
abcababaabbc
.aa...cbbbca
.....abbcbac
......cbccc.
......caca..
```
Key: `a` = `umbra_2`, `b` = `umbra_1`, `c` = `umbra_3`, `d` = `umbra_glow`.

### Anchors (x, y, z in cells)
- `berth_0` at (-63.16, 23.93, -1.35)
- `berth_1` at (18.70, 18.06, -1.35)
- `berth_2` at (-74.86, 13.20, -1.35)
- `berth_3` at (24.99, 7.17, -1.35)
- `berth_4` at (24.99, -7.17, -1.35)
- `berth_5` at (-74.86, -13.20, -1.35)
- `berth_6` at (18.70, -18.06, -1.35)
- `berth_7` at (-63.16, -23.93, -1.35)
- `dock_0` at (-52.00, 0.00, -1.20)
- `laser_0` at (-18.36, 38.98, 0.30)
- `laser_1` at (-52.00, 27.80, -0.90)
- `laser_2` at (-9.60, 16.63, 0.30)
- `laser_3` at (-9.60, -16.63, 0.30)
- `laser_4` at (-52.00, -27.80, -0.90)
- `laser_5` at (-18.36, -38.98, 0.30)

### Lit faces (the only glow)
- `umbra_glow`: 1128 faces, e.g. (5.8,42.0) (7.7,42.0) (-15.6,41.7) (-15.6,41.7) (5.9,41.7) (5.9,41.7) (7.7,41.7) (7.7,41.7) (5.9,41.5) (7.6,41.5) ...
<!-- measured:end -->
