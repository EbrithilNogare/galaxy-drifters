# §world — The world, its history, its species

Lists: `design/gdd-data.js` → `history`, `species`, `universe`. Missions and achievements: `design/story-data.js`.
The player learns the history from story missions and a history page that fills in. Knowing it is never needed to play.

## History
Nobody's history has magic in it. Everyone evolved the normal way; the Sunlighters only started first.

1. **The First** (about 12 billion years ago). Life starts on one of the first rocky planets. Nothing special, only early: Earth is 4.5 billion years old.
2. **The Sunlighters.** That life keeps evolving longer than anyone else has existed. It learns to move stars, then to build whole solar systems.
3. **The roads.** Black holes are natural. The Sunlighters learned to cross them, left bases beside some, and moved on further than anyone can follow.
4. **The others** (1 billion – a few million years ago). The Wenna, Krett, Oolm and Tesk each evolve in their own galaxy, far beyond Earth today. They fly between their stars, but none can cross a black hole. No species has met one from another galaxy.
5. **The border wars** (the last 50 000 years). Two species share each galaxy and fight where their space meets: battlefields.
6. **Earth now.** Grey. The land is full, cities float on the oceans, everything comes from space. People jump between nearby stars with fuel cells. Nobody has met another species.
7. **You.** A new miner with one Nano. At about hour 24 you find an old Sunlighter base in a system too perfect to be natural. It writes black-hole crossing into your lab, and nobody can copy it. From then on you explore: you study every species for its technology and follow the Sunlighters' star maps.

**The Sunlighters are a dream, never a task.** You never meet them. Each galaxy has a Sunlighter star map that points further; the last one points past the Halo. There is no ending: the game goes on, and more galaxies may come later.

## Earth and people
- You start at Earth Station, in orbit above Earth, in the real Solar System. Earth is background only: grey, with cities on the ocean.
- The Milky Way and the Solar System are real. Everything else is invented, follows real physics, and has our own names.
- **One Earth**, no human factions; missions come from Earth. The **Wakeful** stay: raiders who left Earth's companies. They are the enemies in the Milky Way.
- Earth pilots fly in the Milky Way only. Own race: you cannot attack Earth's ships. The one exception is Earth's **Mining Operation** crew (Mid Transporters round the station): not friendly, passive, they fight back if you shoot first. Missions come from Earth Station Control by relay; the further you are, the later and quieter it gets. Contracts come from Earth in the Milky Way and from alien stations elsewhere.
- The intro: a 30–60 s film on the first start, skippable, before the first flight. It is made of scenes built from the game's own 3D models, with text lines on top. Earth's Mining Office (part of Earth Station Control) welcomes you with a short HR training that shows mining and fighting.

## Species
| Species | Galaxy | Ships | To you | You learn |
|---|---|---|---|---|
| **Krett** | Ember Reach | built: crystal triangles | hostile in their space | packs call the next pack |
| **Wenna** | Ember Reach | grown: webs | hostile in their space | webs slow you near rich rocks |
| **Oolm** | Shroud | grown: jellies | they attack what shines | lights off |
| **Tesk** | Shroud | built: turned squares | hostile ships, but the best market | prices move, tolls on jumps |
| **The Hush** | Shroud, the Halo | other ships stuck together | always hostile | — |

- 5 ships each (scout, worker, warship, carrier, boss), no grid inside. Low poly models like the rest (`06-art-style.md`).
- 2 alien modules each for now, later 5 or more (`species[].modules`): odd shapes on the grid, an effect no human module has. Each species' home system sells them, for Lode and its drop (`02-resources.md`).
- Every species builds its own stations, shaped like its ships. You can dock at all of them: sell, buy, save, respawn. Every station has a safe zone where nobody attacks.
- No friendly alien pilots: in alien galaxies there are only enemies. You overhear their chat.
- **The Hush** is life in dark matter, the one enemy every species fears. It comes out around burned-out stars.

## Languages
Alien chat is English written in an alien font, one font per species, letter for letter. A sharp player can decode it by hand.
Buy books at alien stations and research the language in the lab; then the chat shows plain English.
A keystone (`08-progress.md`) also makes it readable.

## Battlefields
Where two species meet: the Burn (Krett and Wenna) and the Scar (Oolm and Tesk).
Radiation drains shields in the whole system (`03-universe-zones.md`), wreck fields hold the drops of both species, mines wait in the dark.

## Voice
Dark and calm. Short sentences, plain words, things left unsaid. The more frightening it is, the more politely it is said.
- Good: "Carry this box to Cinder. If it gets heavier, do not stop."
- Bad: "An ancient evil awakens! Save the galaxy, hero!"
- No exclamation marks, no prophecy, no chosen one. Never explain a mystery in the same mission that shows it.
- **Earth's messages** (missions, contracts, the intro) keep a little dry corporate humour: polite, deadpan, like a safety notice that knows too much. Never slapstick, never winking. Aliens and the world itself stay dark and calm.
- Good from Earth: "Bring 300 Iron to Earth Station. Your quota is a suggestion. The suggestion is mandatory."
- A task always has somebody behind it and a reason. Never just "deliver 300 Iron".

## Missions
Lists: `design/story-data.js`. Four **chapters** in order, one per galaxy: the Milky Way ends with the Sunlighter base, Ember and Shroud each bring their species and a Sunlighter map, the Halo ends with a map that points further. Two **side threads**, the Wakeful and the Hush, open beside them. Every mission adds one line to your history page (`learn`). A technology needs a level and the mission that gives it (`gives`, `08-progress.md`). Earth only asks what it can know: a discovery is "go and look", never "go and get X", and its reward shows as unknown (`secret`) until it is done.
**Contracts** are the endless side jobs: collect, deliver, hunt. Side missions: bounties and hauling without a time limit.
Paints: steel from the start, three bought at stations, two won by finishing a side thread.

## Achievements
Only for the player, like on Steam: a picture, a name, a line. They give nothing in the game. Each one is a number the game already counts, reaching a goal.
Their pictures are existing sprites in a hexagon, so they cost no new art (in the game, pictograms of the kit until the sprites come over: a gem in the mineral's colour, the ship, the wrench). Built in task achievements-build (2026-12-12): the list is `data/achievements.json` (kinds `achkinds.json`, the numbers counted `achcounts.json`, each naming the events that feed it), the screen is Settings → Achievements, a small popup shows when one is earned, the save keeps them (version 5). Counters whose feature is not built yet (jumps, galaxies, paints, ships owned...) stay at 0.
