---
id: myriad_fighter
name: Myriad Fighter
family: races
code: art/race_myriad.py
---
## Job
The raider flock: a tight dart of sharp shards with a small hold and a nest for two. Myriad weapon: the shard volley, a cluster of loaded shards that leaves the rack together and flies as a swarm to the target.

## Look in one line
A tight dart of forty shards, a small packed hold under the tip, a two-shard nest at the heart and volley racks along both flanks.

## Size
About 8 cells long, 3.6 wide, 1.0 high. About 400 triangles.

## Layout
1. **Dart:** forty shards (0.8 long, 0.24 radius) inside a narrow dart (tip (0, 4), rear half-width 1.8 at y -4), at least 0.55 apart.
2. **Hold:** four cubes (0.6) in a row behind the nest.
3. **Nest:** a pod of radius 0.4 at y 0.5 ringed by four shards.
4. **Weapon:** two flank racks of four loaded volley shards (1.0 long, glowing tips) at x +-1.5, y 1 to -2.

## Colour and light
As the miner.

## Anchors
`laser` x8 at the volley shards; `engine` at the rear (0, -4.0, 0).

## Never
Lasers; a hull.
