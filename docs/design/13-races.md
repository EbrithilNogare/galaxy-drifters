# §races — Candidate races: twenty more shape rules

Twenty races beside the four species (`09-world.md`, `11-models.md` → Aliens), to pick from. They are **candidates**: no galaxy, faction, drop or station yet, only a shape rule, an evolution story that explains it, and three ships each (scout 4, worker 7, warship 12 cells long) as 3D models. The list and the colours are in `design/gdd-data.js` → `races`; the models in `art/race_<id>.py`, each with its spec `art/specs/<id>_<role>.md` and a picture on the Models page. The models are not exported into the game (`export.py -- <dir> races` would).

Rules every race follows (same as the species): a shape rule in code, never human parts (no hexagon sockets, no hazard stripes), three hulls colours dark to light, **one accent that is the only light**, no insides, `laser_` anchors where bolts leave, `engine_` anchors where the accent fire is, flat colours and facets (`06-art-style.md`).

**Evolution decides the shape.** Each race's body plan, home and way of building explain its ships and its stations, so a player can read the race from one silhouette. Stations (150 cells, a `dock` in the middle) follow the same rule at station size; they come in the next step.

| Race | Evolved from | Silhouette | Architecture (stations) | Light |
|---|---|---|---|---|
| **Merrow** | an ocean world; swimmers, never walked | manta rays: flat diamond wings, ridge spine, whip tail | flat reefs of overlapping wing-plates, docks in the shadow between wings | coral-orange glow along the wing edges |
| **Quill** | sky-dwellers who flew before they spoke | feathers: a spine with barbs swept back | fan towers of stacked plates, perches for landing | pale gold on the barb tips |
| **Bruum** | a hive of insects with one queen | honeycomb: hexagonal cells, open at the top | a flat comb of cells, docks in empty cells | honey glow inside open cells |
| **Ossa** | life with an outside skeleton | bone: vertebrae, rib cages, a jaw with teeth | cathedral of ribs round a spine, docks in the jaw | blood red in the joints |
| **Spirel** | shell-dwellers adding a chamber a year | spirals: coiled shells, each chamber bigger | a great coil, docks in the mouth of the shell | aqua at the mouth |
| **Myrr** | one fungal network with many bodies | mushroom caps, ringed gills, stalks, shelves | a forest of caps on stalks, docks under the gills | green spore glow under the gills |
| **Korah** | reef builders: they grew a city | coral: branches that fork again and again | a coral tree, docks in the forks | pale yellow polyp dots |
| **Torin** | magnetic life riding field lines | hoops and coils: rings, crossed hoops, a rod | nested rings on a spindle, docks in the middle ring | violet where rings cross |
| **Dunar** | desert nomads shaped by wind | dunes: low crescents with a steep lee, ripples | drifting dunes, docks in the lee hollow | heat-white at the crest |
| **Echin** | armoured spheres from a heavy moon | urchins: a core with radial spikes | a spiked ball, docks between spike rings | electric cyan on the spike tips |
| **Aerith** | gas-giant floaters, never on ground | balloons: smooth pale envelopes, a gondola below | a cluster of balloons round a hanging deck | warm pink under the envelope |
| **Pyrrh** | a volcanic crust, living in the cracks | cracked crust: dark slabs floating apart | a plate field, docks on the biggest slab | lava orange in the gaps only |
| **Umbra** | cave dwellers who see with sound | ears and horns: dishes, horns, fans | a ring of listening dishes round a core, docks in the middle | cold white on the dish rims |
| **Vireo** | patient plant minds | leaves: lens plates, midribs, stems, seed pods | a hanging canopy of leaves, docks on a big leaf | pink flower glow on the pods |
| **Myriad** | a swarm mind: a thousand shards | swarm: many identical small tetra shards | a flock of shards in a shell, docks in the hollow | neon green on a few shards |
| **Verm** | deep-soil burrowers | segments: a chain of rings with a jaw head | a long segmented worm, docks along the belly | acid yellow between segments |
| **Cogit** | machine minds that outlived their makers | gears: toothed wheels, hubs, rods | meshed gear wheels, docks in the biggest hub | cyan in the hubs |
| **Helio** | sun-worshippers from a dim cold world | mirror petals round a bright focus | a great heliostat flower, docks at the focus | gold at the focus |
| **Fold** | paper-thin storm life | pleats: sharp flat planes folded in zigzags | folded screens, docks in a valley fold | white along the fold lines |
| **Sparr** | zero-gravity web spinners | trusses: open triangle frames, pods on nodes | a lattice with pods hung at its nodes | warning yellow on the nodes |

## The three ships of every race
- **Scout (4 cells):** the shape rule in its smallest form: one idea, readable at 60 px.
- **Worker (7):** the same rule bent to carry: it hauls ore or builds, so it has a hold, scoops or a tool.
- **Warship (12):** the same rule armed: guns grow out of the rule, never bolted on, and the accent lights the weapons.
Each ship has its own spec text with sizes, parts and colours, built exactly as written.

## Open
Which of these become canon (a galaxy, a drop, a station, a faction stance) is the user's choice; none is placed yet.
