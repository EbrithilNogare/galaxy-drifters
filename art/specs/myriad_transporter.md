---
id: myriad_transporter
name: Myriad Transporter
family: races
code: art/race_myriad.py
---
## Job
The freight cloud: shards in two long arms enclosing a packed cargo bay, a passenger nest, volley racks. Myriad weapon: the shard volley, a cluster of loaded shards that leaves the rack together and flies as a swarm to the target.

## Look in one line
Two long arms of shards (a U shape open at the back) around a bay of stacked cubes, a nest of tall shards for passengers at the front, racks on the shoulders.

## Size
About 15 cells long, 7 wide, 1.6 high. About 1,000 triangles.

## Layout
1. **Arms:** shards (0.8 long) in two bands 1.6 wide at x +-3.0, y 7 to -7, joined by a front band across y 6.5.
2. **Bay:** between the arms a block of thirty cubes (0.8) in 3 x 10, `myriad_1`, with two glowing seams.
3. **Passengers:** a nest of ten tall shards (1.3 long) in a ring round a pod (radius 0.7) at y 5.
4. **Weapon:** two racks of five volley shards at x +-3.0, y 6.5, glowing tips.

## Colour and light
As the miner.

## Anchors
`laser` x10 at the volley shards; `engine` at the rear (0, -7.2, 0).

## Never
Lasers.
