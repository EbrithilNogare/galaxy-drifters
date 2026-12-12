---
id: myriad_boss
name: Myriad Boss
family: races
code: art/race_myriad.py
---
## Job
The Mind: a vast flock that is one ship, with a bay, a hall and rank on rank of volley shards. Myriad weapon: the shard volley, a cluster of loaded shards that leaves the rack together and flies as a swarm to the target.

## Look in one line
A huge chevron flock of two hundred shards, a deep hold of cubes down its spine, a hall of tall shards at the front and twelve volley racks along both arms.

## Size
About 22 cells long, 16 wide, 2.4 high. About 1,500 triangles.

## Layout
1. **Chevron:** two hundred shards (0.9 long, 0.26 radius) in two arms from the tip (0, 11) back to (+-8, -10), each 3 wide, plus a spine band 2 wide.
2. **Hold:** the spine band carries forty cubes (0.8) in 4 x 10 behind y 4, `myriad_1`, with glowing seams.
3. **Hall:** a ring of twelve tall shards (1.6 long) round a pod (radius 1.0) at y 6.
4. **Weapon:** twelve racks of four volley shards (1.2 long) spaced along the arms, glowing tips.

## Colour and light
As the miner.

## Anchors
`laser` x48 (twelve racks of four); `engine` at the rear (0, -10.0, 0).

## Never
Lasers; any solid hull.
