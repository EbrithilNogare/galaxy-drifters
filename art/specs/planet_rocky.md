---
id: planet_rocky
name: Planet Rocky
family: space
code: art/space.py
---
## Job
Background: where you are. Dull and simple, so ships and rocks stand out.

## Look
A rusty Mars-like ball on 1,280 small faces (jitter 4 %), flat colour patches, no textures. Three reds (`mars_1`, `mars_2`, `mars_3`) from two layers of noise, a few large dark plains, seven craters (a dark floor `mars_2` ringed by a lighter rim `mars_3`, 7 to 16 degrees wide), a small pale polar cap (`ice`, muted) at the north pole.

## Never
Detail that competes with ships, glow.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 5.24 x 5.33 x 5.24 cells (across x along x height); lowest z -2.64, highest z 2.6.
- Triangles: 1280.
- Materials by surface area: `mars_2` 47%, `mars_1` 32%, `mars_3` 18%, `mars_ice` 3%.
- Anchors: none.
### Top view (front = top row, one character = 0.44 x 0.44 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -2.64 up in steps of 0.58.
```
..55666665..
.5667777765.
36777888765.
677888888765
678888888876
678888988876
678888888876
678888888876
678888888776
467788887763
.4667777764.
..5566665...
```
Paint map of what is seen from above:
```
...bdabc....
...caaabbb..
.abaaaaabaa.
.ccbbbaacbba
cacbbbbcccaa
cacbbbbbcaaa
bccababbbaaa
aaaaabbaaaa.
.aaaaccbabc.
.aaaabbbbc..
..baaaaabbb.
....caacc...
```
Key: `a` = `mars_2`, `b` = `mars_1`, `c` = `mars_3`, `d` = `mars_ice`.
<!-- measured:end -->
