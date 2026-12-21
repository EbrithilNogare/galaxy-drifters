---
id: sparr_boss
name: Sparr Boss
family: races
code: art/race_sparr.py
---
## Job
The Great Web: a vast lattice with cargo cages, a pod hall, a reactor sphere and six web casters. Sparr weapon: the web caster, a nozzle that throws a sticky net of glowing filament over a target and reels it in.

## Look in one line
A huge lattice: a main truss 22 long, two swept arms, eight open cargo cages, a reactor pod in the middle, a hall of three pods, six web casters.

## Size
About 22 cells long, 14 wide, 3.2 high. About 4,800 triangles.

## Layout
1. **Main truss:** eleven frames of radius 1.3 from y 10.5 to -10.5 (z 1.5), 2.1 apart.
2. **Arms:** two arm trusses of five frames of radius 0.7 leaving at y 2, swept forward 40 degrees, 2 between frames.
3. **Cages:** eight cube frames (2.2 x 3 x 1.6) along the main truss flanks at x +-3.0, y 6, 2, -2, -6.
4. **Reactor:** a faceted ellipsoid (radius 1.8) with a glowing band at the middle; three passenger pods (0.9 x 1.4) beneath.
5. **Weapon:** six casters: two at the front, four at the arm tips.

## Colour and light
As the miner; `sparr_glow` on the reactor band.

## Anchors
`laser` x6; `engine` at the rear (0, -11.0, 1.5).

## Never
Lasers.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 16.87 x 21.73 x 4.2 cells (across x along x height); lowest z -0.9, highest z 3.3.
- Triangles: 4421.
- Materials by surface area: `sparr_2` 52%, `sparr_1` 39%, `sparr_3` 7%, `sparr_glow` 3%.
- Anchors: engine x1, laser x4.
### Top view (front = top row, one character = 1.87 x 1.81 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.90 up in steps of 0.47.
```
6..585..6
567787765
.6668666.
..77877..
..77877..
..77877..
..77987..
..66866..
..77877..
..66866..
..77877..
...484...
```
Paint map of what is seen from above:
```
d..aaa..d
aaaaaaaaa
.aaaaaaa.
..aaaca..
..aabac..
..aabaa..
..abbbc..
..cabaa..
..aabaa..
..caaac..
..aaaaa..
...aaa...
```
Key: `a` = `sparr_2`, `b` = `sparr_1`, `c` = `sparr_3`, `d` = `sparr_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -11.00, 1.50)
- `laser_0` at (-1.70, 11.10, 1.50)
- `laser_1` at (1.70, 11.10, 1.50)
- `laser_2` at (-7.73, 11.06, 1.50)
- `laser_3` at (7.73, 11.06, 1.50)

### Lit faces (the only glow)
- `sparr_glow`: 242 faces, e.g. (-7.8,11.1) (-7.8,11.1) (-7.8,11.1) (-7.7,11.1) (-7.7,11.1) (-7.7,11.1) (-7.7,11.1) (-7.7,11.1) (-1.8,11.1) (-1.7,11.1) ...
<!-- measured:end -->
