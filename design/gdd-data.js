/* Galaxy Drifters — design data: the lists and numbers that only tools, the Blender kit and the checks read (the rest of the data is in data/*.json).
 *
 * Read by tools/balance.js, tools/ship-rules.js, tools/check/, art/ (art/kit.py `gdd('art.palette')`), design/story-data.js, board.html (roadmap) and
 * questions.html (openQuestions); design/gdd.html shows roadmap and openQuestions. The design text is docs/design/*.md (design/gdd.html draws it).
 * Numbers and lists live HERE; when you change one, run node tools/balance.js.
 *
 * Conventions
 *  - Ships are classes with a fixed inner grid, laser slots and engine slots (see `ships`). Ship faces UP.
 *  - Looks are only paint / shape. They never change the grid.
 *  - Module outputs are M1 values; marks[].mult scales them.
 *  - Rules that use these numbers: tools/ship-rules.js (code) and docs/design/01-ship.md (text).
 *  - Pictures: low poly 3D models (art below, docs/design/06-art-style.md).
 */
window.GDD = {
  // The feature plugins (docs/architecture.md): tools/check/data.js checks that every folder in game/Assets/_Game/Features has its line here.
  tech: {
    // Feature plugins, one folder each in game/Assets/_Game/Features/. Remove the folder and its two feature-list lines and the game still runs.
    features: [
      { id: "flight",     deps: [],                    milestone: "M1", desc: "Thrust, turn, camera follow" },
      { id: "rim",        deps: ["sol", "combat"],     milestone: "M2", desc: "The soft border of a system: past its circle nothing stops the ship, stray asteroids fall on it (hits through the shield and hull, a share of the ship's points that grows with the time and the distance out; needs Sol for the circle and Combat for the damage: without Combat the rocks fall harmlessly), a warning and a drifting field in the View (data/rim.json)" },
      { id: "sol",        deps: [],                    milestone: "M1", desc: "The start system from data: Earth Station, the Sun, Earth, the Moon and the planets behind where they are today, friendly Earth pilots with call signs and ranks, traffic that docks and leaves (data/systems.json, pilotflight.json, crews.json, callsigns.json, zones.json, sun.json)" },
      { id: "hud",        deps: [],                    milestone: "M1", desc: "The in-flight GUI, View only: status, map, menu row and screen frames; each feature puts its part on it (HudSlots), so none is known to it" },
      { id: "power",      deps: [],                    milestone: "M1", desc: "Built-in power, generators, batteries" },
      { id: "mining",     deps: ["flight"],            milestone: "M2", desc: "Ore rocks: click, fly there, pick up into the cargo (the pickup itself is Core: wrecks use it too)" },
      { id: "cargo",      deps: [],                    milestone: "M2", desc: "Inventory & holds" },
      { id: "fit",        deps: [],                    milestone: "M3", desc: "Inner grid, laser slots, engine slots, shared modules: place, swap, move, take out; the ship's numbers follow (first slice: the Nano)" },
      { id: "trade",      deps: [],                    milestone: "M4", desc: "Over a station: sell the cargo for Lode, buy the shop's modules (first slice: Earth Station, tier 1)" },
      { id: "stations",   deps: ["cargo"],             milestone: "M4", desc: "Docking, market, shipyard" },
      { id: "garage",     deps: [],                    milestone: "M4", desc: "Own several ships (one per class), board another at a station, buy a new class for its price (data/ships.json) and a lost one back for 10% (data/garage.json); paints later" },
      { id: "levels",     deps: [],                    milestone: "M4", desc: "XP from what the player does (data/xp.json), levels, ranks as star classes (data/ranks.json), the level-up popup; later they unlock ships and modules" },
      { id: "missions",   deps: [],                    milestone: "M1", desc: "Main missions one after another and Earth's contracts: collect, later deliver and hunt; handed in at a station from the cargo (first slice: Night shift and Iron contracts at Earth Station)" },
      { id: "zones",      deps: [],                    milestone: "M5", desc: "Haven / Frontier / Badlands / Void rules" },
      { id: "npc",        deps: ["flight", "zones"],   milestone: "M5", desc: "Enemies, AI states" },
      { id: "pilots",     deps: ["npc", "stations"],   milestone: "M5", desc: "NPC pilots who live like players, shared kills, chat" },
      { id: "combat",     deps: ["flight"],            milestone: "M2", desc: "Focus, lasers, shields, HP, anger, wrecks and their salvage, ship loss (first slice: Earth pilots)" },
      { id: "respawn",    deps: ["stations"],          milestone: "M5", desc: "Ship loss, cargo loss, free Nano" },
      { id: "map",        deps: [],                    milestone: "M1", desc: "The star map and the Map screen (View): the galaxies and their systems as a glowing shape with jump links, a card for each system, the system you are in, the four galaxies; travel is M6 (data/galaxies.json, starmap.json, maptuning.json)" },
      { id: "universe",   deps: ["power"],             milestone: "M6", desc: "Hex star systems, galaxies, edge jumps, black holes, map" },
      { id: "cloudsave",  deps: [],                    milestone: "M6", desc: "The device save copied to the server (the guest save, or the account save while signed in; the newer copy wins, silently) and the Account screen" },
      { id: "lab",        deps: [],                    milestone: "M1", desc: "Gas collectors, fuel cells and module parts, research; offline up to 8 h (first slice: the whole lab)" },
      { id: "skills",     deps: ["levels"],            milestone: "M7", desc: "Hexagon skill board, keystones" },
      { id: "species",    deps: ["npc", "universe"],   milestone: "M8", desc: "Alien species, their stations, ships, modules, fonts" },
      { id: "story",      deps: ["missions"],          milestone: "M7", desc: "Story missions, the Sunlighter base, paints" },
      { id: "achievements", deps: [],                  milestone: "M1", desc: "Pictures for the player, no effect in the game: counters fed by the events data/achcounts.json names, goals, the kind-dial screen in Settings, a popup, saved in the save" },
      { id: "settings",   deps: [],                    milestone: "M1", desc: "The gear screen: Graphics (anti-aliasing, quality, GUI scale) and the sections other features and the Debug plugin add (Achievements, Account, Debug)" },
    ],
  },

  // Size of a rock model (art/rocks.py): grid cells across at richness x1; a rock is rockSize × rich (3 at x1.5, 4 at x2). A Micro is 3 cells long.
  spaceView: { rockSize: 2 },

  // Module levels M1–M4: data/marks.json (GDD.marks). Modules with grows:true (shield, generator, cargo) get bigger: they use `size` and `grow`.
  // All others stay 1×1 and use `mult`. Power use = module use × cells. price multiplies the M1 price. parts = module parts from the lab, paid on top of Lode and needs.

  // Ship classes: data/ships.json (the game reads it; tools/data.js copies it into data.gen.js, merged below as GDD.ships).
  // Inner space = floors × (w × h) cells. engines = total engine slots, split evenly over the floors, always under the bottom row.
  // level = needed to buy it (not to get a lost one back). outer = laser slots. speed = px per second on Full HD with no engines fitted.

  // Paints for all your ships. price = bought at a station; from = the side thread whose last mission gives it (story-data.js).
  looks: [
    { id: "steel", name: "Steel", color: "#4a4f57", accent: "#b0602c" }, // from the start; dark industrial paints (docs/design/06-art-style.md)
    { id: "red",   name: "Wakeful", from: "wakeful", color: "#5c2f2a", accent: "#8f8a80" },
    { id: "blue",  name: "Ocean",   price: 20000,  color: "#2c4560", accent: "#a0442c" },
    { id: "green", name: "Moss",    price: 50000,  color: "#3a4a3c", accent: "#a08236" },
    { id: "sand",  name: "Sand",    price: 100000, color: "#6e5f4a", accent: "#5a3626" },
    { id: "night", name: "Hush",    from: "hush",    color: "#2c2e3a", accent: "#6c4f96" },
  ],

  // shipRules: hullRepair, laserRange, enemyForgets, shieldPause, combatSeconds (data/combat.json), loot.asteroid (data/mining.json perRock), corePower, coreEnergy, minPower (data/fit.json),
  // resourceValue, sellShare (data/trade.json), xp (data/levels.json perLevel + data/xp.json) and start (data/start.json) are merged in at the end of this file.
  shipRules: {
    lostShare: 0.1,                          // a destroyed ship comes back for 10% of its price
    // Contracts. Each kind suits one ship role: collect = speed ships, deliver = transporters, hunt = fighters.
    contracts: { collect: 1.2,               // × the normal selling price
      deliver: 0.25,                         // Lode per piece and 10 000 px
      hunt: 0.5 },                           // Lode per HP and shield point of the enemy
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
  // loot = what a destroyed ship always gives, [from, to] pieces of salvage: 1–3 from small and mid ships, 10–15 from big ones and bosses. Tier 5 only from bosses.
  factions: [
    { id: "pilots",  name: "Earth pilots",      stance: "pilot",     zone: "frontier",
      pal: { hull: "#5a5650", stripe: "#b8782e" }, note: "Miners and haulers from Earth. They never start a fight; shoot one and only that ship fights back, and its wreck gives Scrap (data/foes.json).",
      ships: [
        { id: "micro", loot: {} },
        { id: "midt", loot: {} },
        { id: "maxt", loot: {} },
      ] },
    { id: "raiders", name: "The Wakeful",       stance: "hostile",   zone: "badlands",
      pal: { hull: "#3e2c28", stripe: "#a83a2c" }, note: "Miners who left the companies and took the ships. They never dock again.",
      ships: [
        { id: "mili", loot: { scrap: [1, 3] } },
        { id: "bigs", loot: { boards: [6, 9], lens: [4, 6] } },
        { id: "maxf", boss: true, loot: { core: [6, 9], relic: [4, 6] } },
      ] },
    { id: "hush",    name: "The Hush",          stance: "hostile",   zone: "void",
      pal: { hull: "#33283f", stripe: "#e04fc0" }, note: "Life in dark matter. It comes out around burned-out stars.",
      ships: [
        { id: "drone", like: "nano", loot: { scrap: [1, 3] } },
        { id: "hive", like: "max", boss: true, loot: { core: [4, 6], relic: [6, 9] } },
      ] },
  ],

  universe: {
    // The galaxies (data/galaxies.json) and the star systems (data/starmap.json) moved to data/ when the Map screen needed them (docs/design/03-universe-zones.md → Map); GDD.universe.galaxies / .systems are put back below.
    // enemies = how strong they are there (x HP and damage), never depends on the player. stationAway = px from the rocks to a station, jumps included.
    // Star systems: one hexagon each (pointy top, axial hex = [q, r]: q right, r down-right), placed by hand. The seed only places ores and enemies.
    // Each side of a system leads to the neighbour on that side (an edge jump); a side with no neighbour is the galaxy's edge.
    // own = who owns it; rich = how much a rock gives (x1 arm end, x1.5 arm middle, x2 next to the black hole); hole = this system's black hole and when it opens; rule = what the whole system does (rules below).
    // What a system's rule does (systems[].rule). The star itself is only a picture: it never blocks or affects the ship.
    rules: {
      radiation: { shieldDrain: 0.02 },              // share of full shield lost per second in the whole system; never the hull
      dark: { view: 300, sensors: 0.5, forgets: 0.5 }, // px you see around you (map corner too); enemies see and follow you at these shares
      heat: { speed: 0.7 },                           // engines run hot: top speed × this
    },
    // The start, our real Solar System (planets, au = real distance from the Sun, and the play layout): data/systems.json, merged as GDD.systems.
  },

  // Alien species. art: the 3D models' colours, palette names (art.palette): hull dark to light, then the glow; hull and accent are the pictures' and the GUI's.
  // Alien species. ships: scout, worker, warship, carrier, boss (3D models later). drop = resource id. Modules: 2 each for now, paid with Lode and their drop.
  species: [
    { id: "krett", name: "Krett", galaxy: "ember",  grown: false, accent: "#8ce0c8", hull: ["#16222a", "#2c4450", "#4a6c78"], art: ["ink", "navy", "teal", "mint"], look: "Triangles and blades of pale crystal", learn: "One pack calls the next", drop: "teeth", modules: ["Shard Laser: shots split in two", "Prism Plate: sends a fifth of laser damage back"] },
    { id: "wenna", name: "Wenna", galaxy: "ember",  grown: true,  accent: "#d8b0f0", hull: ["#262434", "#433e5a", "#686284"], art: ["violet", "violet_light", "rock", "lilac"], look: "Threads and webs spun between rocks", learn: "Webs slow you near rich rocks", drop: "silk", modules: ["Silk Cargo: cargo that weighs nothing", "Web Spinner: enemies near you fly at half speed"] },
    { id: "oolm",  name: "Oolm",  galaxy: "shroud", grown: true,  accent: "#c8d47a", hull: ["#1c2a1c", "#36502e", "#5c7c44"], art: ["black", "moss", "olive", "warm"], look: "Soft jellies that pulse and split", learn: "Turn your lights off and they drift past", drop: "gel", modules: ["Lightless Drive: always on, enemies see you at half the distance", "Budding Bot: repairs HP slowly, even in combat"] },
    { id: "tesk",  name: "Tesk",  galaxy: "shroud", grown: false, accent: "#a0c0ff", hull: ["#1c2230", "#343e54", "#56627c"], art: ["ink", "navy", "plate", "frost"], look: "Squares inside squares, turned on a corner", learn: "Their prices move; a toll on every jump", drop: "glyphs", modules: ["Vault Cargo: survives your death", "Ledger: sell cargo anywhere for 70%"] },
    { id: "hush",  name: "The Hush", galaxy: "shroud", grown: null, accent: "#d070a0", hull: ["#140e1c", "#2a1f3a", "#463458"], look: "Other ships stuck together", learn: "Life in dark matter. Every species fears it", drop: "voidglass", modules: [] },
  ],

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
  // Named bosses: 2 per galaxy, each with its own name, picture and loot (stats and loot when its galaxy is built). of = faction or species, at = system of its lair.
  bosses: [
    { id: "oru",   name: "Oru",           of: "raiders", ship: "bigs", at: "fence" },
    { id: "quiet", name: "The Quiet One", of: "raiders", ship: "maxf", at: "fence" },
    { id: "krett", name: "",              of: "krett",                 at: "trikk" },
    { id: "wenna", name: "",              of: "wenna",                 at: "wehla" },
    { id: "oolm",  name: "",              of: "oolm",                  at: "lohun" },
    { id: "tesk",  name: "",              of: "tesk",                  at: "setik" },
    { id: "hive",  name: "The Hive",      of: "hush",    ship: "hive", at: "berth" },
    { id: "hush2", name: "",              of: "hush",                  at: "halo" },
  ],

  // The lab (docs/design/10-lab.md) lives in data/labgases.json, labmachines.json, labrecipes.json, labresearch.json and labtuning.json; GDD.lab is built from them at the end of this file.


  // NPC pilots, only in the Milky Way (docs/design/03-universe-zones.md).
  pilots: { perZone: { haven: [6, 10], frontier: [3, 5], badlands: [1, 2], void: [0, 0] }, lootSeconds: 10, xp: "share of damage" },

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
      paint:  { note: "Three paint channels: base (the dark hull, never changes), 1 (big panels = a look's colour), 2 (small accents = a look's accent). _dark = sides and undersides, worked out in the game (30% toward #20242e). paint_main/accent: the old models until they are rebuilt",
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
        station_white: ["metal"], station_grey: ["plate"], station_dark: ["iron"], solar: ["navy", 0, .4, .35], trim_orange: ["rust"], runway: ["ink"] },
      inside: { note: "Inside a ship: dark deck, the module grid as plates. Furniture is light grey on dark frames with thin cyan glowing edges and a few yellow accents (the user's reference); fixed colours, never the paint",
        deck_plate: ["iron"], furn_light: ["pale"], furn_mid: ["steel"], furn_dark: ["hull"], furn_yellow: ["yellow"], trim_glow: ["cyan", 2.4], trim_yellow: ["amber", 1.6],
        deck: ["ink"], tile: ["hull"], tile_edge: ["plate"], tile_engine: ["navy"] },
      rock:   { note: "Rocks and wrecks; the vein colour is set per mineral in the game",
        rock: ["rock"], rock_dark: ["hull"], rock_light: ["metal"], rock_plain: ["rock"], rock_plain_dark: ["hull"], wreck: ["iron"], wreck_burn: ["red", 1.8] },
      hush:   { note: "The Hush: dark violet bodies, one pink glow",
        hush_body: ["violet"], hush_dark: ["black"], hush_light: ["violet_light"], hush_glow: ["pink", 2.4] },
      sunlighter: { note: "The Sunlighter base: pale weathered stone, one cold white line of light",
        sl_stone: ["steel"], sl_stone_light: ["pale"], sl_stone_dark: ["rock"], sl_glow: ["white", 3] },
      hole:   { note: "A black hole: the black ball and its glowing disc, hot inside",
        hole: ["black", 0, 0, 1], hole_ring: ["white", 4], hole_disc_1: ["warm", 1.6], hole_disc_2: ["rust", 1.1], hole_disc_3: ["rust_dark", .8] },
      planet: { note: "Planets and suns, muted so they stay background",
        sand_1: ["dune"], sand_2: ["sand"], sand_3: ["umber"], sand_4: ["dune"], ring_1: ["sand"], ring_2: ["umber"], ring_3: ["dune"],
        ocean: ["ocean"], ocean_deep: ["navy"], ocean_shallow: ["ocean"], land: ["moss"], land_dark: ["moss"], land_dry: ["dune"], land_high: ["sand"], ice: ["pale"], cloud: ["white", 0, 0, .9, .35],
        moon_1: ["rock"], moon_2: ["plate"], moon_3: ["metal"], mars_1: ["rust_dark"], mars_2: ["rust_dark"], mars_3: ["sand"],
        sun: ["warm", 3], sun_hot: ["warm", 3.5], sun_dark: ["amber", 2.6] },
    },
    // Most triangles one model may have (measured on the prototype, rounded up).
    budget: [
      { what: "Nano, Micro, Mili, Mid Speed", tris: 2600 }, { what: "Mid Transporter, Big Speed", tris: 3500 },
      { what: "Big Transporter, Max, Max Speed", tris: 4500 }, { what: "Max Fighter, Max Transporter", tris: 2500, note: "new style: the whole ship with every gun and thruster" },
      { id: "detail", what: "Detail layer of a ship (new style; drawn on the player's ship only)", tris: 6000 },
      { id: "floor", what: "One floor inside a ship (player's ship only, one at a time, zoomed in on the fit screen)", tris: 15000 }, { id: "lab", what: "The lab (same on every ship)", tris: 1500 },
      { id: "station", what: "Station (every maker), Sunlighter base", tris: 25000 }, { id: "module", what: "Module (every size)", tris: 800 }, { id: "gun", what: "Gun, thruster", tris: 300 },
      { id: "rock", what: "Rock with ore", tris: 900 }, { id: "small", what: "Plain rock, ore piece, salvage, drop", tris: 100 }, { id: "wreck", what: "Wreck (all its chunks)", tris: 3000 },
      { id: "alien_s", what: "Alien or Hush scout, worker", tris: 1500 }, { id: "alien_m", what: "Alien or Hush warship, carrier", tris: 3000 }, { id: "alien_boss", what: "Alien or Hush boss", tris: 5000 },
      { id: "hole", what: "Black hole", tris: 1500 }, { id: "ringed", what: "Ringed planet", tris: 2000 }, { id: "planet", what: "Planet, sun, moon (Earth is the detailed one)", tris: 2000 },
      { id: "crew", what: "Human NPC ship of another company (hull, its mounts and engine slots; no floors, no detail layer)", tris: 2600 },
    ],
    // Ship models at real size (docs/design/06-art-style.md -> Ship model recipe). Metres; a ship's width is its short edge.
    // cell = one grid cell, the same in every ship (a module is the same machine everywhere), so a ship's size comes from its plan. lab = the room every ship has [across, along].
    scale: { cell: 7.27, person: 1.8, floor: 5, door: 2.4, window: 1.2, wall: 1, lab: [16, 9] },
    // Lights inside a ship (the game draws them deferred): a light_<kind> anchor in a floor model is a lamp 3.5 m above the deck. range in metres.
    lights: { warm: ["#ffcf9a", 12], cool: ["#cfe6ff", 12], lab: ["#e8f6ff", 10], red: ["#ff6a52", 10], teal: ["#62e3d2", 10] },
    camera: { fov: 40, height: 68, back: 30 }, // perspective; height and back in grid cells from the ship, looks at the ship. About 24° off straight down
    // Every model besides the human ships (docs/design/11-models.md). One model per kind. size = [smallest, largest] cells across;
    // budget = an id in art.budget. The Blender catalog (art/catalog.py) checks every model against both.
    models: [
      { id: "module",   family: "gear",     kinds: ["shield", "generator", "cargo", "repair", "pickup"], size: [0.9, 2],  budget: "module", note: "one per size of marks[].size, and M4 its own (_2x2_m4); lamps show the level" },
      { id: "gun",      family: "gear",     kinds: ["laser", "heavy"],                     size: [1.4, 1.8], budget: "gun", note: "turns round its origin; reaches 1.2 cells at most" },
      { id: "thruster", family: "gear",     kinds: ["thruster"],                           size: [0.7, 1],   budget: "gun" },
      { id: "rock",     family: "rocks",    kinds: ["round", "long", "split", "cluster", "cubic"],  size: [2, 4],     budget: "rock", note: "× 3 sizes: rockSize × universe.systems[].rich" },
      { id: "stone",    family: "rocks",    kinds: ["a", "b", "c"],                        size: [1, 6],     budget: "small" },
      { id: "piece",    family: "rocks",    kinds: ["ore"],                                size: [0.2, 0.4], budget: "small" },
      { id: "wreck",    family: "loot",     kinds: ["fresh", "old"],                       size: [2, 20],    budget: "wreck", note: "cut from any ship model" },
      { id: "salvage",  family: "loot",     kinds: ["crate"],                              size: [0.3, 0.5], budget: "small" },
      { id: "drop",     family: "loot",     kinds: ["teeth", "silk", "gel", "glyphs"],     size: [0.3, 0.5], budget: "small" },
      { id: "station",  family: "stations", kinds: ["wheel", "disc", "rings", "piers"],    size: [100, 160], budget: "station", note: "Earth Station (disc) is built at its game size, 105" },
      { id: "base",     family: "stations", kinds: ["sunlighter"],                         size: [190, 210], budget: "station" },
      { id: "sun",      family: "space",    kinds: ["star"],                               size: [8, 12],    budget: "planet", note: "background, not to scale" },
      { id: "planet",   family: "space",    kinds: ["rocky", "terran", "gas", "moon"],     size: [2, 10],    budget: "planet", note: "background, not to scale" },
      { id: "ringed",   family: "space",    kinds: ["gas"],                                size: [8, 16],    budget: "ringed" },
      { id: "hole",     family: "space",    kinds: ["black"],                              size: [28, 32],   budget: "hole" },
      { id: "alien",    family: "aliens",   kinds: ["krett", "wenna", "oolm", "tesk", "hush"], roles: { scout: 4, worker: 7, warship: 12, carrier: 16, boss: 22 },
        budgets: { scout: "alien_s", worker: "alien_s", warship: "alien_m", carrier: "alien_m", boss: "alien_boss" }, note: "roles = cells long" },
      { id: "lab",      family: "lab",      kinds: [],                                      size: [2, 2.4],  budget: "lab", note: "the lab room on its own (rim walls on three sides), for pictures only, not shipped; on a ship it is the part without walls" },
      { id: "astation", family: "aliens",   kinds: ["krett", "wenna", "oolm", "tesk"],     size: [140, 160], budget: "station" },
      // The kept candidate races (docs/design/13-races.md): scout, worker and warship are in art/race_<id>.py; these are the working fleet and the station.
      { id: "race",     family: "races",    kinds: ["merrow", "myriad", "ossa", "sparr", "torin", "umbra"], roles: { miner: 9, fighter: 8, transporter: 15, boss: 22 },
        budgets: { miner: "alien_m", fighter: "alien_m", transporter: "alien_m", boss: "alien_boss" }, note: "roles = cells long; every one has a hold and a place for passengers and a weapon of its race (never a laser)" },
      // Humans outside the player's company (decisions 2026-12-13): Earth Mining's own ships, roles = cells long (the classes they fly in Sol).
      { id: "crew",     family: "crew",     kinds: ["miner", "hauler", "patrol"], roles: { miner: 10.5, hauler: 7, patrol: 8 },
        budgets: { miner: "crew", hauler: "crew", patrol: "crew" }, note: "the human tech language in the company's livery (crew_1 khaki, crew_2 hazard yellow), never the player's paint" },
      { id: "rstation", family: "races",    kinds: ["merrow", "myriad", "ossa", "sparr", "torin", "umbra"], size: [140, 160], budget: "station" },
    ],
  },

  // Waiting for the user, answered on the Questions page (design/questions.html). rec = the recommended option.
  // When answered: apply it, log it in docs/decisions.md and delete it here.
  // kind "q" = one answer, 2-5 options, exactly one rec; kind "v" = variants, pick any, 2-20 options, at least one rec.
  // topic groups the page; info = the longer text behind "Read more" (paragraphs split by a blank line); round = which planning round asked it.
  // The page adds to every question: "You decide after research", "I don't know", "Explain better" and a free text field.
  openQuestions: [
    // ---------- Pace of the year ----------
    { id: "galaxy-split", topic: "Pace of the year", kind: "q", round: 1,
      q: "How should the 365 hours split between the four galaxies?",
      why: "Today the Milky Way ends at hour 24, Ember at 75, Shroud at 210, the Halo at 365. The Halo would be 155 hours with one enemy (the Hush): the risk of a boring end.",
      info: "Research on long games says: the gap between big new things may grow, about 1.5-2x each time, but never more than about a week of play without a new mechanic, and a new place should reset how strong you feel.\n\nThe Sunlighter base at hour 24 is decided, so the Milky Way stays about 24 h. The question is how the other 340 h are shared. Shroud has the most content (Oolm, Tesk, the Scar, the Hush in the Hollow). The Halo has 6 systems and the Hush only.\n\nShort galaxies feel fresh; long ones need more systems, bosses and side goals inside them. Whatever is picked, balance.js gets the new hours and the ship prices follow.",
      options: [
        { a: "Keep 24 / 51 / 135 / 155 h and fill the Halo with endgame goals (M4 collection, harder bosses)" },
        { a: "Growing: 24 / 66 / 120 / 155 h (Ember longer, Shroud shorter); the Halo is the long endgame", },
        { a: "Even after the Milky Way: 24 / 110 / 115 / 115 h", },
        { a: "Halo short: 24 / 80 / 160 / 100 h; the last weeks are spent finishing M4 everywhere, not in one galaxy", rec: true, info: "Every galaxy stays useful to the end: M4 parts need ores and salvage from all four." },
      ] },
    { id: "endgame", topic: "Pace of the year", kind: "q", round: 1,
      q: "What does a player do after owning everything (after about a year)?",
      why: "The game has no ending (decided). Players who finish will look for a reason to keep flying.",
      info: "Options seen in other games: new content in updates (Stardew, Terraria), a harder version of the world (new game plus), a restart with a lasting bonus (prestige, common in idle games), collections and records.\n\nA restart fights the core goal 'own everything'. Updates cost you time. Harder bosses and collections are cheap because they reuse what exists.",
      options: [
        { a: "Nothing special: the year is the game; more galaxies may come in updates" },
        { a: "Collections and harder boss tiers: every boss returns at Veteran and Elite strength with its own paint or title", rec: true },
        { a: "Past the Halo: endless seeded systems, each harder than the last, with records" },
        { a: "New game plus: start again with your paints and achievements, enemies twice as strong" },
      ] },
    { id: "daily-hook", topic: "Pace of the year", kind: "q", round: 1,
      q: "What brings the player back every day?",
      why: "The game is built for 1 hour a day. Today only the lab (8 h offline) waits for you.",
      info: "Kind daily hooks give something without punishing a missed day. Mean hooks are streaks that reset, or rewards that expire. The research says timers should never be the only fun thing, and a full timer should show that it is full.\n\nThe lab already fits a daily rhythm: start long jobs at the end of a session, collect at the start of the next.",
      options: [
        { a: "Only the lab, as today" },
        { a: "The lab plus a daily relay order: the first 3 contracts each day pay double; missed days are not lost (up to 3 days bank up)", rec: true },
        { a: "The lab plus weekly bosses: each named boss respawns once a week" },
        { a: "A daily login reward" },
      ] },
    { id: "difficulty", topic: "Pace of the year", kind: "q", round: 1,
      q: "Is there a difficulty choice?",
      why: "Enemy strength depends only on the place (decided). Some players want an easier or harder game.",
      options: [
        { a: "No: one game for everyone, as decided", rec: true },
        { a: "A Relaxed setting: enemies do half damage, losing a ship costs nothing" },
        { a: "A Hard setting only: enemies stronger, the lost ship's buy-back 25%" },
      ] },

    // ---------- The start ----------
    { id: "teach", topic: "The start", kind: "q", round: 1,
      q: "How does the game teach the first hour?",
      why: "There is no tutorial today. The first 5 minutes must give a fly, a rock, a sale and a fitted module, or the player leaves (research: median day-1 return is about 22 %).",
      info: "Ways to teach: by missions (Earth Control asks for one thing at a time), by pop-up steps that block the game, or by short hints the first time something happens. The intro film (decided) comes before all of it.\n\nTeaching through missions keeps the voice of Earth's Mining Office (dry corporate humour) and adds no new screen.",
      options: [
        { a: "Night shift becomes a short chain: fly here, mine 3 rocks, sell, fit the module you bought; Earth Control talks, nothing blocks", rec: true },
        { a: "Hints only: a one-line tip the first time you meet each thing" },
        { a: "A guided tutorial with arrows that pauses the game" },
        { a: "Nothing: players learn by trying" },
      ] },

    // ---------- The universe (M6) ----------
    { id: "system-make", topic: "The universe", kind: "q", round: 1,
      q: "How are the 30 other star systems made?",
      why: "Each needs a star, planets, maybe a belt and a station, its two ores, enemies and something to remember it by.",
      info: "Hand-made systems are the best and the slowest. A short recipe per system in data (star, planets, belt, station look, one special feature) lets the seed place the rest, so each system is a few lines of data. Fully seeded systems are fast and forgettable.",
      options: [
        { a: "Each system by hand, like Sol" },
        { a: "A short recipe per system in data (star, planets, belt, station, one special feature); the seed places rocks and enemies", rec: true },
        { a: "Seeded from the star type, nothing by hand" },
      ] },
    { id: "system-features", topic: "The universe", kind: "v", round: 1,
      q: "What should make a star system memorable? Pick every feature you like.",
      why: "Each system gets one or two of these, so the 31 systems feel different (decided: each system holds a clue).",
      info: "Each feature is a few rules plus a model or effect. Picked ones go into the system recipes; one feature can repeat in a few systems.",
      options: [
        { a: "Asteroid belt ring: a dense ring of rich rocks", rec: true },
        { a: "Nebula: hides you and enemies inside it", rec: true },
        { a: "Comet: crosses the system on a path, rare ore in its tail" },
        { a: "Mega-wreck: a huge old ship to loot piece by piece", rec: true },
        { a: "Gas giant: the lab collects twice as fast near it", rec: true },
        { a: "Ion storm: a moving cloud that drains shields" },
        { a: "Binary stars: two suns, a hot zone between them" },
        { a: "Pulsar beam: a sweeping beam you must not cross" },
        { a: "Ice field: rocks that slow you on contact" },
        { a: "Gravity well: a slingshot that throws you faster" },
        { a: "Minefield: old mines left from a war", rec: true },
        { a: "Ancient beacon: a Sunlighter clue you decode" },
        { a: "Wandering trader: a ship that sells rare modules, moves each day" },
        { a: "Shipyard station: sells ships only here" },
        { a: "Rogue planet: a dark planet drifting through" },
        { a: "Ruin field: Sunlighter stones, history lines" },
        { a: "Solar flare: every few minutes the star flares, hide behind a planet" },
        { a: "Abandoned station: no safe zone, rich loot" },
        { a: "Pirate den: a Wakeful base you can clear" },
        { a: "Quiet system: nothing hostile, only calm mining" },
      ] },
    { id: "zone-shape", topic: "The universe", kind: "q", round: 1,
      q: "What shape do zones have inside a system?",
      why: "Zones (Haven, Frontier, Badlands, Deep Void) are areas inside systems (decided). Their shape decides how a player reads danger.",
      info: "Rings are easy to read on the map and fit the rim and jump ring: safe in the middle, danger outside, so jumping always means passing danger. Wedges let a system be half safe. Blobs placed per system are the most varied and the hardest to read.",
      options: [
        { a: "Rings: Haven round the station, then Frontier, Badlands at the edge", rec: true },
        { a: "Wedges round the star, one zone each" },
        { a: "Blobs placed by hand per system" },
        { a: "One zone per whole system" },
      ] },
    { id: "stations-where", topic: "The universe", kind: "q", round: 1,
      q: "Which systems have a station?",
      why: "At most one per system (decided). A station is where you sell, buy, save and respawn.",
      options: [
        { a: "Every system except the black holes", rec: true },
        { a: "About half: travel to sell matters more" },
        { a: "Only the owner's home systems (2-3 per galaxy)" },
      ] },
    { id: "jump-feel", topic: "The universe", kind: "q", round: 1,
      q: "How does crossing a black hole look and play?",
      why: "It is the big moment of each galaxy (4 times in the game).",
      options: [
        { a: "A short tunnel scene (about 10 s, skippable after the first time)", rec: true },
        { a: "A flight through the hole's disc you can fail (you come out damaged)" },
        { a: "Instant, like a normal jump" },
      ] },

    // ---------- Danger (M5) ----------
    { id: "encounters", topic: "Danger", kind: "q", round: 1,
      q: "How do enemies meet you in Badlands?",
      why: "Badlands enemies attack on sight (decided). How they are placed decides if danger feels fair.",
      info: "Patrols move and find you. Outposts stay, so you can plan, clear them and come back later. Ambushes punish mining. A mix of patrols and outposts is what most space games use.",
      options: [
        { a: "Patrols of 2-4 ships flying routes" },
        { a: "Outposts: fixed nests you clear, they come back later" },
        { a: "Patrols and outposts both", rec: true },
        { a: "Ambushes while you mine" },
      ] },
    { id: "enemy-tricks", topic: "Danger", kind: "v", round: 1,
      q: "Which enemy behaviours do you want? Pick every one you like.",
      why: "Today the only enemy follows you and shoots. Each faction should fight differently.",
      info: "Each picked behaviour goes to one faction or species (in brackets my idea where it fits).",
      options: [
        { a: "Kiter: stays at its longest reach (Wakeful)", rec: true },
        { a: "Rusher: flies straight at you, strong up close (Krett)", rec: true },
        { a: "Flees at low HP and calls friends (Krett packs)", rec: true },
        { a: "Shield escort: protects a weaker ship" },
        { a: "Healer: repairs others" },
        { a: "Mine layer: drops mines behind it" },
        { a: "Swarm: many tiny drones (the Hush)", rec: true },
        { a: "Sniper: very long reach, slow" },
        { a: "Cloaker: invisible until it fires" },
        { a: "EMP: empties your battery" },
        { a: "Tractor: pulls you closer" },
        { a: "Thief: steals cargo and runs (Wakeful)", rec: true },
        { a: "Web: slows you (Wenna)", rec: true },
        { a: "Light-hunter: attacks what shines, ignores you if lights are off (Oolm)", rec: true },
        { a: "Toll ship: blocks a jump arc until paid or killed (Tesk)" },
        { a: "Merger: two damaged ships join into one stronger (the Hush)" },
        { a: "Carrier: launches small ships" },
        { a: "Berserker: stronger the lower its HP" },
      ] },
    { id: "boss-shape", topic: "Danger", kind: "q", round: 1,
      q: "What is a boss fight like?",
      why: "8 named bosses (decided). A boss is too strong for the ship you arrive with, but some fully fitted ship can beat it (decided).",
      options: [
        { a: "A big ship with phases: at 66 % and 33 % HP it changes how it fights", rec: true },
        { a: "A big ship with helpers that keep coming" },
        { a: "A lair with hazards (mines, storm) round a strong ship" },
        { a: "Just a very strong ship" },
      ] },
    { id: "boss-again", topic: "Danger", kind: "q", round: 1,
      q: "Can a boss be fought again?",
      options: [
        { a: "Yes, it comes back after 10 hours of play, with less loot the second time", rec: true },
        { a: "Once a week in real time" },
        { a: "Only once" },
      ] },

    // ---------- Ships and economy ----------
    { id: "gap-fillers", topic: "Ships and economy", kind: "v", round: 1,
      q: "What fills the long gaps between two ships? Pick every one you like.",
      why: "Late in the year the next ship is 40-90 hours away. Research: more than 3-4 sessions with nothing new is where players leave. Something smaller must always be close.",
      info: "Each pick becomes a goal under a week away (the research's short / medium / long ladder: always a goal under 5 minutes, under 1 hour, under 1 week).",
      options: [
        { a: "Paints (decided: 3 bought, 2 won)", rec: true },
        { a: "Alien modules from each home system", rec: true },
        { a: "Boss trophies: a part of each boss to mount on your ship" },
        { a: "Lab upgrades (already built)", rec: true },
        { a: "Skill keystones", rec: true },
        { a: "Hull variants: the same class in another shape (like the second Max Fighter)", rec: true },
        { a: "Named unique modules crafted from salvage" },
        { a: "Station standing: favours, discounts, a berth" },
        { a: "History page entries and clues", rec: true },
        { a: "Achievement rewards" },
        { a: "Engine trail colours" },
        { a: "Naming your ships" },
        { a: "Chains of contracts with a big last pay" },
        { a: "Star map pieces that point to secrets", rec: true },
        { a: "Jackpot rocks: a rare huge rock in a system once a day" },
        { a: "A ship-in-a-bottle trophy shelf in the Garage" },
      ] },
    { id: "hull-variants", topic: "Ships and economy", kind: "q", round: 1,
      q: "Do ship classes get other hull shapes (like the second Max Fighter model)?",
      why: "A second shape of a class is a strong gap filler and a model the player sees all the time.",
      options: [
        { a: "Yes, same numbers, another look; bought or won", rec: true },
        { a: "Yes, small trade-offs (a little more cargo, a little less speed)" },
        { a: "No: one shape per class" },
      ] },
    { id: "ach-rewards", topic: "Ships and economy", kind: "q", round: 1,
      q: "What does an achievement give?",
      why: "Open since 2026-12-15: they may give rewards, which kind is not decided.",
      options: [
        { a: "Nothing, like Steam" },
        { a: "Titles and paints only (looks, never power)", rec: true },
        { a: "Lode" },
        { a: "Skill points" },
      ] },
    { id: "money", topic: "Ships and economy", kind: "q", round: 1,
      q: "How does the game earn money, if at all?",
      why: "Antimatter exists as a premium currency that does nothing (decided 2026-12-12). It must get a job or go.",
      info: "Paying to skip timers or buy power fights the 'no pressure' feel and the research says it feels bad. A free first part and one purchase matches the story gate: the Sunlighter base (hour 24) is where the Milky Way ends and the black hole opens. Cosmetics only is the friendliest free model but earns least. The repo is public (CC BY-NC-ND), so a paid web build needs the server to check purchases.",
      options: [
        { a: "Free forever, no money; remove Antimatter" },
        { a: "The Milky Way free; one purchase opens the black hole and the rest", rec: true },
        { a: "Free, Antimatter buys looks only (paints, hull variants)" },
        { a: "Free, Antimatter also skips lab timers" },
        { a: "Paid in the stores, free on the web" },
      ] },

    // ---------- Depth (M7) ----------
    { id: "skill-fill", topic: "Depth", kind: "q", round: 1,
      q: "Can the player take every skill by the end of the year?",
      why: "One point per level (about 59 levels in a year) plus bosses and missions (decided). The board's size decides if builds matter.",
      options: [
        { a: "Yes, the whole board by the end: fits 'own everything'", rec: true },
        { a: "About 70 %: you choose a build, respec is useful" },
        { a: "About 40 %: strong builds, frequent respec" },
      ] },
    { id: "mission-kinds", topic: "Depth", kind: "v", round: 1,
      q: "Which kinds of story missions do you want? Pick every one you like.",
      why: "Chapters are 6, 6, 6, 4 missions plus two side threads of 4 (decided); story missions are about peoples and the secret, never 'deliver this ore' (decided).",
      options: [
        { a: "Find a hidden place from a clue", rec: true },
        { a: "Scan anomalies on the map", rec: true },
        { a: "Recover a black box from a wreck", rec: true },
        { a: "Decode an alien signal", rec: true },
        { a: "Survive a storm or a wave of enemies" },
        { a: "Escort a ship" },
        { a: "Chase a fleeing ship" },
        { a: "Defend a station" },
        { a: "Place beacons in a pattern" },
        { a: "Sample a nebula with the lab", rec: true },
        { a: "Sneak past patrols (lights off)" },
        { a: "Rescue a stranded pilot" },
        { a: "Solve a star-map puzzle", rec: true },
        { a: "Bring an alien artefact to the lab", rec: true },
        { a: "Clear a boss lair", rec: true },
        { a: "Follow a Hush trail" },
        { a: "Race through rings" },
        { a: "Collect history fragments across a galaxy" },
      ] },
    { id: "lab-keystone", topic: "Depth", kind: "q", round: 1,
      q: "What is the lab's keystone on the skill board?",
      why: "Open on the board (card keystones): the Build branch needs a keystone that makes the lab better.",
      options: [
        { a: "A second craft slot: two crafts at once", rec: true },
        { a: "Offline time 8 h → 16 h" },
        { a: "Auto cells: crafts fuel cells by itself when the store runs low" },
        { a: "Gas twice as fast in Badlands and Void" },
      ] },

    // ---------- Aliens and the far galaxies ----------
    { id: "races-canon", topic: "Aliens", kind: "q", round: 1,
      q: "What happens to the six kept candidate races (Merrow, Myriad, Ossa, Sparr, Torin, Umbra)?",
      why: "Their models exist; which become canon is your choice (decided). Decided too: extra species wait first.",
      options: [
        { a: "Wait: none in the first year; they are the next galaxies after the Halo", rec: true },
        { a: "One or two as minor factions in Shroud and the Halo, to fill the long galaxies" },
        { a: "All six as neutral traders spread over the galaxies" },
        { a: "Drop them" },
      ] },
    { id: "hush-ideas", topic: "Aliens", kind: "v", round: 1,
      q: "What makes the Hush frightening? Pick every one you like.",
      why: "The Hush is the one enemy every species fears (decided). It ends the year, so it must feel different from everything before.",
      options: [
        { a: "Unseen until close: no marker, only a ripple", rec: true },
        { a: "Grows from wrecks: eats dead ships and gets bigger", rec: true },
        { a: "Merges: two Hush ships join into one" },
        { a: "Drawn to engine heat: drifting quietly is safe", rec: true },
        { a: "Darkness: lamps and HUD flicker near it" },
        { a: "Copies: wears pieces of ships it ate, even yours" },
        { a: "Silence: alien chat stops when it is near", rec: true },
        { a: "Swarms out of burned-out stars on a timer" },
        { a: "Eats stations: a station can fall and come back" },
        { a: "Cannot be killed, only driven off (except bosses)" },
      ] },
    { id: "halo-special", topic: "Aliens", kind: "v", round: 1,
      q: "What is special about the Halo, the galaxy the Sunlighters built? Pick any.",
      options: [
        { a: "Perfect systems: rings of planets in exact patterns", rec: true },
        { a: "Machines still working: gates, mirrors, a Dyson shell piece", rec: true },
        { a: "Sunlighter tech in the lab: one research per system" },
        { a: "Only M4 ores and tier-5 salvage", rec: true },
        { a: "No stations: you live from your lab and cargo" },
        { a: "The last star map, pointing past the Halo", rec: true },
        { a: "Systems that move on the map" },
      ] },

    // ---------- Look, sound and release ----------
    { id: "ore-looks", topic: "Look, sound and release", kind: "q", round: 1,
      q: "Which rock look do the other nine ores get? (Iron is Cubic.)",
      why: "Waiting on the board since 2026-12-10 (card ore-look). Five looks were ranked: Crack nodes, Cubic, Crackle crust, Basalt columns, Glowing cracks.",
      options: [
        { a: "One look per tier: tier 1 Cubic, 2 Crack nodes, 3 Crackle crust, 4 Basalt columns, 5 Glowing cracks", rec: true },
        { a: "All Cubic, only the colour changes" },
        { a: "Every rock picks one of the five at random; colour shows the ore" },
      ] },
    { id: "music", topic: "Look, sound and release", kind: "q", round: 1,
      q: "What should the game sound like (from M7)?",
      options: [
        { a: "Dark ambient synth, slow pads, sparse", rec: true },
        { a: "Industrial: machines, hums, metal" },
        { a: "Sparse orchestra" },
        { a: "Chiptune to match the pixel GUI" },
      ] },
    { id: "first-public", topic: "Look, sound and release", kind: "q", round: 1,
      q: "When do strangers first play it?",
      why: "Real players give the numbers balance.js only guesses today (card measure).",
      options: [
        { a: "When the Milky Way is complete (about 24 hours of play): a free web beta", rec: true },
        { a: "Now, as an open alpha of Sol" },
        { a: "Only when all four galaxies are done" },
      ] },
  ],

  // Galaxy by galaxy. No deadline, so no weeks; if something must wait, species wait first.
  // How fast the player should progress. Checked by: node tools/balance.js. Explained in docs/design/08-progress.md.
  balance: {
    tolerance: 0.1,   // a step may be this much too early or late
    fastest: 0.6,     // a player who always does the best-paid thing still needs at least this share of the time
    day: { mine: 0.4, contract: 0.4, hunt: 0.2 }, // how a normal player spends the time
    // by = hour when this ship is bought (or, for a step without a new ship, when its modules are all bought).
    // Then it is filled with modules of this level. 1 hour = 1 day for a normal player.
    path: [
      { ship: "nano",  mark: 1, place: "milky", by: 0 },
      { ship: "micro", mark: 1, place: "milky", by: 0.5 },
      { ship: "mili",  mark: 1, place: "milky", by: 3 },
      { ship: "mids",  mark: 2, place: "milky", by: 10 },
      { ship: "midt",  mark: 2, place: "ember",  by: 24 },
      { ship: "bigs",  mark: 2, place: "ember",  by: 45 },
      { ship: "bigt",  mark: 3, place: "ember",  by: 75 },
      { ship: "max",   mark: 3, place: "shroud", by: 115 },
      { ship: "maxs",  mark: 3, place: "shroud", by: 160 },
      { ship: "maxf",  mark: 3, place: "shroud", by: 210 },
      { ship: "maxt",  mark: 3, place: "halo",   by: 265 },
      { ship: "maxt",  mark: 4, place: "halo",   by: 365, also: { "laser:4": 16, "thruster:4": 8 } },
    ],
    // Guesses about playing. Replace them with measured values once the game runs.
    guess: {
      busy: 0.6,            // share of the time really spent working; the rest is looking, fitting, reading the map
      rockGap: 510,         // px between two rocks (2 per screen)
      straight: 0.6,        // average speed compared to top speed
      look: 3,              // seconds to see and click the next rock
      pickup: 1.35,         // seconds to pick it up
      dock: 20,             // seconds to sell and leave
      contractMinutes: 10,
      findEnemy: 45,        // seconds between two fights
      enemyFill: 0.4, bossFill: 0.6, enemyAim: 0.7, // how much of its slots an enemy uses, how often it hits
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
// GDD.universe as the pages and tools read it: the galaxies and the star systems come from data/ (galaxies.json, starmap.json), the rules stay here.
window.GDD.universe.galaxies = window.GDD.galaxies;
window.GDD.universe.systems = window.GDD.starmap;

// GDD.lab, the lab's numbers in the shape the design pages and art/shipkit.py read (collectors, upgrade, machines, queue, crafts, research, offlineHours), from the topics in data/.
{
  const D = window.GDD_DATA, t = (D.labtuning || []).find(e => e.id === 'default');
  if (t) window.GDD.lab = {
    collectors: D.labgases.map(g => Object.assign({ gas: g.id }, g)),
    upgrade: Object.assign({ coins: t.upgrade.lode }, t.upgrade), machines: D.labmachines, queue: t.queue, crafts: D.labrecipes, research: D.labresearch,
    offlineHours: t.offlineHours, maxLevel: t.maxLevel, partsMax: t.partsMax, places: t.places,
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
  if (trade) { R.resourceValue = trade.resourceValue; R.sellShare = trade.sellShare; }
  if (levels && window.GDD.xp) R.xp = Object.assign({ perLevel: levels.perLevel }, ...window.GDD.xp.map(e => ({ [e.id]: e.xp })));
  if (start) R.start = { coins: start.lode, ship: start.ship, modules: start.modules, fitting: start.fitting };
}
