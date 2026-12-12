---
id: myriad_miner
name: Myriad Miner
family: races
code: art/race_myriad.py
---
## Job
The grinder swarm: shards that chew rock and hand it to a hold of packed shards; a nest shelters the crew. Myriad weapon: the shard volley, a cluster of loaded shards that leaves the rack together and flies as a swarm to the target.

## Look in one line
A loose cloud of pyramid shards in a boat shape, a dense packed hold of dark cubes in the middle, a nest of shards round the crew pod, a rack of volley shards at the front.

## Size
About 9 cells long, 5 wide, 1.4 high. About 700 triangles.

## Layout
1. **Shards:** sixty pyramids (0.7 long, 0.21 radius), pointing forward, spread over a boat-shaped area 9 long and 5 wide, at least 0.6 apart.
2. **Hold:** a block of twelve small cubes (0.6) in a 3 x 4 grid in the middle, `myriad_1`, with a glowing seam: the packed ore.
3. **Crew nest:** a ring of eight tall shards (1.0 long) round a small faceted pod (radius 0.5) at y 2.5: where the crew sit.
4. **Grinders:** the front twelve shards are bigger (1.1 long) and `myriad_3`: they cut rock.
5. **Weapon:** a rack of two rows of three loaded volley shards (0.9 long, glowing tips) on each side at y 0.5, x +-2.2.

## Colour and light
Shards `myriad_1` to `myriad_3`, hold cubes `myriad_1`; the only light is `myriad_glow` on the volley tips, the hold seam and the crew pod.

## Anchors
`laser` x12 at the volley shards; `engine` at the rear (0, -4.3, 0).

## Never
Lasers; a solid hull.
