/* Galaxy Drifters — design data: the lists and numbers that only tools, the Blender kit and the checks read (the rest of the data is in data/*.json).
 *
 * Read by tools/balance.js, tools/ship-rules.js, tools/check/, art/ (art/kit.py `gdd('art.palette')`), design/story-data.js, board.html (roadmap) and
 * questions.html (openQuestions); design/gdd.html shows roadmap and openQuestions. The design text is docs/design/*.md (design/gdd.html draws it).
 * Numbers and lists live HERE; when you change one, run node tools/balance.js.
 *
 * Conventions
 *  - Ships are classes with a fixed inner grid, laser slots and engine slots (see `ships`). Ship faces UP.
 *  - Looks are only paint / shape. They never change the grid.
 *  - Module outputs are M1 values; marks[].mult scales them (a module with `factors`, the Thruster, has its own number per mark instead).
 *  - Rules that use these numbers: tools/ship-rules.js (code) and docs/design/01-ship.md (text).
 *  - Pictures: low poly 3D models (art below, docs/design/06-art-style.md).
 */
window.GDD = {
  // The feature plugins (docs/architecture.md): tools/check/data.js checks that every folder in game/Assets/_Game/Features has its line here.
  tech: {
    // Feature plugins, one folder each in game/Assets/_Game/Features/. Remove the folder and its two feature-list lines and the game still runs.
    features: [
      { id: "flight",     deps: [],                    milestone: "M1", desc: "Thrust, turn, camera follow" },
      { id: "intro",      deps: [],                    milestone: "M1", desc: "The intro film (data/intro.json): on a device's first new game seven one-line shots of the game's own models play over everything, the clock standing still; a tap skips it; noted on the device, not in the save" },
      { id: "rim",        deps: ["sol", "combat"],     milestone: "M2", desc: "The soft border of a system: past its circle nothing stops the ship, stray asteroids fall on it (hits through the shield and hull, a share of the ship's points that grows with the time and the distance out; needs Sol for the circle and Combat for the damage: without Combat the rocks fall harmlessly), a warning and a drifting field in the View (data/rim.json)" },
      { id: "books",      deps: [],                    milestone: "M7", desc: "Pieces of alien books (data/books.json): old wrecks of a race that come back after an hour, one archive a system, 2 for each of its ships destroyed; with 100 the lab has the language's book" },
      { id: "icefield",   deps: [],                    milestone: "M6", desc: "A closed thin ring of ice rocks round the star of a system (data/icefields.json, keyed by the system): a ship that touches one is slowed to a share of its top speed, the player's and the pilots' alike; no ore, nothing to pick up; the Narrows has one, Sol none. Made from the data alone, no entity" },
      { id: "systemrules", deps: ["flight", "combat"],   milestone: "M6", desc: "The rules of whole systems (data/systemrules.json; which system: starmap.json): heat slows the player's top speed, radiation drains its shield and stops the recharge, dark makes enemies see it and follow it less far; a system without a rule is untouched" },
      { id: "webs",       deps: ["sol"],              milestone: "M8", desc: "The webs of the Wenna round rich rocks (data/webs.json): a ship inside flies slower, theirs do not; and the web a Web Spinner spins round the player's ship, which holds enemies" },
      { id: "lairs",      deps: ["combat"],            milestone: "M6", desc: "The lairs of the named bosses (data/lairs.json, keyed by the system, and lairtuning.json): Oru with his raiders in a mine field, the Quiet One silent in a storm where no shield recharges, her drones; a boss is back an hour of real time after its death, with the same loot" },
      { id: "hush",       deps: ["combat"],            milestone: "M9", desc: "Burned-out stars and the Hush (data/hush.json, keyed by the system, and hushtuning.json): on a timer the star nearest to the player wakes, warns, sends out a swarm that looks for the ship and takes it back; a ripple in the dark shows where one moves" },
      { id: "sol",        deps: [],                    milestone: "M1", desc: "The start system from data: Earth Station, the Sun, Earth, the Moon and the planets behind where they are today, friendly Earth pilots with call signs and ranks, traffic that docks and leaves (data/systems.json, pilotflight.json, crews.json, callsigns.json, zones.json, sun.json)" },
      { id: "hud",        deps: [],                    milestone: "M1", desc: "The in-flight GUI, View only: status, map, menu row and screen frames; each feature puts its part on it (HudSlots), so none is known to it" },
      { id: "power",      deps: [],                    milestone: "M1", desc: "Built-in power, generators, batteries" },
      { id: "mining",     deps: ["flight"],            milestone: "M2", desc: "Ore rocks: click, fly there, pick up into the cargo (the pickup itself is Core: wrecks use it too)" },
      { id: "cargo",      deps: [],                    milestone: "M2", desc: "Inventory & holds" },
      { id: "fit",        deps: [],                    milestone: "M3", desc: "Inner grid, laser slots, engine slots, shared modules: place, swap, move, take out; the ship's numbers follow (first slice: the Nano)" },
      { id: "trade",      deps: [],                    milestone: "M4", desc: "Over a station: sell the cargo for Lode, buy the shop's modules (first slice: Earth Station, tier 1)" },
      { id: "stations",   deps: ["cargo"],             milestone: "M4", desc: "Docking, market, shipyard" },
      { id: "garage",     deps: [],                    milestone: "M4", desc: "Own several ships (one per class), board another at a station, buy a new class for its price (data/ships.json) and repair a lost one for 10% (data/garage.json)" },
      { id: "paints",     deps: [],                    milestone: "M4", desc: "Paints (data/paints.json): bought at a station for Lode, owned for all ships, put on the ship flown (a row on the Garage screen); recolours the outside paint channels 1 and 2 and darkens the first colour onto the roof. The two side-thread paints wait for the thread's last mission" },
      { id: "levels",     deps: [],                    milestone: "M4", desc: "XP from what the player does (data/xp.json), levels, ranks as star classes (data/ranks.json), the level-up popup; later they unlock ships and modules" },
      { id: "missions",   deps: [],                    milestone: "M1", desc: "Main missions one after another and Earth's contracts: collect, deliver and hunt; handed in at a station from the cargo (first slice: Night shift and Iron contracts at Earth Station); the Active tab shows a 3D holo table with a hologram of where the order leads" },
      { id: "zones",      deps: [],                    milestone: "M5", desc: "Haven / Frontier / Badlands / Void rules" },
      { id: "npc",        deps: ["flight", "zones"],   milestone: "M5", desc: "Enemies, AI states" },
      { id: "pilots",     deps: ["npc", "stations"],   milestone: "M5", desc: "NPC pilots who live like players, shared kills, chat" },
      { id: "combat",     deps: ["flight"],            milestone: "M2", desc: "Focus, lasers, shields, HP, anger, wrecks and their salvage, ship loss (first slice: Earth pilots)" },
      { id: "respawn",    deps: ["stations"],          milestone: "M5", desc: "Ship loss, cargo loss, free Nano" },
      { id: "map",        deps: [],                    milestone: "M1", desc: "The star map and the Map screen (View): the galaxies and their systems as a glowing shape with jump links, a card for each system, the system you are in, the four galaxies; travel is M6 (data/galaxies.json, starmap.json, maptuning.json)" },
      { id: "universe",   deps: ["power"],             milestone: "M6", desc: "Hex star systems, galaxies, edge jumps, black holes, map" },
      { id: "cloudsave",  deps: [],                    milestone: "M6", desc: "The device save copied to the server (the guest save, or the account save while signed in; the newer copy wins, silently) and the Account screen" },
      { id: "lab",        deps: [],                    milestone: "M1", desc: "Gas collectors, fuel cells and module parts, research; offline up to 8 h (first slice: the whole lab)" },
      { id: "robot",      deps: ["fit", "mining", "skills"], milestone: "M7", desc: "The big Mining skill's module (data/robot.json): a robot that flies to the rocks near the ship and empties them into the hold through Core's Pickups" },
      { id: "cloak",      deps: ["fit", "combat", "lab", "skills"], milestone: "M7", desc: "The big Combat skill's module (data/cloak.json): 30 s unseen for 20 xenon from the lab, the ship's own beam ends it; who is hidden is Core's Cloaked, which Combat obeys. Also the Oolm Drift Sac: a ship that lies still is hidden until it moves" },
      { id: "bell",       deps: ["fit"],               milestone: "M9", desc: "The Umbra's module (data/bell.json): a key rings it, the engines of enemies near the ship are dead for 3 s, then it rests for 20 s; bosses are too big for it" },
      { id: "keys",       deps: ["combat", "trade"],   milestone: "M9", desc: "The keys of a fight (data/keys.json): stronger shots, leech shots and shield cells bought at stations as charges, the player's own order; each key orders what it does by a command and pays when its event answers" },
      { id: "skills",     deps: ["levels"],            milestone: "M7", desc: "The skill honeycomb in the lab (data/skills.json): a point a level, boss and mission; a skill needs a learned neighbour of its colour; six big skills; what they change is Core's Perks" },
      { id: "species",    deps: ["npc", "universe"],   milestone: "M8", desc: "Alien species, their stations, ships, modules, fonts" },
      { id: "story",      deps: ["missions"],          milestone: "M7", desc: "Story missions, the Sunlighter base, paints" },
      { id: "achievements", deps: [],                  milestone: "M1", desc: "Pictures for the player, no effect in the game: counters fed by the events data/achcounts.json names, goals, the wall of shift tags, a popup, saved in the save" },
      { id: "daily",      deps: [],                    milestone: "M1", desc: "The daily reward (data/daily.json): Antimatter that rises each calendar day of the player's own clock to day 7, taken from a small panel; the View sends the day, the Sim keeps the streak (a save field); waits until the first main mission is done" },
      { id: "jump",       deps: ["sol", "map", "lab"], milestone: "M6", desc: "The jump drive (data/jump.json): in the outer ring of a system a 60° arc faces each neighbour of the star map that can be flown; press Jump, charge 10 s (a hit, leaving the arc or a second press cancels), one fuel cell, and the game is saved and built again in the next system, in its arc that faces back. The drive is the pilot's (a save field); the Debug menu gives it until Past Mars does" },
      { id: "guide",      deps: [],                    milestone: "M1", desc: "The cheat sheet (data/guide.json): short pages with a large picture that say what is what; opened from Settings and by the ? key of the title bars, at the page that fits the screen; what the pilot has not met yet is ???" },
      { id: "settings",   deps: [],                    milestone: "M1", desc: "The gear screen: Graphics (anti-aliasing, quality, GUI scale) and the sections other features and the Debug plugin add (Achievements, Sound, Account, Debug)" },
      { id: "sound",      deps: ["settings"],          milestone: "M7", desc: "The music and every sound (data/sounds.json, soundtuning.json): it plays by the names of the Sim's events; a master and three volumes in Settings, kept in the save; files made by art/sound/sounds.js" },
    ],
  },

  // Size of a rock model (art/rocks.py): grid cells across at richness x1; a rock is rockSize × rich (3 at x1.5, 4 at x2). A Micro is 3 cells long.
  spaceView: { rockSize: 2 },

  // Module levels M1–M4: data/marks.json (GDD.marks). Modules with grows:true (shield, generator, cargo) get bigger: they use `size` and `grow`.
  // All others stay 1×1 and use `mult`, except a module that lists its own `factors` (one number per mark, first 1, never falling: the Thruster, 1 / 1.2 / 1.4 / 1.7). Power use = module use × cells. price multiplies the M1 price. parts = module parts from the lab, paid on top of Lode and needs.

  // Ship classes: data/ships.json (the game reads it; tools/data.js copies it into data.gen.js, merged below as GDD.ships).
  // Inner space = floors × (w × h) cells. engines = total engine slots, split evenly over the floors, always under the bottom row.
  // level = needed to buy it (not to get a lost one back). outer = laser slots. mass = what the engines move: a ship's speed (px per second on Full HD) is its fitted thrust ÷ mass, so a class has no speed of its own and no engine means no flight (docs/design/01-ship.md → Engines).

  // Paints for all your ships: data/paints.json (price = bought at a station, only = the one station, or the one galaxy, that sells it, from = the side thread whose last mission gives it; GDD.paints).

  // shipRules: hullRepair, laserRange, enemyForgets, shieldPause, combatSeconds (data/combat.json), loot.asteroid (data/mining.json perRock), corePower, coreEnergy, minPower (data/fit.json),
  // resourceValue (data/trade.json), xp (data/levels.json perLevel + data/xp.json) and start (data/start.json) are merged in at the end of this file.
  shipRules: {
    lostShare: 0.1,                          // a destroyed ship comes back for 10% of its price
    // Contracts. Each kind suits one ship role: collect = speed ships, deliver = transporters, hunt = fighters.
    contracts: { collect: 1.2,               // × the normal selling price (deliver: data/contracts.json "deliver" → rate, Lode per piece and jump; tools/balance.js --deliver)
      hunt: 0.7 },                           // Lode a Hunt contract pays per point of hull and cover of an enemy, on top of what its wreck holds (data/contracts.json "hunt")
  },

  // Module kinds and their colours: data/categories.json (GDD.categories).
  // modules: data/modules.json. slot: inner (grid cells, may be rotated) | outer (laser slot) | engine. use = power per second and cell.
  // needs = raw resources paid on top of Lode, per level. Nothing is mandatory: any mix of modules, or none, still flies.

  // resources: data/resources.json. Ore is sold for Lode or paid for M3 and M4 modules. Salvage is kept apart from cargo, never lost and never sold: it only pays for modules.
  // src: asteroid (rocks in space) | salvage (sucked out of destroyed ships) | drop (alien drops, like salvage); look = the rock model of a mineral.

  stars: [
    { id: "yellow", name: "Yellow star", color: "#ffe28a" },
    { id: "red",    name: "Red dwarf",   color: "#ff7a5a" },
    { id: "blue",   name: "Blue giant",  color: "#9fd2ff" },
    { id: "white",  name: "White dwarf", color: "#f4f6ff" },
    { id: "pulsar", name: "Pulsar",      color: "#c9e6ff" },
    { id: "brown",  name: "Brown dwarf", color: "#8a4a3a" },
  ],

  // The zones (haven, frontier, badlands, void): data/zones.json (GDD.zones).

  // like = fights like this ship class (for ships the player cannot buy).
  // loot (data/loot.json, put back into each ship below as GDD.factions[].ships[].loot = { resource: [from, to] }) = what a destroyed ship always gives: 1–3 pieces from small and mid ships, 10–15 from big ones and bosses. Tier 5 only from bosses.
  factions: [
    { id: "pilots",  name: "Earth pilots",      stance: "pilot",     zone: "frontier",
      pal: { hull: "#5a5650", stripe: "#b8782e" }, note: "Miners and haulers from Earth. They never start a fight; shoot one and only that ship fights back, and its wreck gives Scrap (data/loot.json).",
      ships: [
        { id: "micro" },
        { id: "midt" },
        { id: "maxt" },
      ] },
    { id: "raiders", name: "The Wakeful",       stance: "hostile",   zone: "badlands",
      pal: { hull: "#3e2c28", stripe: "#a83a2c" }, note: "Miners who left the companies and took the ships. They never dock again.",
      ships: [
        { id: "mili" },
        { id: "bigs" },
        { id: "maxf", boss: true },
      ] },
    { id: "hush",    name: "The Hush",          stance: "hostile",   zone: "void",
      pal: { hull: "#33283f", stripe: "#e04fc0" }, note: "Life in dark matter. It comes out around burned-out stars.",
      ships: [
        { id: "drone", like: "nano" },
        { id: "hive", like: "max", boss: true },
      ] },
  ],

  universe: {
    // The galaxies (data/galaxies.json) and the star systems (data/starmap.json) moved to data/ when the Map screen needed them (docs/design/03-universe-zones.md → Map); GDD.universe.galaxies / .systems are put back below.
    // enemies = how strong they are there (x HP and damage), never depends on the player. stationAway = px from the rocks to a station, jumps included.
    // Star systems: one hexagon each (pointy top, axial hex = [q, r]: q right, r down-right), placed by hand. The seed only places ores and enemies.
    // Each side of a system leads to the neighbour on that side (an edge jump); a side with no neighbour is the galaxy's edge.
    // own = who owns it; rich = how much a rock gives (x1 arm end, x1.5 arm middle, x2 next to the black hole); hole = this system's black hole and when it opens; rule = what the whole system does (data/systemrules.json).
    // What a system's rule does (systems[].rule): data/systemrules.json. The star itself is only a picture: it never blocks or affects the ship.
    // The start, our real Solar System (planets, au = real distance from the Sun, and the play layout): data/systems.json, merged as GDD.systems.
  },

  // Alien species. art: the 3D models' colours, palette names (art.palette): hull dark to light, then the glow; hull and accent are the pictures' and the GUI's.
  // Alien species. ships: scout, worker, warship, carrier, boss (3D models later). drop = resource id. Modules: 2 each for now, paid with Lode and their drop.
  species: [
    { id: "krett", name: "Krett", galaxy: "ember",  grown: false, accent: "#8ce0c8", hull: ["#16222a", "#2c4450", "#4a6c78"], art: ["ink", "navy", "teal", "mint"], look: "Triangles and blades of pale crystal", learn: "One pack calls the next", drop: "teeth", modules: ["Shard Laser: shots split in two", "Prism Plate: sends a fifth of laser damage back"] },
    { id: "wenna", name: "Wenna", galaxy: "ember",  grown: true,  accent: "#d8b0f0", hull: ["#262434", "#433e5a", "#686284"], art: ["violet", "violet_light", "rock", "lilac"], look: "Threads and webs spun between rocks", learn: "Webs slow you near rich rocks", drop: "silk", modules: ["Silk Cargo: holds twice as much as Cargo of its size", "Web Spinner: enemies near you fly at half speed"] },
    { id: "oolm",  name: "Oolm",  galaxy: "shroud", grown: true,  accent: "#c8d47a", hull: ["#1c2a1c", "#36502e", "#5c7c44"], art: ["black", "moss", "olive", "warm"], look: "Soft jellies that pulse and split", learn: "Turn your lights off and they drift past", drop: "gel", modules: ["Lightless Drive: always on, enemies see you at half the distance", "Budding Bot: repairs HP slowly, even in combat"] },
    { id: "tesk",  name: "Tesk",  galaxy: "shroud", grown: false, accent: "#a0c0ff", hull: ["#1c2230", "#343e54", "#56627c"], art: ["ink", "navy", "plate", "frost"], look: "Squares inside squares, turned on a corner", learn: "They write everything down; a toll on every jump into Tessar", drop: "glyphs", modules: ["Vault Cargo: survives your death", "Ledger: sell cargo anywhere for 70%"] },
    { id: "hush",  name: "The Hush", galaxy: "shroud", grown: null, accent: "#d070a0", hull: ["#140e1c", "#2a1f3a", "#463458"], look: "Other ships stuck together", learn: "Life in dark matter. Every species fears it", drop: "voidglass", modules: [] },
  ],

  // Planned (docs/design/09-world.md, Languages; starting values, measured later): a race's station trades only once you know its language: find `pieces` of its books, then research it for `minutes`
  // (data/labresearch.json still holds the old book and hours: it changes with the code). Pieces for: an old drifting wreck of the race (`perSystem` of them, each back after `backMinutes`), one of its ships destroyed,
  // the archive of a system (once), the race's mission (once). guess = what a normal player finds an hour among one race (half of it where two races share a system).
  languages: {
    pieces: 100, minutes: 10,
    wreck: { pieces: 5, perSystem: 4, backMinutes: 60 }, ship: { pieces: 2 }, archive: { pieces: 10 },
    mission: { pieces: 20, krett: "The other side", wenna: "Slowly, in Wehla", oolm: "Out of the dark", tesk: "A book for the lab" },
    guess: { wrecks: 3, ships: 3 },
  },

  // Candidate races kept by the user (docs/design/13-races.md): not placed in the world yet. One shape rule each, three ships (scout, worker, warship: art/race_<id>.py).
  // hull = three greys of the race, dark to light; accent = its only light. Same fields as species[] where they overlap.
  races: [
    { id: "merrow", name: "Merrow", evolved: "Ocean world: they swim, so everything flies like a ray", look: "Manta wings: flat diamond wings with a ridge spine and a whip tail", hull: ["#0f2430", "#1b4256", "#2f6c82"], art: ["ink", "navy", "ocean", "amber"], accent: "#ff8a5c" },
    { id: "ossa", name: "Ossa", evolved: "Hard-skeleton life: the bones are on the outside", look: "Bone: a spine of vertebrae, curved rib cages, a jaw prow with teeth", hull: ["#262420", "#6b665a", "#b8b2a0"], art: ["iron", "rock", "pale", "red"], accent: "#ff5a5a" },
    { id: "torin", name: "Torin", evolved: "Magnetic life in a gas giant belt: they live on field lines", look: "Rings and coils: toroids, crossed hoops, a rod through the middle", hull: ["#1e2024", "#3c424a", "#707a86"], art: ["iron", "hull", "metal", "lilac"], accent: "#c05aff" },
    { id: "umbra", name: "Umbra", evolved: "Cave dwellers who see with sound", look: "Ears and horns: parabolic dishes, horns and fans round a narrow body", hull: ["#0e1020", "#1c2040", "#2c3466"], art: ["black", "navy", "violet_light", "white"], accent: "#e0e8ff" },
    { id: "myriad", name: "Myriad", evolved: "Swarm intelligence: no ship, only a thousand shards that agree", look: "Swarm: dozens of small identical tetra shards flying as one shape", hull: ["#202020", "#484848", "#8c8c8c"], art: ["iron", "plate", "steel", "green"], accent: "#5aff5a" },
    { id: "sparr", name: "Sparr", evolved: "Zero-gravity web spinners: all structure, no walls", look: "Trusses: open triangle frames with pods hung at the nodes", hull: ["#1c1c1c", "#4a3a2a", "#8a6a4a"], art: ["black", "umber", "sand", "amber"], accent: "#ffcc00" },
  ],
  // The skill honeycomb lives in data/skills.json, skillbranches.json, skillstats.json and skilltuning.json. Points in a year: 45 levels, 8 bosses, 5 named bounties and 8 missions (the last of each chapter (4) and
  // side thread (3), and the Night shift chain) = 66, the whole tree; skilltuning.json lists the givers that are built. No XP or Antimatter skills (they would break the year plan).
  // Named bosses: 2 per galaxy, each with its own name, picture and loot (a built one: data/lairs.json, foes.json, loot.json). of = faction or species, at = system of its lair.
  // fight = the plan of one that is not built yet (it moves to data/ then; tools/balance.js checks it): hull, own = its second bar (a shield, or what its species has instead), dps, heal = what it wins back in a usual fight,
  // helpers = what stands or flies round it and must be shot too (count: in the whole fight, atOnce: as many shoot together, each with hull and dps); loot = pieces, the same every time.
  bosses: [
    { id: "oru",   name: "Oru",           of: "raiders", ship: "maxf", at: "fence", lair: "oru" },
    { id: "quiet", name: "The Quiet One", of: "hush", ship: "hush_boss", at: "fence", lair: "quiet" },
    { id: "krett", name: "Akkra",         of: "krett", ship: "krett_boss", at: "trikk", lair: "akkra" },
    { id: "wenna", name: "Lissa",         of: "wenna", ship: "wenna_boss", at: "wehla", lair: "lissa" },
    { id: "oolm",  name: "Ullo",          of: "oolm", ship: "oolm_boss", at: "lohun", lair: "ullo" },
    { id: "tesk",  name: "The Auditor",   of: "tesk", ship: "tesk_boss", at: "setik", lair: "auditor" },
    { id: "hive",  name: "The Hive",      of: "hush", ship: "hush_boss", at: "hollow", lair: "hive" },
    { id: "hush2", name: "",              of: "hush",                  at: "halo" },
  ],

  // The lab (docs/design/10-lab.md) lives in data/labgases.json, labmachines.json, labrecipes.json, labresearch.json and labtuning.json; GDD.lab is built from them at the end of this file.


  // NPC pilots, only in the Milky Way (docs/design/03-universe-zones.md). frontier: Sol's friendly pilots, alone and with its traffic (data/systems.json cast).
  pilots: { perZone: { haven: [6, 10], frontier: [10, 22], badlands: [1, 2], void: [0, 0] }, lootSeconds: 10, xp: "share of damage" },

  // The look of the 3D models (rules: docs/design/06-art-style.md -> Palette). The Blender kit (art/kit.py) builds its materials from these lists.
  // palette: the 32 colours every model takes its colours from, named by colour, never by use; nothing else may appear on a model.
  // material: [palette colour, glow, metal, roughness, alpha]; glow 0 = none, metal 0 and roughness 0.7 when left out. Flat colours only, no textures.
  // The material names stay: the game recolours some by name (paint_1, paint_2, vein, level_1..4, laser_glow, sun*: docs/design/11-models.md).
  art: {
    palette: {
      black: "#0b0c0e", ink: "#161c24", iron: "#2b2e33", hull: "#383c43", plate: "#4a4f57", metal: "#6c7077", steel: "#8b8f95", pale: "#c3c8cf", white: "#ffffff",
      rock: "#5e5a62", umber: "#5e4c3e", sand: "#7d6a54", dune: "#988468",
      rust: "#b0602c", rust_dark: "#7e4422", yellow: "#c8962c", navy: "#1a3756", ocean: "#2a5078", teal: "#3c7270", moss: "#37603f", olive: "#5f7348",
      violet: "#33283f", violet_light: "#4a3a5c",
      amber: "#ffb04a", warm: "#ffcf86", red: "#ff5a4a", green: "#5fe08a", cyan: "#6fd4f4", mint: "#8be1c8", frost: "#a0c0ff", pink: "#e04fc0", lilac: "#c49cf8",
    },
    materials: {
      paint:  { note: "Three paint channels: base (the dark hull and roof; a player's paint gives the roof a dark shade of its colour), 1 (big panels = a look's colour), 2 (small accents = a look's accent). _dark = sides and undersides, worked out in the game (30% toward #20242e). paint_main/accent: the old models until they are rebuilt",
        paint_base: ["hull"], paint_base_dark: ["iron"], paint_1: ["plate"], paint_1_dark: ["hull"], paint_2: ["rust"], paint_2_dark: ["rust_dark"],
        paint_main: ["plate"], paint_main_dark: ["hull"], paint_accent: ["rust"], paint_accent_light: ["rust"], paint_accent_dark: ["rust_dark"] },
      crew:   { note: "Earth Mining, the company of the passive human NPCs (art/specs/crew_*.md): khaki panels and hazard-yellow bands instead of the player's paint channels",
        crew_1: ["sand"], crew_1_dark: ["umber"], crew_2: ["yellow"] },
      metal:  { note: "Gunmetal: the frame, plates, pipes and vents of everything",
        metal: ["metal", 0, 0, .6], metal_light: ["steel", 0, 0, .6], metal_mid: ["plate", 0, 0, .65], metal_dark: ["iron"], metal_black: ["black"], hazard: ["yellow"],
        hull_light: ["pale"], hull_mid: ["steel"], hull_dark: ["plate"] },
      glow:   { note: "The only things that shine: engines, lasers, ore, shields and a few lamps. window_glass is the ships' crew windows: dark, glossy, never lit, never blue (user, 2026-12-13)",
        engine_glow: ["cyan", 3], laser_glow: ["red", 4], vein: ["white", 2.5], vein_hot: ["white", 3.5], vein_dark: ["steel", 1.2], shield_glow: ["cyan", 1.3], core_glow: ["cyan", 1.6], screen: ["cyan", 1],
        glass: ["ocean", .2, 0, .15], glass_dark: ["navy", .1, 0, .15], window_glass: ["ink", 0, .6, .2], lamp: ["green", 2], lamp_y: ["amber", 1.6], lamp_r: ["red", 1.6], lamp_g: ["green", 1.2], lamp_b: ["cyan", 1.2],
        window: ["warm", .9], window_cool: ["cyan", .8], light_orange: ["amber", 2.5], light_blue: ["cyan", 2.5], light_red: ["red", 2.5], salvage_glow: ["warm", 2.5] },
      module: { note: "Category colours of modules, darkened so they sit in the metal",
        mod_defense: ["ocean"], mod_power: ["yellow"], mod_power_glow: ["amber", 2], mod_cargo: ["olive"], mod_boost: ["violet_light"], mod_boost_glow: ["lilac", 1.6], mod_laser: ["rust_dark"], mod_engine: ["teal"] },
      station: { note: "Stations: concrete grey, rust trim, dark runways",
        station_white: ["metal"], station_grey: ["plate"], station_dark: ["iron"], solar: ["navy", 0, .4, .35], trim_orange: ["rust"], runway: ["ink"],
        station_hull: ["hull"], station_window: ["warm", 2.4], solar_dark: ["ink", 0, .7, .2], // Earth Station (night look): roofs and tunnels, lit windows, glossy near-black solar
        air_skin: ["white", .3, 0, .95], air_lit: ["white", .7, 0, .95], court_blue: ["ocean", 1, 0, .9], court_green: ["moss", 1, 0, .9], court_line: ["white", .6, 0, .9] }, // its two sports halls: the skin held up by air, the lit one, the tennis courts
      inside: { note: "Inside a ship: dark deck, the module grid as plates. Furniture is light grey on dark frames with thin cyan glowing edges and a few yellow accents (the user's reference); fixed colours, never the paint",
        deck_plate: ["iron"], furn_light: ["pale"], furn_mid: ["steel"], furn_dark: ["hull"], furn_yellow: ["yellow"], trim_glow: ["cyan", 2.4], trim_yellow: ["amber", 1.6],
        deck: ["ink"], tile: ["hull"], tile_edge: ["plate"], tile_engine: ["navy"] },
      lab:    { note: "The Lab screen's room (art/specs/lab.md): steel and grating of the gas bay, fabric, see-through glass; the liquids and gas lamps are white here and the game tints them per gas (data/labgases.json)",
        lab_steel: ["plate", 0, .35, .45], lab_grate: ["iron", 0, .15, .65], lab_copper: ["rust", 0, .85, .32],
        lab_fabric: ["teal", 0, 0, .95], lab_fabric_rust: ["rust_dark", 0, 0, .95], lab_leaf: ["moss", 0, 0, .8],
        lab_glass: ["frost", 0, 0, .04, .12], lab_glass_tint: ["ocean", 0, 0, .05, .28], lab_bubble: ["white", 2.5],
        lab_specimen: ["mint", 1.1, 0, .1, .42], lab_creature: ["pink", 1.4], lab_liquid: ["white", 1.8, 0, .1, .7], lab_liquid_top: ["white", 2.6, 0, .1, .9], lab_gas_lit: ["white", 3] },
      rock:   { note: "Rocks and wrecks; the vein colour is set per mineral in the game",
        rock: ["rock"], rock_dark: ["hull"], rock_light: ["metal"], rock_plain: ["rock"], rock_plain_dark: ["hull"], wreck: ["iron"], wreck_burn: ["red", 1.8] },
      ore:    { note: "Rocks drawn for their ore: the game swaps each for the shader material of the same name (Editor/MaterialSetup.cs); these colours are for Blender",
        basalt: ["hull"], ore_lava: ["red", 1], ore_copper: ["rust", 0, .85, .32], ore_comb: ["umber", 0, .6, .6], ore_ice: ["cyan", .3, 0, .15], ore_void: ["violet", .2, 0, .1], ore_glass: ["black", 0, 0, .1], ore_core: ["green", 2], ore_quartz: ["pink", .35, 0, .2], ore_rutile: ["pale", .15, .85, .3] },
      hush:   { note: "The Hush: dark violet bodies, one pink glow",
        hush_body: ["violet"], hush_dark: ["black"], hush_light: ["violet_light"], hush_glow: ["pink", 2.4] },
      sunlighter: { note: "The Sunlighter base: pale weathered stone, one cold white line of light",
        sl_stone: ["steel"], sl_stone_light: ["pale"], sl_stone_dark: ["rock"], sl_glow: ["white", 3] },
      hole:   { note: "A black hole: the black ball and its glowing disc, hot inside",
        hole: ["black", 0, 0, 1], hole_ring: ["white", 4], hole_disc_1: ["warm", 1.6], hole_disc_2: ["rust", 1.1], hole_disc_3: ["rust_dark", .8] },
      planet: { note: "Planets and suns, muted so they stay background",
        sand_1: ["dune"], sand_2: ["sand"], sand_3: ["umber"], sand_4: ["dune"], ring_1: ["sand"], ring_2: ["umber"], ring_3: ["dune"],
        ocean: ["ocean"], ocean_deep: ["navy"], ocean_shallow: ["ocean"], land: ["moss"], land_dark: ["moss"], land_dry: ["dune"], land_high: ["sand"], ice: ["pale"], cloud: ["white", 0, 0, .9, .35],
        moon_1: ["rock"], moon_2: ["plate"], moon_3: ["metal"], mars_1: ["rust_dark"], mars_2: ["rust_dark"], mars_3: ["sand"], mars_ice: ["pale"],
        sun: ["warm", 3], sun_hot: ["warm", 3.5], sun_dark: ["amber", 2.6],
        star_crust: ["black"], star_crust_light: ["iron"], star_crack: ["rust_dark", 1.3], star_ember: ["rust", 1.6] }, // a burned-out star of the Hollow: the game raises the cracks before a swarm
    },
    // Most triangles one model may have (measured on the prototype, rounded up).
    budget: [
      { what: "Nano, Micro, Mili, Mid Speed", tris: 2600 }, { what: "Mid Transporter, Big Speed", tris: 3500 },
      { what: "Big Transporter, Max, Max Speed", tris: 4500 }, { what: "Max Fighter, Max Transporter", tris: 2500, note: "new style: the whole ship with every gun and thruster" },
      { id: "detail", what: "Detail layer of a ship (new style; drawn on the player's ship only)", tris: 6000 },
      { id: "floor", what: "One floor inside a ship (player's ship only, one at a time, zoomed in on the fit screen)", tris: 15000 }, { id: "lab", what: "The lab (same on every ship)", tris: 1500 }, { id: "labroom", what: "The Lab screen's room, every collector at its biggest level (a gas stack is one level shown at a time)", tris: 26000 },
      { id: "station", what: "Station (every maker), Sunlighter base", tris: 25000 }, { id: "module", what: "Module (every size)", tris: 800 }, { id: "gun", what: "Gun, thruster nozzles", tris: 300 }, { id: "engine", what: "Engine inside the hull (drawn only in Fit)", tris: 900 },
      { id: "rock", what: "Rock with ore", tris: 900 }, { id: "small", what: "Plain rock, ore piece, salvage, drop", tris: 100 }, { id: "wreck", what: "Wreck (all its chunks)", tris: 3000 }, { id: "cell", what: "Fuel cell", tris: 900 }, { id: "mine", what: "A mine of a boss's lair", tris: 600 },
      { id: "alien_s", what: "Alien or Hush scout, worker", tris: 1500 }, { id: "alien_m", what: "Alien or Hush warship, carrier", tris: 3000 }, { id: "alien_boss", what: "Alien or Hush boss", tris: 5000 },
      { id: "hole", what: "Black hole", tris: 1500 }, { id: "ringed", what: "Ringed planet", tris: 2000 }, { id: "planet", what: "Planet, sun, moon (Earth, a whole ball with real coasts, needs most)", tris: 3000 }, { id: "globe", what: "A planet that fills a picture (the Earth in Trade)", tris: 10000 },
      { id: "place", what: "A station screen's room (Garage, Trade, Achievements), shown alone", tris: 30000 }, { id: "robot", what: "Repair robot (arm, drone)", tris: 2500 }, { id: "table", what: "The Missions screen's projector table, shown alone", tris: 8000 },
      { id: "crew", what: "Human NPC ship of another company (hull, its mounts and engine slots; no floors, no detail layer)", tris: 2600 },
    ],
    // Ship models at real size (docs/design/06-art-style.md -> Ship model recipe). Metres; a ship's width is its short edge.
    // cell = one grid cell, the same in every ship (a module is the same machine everywhere), so a ship's size comes from its plan. lab = the room every ship has [across, along].
    scale: { cell: 7.27, person: 1.8, floor: 5, door: 2.4, window: 1.2, wall: 1, lab: [16, 9] },
    // Lamps: a light_<kind>_<n> anchor in a model (in a ship floor 3.5 m above the deck; lamp = a small work lamp, gas = a glow at a lab tank, tinted by the game); kinds, colours and ranges: data/lights.json.
    camera: { fov: 40, height: 68, back: 30 }, // perspective; height and back in grid cells from the ship, looks at the ship. About 24° off straight down
    // Every model besides the human ships (docs/design/11-models.md). One model per kind. size = [smallest, largest] cells across;
    // budget = an id in art.budget. The Blender catalog (art/catalog.py) checks every model against both.
    models: [
      { id: "module",   family: "gear",     kinds: ["shield", "generator", "cargo", "repair", "pickup", "cloak", "robot", "prism", "spinner", "silkcargo", "lightless", "budding", "vault", "ledger", "echo", "drift", "muffler", "bell"], size: [0.9, 3],  budget: "module", note: "one per size of marks[].size, and M4 its own (_2x2_m4); lamps show the level" },
      { id: "gun",      family: "gear",     kinds: ["laser", "shard"],                     size: [1.4, 1.8], budget: "gun", note: "turns round its origin; reaches 1.2 cells at most" },
      { id: "miner",    family: "gear",     kinds: ["robot_miner"],                        size: [1, 1.6],   budget: "gun", note: "the mining robot in flight; its bay in the ship is module_robot" },
      { id: "thruster", family: "gear",     kinds: ["thruster"],                           size: [1.2, 1.35], budget: "engine", note: "the machine behind the wall, one per mark, reaching the stern wall" },
      { id: "nozzle",   family: "gear",     kinds: ["nozzles"],                            size: [3, 3.5],   budget: "gun", note: "the four outer nozzles side by side; the game takes each from parts.glb" },
      { id: "ore",      family: "ores",     kinds: ["boulder", "nodule", "tree", "rose", "star", "comb", "ice", "knives", "eye", "burst"], size: [2, 4], budget: "rock", note: "× 3 sizes: rockSize × universe.systems[].rich, one look for one ore; shader materials (Editor/MaterialSetup.cs)" },
      { id: "stone",    family: "rocks",    kinds: ["a", "b", "c"],                        size: [1, 6],     budget: "small" },
      { id: "piece",    family: "rocks",    kinds: ["ore"],                                size: [0.2, 0.4], budget: "small" },
      { id: "wreck",    family: "loot",     kinds: ["fresh", "old"],                       size: [2, 20],    budget: "wreck", note: "cut from any ship model" },
      { id: "salvage",  family: "loot",     kinds: ["crate"],                              size: [0.3, 0.5], budget: "small" },
      { id: "modpart",  family: "loot",     kinds: ["module_part"],                        size: [0.3, 0.5], budget: "small" },
      { id: "mine",     family: "loot",     kinds: ["raider"],                             size: [1.4, 2],   budget: "mine", note: "goes off when a ship is near (bosses: Oru)" },
      { id: "fuel",     family: "loot",     kinds: ["cell"],                               size: [0.9, 1.3], budget: "cell", note: "its ball is drawn by the game with a moving shader" },
      { id: "drop",     family: "loot",     kinds: ["teeth", "silk", "gel", "glyphs"],     size: [0.3, 0.5], budget: "small" },
      { id: "station",  family: "stations", kinds: ["sunflower", "town", "mast", "gate", "snail", "disc", "rings", "piers"],    size: [100, 160], budget: "station", note: "Earth Station (disc) is built at its game size, 105" },
      { id: "base",     family: "stations", kinds: ["sunlighter"],                         size: [190, 210], budget: "station" },
      { id: "sun",      family: "space",    kinds: ["star", "burnt"],                      size: [8, 13],    budget: "planet", note: "background, not to scale" },
      { id: "planet",   family: "space",    kinds: ["rocky", "terran", "gas", "moon"],     size: [2, 10],    budget: "planet", note: "background, not to scale" },
      { id: "ringed",   family: "space",    kinds: ["gas"],                                size: [8, 16],    budget: "ringed" },
      { id: "hole",     family: "space",    kinds: ["black"],                              size: [28, 32],   budget: "hole" },
      { id: "globe",    family: "space",    kinds: ["terran"],                            size: [2, 10],    budget: "globe", note: "a planet that fills a picture: a rounder ball with finer coasts" },
      { id: "ringwork", family: "space",    kinds: ["broken", "half", "whole"],            size: [76, 92],   budget: "planet", note: "built round a star: by the Sunlighters round the black hole of the Leaving (broken), by the Tesk round Tessar's star (half: not finished) and Setik's (whole)" },
      { id: "alien",    family: "aliens",   kinds: ["krett", "wenna", "oolm", "tesk", "hush"], roles: { scout: 4, worker: 7, warship: 12, carrier: 16, boss: 22 },
        budgets: { scout: "alien_s", worker: "alien_s", warship: "alien_m", carrier: "alien_m", boss: "alien_boss" }, note: "roles = cells long" },
      { id: "lab",      family: "lab",      kinds: [],                                      size: [2.4, 2.8], budget: "labroom", note: "the Lab screen's room (the Cellar) with every machine at each of its levels; the small lab inside each ship is the ship's own part" },
      { id: "torn",     family: "aliens",   kinds: ["oolm_piece"],                                          size: [4, 7],     budget: "alien_m", note: "what comes off a species boss and swims back" },
      { id: "nest",     family: "aliens",   kinds: ["krett_spire", "wenna_spinner"],                         size: [9, 13],    budget: "alien_m", note: "what stands round a species boss and must be broken" },
      { id: "astation", family: "aliens",   kinds: ["krett", "wenna", "oolm", "tesk"],     size: [140, 160], budget: "station" },
      // The kept candidate races (docs/design/13-races.md): scout, worker and warship are in art/race_<id>.py; these are the working fleet and the station.
      { id: "race",     family: "races",    kinds: ["merrow", "myriad", "ossa", "sparr", "torin", "umbra"], roles: { miner: 9, fighter: 8, transporter: 15, boss: 22 },
        budgets: { miner: "alien_m", fighter: "alien_m", transporter: "alien_m", boss: "alien_boss" }, note: "roles = cells long; every one has a hold and a place for passengers and a weapon of its race (never a laser)" },
      // Humans outside the player's company (decisions 2026-12-13): Earth Mining's own ships, roles = cells long (the classes they fly in Sol).
      { id: "crew",     family: "crew",     kinds: ["miner", "hauler", "patrol"], roles: { miner: 10.5, hauler: 7, patrol: 8 },
        budgets: { miner: "crew", hauler: "crew", patrol: "crew" }, note: "the human tech language in the company's livery (crew_1 khaki, crew_2 hazard yellow), never the player's paint" },
      // The rooms of the station screens and their robots (art/places.py): the Garage's Dry dock, the Trade's Crane line.
      { id: "place",    family: "places",   kinds: ["garage", "trade", "tags"],            size: [25, 85],   budget: "place", note: "metres in the code, cells in the file; the room faces the camera; the Trade's stars reach far to the sides" },
      { id: "robot",    family: "places",   kinds: ["arm", "drone"],                       size: [0.5, 4],   budget: "robot", note: "the arm: one object per joint" },
      { id: "table",    family: "places",   kinds: ["holo"],                                size: [2, 3],     budget: "table", note: "metres in the code, cells in the file; the game draws the hologram over its anchor" },
      { id: "rstation", family: "races",    kinds: ["merrow", "myriad", "ossa", "sparr", "torin", "umbra"], size: [140, 160], budget: "station" },
    ],
  },

  // Waiting for the user, answered on the Questions page (design/questions.html). rec = the recommended option.
  // When answered: apply it, log it in docs/decisions.md and delete it here.
  // kind "q" = one answer, 2-5 options, exactly one rec; kind "v" = variants, pick any, 2-20 options, at least one rec.
  // topic groups the page; info = the longer text behind "Read more" (paragraphs split by a blank line); round = which planning round asked it.
  // The page adds to every question: "You decide after research", "I don't know", "Explain better" and a free text field.
  openQuestions: [
    { id: "language-boards", topic: "Alien languages", kind: "q", round: 5, q: "What else waits for a race's language, besides its shop and market?",
      why: "Story missions come from Earth by relay, so they never wait.",
      options: [
        { a: "Its contracts and its Wanted board; story missions stay open", rec: true, info: "One rule: what the station itself writes, you must be able to read. The plan needs them only after the language." },
        { a: "Only the shop and the market", info: "Contracts and bounties show in their letters but can be taken." },
        { a: "Also the story missions at that race's places", info: "Slower: the mission that gives the first 20 pieces would have to move." },
      ] },
    { id: "language-ships", topic: "Alien languages", kind: "q", round: 5, q: "Can you buy a new ship at an alien station before you know its language?",
      why: "You named modules, paints and cargo. Switching to a ship you own and fitting your own modules always work.",
      options: [
        { a: "No, it waits like the rest", rec: true, info: "One rule for the player: before the language only docking, repair and fuel cells. No ship of the year plan falls into such a wait." },
        { a: "Yes, ships are always sold", info: "They are human ships, but then a station you cannot talk to sells the dearest thing in the game." },
      ] },
    { id: "plain-speech", topic: "Alien languages", kind: "q", round: 5, q: "What does the keystone Plain speech do now?",
      why: "It let you read alien chat without research, which would skip the gate.",
      options: [
        { a: "Alien ships whose language you know warn you first: their alert lasts 3 times as long", rec: true, info: "Time to leave or to shoot first. Useless without the languages, so it skips nothing." },
        { a: "Stations whose language you know trade 5% better", info: "Simple, but it moves the balance and looks like the Trade branch." },
        { a: "You find twice as many pieces", info: "Worthless once the four languages are known (hour 128)." },
      ] },
  ],

  // Galaxy by galaxy. No deadline, so no weeks; if something must wait, species wait first.
  // How fast the player should progress. Checked by: node tools/balance.js. Explained in docs/design/08-progress.md.
  balance: {
    tolerance: 0.1,   // a step may be this much too early or late
    fastest: 0.6,     // a player who always does the best-paid thing still needs at least this share of the time
    day: { mine: 0.25, contract: 0.25, hunt: 0.5 }, // how a normal player spends the time
    // by = hour when this ship is bought (or, for a step without a new ship, when its modules are all bought).
    // Then it is filled with modules of this level. 1 hour = 1 day for a normal player.
    path: [
      { ship: "nano",  mark: 1, place: "milky", by: 0 },
      { ship: "micro", mark: 1, place: "milky", by: 0.7 },
      { ship: "mili",  mark: 1, place: "milky", by: 3 },
      { ship: "mids",  mark: 2, place: "milky", by: 11 },
      { ship: "midt",  mark: 2, place: "ember",  by: 25 },
      { ship: "bigs",  mark: 2, place: "ember",  by: 47 },
      { ship: "bigt",  mark: 3, place: "ember",  by: 78 },
      { ship: "max",   mark: 3, place: "shroud", by: 121 },
      { ship: "maxs",  mark: 3, place: "shroud", by: 166 },
      { ship: "maxf",  mark: 3, place: "shroud", by: 216 },
      { ship: "maxt",  mark: 3, place: "halo",   by: 274 },
      { ship: "maxt",  mark: 4, place: "halo",   by: 365, also: { "laser:4": 16, "thruster:4": 8 } },
    ],
    // Guesses about playing. Replace them with measured values once the game runs.
    guess: {
      labShare: 0.05,       // share of the income a normal player puts into the Lab's upgrades
      busy: 0.8,            // share of the time really spent working (2026-12-17: the playthrough bot at skill 0.8, humans' stand-in)
      rockGap: 88,          // cells (20 px) from one rock to the next in Sol, measured with the AI player (2027-01-01); tools/balance.js works out the other systems from data/orefield.json
      straight: 0.6,        // average speed on a long way compared to top speed
      look: 0.5,            // seconds to see and click the next rock (the bot's click)
      pickup: 0.75,         // seconds to pick it up (a part of it while still flying)
      dock: 20,             // seconds to sell and leave
      contractMinutes: 3,   // the bot finishes about 19 an hour while mining
      findEnemy: 45,        // seconds from one enemy of a Hunt contract to the next
      findGroup: 80,        // seconds from one group (or lone enemy) to the next while hunting: a person then earns about 70 % of what the hunting pilot of App/Sim/Tests~/HuntTests.cs does, who always knows where the next one is (2027-01-01)
      dodge: 0.5,           // the share of an enemy's heavy shots an ordinary pilot steps out of
      bossFill: 0.6, enemyAim: 0.7, // how much of its slots a planned boss uses, how often it hits
    },
    // The year of play (docs/design/08-progress.md → The year of play): what the player does, hour by hour (day n = hour n for 1 hour a day).
    // Ships are balance.path (their hours are its `by`); the first M2/M3/M4 modules come from the simulation. tools/balance.js checks that no
    // phase goes longer than its gap without a step that is not small; tools/playthrough.js plays the built part and compares it with the steps' checks.
    // step: h = hour, kind (film, tutorial, mission, side, bounty, boss, system, species, module, research, lab, skill, paint, unlock, contract, title, prep),
    // name, do = what the player does (a few words), at = system id, pic = picture (design/renders/spec/<pic>_q.webp, or "gdd:<screen>"),
    // gets = what it gives, small = a goal between new things (not counted for the gap), check = what tools/playthrough.js looks for (built parts only),
    // idea = an AI proposal the user has not reviewed yet (2026-12-17).
    year: {
      phases: [ // a phase runs from the last phase's end to until; gap = the longest stretch without something new (none: not checked)
        { name: "First session", until: 1,   place: "milky", line: "Learn to mine, sell, fit and fight" },
        { name: "First week",    until: 7,   gap: 1, place: "milky", line: "The Mili, the jump drive, the first other star" },
        { name: "Milky Way",     until: 24,  gap: 2, place: "milky", line: "Eight systems, the Wakeful, the Sunlighter base" },
        { name: "Ember Reach",   until: 104, gap: 3, place: "ember", line: "Krett and Wenna at war, the first alien modules" },
        { name: "Shroud",        until: 264, gap: 5, place: "shroud", line: "The dark, the Tesk market, the Umbra, the Hush" },
        { name: "The Halo",      until: 365, gap: 7, place: "halo", line: "Perfect empty systems; gather quietly while the Hush hunts" },
      ],
      steps: [
        // First session: the tutorial chain, then free play
        { h: 0,    kind: "film",     name: "Intro film", do: "Watch the Mining Office's HR training (skippable)", at: "sol", pic: "station_hoop", small: true },
        { h: 0.01, kind: "tutorial", name: "Night shift: the order", do: "Take Earth's order in Missions", at: "sol", pic: "gdd:missions", small: true },
        { h: 0.03, kind: "tutorial", name: "Night shift: first Iron", do: "Mine 40 Iron in the belt, hand it in at Earth Station", at: "sol", pic: "ore_boulder_2", small: true, check: { has: "iron", n: 40 } },
        { h: 0.055, kind: "tutorial", name: "Night shift: first sale", do: "Mine the next load and sell it at the market", at: "sol", pic: "gdd:trade", small: true, check: { sold: "iron" } },
        { h: 0.08, kind: "tutorial", name: "Night shift: first module", do: "Buy a Shield, fit it on the grid", at: "sol", pic: "gdd:fit", small: true, check: { bought: "shield" } },
        { h: 0.12, kind: "side",     name: "Raiders at the belt", do: "With the new Shield, shoot a lone small Wakeful near Mars: the fight lesson (the start kit alone loses)", at: "sol", pic: "nano", thread: "wakeful", gets: "Scrap", small: true, check: { kill: "mili" } },
        { h: 0.15, kind: "tutorial", name: "Night shift", do: "Bring the rest: 300 Iron in all", at: "sol", pic: "station_hoop", gets: "600 LD", small: true, check: { mission: "night-shift" } },
        { h: 0.17, kind: "lab",      name: "First lab job", do: "Craft a fuel cell from the gas already in the tanks", at: "sol", pic: "lab", small: true, check: { lab: "job" } },
        { h: 0.35, kind: "contract", name: "First contract", do: "Take and finish a Collect contract", at: "sol", pic: "gdd:missions", small: true, check: { contracts: 1 } },
        { h: 0.7,  kind: "tutorial", name: "The Mining crew", do: "Fit two Shields and a Generator, then dare to shoot an Earth Mining hauler", at: "sol", pic: "crew_hauler", gets: "Scrap", small: true, check: { kill: "midt" } },
        { h: 0.9,  kind: "goal",     name: "Level 3", do: "Reach level 3 (the Mili's level)", at: "sol", pic: "gdd:account", small: true, check: { level: 3 } },
        // First week
        { h: 1.5,  kind: "unlock",   name: "Daily reward", do: "Come back tomorrow: 10 to 100 Antimatter, rising for 7 days", at: "sol", pic: "gdd:account" },
        { h: 2,    kind: "skill",    name: "First skills", do: "Lab, research desk: every level gives a point", at: "sol", pic: "lab", small: true },
        { h: 2.2,  kind: "mission",  name: "Past Mars", do: "Carry parts to the silent miners past Mars", at: "sol", pic: "crew_miner", thread: "milky", gets: "Jump drive", check: { mission: "past-mars" } },
        { h: 3,    kind: "lab",      name: "Collectors level 2", do: "Upgrade the hydrogen and helium collectors (neon opens at level 8, xenon at 15)", at: "sol", pic: "lab", small: true, check: { lab: "collectors", level: 2, gases: ["hydrogen", "helium"] } },
        { h: 4,    kind: "system",   name: "The Narrows", do: "First jump: second station, Copper", at: "narrows", pic: "station_sunflower" },
        { h: 4.5,  kind: "contract", name: "Deliver contracts", do: "Carry ore between Sol and the Narrows", at: "narrows", pic: "midt", small: true },
        { h: 5,    kind: "species",  name: "Kiting Wakeful", idea: true, do: "A Wakeful Mili keeps its distance and ignores you until shot", at: "narrows", pic: "mili" },
        { h: 5.5,  kind: "unlock",   name: "M2 modules", do: "Level 5: green, 1×2 modules", at: "sol", pic: "module_shield_1x2", small: true, check: { level: 5 } },
        { h: 6,    kind: "system",   name: "The Shallows", do: "A quiet Haven: old mines, no enemies", at: "shallows", pic: "planet_terran" },
        // Milky Way
        { h: 8,    kind: "system",   name: "The Fence", do: "The border; Wakeful raiders; one star system looks too perfect", at: "fence", pic: "planet_rocky" },
        { h: 8.5,  kind: "lab",      name: "Collectors level 3", do: "Upgrade the hydrogen and helium collectors again", at: "sol", pic: "lab", small: true, check: { lab: "collectors", level: 3, gases: ["hydrogen", "helium"] } },
        { h: 9,    kind: "mission",  name: "Copper from the Narrows", do: "Bring 200 Copper; the charts are wrong", at: "narrows", pic: "ore_tree_3", thread: "milky", gets: "2000 LD", check: { mission: "copper" } },
        { h: 12.5, kind: "system",   name: "The Drain", do: "See the black hole; nothing can cross it yet", at: "drain", pic: "hole_black" },
        { h: 13,   kind: "paint",    name: "Royal Blue paint", do: "Buy it at any station (20 000 LD)", at: "narrows", pic: "gdd:garage" },
        { h: 15,   kind: "side",     name: "Wakeful pirate den", do: "Clear a den of six raiders in the Fence", at: "fence", pic: "mili", gets: "Circuit Boards" },
        { h: 16,   kind: "boss",     name: "Oru's lair", do: "Find Oru; he is too strong for now", at: "fence", pic: "bigs" },
        { h: 17.5, kind: "system",   name: "The Sieve", do: "Badlands: Wakeful ambush on sight", at: "sieve", pic: "wreck_fresh" },
        { h: 18.5, kind: "mission",  name: "An impossible star", do: "Fly to the system with planets in exact rings", at: "fence", pic: "planet_rocky", thread: "milky" },
        { h: 19.5, kind: "system",   name: "Greyfield", do: "Earth pilots mining old fields; Rose Quartz", at: "greyfield", pic: "crew_miner" },
        { h: 21,   kind: "boss",     name: "The Quiet One's lair", do: "Find her; she shuts stations down", at: "fence", pic: "maxf" },
        { h: 22,   kind: "system",   name: "The Breakers", do: "Wild Wakeful space", at: "breakers", pic: "ore_comb_3" },
        { h: 22.5, kind: "mission",  name: "The Sieve", do: "Destroy 5 Wakeful to open the road", at: "sieve", pic: "mili", thread: "milky" },
        { h: 23,   kind: "system",   name: "Last Light", do: "No station; the Wakeful sleep in their ships", at: "lastlight", pic: "wreck_old" },
        { h: 23.2, kind: "side",     name: "Where they sleep", do: "Look at the Wakeful camp; touch nothing", at: "lastlight", pic: "bigs", thread: "wakeful" },
        { h: 24,   kind: "mission",  name: "A pulse in the Fence", do: "Find the Sunlighter base (level 11)", at: "fence", pic: "base_sunlighter", thread: "milky", gets: "Crossing black holes" },
        // Ember Reach
        { h: 26,   kind: "system",   name: "The Swallow", do: "Come out of the Drain; a Krett pack calls the next", at: "swallow", pic: "krett_scout" },
        { h: 28,   kind: "system",   name: "The Kilns", do: "Heat; a Krett and a Wenna station side by side", at: "kilns", pic: "astation_krett" },
        { h: 29,   kind: "mission",  name: "The other side", do: "Look around the Kilns and report", at: "kilns", pic: "astation_wenna", thread: "ember" },
        { h: 31,   kind: "research", name: "Krett language", do: "100 pieces of their books, then 10 minutes in the lab: Flint Station trades with you", at: "kilns", pic: "drop_teeth" },
        { h: 32,   kind: "contract", name: "Alien contracts", idea: true, do: "A station's contracts and Wanted board open with its language; the Krett first", at: "kilns", pic: "astation_krett" },
        { h: 33,   kind: "mission",  name: "Something for home", do: "Sell 200 Aurelite at an alien station", at: "kilns", pic: "ore_comb_3", thread: "ember" },
        { h: 35,   kind: "species",  name: "Wenna snipers", do: "Close the distance on webs that shoot from far", at: "kilns", pic: "wenna_scout" },
        { h: 37.5, kind: "system",   name: "Trikk", do: "Krett home: heat, their station sells their modules", at: "trikk", pic: "krett_warship" },
        { h: 40,   kind: "side",     name: "Oru, again", do: "Go home and destroy Oru with a fitted ship", at: "fence", pic: "bigs", thread: "wakeful" },
        { h: 41,   kind: "unlock",   name: "M3 modules", do: "Level 18: blue, 2×2 modules with parts", at: "trikk", pic: "module_shield_2x2", small: true },
        { h: 42.5, kind: "mission",  name: "Three, then four", do: "Leave a Krett pack before the fifth arrives", at: "trikk", pic: "krett_scout", thread: "ember", gets: "Shard Laser technology" },
        { h: 44,   kind: "module",   name: "Shard Laser", do: "Buy it at Trikk: shots split in two", at: "trikk", pic: "gun_laser" },
        { h: 49,   kind: "system",   name: "Wehla", do: "Wenna home: webs between the rocks", at: "wehla", pic: "wenna_warship" },
        { h: 51.5, kind: "mission",  name: "Slowly, in Wehla", do: "Reach the heart of the web, slowly", at: "wehla", pic: "wenna_worker", thread: "ember", gets: "Silk Cargo technology" },
        { h: 52.5, kind: "research", name: "Wenna language", do: "100 pieces, 10 minutes in the lab: Wenna stations trade with you", at: "wehla", pic: "drop_silk" },
        { h: 53,   kind: "module",   name: "Silk Cargo", do: "Buy it at Wehla: twice the hold of a Cargo of its size", at: "wehla", pic: "drop_silk" },
        { h: 55,   kind: "mission",  name: "The Burn", do: "Fly through the battlefield; radiation eats shields", at: "burn", pic: "wreck_fresh", thread: "ember" },
        { h: 57.5, kind: "bounty",   name: "Bounty: Shardback", idea: true, do: "Hunt a Krett carrier and its escort, once", at: "burn", pic: "krett_carrier", gets: "Lode, Antimatter, skill point" },
        { h: 60,   kind: "boss",     name: "Boss: Akkra", do: "Break her three crystal spires, then beat her", at: "trikk", pic: "krett_boss" },
        { h: 62.5, kind: "system",   name: "Ulwen", do: "Wenna webs round the Cryonite", at: "ulwen", pic: "wenna_carrier" },
        { h: 65,   kind: "research", name: "Krett Teeth", do: "Research the drop in the lab", at: "trikk", pic: "drop_teeth" },
        { h: 67.5, kind: "system",   name: "Kett", do: "Krett packs everywhere", at: "kett", pic: "krett_carrier" },
        { h: 70,   kind: "system",   name: "Skarr", do: "The end of the Krett arm", at: "skarr", pic: "krett_worker" },
        { h: 72.8, kind: "module",   name: "Web Spinner", do: "Buy it at Wehla: enemies near you fly at half speed", at: "wehla", pic: "drop_silk" },
        { h: 75.5, kind: "system",   name: "Senn", do: "The end of the Wenna arm", at: "senn", pic: "wenna_scout" },
        { h: 79.5, kind: "boss",     name: "Boss: Lissa", do: "Hunt down her four spinners, then beat her", at: "wehla", pic: "wenna_boss" },
        { h: 82.5, kind: "paint",    name: "Fern paint", do: "Buy it at an Ember station", at: "kilns", pic: "gdd:garage" },
        { h: 85,   kind: "bounty",   name: "Bounty: Long Thread", idea: true, do: "Hunt a Wenna sniper and its escort, once", at: "senn", pic: "wenna_carrier", gets: "Lode, Antimatter, skill point" },
        { h: 87.5, kind: "module",   name: "Prism Plate", do: "Buy it at Trikk: a fifth of laser damage goes back", at: "trikk", pic: "drop_teeth" },
        { h: 90.5, kind: "side",     name: "The quiet one", do: "Go home and stop the Quiet One", at: "fence", pic: "maxf", thread: "wakeful", gets: "Raspberry paint" },
        { h: 93.2, kind: "research", name: "Wenna Silk", do: "Research the drop in the lab", at: "wehla", pic: "drop_silk" },
        { h: 96,   kind: "skill",    name: "Keystone: Mining robot", idea: true, do: "Finish the Mining branch: a module that picks up rocks", at: "kilns", pic: "module_pickup_1x1" },
        { h: 98.5, kind: "achievement", name: "Every last ember", do: "Visit every Ember system", at: "kilns", pic: "gdd:achievements" },
        { h: 101.2, kind: "mission", name: "A map in the wrecks", do: "Follow a pattern in the wrecks of both sides", at: "burn", pic: "wreck_old", thread: "ember" },
        { h: 104,  kind: "unlock",   name: "Second Sunlighter map", do: "The map points through the Swallow to Shroud", at: "swallow", pic: "hole_black" },
        // Shroud
        { h: 106,  kind: "system",   name: "The Leaving", do: "Come out in the dark; the Oolm hide until they fire", at: "leaving", pic: "oolm_scout" },
        { h: 109,  kind: "system",   name: "Lohun", do: "Oolm home: dark, brown dwarfs", at: "lohun", pic: "oolm_warship" },
        { h: 112,  kind: "mission",  name: "Out of the dark", idea: true, do: "Find a way out of the Oolm's dark", at: "lohun", pic: "oolm_worker", thread: "shroud" },
        { h: 115,  kind: "mission",  name: "Lights off", do: "Cross Lohun with your lights off", at: "lohun", pic: "oolm_carrier", thread: "shroud", gets: "Lightless Drive technology" },
        { h: 116.5,kind: "research", name: "Oolm language", do: "100 pieces, 10 minutes in the lab: Lohun trades with you", at: "lohun", pic: "drop_gel" },
        { h: 117,  kind: "module",   name: "Lightless Drive", do: "Buy it at Lohun: enemies see you at half the distance", at: "lohun", pic: "drop_gel" },
        { h: 118,  kind: "system",   name: "Tessar", do: "Tesk tolls on every jump", at: "tessar", pic: "tesk_scout" },
        { h: 120,  kind: "system",   name: "Setik", do: "Tesk home: their finished double ring round a star", at: "setik", pic: "astation_tesk" },
        { h: 123,  kind: "mission",  name: "A book for the lab", do: "Find a Tesk ledger in a wreck: 20 pieces of their language", at: "setik", pic: "drop_glyphs", thread: "shroud" },
        { h: 124,  kind: "species",  name: "Umbra", do: "In Uloh's dark they hear you; the cloak does not hide you", at: "uloh", pic: "umbra_scout" },
        { h: 128,  kind: "research", name: "Tesk language", do: "100 pieces, 10 minutes in the lab: Folio Station trades with you", at: "setik", pic: "drop_glyphs" },
        { h: 132,  kind: "paint",    name: "Cocoa Cream paint", do: "Buy it at Setik", at: "setik", pic: "gdd:garage" },
        { h: 136,  kind: "module",   name: "Vault Cargo", do: "Buy it at Setik: cargo that survives your death", at: "setik", pic: "drop_glyphs" },
        { h: 140,  kind: "boss",     name: "Boss: Ullo", do: "Burn the torn-off gel before it swims back", at: "lohun", pic: "oolm_boss" },
        { h: 143,  kind: "side",     name: "A voice in the dark", idea: true, do: "Answer an Umbra call by sound", at: "uloh", pic: "umbra_miner", thread: "umbra" },
        { h: 146,  kind: "mission",  name: "To keep the relay", do: "Bring 150 Pyrax to Setik so Earth can still hear you", at: "setik", pic: "ore_knives_4", thread: "shroud" },
        { h: 150,  kind: "module",   name: "Budding Bot", do: "Buy it at Lohun: slow repair, even in a fight", at: "lohun", pic: "drop_gel" },
        { h: 154,  kind: "research", name: "Oolm Gel", do: "Research the drop in the lab", at: "lohun", pic: "drop_gel" },
        { h: 157,  kind: "lab",      name: "Lab level 9", idea: true, do: "Pay Antimatter; opens a new research", at: "setik", pic: "lab" },
        { h: 160,  kind: "research", name: "Dark xenon", idea: true, do: "Lab research: xenon ×2 in dark systems (the cloak runs on it)", at: "uloh", pic: "lab" },
        { h: 163,  kind: "skill",    name: "Keystone: Free jumps", idea: true, do: "Finish the Flight branch: jumps cost no cell", at: "setik", pic: "thruster" },
        { h: 169,  kind: "module",   name: "Echo Dish", do: "Buy it at Uloh: dark systems show twice as far", at: "uloh", pic: "umbra_transporter" },
        { h: 172,  kind: "bounty",   name: "Bounty: The Debtor", idea: true, do: "Hunt a Tesk warship that owes everyone, once", at: "tessar", pic: "tesk_carrier", gets: "Lode, Antimatter, skill point" },
        { h: 175,  kind: "boss",     name: "Boss: The Auditor", do: "Beat him while his clerks swarm round you", at: "setik", pic: "tesk_boss" },
        { h: 178,  kind: "research", name: "Tesk Glyphs", do: "Research the drop in the lab", at: "setik", pic: "drop_glyphs" },
        { h: 181,  kind: "mission",  name: "The Tesk price", do: "Bring Oolm Gel to the Tesk", at: "setik", pic: "drop_gel", thread: "shroud", gets: "Seal Key" },
        { h: 185,  kind: "system",   name: "The Scar", do: "Oolm against Tesk; a pulsar; radiation", at: "scar", pic: "wreck_old" },
        { h: 188,  kind: "side",     name: "Their harbour", idea: true, do: "The Umbra open their station to you", at: "uloh", pic: "astation_umbra", thread: "umbra" },
        { h: 190,  kind: "unlock",   name: "M4 modules", do: "Level 42: gold modules (Antimatter in the price)", at: "setik", pic: "module_shield_2x2_m4" },
        { h: 192,  kind: "module",   name: "Ledger", do: "Buy it at Setik: sell cargo anywhere for 70%", at: "setik", pic: "drop_glyphs" },
        { h: 196,  kind: "bounty",   name: "Bounty: Pale Drift", idea: true, do: "Hunt an Oolm carrier in the dark, once", at: "uloh", pic: "oolm_carrier", gets: "Lode, Antimatter, skill point" },
        { h: 200,  kind: "side",     name: "A missing sun", do: "The Hollow: burned-out stars; the first Hush. It cannot be killed", at: "hollow", pic: "hush_scout", thread: "hush" },
        { h: 204,  kind: "module",   name: "Drift Sac", do: "Buy it at Lohun: lie still and enemies lose you", at: "lohun", pic: "drop_gel" },
        { h: 208,  kind: "side",     name: "What is left", idea: true, do: "Drive one of the Hush off; the lab reads what falls", at: "hollow", pic: "hush_worker", thread: "hush" },
        { h: 212,  kind: "lab",      name: "Lab level 10", idea: true, do: "Pay Antimatter; opens Sunlighter reading", at: "setik", pic: "lab" },
        { h: 219,  kind: "module",   name: "Muffler", do: "Buy it at Uloh: quiet engines, the Umbra and the Hush notice you later", at: "uloh", pic: "umbra_transporter" },
        { h: 223,  kind: "research", name: "Sunlighter reading", idea: true, do: "Lab research: you can read their beacons", at: "setik", pic: "base_sunlighter" },
        { h: 227,  kind: "side",     name: "The Listener", idea: true, do: "Clear the Umbra lair", at: "uloh", pic: "umbra_boss", thread: "umbra" },
        { h: 231.5, kind: "skill",   name: "Keystone: Cloak", idea: true, do: "Finish the Combat branch: 30 s invisible for 20 xenon", at: "setik", pic: "module_shield_2x2" },
        { h: 236,  kind: "side",     name: "Glass that hums", do: "Bring 200 Voidglass from where the Hush has been", at: "hollow", pic: "ore_eye_4", thread: "hush" },
        { h: 240,  kind: "boss",     name: "Boss: The Hive", do: "Beat the Hush hive in the Hollow", at: "hollow", pic: "hush_boss" },
        { h: 244,  kind: "bounty",   name: "Bounty: The Deaf One", idea: true, do: "Hunt the Umbra who cannot hear; it fights by sight", at: "uloh", pic: "umbra_fighter", gets: "Lode, Antimatter, skill point" },
        { h: 249,  kind: "module",   name: "Bell", do: "Buy it at Uloh: ring it, enemies near you lose their engines for 3 s", at: "uloh", pic: "umbra_warship" },
        { h: 254,  kind: "achievement", name: "Nothing to see here", do: "Visit every Shroud system", at: "setik", pic: "gdd:achievements" },
        { h: 259,  kind: "prep",     name: "Stock up for the Halo", idea: true, do: "No stations ahead: buy extra cells for Antimatter, fill the cargo", at: "setik", pic: "gdd:trade" },
        { h: 264,  kind: "mission",  name: "Go on", do: "Fly to the Leaving with the Seal Key", at: "leaving", pic: "hole_black", thread: "shroud", gets: "Third Sunlighter map" },
        // The Halo
        { h: 270,  kind: "mission",  name: "The Leaving", do: "Cross; a galaxy of perfect systems, nobody home", at: "threshold", pic: "hole_black", thread: "halo" },
        { h: 279,  kind: "research", name: "Threshold research", do: "Read its Sunlighter beacon in the lab", at: "threshold", pic: "base_sunlighter" },
        { h: 285,  kind: "system",   name: "The Berth", do: "Dark; the Hush feeds round a second base", at: "berth", pic: "base_sunlighter" },
        { h: 290,  kind: "mission",  name: "The second base", do: "Find the second base, larger and colder", at: "berth", pic: "base_sunlighter", thread: "halo" },
        { h: 296,  kind: "research", name: "Berth research", do: "Read its beacon in the lab", at: "berth", pic: "base_sunlighter" },
        { h: 298,  kind: "skill",    name: "Keystone: Earth and back", idea: true, do: "Finish the Trade branch: sell at Earth, jump back", at: "berth", pic: "station_hoop" },
        { h: 304,  kind: "system",   name: "The Even", do: "Planets on exact rings", at: "even", pic: "planet_rocky" },
        { h: 309,  kind: "research", name: "Even research", do: "Read its beacon in the lab", at: "even", pic: "base_sunlighter" },
        { h: 314,  kind: "mission",  name: "What they built with", do: "Bring 100 Nexium; it forms where a star was moved", at: "even", pic: "ore_burst_4", thread: "halo" },
        { h: 316,  kind: "system",   name: "The Halo", do: "The perfect system; the last map is here", at: "halo", pic: "ringed_gas" },
        { h: 322,  kind: "side",     name: "It is polite", do: "Stop. Lights off. Wait while it passes", at: "berth", pic: "hush_carrier", thread: "hush", gets: "Ultraviolet paint" },
        { h: 327,  kind: "research", name: "Halo research", do: "Read its beacon in the lab", at: "halo", pic: "base_sunlighter" },
        { h: 332,  kind: "system",   name: "The Still", do: "A star that was moved", at: "still", pic: "sun_star" },
        { h: 337,  kind: "skill",    name: "Keystone: Long shift", idea: true, do: "Finish the Build branch: the lab works 16 h offline", at: "still", pic: "lab" },
        { h: 340,  kind: "boss",     name: "Boss: The Choir", idea: true, do: "Beat the second Hush boss", at: "halo", pic: "hush_boss" },
        { h: 345,  kind: "research", name: "Still research", do: "Read its beacon in the lab", at: "still", pic: "base_sunlighter" },
        { h: 349,  kind: "system",   name: "The Plain", do: "Nothing, very carefully placed", at: "plain", pic: "planet_moon" },
        { h: 354,  kind: "research", name: "Plain research", do: "Read its beacon in the lab", at: "plain", pic: "base_sunlighter" },
        { h: 358.5, kind: "skill",   name: "Keystone: Plain speech", idea: true, do: "Finish the Science branch: aliens you can read warn you first; the board is full", at: "plain", pic: "drop_glyphs" },
        { h: 365,  kind: "mission",  name: "Further", do: "Follow the last map; no road there yet", at: "halo", pic: "sun_star", thread: "halo" },
      ],
    },
  },

  roadmap: [
    { id: "M0", name: "Design",       goal: "This document. Decisions locked." },
    { id: "M1", name: "Flight",       goal: "Fly the Nano around a star. Speed and turning." },
    { id: "M2", name: "Collect",      goal: "Asteroids, salvage, pickup, cargo." },
    { id: "M3", name: "Fitting",      goal: "Inner grid, laser and engine slots, shared modules." },
    { id: "M4", name: "Trade",        goal: "Station market, buy ships, garage." },
    { id: "M5", name: "Danger",       goal: "Zones, enemies, NPC pilots, combat, death & respawn." },
    { id: "M6", name: "Universe",     goal: "The 31 hex systems, edge jumps, the Sunlighter base, black holes, galaxy map, save/load." },
    { id: "M7", name: "Depth",        goal: "Skills, story missions, the Milky Way complete." },
    { id: "M8", name: "Ember",        goal: "Krett and Wenna, their stations, the Burn." },
    { id: "M9", name: "Shroud",       goal: "Oolm, Tesk, the Scar, the Hush." },
    { id: "M10", name: "Halo",        goal: "The Halo, M4 modules, relics, polish." },
  ],
};

// Topics that moved to data/ (the only source, read by the game): design/data.gen.js, written from it by tools/data.js. The pages load it
// before this file; node tools get it here. A topic lives in one place: the same name here and in data/ is an error.
if (!window.GDD_DATA && typeof require === 'function') require('./data.gen.js');
if (!window.GDD_DATA) throw new Error('design/data.gen.js is not loaded: add <script src="data.gen.js"></script> before gdd-data.js');
for (const [topic, list] of Object.entries(window.GDD_DATA)) {
  if (topic in window.GDD) throw new Error(`gdd-data.js: ${topic} is in data/${topic}.json too: a topic lives in one place`);
  window.GDD[topic] = list;
}
// GDD.factions[].ships[].loot as the tools read it ({ resource: [from, to] }), from data/loot.json (the game's only copy: a loot table for each ship class).
for (const f of window.GDD.factions) for (const ship of f.ships) {
  const table = (window.GDD.loot || []).find(l => l.id === ship.id);
  ship.loot = Object.fromEntries((table ? table.drops : []).map(d => [d.resource, [d.min, d.max]]));
}
// GDD.universe as the pages and tools read it: the galaxies and the star systems come from data/ (galaxies.json, starmap.json), the rules stay here.
window.GDD.universe.galaxies = window.GDD.galaxies;
window.GDD.universe.systems = window.GDD.starmap;

// GDD.lab, the lab's numbers in the shape the design pages and art/shipkit.py read (collectors, upgrade, machines, queue, crafts, research, offlineHours), from the topics in data/.
{
  const D = window.GDD_DATA, t = (D.labtuning || []).find(e => e.id === 'default');
  if (t) window.GDD.lab = {
    collectors: D.labgases.map(g => Object.assign({ gas: g.id }, g)),
    upgrade: Object.assign({ coins: t.upgrade.lode }, t.upgrade), machines: D.labmachines, queue: t.queue, crafts: D.labrecipes, research: D.labresearch,
    offlineHours: t.offlineHours, collectorLevels: t.collectorLevels, machineLevels: t.machineLevels, partsMax: t.partsMax, places: t.places,
  };
}

// Numbers that left shipRules for the mechanic that reads them (data/combat.json, data/mining.json): the tools still look in shipRules.
{
  const one = topic => (window.GDD[topic] || []).find(e => e.id === 'default');
  const combat = one('combat'), mining = one('mining');
  if (combat) for (const k of ['hullRepair', 'shieldPause', 'combatSeconds']) window.GDD.shipRules[k] = combat[k];
  if (mining) window.GDD.shipRules.loot = { asteroid: mining.perRock };
  const fit = one('fit'), trade = one('trade'), levels = one('levels'), start = one('start'), R = window.GDD.shipRules;
  if (fit) { R.corePower = { base: fit.powerBase, perSlot: fit.powerPerSlot }; R.coreEnergy = fit.energy; R.minPower = fit.minPower; }
  if (trade) { R.resourceValue = trade.resourceValue; }
  if (levels && window.GDD.xp) R.xp = Object.assign({ perLevel: levels.perLevel }, ...window.GDD.xp.map(e => ({ [e.id]: e.xp, [e.id + 'PerPoint']: e.perPoint || 0 })));
  if (start) R.start = { coins: start.lode, ship: start.ship, modules: start.modules, fitting: start.fitting };
}
