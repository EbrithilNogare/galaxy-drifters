---
id: sun_burnt
name: Burned-out Star
family: space
code: art/space.py
---
## Job
A star of the Hollow that has gone out. The danger of the place: from it the Hush swarm. It must read as "dead, but something is still in there" from far away, and be darker than any planet.

## Look
A black burnt shell of thick, uneven plates (`star_crust`, the raised ones `star_crust_light`) with ember light in the cracks between them (`star_crack`). One side is torn open toward the camera: the plates round the hole stand up and lean outward, some have broken off and float beside it, and deep inside the dark shell a last coal still burns, half of it cold already (`star_ember`). The game raises the light of the cracks slowly before a swarm comes.

## Never
A bright ball, a smooth ball, a regular pattern, flames. Violet growth (that is the Hush).

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 9.95 x 9.85 x 11.03 cells (across x along x height); lowest z -4.2, highest z 6.83.
- Triangles: 2952.
- Materials by surface area: `star_crust` 65%, `star_crack` 25%, `star_crust_light` 8%, `star_ember` 2%.
- Anchors: none.
### Top view (front = top row, one character = 0.83 x 0.82 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -4.20 up in steps of 1.23.
```
..3455554...
.3556666553.
.5666666554.
455678877654
566798888865
557778888885
46777883.667
56777444.556
466777...654
.5577606677.
.4555666675.
..3455665...
```
Paint map of what is seen from above:
```
...aaaaa....
..aaccbaaa..
.aabbbaabaa.
aaaababbaaa.
aaaabadbabaa
abaaacdaaaba
aaabddaa..aa
aaaaada...a.
.aaaa....aa.
.aabaa..aaa.
..aaacacaa..
....acaaa...
```
Key: `a` = `star_crust`, `b` = `star_crack`, `c` = `star_crust_light`, `d` = `star_ember`.

### Lit faces (the only glow)
- `star_crack`: 223 faces, e.g. (-0.7,4.4) (-0.7,4.4) (-0.0,4.4) (0.0,4.4) (0.7,4.4) (0.7,4.4) (-1.4,4.2) (-1.4,4.2) (-0.1,4.2) (0.1,4.2) ...
- `star_ember`: 36 faces, e.g. (-0.5,1.5) (-0.5,1.5) (0.0,1.5) (0.5,1.5) (-0.9,1.2) (0.1,1.2) (0.9,1.2) (0.9,1.2) (-0.6,1.0) (0.6,1.0) ...
<!-- measured:end -->
