# §world — The world, its history, its species

The setting, who lives where, the story and how texts sound. Lists: `design/gdd-data.js` → `species`, `universe`; missions and achievements: `design/story-data.js`. Models of species: `11-models.md`, `13-races.md`.

![Earth Station](../../design/renders/spec/station_hoop_q.webp)
![Mining crew miner](../../design/renders/spec/crew_miner_q.webp)
![Krett warship](../../design/renders/spec/krett_warship_q.webp)

## Built
- **Earth and the start.** You start at Earth Station in orbit above Earth in the real Solar System (`data/systems.json`). Earth is a grey background picture with cities on the ocean. The Moon and the planets are where they really are today (`03-universe-zones.md`).
- **One Earth**, no human factions. Missions and contracts come from Earth Station Control by relay (`08-progress.md`).
- **Earth's pilots** fly in Sol: friendly, with call signs and ranks. You cannot attack them. The one exception is Earth's **Mining Operation** crew (Mid Transporters round the station): not friendly, passive, they fight back if you shoot first.
- **Missions:** two main missions (Night shift, then Past Mars: the silent miners past Mars, Sol's home `past-mars` with two Mining crew ships; the delivery needs no one alive there) and Iron contracts. Each finished main mission adds a history line (`learn` in `data/missions.json`) to the history time line.
- **History time line** (the Done tab of the Missions screen): the lines stand in the order of the world's past, oldest at the top (`data/eras.json`: the Sunlighters, the other peoples, the border wars, Earth, your own time). An era is named once something in it is known, and each unknown stretch shows as one gap.
- **Achievements:** the list is built (`08-progress.md`).
- **Wanted boards:** an alien station posts its named bounty in its people's own voice, one or two dry sentences, under "<race> Wanted board" (`08-progress.md` → Named bounties).
- **Voice** (applies to every text): dark and calm. Short sentences, plain words, things left unsaid. The more frightening it is, the more politely it is said.
  - Good: "Carry this box to Cinder. If it gets heavier, do not stop." Bad: "An ancient evil awakens! Save the galaxy, hero!"
  - No exclamation marks, no prophecy, no chosen one. Never explain a mystery in the same mission that shows it.
  - **Earth's messages** keep a little dry corporate humour: polite, deadpan, like a safety notice that knows too much. Chapter 1 asks sound like a tired, kind office: warm sideways jokes, the worry shows. Never slapstick, never winking. Aliens and the world itself stay dark and calm. Good from Earth: "Bring 300 Iron to Earth Station. Your quota is a suggestion. The suggestion is mandatory."
  - A task always has somebody behind it and a reason. Earth only asks what it can know: a discovery is "go and look", never "go and get X".
- Alien ship and station models exist (Krett, Wenna, Oolm, Tesk, the Hush, six candidate races) but only the station models of the Krett, Wenna, Oolm, Tesk and Umbra are placed (`03-universe-zones.md`).

## Planned
### History
Nobody's history has magic in it. Everyone evolved the normal way; the Sunlighters only started first. The player learns it from story missions and the history time line that fills in; knowing it is never needed to play.
1. **The First** (about 12 billion years ago): life starts on one of the first rocky planets. Only early; Earth is 4.5 billion years old.
2. **The Sunlighters:** that life keeps evolving longer than anyone else has existed, learns to move stars, then to build whole solar systems.
3. **The roads:** black holes are natural. The Sunlighters learned to cross them, left bases beside some, and moved on further than anyone can follow.
4. **The others** (1 billion to a few million years ago): Wenna, Krett, Oolm and Tesk each evolve in their own galaxy. None can cross a black hole; no species has met one from another galaxy.
5. **The border wars** (the last 50 000 years): two species share each galaxy and fight where their space meets.
6. **Earth now:** grey, the land full, cities float on the oceans, everything comes from space. People jump between nearby stars with fuel cells. Nobody has met another species.
7. **You:** a new miner with one Nano. At about hour 24 you find an old Sunlighter base in a system too perfect to be natural. It writes black-hole crossing into your lab; nobody can copy it. From then on you explore and study every species for its technology.
- **The Sunlighters are a dream, never a task.** You never meet them. Each galaxy has a star map that points further; the last points past the Halo. No ending; more galaxies may come.
- The Milky Way and Solar System are real; everything else is invented, follows real physics, and has our own names. The **Wakeful** (raiders who left Earth's companies) are the enemies in the Milky Way. The intro film (about 22 s, skippable, from the game's own 3D models: the safety film of Earth's Mining Office, seven shots with one sentence each, `data/intro.json`) comes before the first flight.

### Species
| Species | Galaxy | Ships | To you | You learn |
|---|---|---|---|---|
| **Krett** | Ember Reach | built: crystal triangles | hostile in their space | packs call the next pack |
| **Wenna** | Ember Reach | grown: webs | hostile in their space; snipe from far | close the distance |
| **Oolm** | Shroud | grown: jellies | cloaked in the dark until they fire | lights off, watch for the first shot |
| **Tesk** | Shroud | built: turned squares | calm until you shoot, then they keep their longest reach | they write everything down; Tessar takes a toll |
| **The Hush** | Shroud, the Halo | other ships stuck together | always hostile; cannot be killed, only driven off | stay unseen |
- 5 ships each (scout, worker, warship, carrier, boss), no grid inside.
- 2 alien modules each for now (3 for Oolm, Tesk and Umbra), later 5 or more (`species[].modules`): odd shapes on the grid, an effect no human module has. Each home system sells them for Lode and its drop (`02-resources.md`).
- Every species builds stations shaped like its ships; you can dock at all of them, each with a safe zone. No friendly alien pilots: you overhear their chat.
- **The Hush** is life in dark matter, the one enemy every species fears; it comes out of burned-out stars (built in the Hollow: `03-universe-zones.md` → The Hollow).
- **Races (candidates, `13-races.md`):** six more shape rules; Umbra are a small faction in Shroud with a harbour in Uloh (they hear you in the dark and through a cloak; built), the rest wait.

### Languages and battlefields
Numbers: `gdd-data.js` → `languages`; what the game has: `data/books.json`, `Features/Books` (today the Krett in the Swallow, the Burn and Trikk, the Wenna in Wehla, the Oolm in the Leaving, Lohun and the Scar, the Tesk in Tessar, Setik and the Scar: four wrecks of a race in a system, an archive in most).
- Alien chat is English in an alien font, one per species, letter for letter; a sharp player can decode it. A known language shows plain English.
- **A language opens the race's stations** (Krett, Wenna, Oolm, Tesk; built: Flint and Splinter Station of the Krett, Loom and Skein Station of the Wenna, Bloom Station of the Oolm, Folio Station of the Tesk, `race` in `systems.json`; a race's stations lock only once its pieces can be found). Find 100 pieces of their books, then research it 10 minutes in the lab (`10-lab.md`). The Umbra open theirs by their side thread instead.
  - Without it: docking, repair, waking there after a lost ship, fuel cells, your own ships and modules. Locked: buying modules and paints, selling cargo. Proposed: buying ships, the station's contracts and its Wanted board wait too; story missions never do (Earth sends them).
  - Until then your cargo sells at human stations, or at a race you can already read.
- **Pieces** lie only in the race's own galaxy: in its home systems, where two races meet (both races' pieces), and at the hole you arrive by (Krett in the Swallow, Oolm in the Leaving). They take no cargo space; none drop after 100.
  - An old drifting wreck of the race: 5. Four per race in a system, each back after an hour. Nobody has to be shot for it, so where they leave you alone (the Frontier systems of the Wenna and Tesk) you can leave them alone.
  - One of its ships destroyed: 2, whoever started the fight.
  - The system's archive, a dead relay to find: 10, once.
  - The race's mission: 20, once (The other side, Slowly in Wehla, Out of the dark, A book for the lab).
  - About 3 to 4.5 hours of normal play among one race, at most 6 without a shot; wrecks come back, so nobody gets stuck.
- **The locked shop:** the goods stand behind a shut glass, their names in the race's letters, no prices. One display in the middle counts `37/100`, a lamp for every ten pieces; at 100 it says to research the language in the lab. Repair and fuel cells stay lit and in plain pictures.
- Battlefields where two species meet: the Burn (Krett and Wenna), the Scar (Oolm and Tesk): radiation drains shields in the whole system, wreck fields hold both species' drops, mines wait in the dark.

### Missions and paints
- Story missions come from three Earth desks by relay: the **Mining Office** (ore and quotas, dry HR humour), **Control** (traffic and security), **Survey** (charts and finds). Chapter 1: Night shift, Past Mars (gives the jump drive), Copper from the Narrows, An impossible star, The Sieve (a Wakeful fight), A pulse in the Fence (`design/story-data.js`).
- Four **chapters** in order, one per galaxy: the Milky Way ends with the Sunlighter base; Ember and Shroud each bring their species and a Sunlighter map; the Halo ends with a map that points further. Three **side threads** open beside them: the Wakeful (4, Milky Way to Ember Reach; built as side missions with an order of their own, `08-progress.md`), the Umbra (3, Shroud; built inside the main list) and the Hush (4, Shroud to the Halo; its first three are in the main list). Every mission adds a line to the history page (`learn`). A discovery's reward shows as unknown (`secret`) until done.
- **Mission kinds** (`docs/decisions.md` → Missions): clues, anomalies, black boxes, signals, storms and waves, chases, defence, beacons, nebula samples, sneaking, rescues, star-map puzzles, artefacts, boss lairs, Hush trails, history fragments. Straightforward: hard to fight, never hard to figure out. Half of them may be plain kill or mine tasks with a story line on top. No mission asks to kill the Hush.
- Contracts: collect, deliver, hunt; side missions: hauling without a time limit.
- **Paints:** Silver Green from the start, seven bought at stations, two won by finishing the Wakeful and Hush threads, two from achievements and six for a whole kind of them.
