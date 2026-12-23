# §races — Candidate races: six more shape rules

Six races beside the four species, drafted as models only: Merrow, Myriad, Ossa, Sparr, Torin, Umbra (picked by the user from twenty; the other fourteen were removed). Species: `09-world.md`; models: `11-models.md` → Aliens. List and colours: `design/gdd-data.js` → `races`; code `art/race_<id>.py`, specs `art/specs/<id>_<role>.md`, pictures on `design/models.html`.

![Merrow warship](../../design/renders/spec/merrow_warship_q.webp)
![Myriad warship](../../design/renders/spec/myriad_warship_q.webp)
![Umbra station](../../design/renders/spec/astation_umbra_q.webp)

## Built
- Only models exist. No galaxy, faction, drop, station placement or stance yet. The models are **not exported into the game** (`art/export.py -- <dir> races` would).
- **Rules every race follows** (same as the species): a shape rule in code, never human parts (no hexagon sockets, no hazard stripes); three hull colours dark to light and **one accent that is the only light**; no insides; `laser_` anchors where bolts leave and `engine_` anchors where the accent fire is; flat colours and facets (`06-art-style.md`).
- **Evolution decides the shape**, so a player can read the race from one silhouette:

| Race | Evolved from | Silhouette | Stations | Light |
|---|---|---|---|---|
| **Merrow** | an ocean world; swimmers | manta rays: flat diamond wings, ridge spine, whip tail | flat reefs of wing-plates, docks in the shadow between wings | coral-orange along wing edges |
| **Ossa** | life with an outside skeleton | bone: vertebrae, rib cages, a jaw with teeth | cathedral of ribs round a spine, docks in the jaw | blood red in the joints |
| **Torin** | magnetic life on field lines | hoops and coils: rings, crossed hoops, a rod | nested rings on a spindle, docks in the middle ring | violet where rings cross |
| **Umbra** | cave dwellers who see with sound | ears and horns: dishes, horns, fans | a bow of nine ear fans before a round heart, the dock behind it | cold white on dish rims |
| **Myriad** | a swarm mind of a thousand shards | many identical small tetra shards | a flock of shards in a shell, docks in the hollow | neon green on a few shards |
| **Sparr** | zero-gravity web spinners | trusses: open triangle frames, pods on nodes | a lattice with pods at its nodes | warning yellow on the nodes |

- **Ships of every race:** scout (4 cells long: the rule in its smallest form, readable at 60 px), worker (7: bent to carry), warship (12: armed; guns grow out of the rule and the accent lights the weapons), plus **miner** (9), **fighter** (8), **transporter** (15), **boss** (22).
  - Each carries a hold (about 40% of a miner, 65% of a transporter) and a cabin of the race's own kind (a bulb, nest, heart, pod, field bottle, chamber).
  - Weapons are never lasers: Merrow **harpoons** on glowing tethers, Myriad **shard volleys**, Ossa **bone lances**, Sparr **web casters**, Torin **coil guns**, Umbra **sonic horns**. The `laser_` anchors still mark where a shot leaves.
- **A station** (150 cells, drawn at 75 and scaled twice, `astation_<race>`) is a harbour first. In order of importance: a **dock** (flat landing floor of at least 20 cells, `dock` anchor in the middle), **berths** (eight or twelve pads, `berth` anchors, big enough for a Transporter), a **cargo yard**, **industry** (sieves, mills, spinneries, a collider, a foundry), **habitat** and a few **weapon emplacements**. Never: an inside, traffic lanes, small decoration, anything on the dock, a second centre; glow under a few percent of the picture.

## Planned
- **Umbra become a small faction in Shroud** in the first year: they see with sound, so dark systems and the cloak do not hide you from them (built: Uloh, `03-universe-zones.md`; listener, warship and station). The other five wait for the galaxies after the Halo.
- If kept, a race gets a home galaxy and species entry (`09-world.md`), drops, alien modules, an exported model set and a station that sells its modules.
