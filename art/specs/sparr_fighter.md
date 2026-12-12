---
id: sparr_fighter
name: Sparr Fighter
family: races
code: art/race_sparr.py
---
## Job
The netter: a light delta frame that throws webs from two casters. Sparr weapon: the web caster, a nozzle that throws a sticky net of glowing filament over a target and reels it in.

## Look in one line
A light delta-shaped truss, two web casters at its front corners, a one-cage hold, a tiny crew pod.

## Size
About 8 cells long, 4.4 wide, 1.4 high. About 1,300 triangles.

## Layout
1. **Frame:** a beam of four frames of radius 0.5 (y 3, 1, -1, -3) plus two outrigger struts to nodes at (+-2.0, -1.5).
2. **Cage:** one open cube frame 1.2 x 1.4 x 0.9 behind the middle with a crate in it.
3. **Pod:** an ellipsoid (0.4 x 0.7) under the second frame.
4. **Weapon:** two casters at x +-1.7, y 2.6 with net cones.

## Colour and light
As the miner.

## Anchors
`laser` x2 at the nozzles; `engine` at the rear (0, -3.4, 1.0).

## Never
Lasers.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4.24 x 6.83 x 1.68 cells (across x along x height); lowest z -0.05, highest z 1.63.
- Triangles: 946.
- Materials by surface area: `sparr_2` 69%, `sparr_1` 15%, `sparr_3` 8%, `sparr_glow` 7%.
- Anchors: engine x1, laser x2.
### Top view (front = top row, one character = 0.61 x 0.57 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.05 up in steps of 0.19.
```
5.....5
7749477
77...77
6..3..6
..494..
..232..
.......
..8.8..
5.494.5
6.868.6
.......
..494..
```
Paint map of what is seen from above:
```
c.....c
dd.a.dd
b.aaa.b
...a...
...b...
...b...
.aaaaa.
..aaa..
.aadaa.
..aaa..
..aaa..
...a...
```
Key: `a` = `sparr_2`, `b` = `sparr_1`, `c` = `sparr_glow`, `d` = `sparr_3`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.40, 1.00)
- `laser_0` at (-1.70, 3.70, 1.00)
- `laser_1` at (1.70, 3.70, 1.00)

### Lit faces (the only glow)
- `sparr_glow`: 128 faces, e.g. (-1.8,3.7) (-1.7,3.7) (-1.7,3.7) (-1.7,3.7) (-1.7,3.7) (-1.7,3.7) (-1.7,3.7) (-1.6,3.7) (1.6,3.7) (1.7,3.7) ...
<!-- measured:end -->
