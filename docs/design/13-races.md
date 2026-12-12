# §races — Candidate races: six more shape rules

Six races beside the four species (picked by the user from twenty drafted: Merrow, Myriad, Ossa, Sparr, Torin, Umbra; the other fourteen were removed) (`09-world.md`, `11-models.md` → Aliens), to pick from. They are **candidates**: no galaxy, faction, drop or station yet, only a shape rule, an evolution story that explains it, and three ships each (scout 4, worker 7, warship 12 cells long) as 3D models. The list and the colours are in `design/gdd-data.js` → `races`; the models in `art/race_<id>.py`, each with its spec `art/specs/<id>_<role>.md` and a picture on the Models page. The models are not exported into the game (`export.py -- <dir> races` would).

Rules every race follows (same as the species): a shape rule in code, never human parts (no hexagon sockets, no hazard stripes), three hulls colours dark to light, **one accent that is the only light**, no insides, `laser_` anchors where bolts leave, `engine_` anchors where the accent fire is, flat colours and facets (`06-art-style.md`).

**Evolution decides the shape.** Each race's body plan, home and way of building explain its ships and its stations, so a player can read the race from one silhouette. Stations (150 cells, a `dock` in the middle) follow the same rule at station size; they come in the next step.

| Race | Evolved from | Silhouette | Architecture (stations) | Light |
|---|---|---|---|---|
| **Merrow** | an ocean world; swimmers, never walked | manta rays: flat diamond wings, ridge spine, whip tail | flat reefs of overlapping wing-plates, docks in the shadow between wings | coral-orange glow along the wing edges |
| **Ossa** | life with an outside skeleton | bone: vertebrae, rib cages, a jaw with teeth | cathedral of ribs round a spine, docks in the jaw | blood red in the joints |
| **Torin** | magnetic life riding field lines | hoops and coils: rings, crossed hoops, a rod | nested rings on a spindle, docks in the middle ring | violet where rings cross |
| **Umbra** | cave dwellers who see with sound | ears and horns: dishes, horns, fans | a ring of listening dishes round a core, docks in the middle | cold white on the dish rims |
| **Myriad** | a swarm mind: a thousand shards | swarm: many identical small tetra shards | a flock of shards in a shell, docks in the hollow | neon green on a few shards |
| **Sparr** | zero-gravity web spinners | trusses: open triangle frames, pods on nodes | a lattice with pods hung at its nodes | warning yellow on the nodes |

## The three ships of every race
- **Scout (4 cells):** the shape rule in its smallest form: one idea, readable at 60 px.
- **Worker (7):** the same rule bent to carry: it hauls ore or builds, so it has a hold, scoops or a tool.
- **Warship (12):** the same rule armed: guns grow out of the rule, never bolted on, and the accent lights the weapons.
Each ship has its own spec text with sizes, parts and colours, built exactly as written.

## Open
Which of these become canon (a galaxy, a drop, a station, a faction stance) is the user's choice; none is placed yet.
