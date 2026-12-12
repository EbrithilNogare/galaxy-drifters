---
id: torin_miner
name: Torin Miner
family: races
code: art/race_torin.py
---
## Job
The magnet dredger: a ring magnet in front drags rock in, three field bottles hold it, a cabin sphere carries the crew. Torin weapon: the coil gun, a barrel running through stacked magnet rings that throw a slug along the field.

## Look in one line
A long rod with a big glowing magnet ring in front, three ore spheres each held inside its own hoop, a cabin sphere and two short coil guns.

## Size
About 9 cells long, 4.4 wide, 3 high. About 2,200 triangles.

## Layout
1. **Rod:** y -4.4 to 4.4, radius 0.14, cones at both ends.
2. **Magnet:** a ring of radius 1.7 (tube 0.2), tilted 90 degrees (standing across the ship) at y 3.6, with a glowing band: it pulls rock.
3. **Bottles:** three faceted spheres (radius 0.8, `torin_1`) at y 1.6, -0.2, -2.0, each in a hoop of radius 1.2 (tube 0.1): the hold, about 50 % of the length.
4. **Cabin:** a smaller sphere (radius 0.5, `torin_3`, glowing band) at y 3.0 under the magnet: where the crew sit.
5. **Weapon:** two coil guns at x +-1.3, y 2.0: a barrel 2.4 long with four small rings and a glowing muzzle.

## Colour and light
Hoops `torin_2`, spheres `torin_1`, caps `torin_3`; the only light is `torin_glow` on the magnet band, cabin band, bottle bands and muzzles.

## Anchors
`laser` x2 at the muzzles; `engine` at the rear (0, -4.4, 2.0).

## Never
Lasers; plates.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.45 x 10.25 x 3.75 cells (across x along x height); lowest z 0.12, highest z 3.88.
- Triangles: 1888.
- Materials by surface area: `torin_2` 46%, `torin_glow` 19%, `torin_3` 18%, `torin_1` 17%.
- Anchors: engine x1, laser x2.
### Top view (front = top row, one character = 0.86 x 0.85 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.12 up in steps of 0.42.
```
4884
7887
7987
5885
4764
4554
4564
4554
4564
4554
.44.
.44.
```
Paint map of what is seen from above:
```
.aa.
baab
cbac
baab
acba
aaaa
acaa
aaaa
acba
acba
.aa.
.bb.
```
Key: `a` = `torin_2`, `b` = `torin_3`, `c` = `torin_1`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -4.40, 2.00)
- `laser_0` at (-1.30, 4.65, 2.00)
- `laser_1` at (1.30, 4.65, 2.00)

### Lit faces (the only glow)
- `torin_glow`: 102 faces, e.g. (-0.0,4.8) (-1.3,4.7) (1.3,4.7) (-1.7,3.8) (-1.4,3.8) (-1.4,3.8) (-0.5,3.8) (-0.5,3.8) (0.5,3.8) (0.5,3.8) ...
<!-- measured:end -->
