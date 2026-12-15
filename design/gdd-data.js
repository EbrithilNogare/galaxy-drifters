/* Galaxy Drifters — design data (single source of truth for lists & numbers)
 *
 * Read by design/gdd.html (the visual design document) via <script src>.
 * Prose rules live in docs/design/*.md. Numbers and lists live HERE.
 * When you change a design value, change it here and the visuals update.
 *
 * Conventions
 *  - Ships are classes with a fixed inner grid, laser slots and engine slots (see `ships`). Ship faces UP.
 *  - Looks are only paint / shape. They never change the grid.
 *  - Module outputs are M1 values; marks[].mult scales them.
 *  - Rules that use these numbers: design/ship-rules.js (code) and docs/design/01-ship.md (text).
 *  - Pictures: low poly 3D models (art below, docs/design/06-art-style.md). Until the design doc is redrawn it still shows the old
 *    code-drawn sprites: ship-sprites.js, ship-interiors.js, world-sprites.js, station-sprites.js.
 */
window.GDD = {
  meta: { title: "Galaxy Drifters", version: "0.6", updated: "2026-12-07" },

  // Section ids used by the visual doc (gdd.html) and the markdown docs.
  sections: [
    { id: "ship",      title: "Ships",         doc: "docs/design/01-ship.md" },
    { id: "space",     title: "Space view",    doc: "docs/design/05-energy-flight.md" },
    { id: "loop",      title: "Core loop",     doc: "docs/design/00-vision.md" },
    { id: "progress",  title: "Progress",      doc: "docs/design/08-progress.md" },
    { id: "build",     title: "Fitting",       doc: "docs/design/01-ship.md" },
    { id: "modules",   title: "Modules",       doc: "design/gdd-data.js#modules" },
    { id: "power",     title: "Power",         doc: "docs/design/01-ship.md" },
    { id: "resources", title: "Resources",     doc: "docs/design/02-resources.md" },
    { id: "craft",     title: "Module costs",  doc: "docs/design/02-resources.md" },
    { id: "universe",  title: "Universe",      doc: "docs/design/03-universe-zones.md" },
    { id: "zones",     title: "Zones & NPCs",  doc: "docs/design/03-universe-zones.md" },
    { id: "stations",  title: "Stations",      doc: "docs/design/03-universe-zones.md" },
    { id: "lab",       title: "The lab",       doc: "docs/design/10-lab.md" },
    { id: "combat",    title: "Combat & death",doc: "docs/design/04-combat-death.md" },
    { id: "world",     title: "World",         doc: "docs/design/09-world.md" },
    { id: "system",    title: "Design system", doc: "docs/design-system.md" },
    { id: "ui",        title: "UI & controls", doc: "docs/design/07-ui-controls.md" },
    { id: "art",       title: "Art style",     doc: "docs/design/06-art-style.md" },
    { id: "tech",      title: "Tech",          doc: "docs/architecture.md" },
    { id: "roadmap",   title: "Roadmap",       doc: "design/gdd-data.js#roadmap" },
  ],

  // Technology (see docs/architecture.md)
  tech: {
    stack: [
      { id: "csharp",    name: "C#",                role: "The one language of the game. The rules (Sim) are plain C# with no engine; Unity code (View) only draws, plays sound and turns input into commands" },
      { id: "engine",    name: "Unity 6.7 LTS + URP", role: "Engine and renderer: low poly 3D models on the flat play plane, slightly tilted camera, real lights. IL2CPP for web, Android and iOS" },
      { id: "ugui",      name: "uGUI",              role: "Everything you click, read in a panel or type: Canvas screens built in C# from the UI kit (pixel frames, Departure Mono), never hand-edited prefabs" },
      { id: "nunit",     name: "NUnit (dotnet for the Sim)", role: "Tests of the Sim and its scenarios run with dotnet in any session, without Unity; Unity's own test runner covers the View" },
      { id: "pwa",       name: "Our WebGL template", role: "Plain web page, landscape; PWA install later; gzip files with Unity's decompression fallback" },
      { id: "native",    name: "Unity native Android / iOS", role: "Store apps built by Unity itself, from the same project (not Capacitor)" },
      { id: "pages",     name: "GitHub Pages",      role: "Hosts the web build, free for a public repository; started by hand from GitHub Actions" },
      { id: "worker",    name: "Cloudflare Workers + D1", role: "Accounts, cloud saves and the remote balance config on the free plan; TypeScript in server/, deployed by GitHub Actions" },
      { id: "newrelic",  name: "New Relic",         role: "Logs and errors from the server and the game; Claude reads them" },
      { id: "gameci",    name: "GameCI on GitHub Actions", role: "Compiles and tests Unity on every push, builds web, Android and iOS by hand; the free Personal licence" },
    ],
    // Feature plugins, one folder each in game/Assets/_Game/Features/. Remove the folder and its two feature-list lines and the game still runs.
    features: [
      { id: "flight",     deps: [],                    milestone: "M1", desc: "Thrust, turn, camera follow" },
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
      { id: "achievements", deps: [],                  milestone: "M1", desc: "Pictures for the player, no effect in the game: counters fed by the events data/achcounts.json names, goals, the honeycomb screen in Settings, a popup, saved in the save" },
      { id: "settings",   deps: [],                    milestone: "M1", desc: "The gear screen: Graphics (anti-aliasing, quality, GUI scale) and the sections other features and the Debug plugin add (Achievements, Account, Debug)" },
    ],
  },

  // UI layout (landscape). Positions are for the HUD mockups.
  ui: {
    orientation: "landscape",
    // Point-to-move (like Diablo): the ship flies to a PLACE, never "in a direction".
    // Holding keeps re-targeting the place under the pointer, so it feels like steering.
    // Camera keeps the ship centred.
    movement: {
      hold:  "Hold finger / left mouse: ship keeps flying toward the point under it.",
      tap:   "Tap / click: ship flies to that spot and stops there.",
      release: "Releasing a hold = the last point becomes the destination.",
      keys:  "W A S D: secondary, direct thrust (desktop only).",
    },
    hud: [
      { id: "status",  pos: "top-left",     name: "One glass panel: the level hexagon (the rank's star class and its step stars on an orbit, the level's number, XP as light along the edge), then rows HP, shield, energy, cargo: an icon and a slanted bar with value/max inside, the slashes in one column; a hit flashes the edge and leaves a pale lag, a repair runs chevrons, a full hold turns amber with hazard stripes; Lode and Antimatter under it" },
      { id: "zone",    pos: "below the map", name: "Place name in the zone colour, the map's rim too; Docked in amber over a station" },
      { id: "radar",   pos: "top-right",    name: "Hexagon map: ships, and the station as a grey disc. The side of its rim toward the station is light blue. Click = galaxy map" },
      { id: "station", pos: "menu, only at a station", name: "Trade (sell cargo, buy modules and cells) · Garage (board or buy a ship), amber keys" },
      { id: "menu",    pos: "left of the map", name: "Hexagon keys with an icon and a name: Fit (hull plan) · Lab · Missions · Settings (gear: Graphics, Achievements, Account, Debug); at a station also Trade · Garage. Pointing at one says what it does" },
      { id: "target",  pos: "round and above a ship", name: "Corner brackets round a clicked ship in its colour (green ally, grey neutral, orange hostile, red under attack); a ship you may fight also gets its name and thin shield and HP bars above them" },
    ],
    // Every screen of the playable space view, as text. Rules behind them: docs/design/*.md.
    screens: [
      { id: "fit", name: "Fit", open: "Fit button, anywhere outside combat", parts: [
        "Across the top, the ship's numbers as the HUD's stat rows, two rows of four: HP, shield, battery, power in use, cargo, speed, damage, regen. Each bar is full at the most this hull can reach in that number (power: at what the modules make), with ten even ticks. What the held module would change shows on the bar (green gained, red lost) with the change beside it.",
        "At the left, small floor keys: Deck over a big number, one per deck, and Hull (outside, for lasers) with a laser.",
        "In the middle, the ship in 3D, nose up, seen from behind and above at a slight tilt so its shape reads: the same hull as in flight, cut open just above the chosen deck so that deck (and the ones under it) shows inside; the Hull key shows the whole outside. Every place is a tile on the model: the deck's own grid cells, the engine tiles behind the grid under the thruster of that slot, the laser slots on the hull's gun mounts. Every fitted module stands on its cells as its own 3D model (a 2 x 2 module covers exactly four cells), a fitted laser as its gun (pulse or heavy); the hull has no gun where no laser is fitted. A line under it says what to do, the module in hand, or why the ship refused.",
        "At the right, the modules you own: a square grid of their 3D models seen at an angle, with the name under each, the kind's colour at its foot, the mark in its corner and how many are free of how many owned, by kind.",
        "Drag a module from the list onto the ship (or tap it, then tap a place): its 3D model is picked up and carried over the ship; over a place it snaps onto the cells it would take, edged and lit green, or shows red where it cannot go. Places where it fits get an orange edge. Dropping it on a fitted module swaps them, if it fits; if not, the old one stays. Drag a fitted module to another place to move it, or back onto the list to take it out; tap one to take it out.",
        "Buying is only in Trade." ] },
      { id: "lab", name: "Lab", open: "Lab button (flask), anywhere", parts: [
        "The Lab button zooms from the whole ship onto its lab. The left of the screen is the lab room as the ship's own 3D interior model (floor 1 only, never a turret or anything of the outside) seen from above at an angle, with a glass plate on a pin over every machine: a tank's gas, how full it is and its rate an hour (or the time left on its upgrade), the crafter's job and queue, the research desk's topic, the specimen tube's research progress, the cell store's cells, the rack's parts. Each tank shows its level through its glass: a dark cover over the empty part, a line at the level, marks at a quarter, a half and three quarters.",
        "Over the room: a hint at the top, and at the bottom the Flow key (lights the gas lines to the crafter, and from it to the store and the rack; they also light for the gas of the job that crafts and for the tank you chose) with a line for what finished last.",
        "The right of the screen is the lab's menu, always open: tabs Collect, Craft and Research, and under them what runs now (one upgrade, one craft, one research, each with the time left). Press a machine or its plate: it is selected (its plate lit orange) and its tab opens at its part; the camera stays on the room.",
        "Collect: four tall glass tubes (the tube bench) with symbol, level, amount and the gas glowing to its level; a press chooses one. Under them the rate an hour (the place and the research counted), the time until full, and the chosen collector's next level, cost, level needed, time and Upgrade.",
        "Craft: recipes with gas costs and time, an amount (- and +), Add to queue (refused with the reason when the queue or the cell store is full), the queue with progress; X takes a job out and gives its gas back. Then the crafter's, the rack's and the cell store's upgrades (helium).",
        "Research: topics, where they come from and how long they take; a language needs its book and an alien drop topic one drop, and says so while it lacks it. Start. Then the research desk's upgrade." ] },
      { id: "missions", name: "Missions", open: "Missions button, anywhere (a dot on it when something can be handed in here)", parts: [
        "Tabs Active, Contracts and Done on top (design 01 Dispatch Console; its right column is left out).",
        "Active, left: the orders grouped Main (the galaxy's chapter, done / all) and Contracts (taken / slots), each a row with name, what is left and a bar; the one on the HUD says HUD. Take a contract opens the Contracts tab.",
        "Active, right: the chosen order: what kind and where, its name large, Earth's words in a card with sender and relay delay, the objective with its bar, the reward and what the hold has of it. Under it Hand in (lit at its station with cargo for it), Set course (flies to the station), Track (shows it on the HUD) and, for a contract, Drop.",
        "Contracts (design 08 Contract Exchange): the station, its slots, what the taken ones pay and when new offers come; a table of job, route, zone, pay and the pay against the market, the taken ones first with their bars. A press on a row opens Earth's words and Accept (or Open and Drop).",
        "Done: the main missions finished with the line each added to your history, and how many contracts were done." ] },
      { id: "achievements", name: "Achievements", open: "Settings (gear) → Achievements, anywhere", parts: [
        "One big hexagon cut into six touching triangles, one per kind (Mining, Fight, Fleet, Travel, Missions, History), each facing its own edge, its empty cells tinted in the kind's colour, filled from the middle outward. The name and count sit beside each triangle. The grid is sized to the largest kind, never the other way round.",
        "The centre hexagon is your total. Gold = earned, orange edge = the three you are closest to.",
        "Click one to see it large on the right: name, line, kind, its bar and how much is left." ] },
      { id: "settings", name: "Settings", open: "Settings key (the gear), anywhere", parts: [
        "One level: the sections are tabs along the top: Graphics, Achievements, Account, Debug (the dev build's tools).",
        "Under them the chosen section as one list (Graphics: anti-aliasing, quality and UI scale), each setting a row with its name on the left and its choices on the right; a choice lights at once. A list longer than the screen scrolls, one that fits does not." ] },
      { id: "trade", name: "Trade", open: "Trade key, only at a station", parts: [
        "Tabs Sell, Buy and Cells (Cells only with the lab); your Lode top right.",
        "Sell: the clerk's counter offer on the left, one price for the whole hold, large, with Sell all; on the right every resource on its own with its worth and Sell, then the spare modules to sell back.",
        "Buy: the station's modules, each with what you own (or the level or parts it still needs), its price and Buy; what you cannot take yet is dimmed.",
        "Cells: a fuel cell with your cells out of what the store holds, its price and Buy, and the module parts you hold." ] },
      { id: "garage", name: "Garage", open: "Garage key, only at a station", parts: [
        "Left: the chosen class large as its own 3D model seen from above, as the Fit screen sees a ship, arrows to step through all classes, and a strip of every class under it, each its model too (faint while out of reach): Flying, Yours, Lost, or its level.",
        "Right: the vessel requisition form: its numbers, your level and Lode, and Board (one of yours), Sign and pay (a new one, once its level is reached) or Buy back (a lost one, 10% of the price, no level needed).",
        "Boarding needs the station and room in the new ship's hold for your cargo; a ship that waited in the garage is repaired." ] },
      { id: "map", name: "Map", open: "A press on the small map (no key in the menu row); it opens on System", parts: [
        "A dark glass stage with light projected on it, and three icon keys on the right: System, Galaxy, Universe. Changing level zooms: from the galaxy into your system's star and out again, never a slide.",
        "Galaxy: the galaxy's shape as a dot-matrix hologram of light (fixed seed; a two-armed spiral round the Drain for the Milky Way), its systems as stars in the colour of their zone joined by thin jump links, the black hole a dark disc with a lit rim, you ringed and pulsing. A press on a star opens its card: zone and what it means, owner, ores and richness, rule, neighbours, and a Jump key that cannot be pressed yet (no jump drive) with the reason. A galaxy nobody charted shows stars without names.",
        "System: the whole system you are in as a flat circle seen from straight above, north up, to scale (the slowest ship crosses it in 120 s): the star, the planets on today's orbits, the station, the rocks, the ships in their colours, you, and your course. A tap anywhere on it flies you there while the map stays open; a tap elsewhere changes the target. No drag, no system card (a system's details are a label on the galaxy map).",
        "Universe: the four galaxies in their shapes and the dashed purple black-hole tunnels between them (all locked), on one big canvas where each galaxy keeps its place at every screen size: drag it, zoom with the wheel or two fingers; the first look has your galaxy in the middle. A press on a galaxy opens its card, which opens its map." ] },
    ],
    controls: [
      { action: "Fly (main)",      touch: "Hold finger where to go",       desktop: "Hold left mouse where to go" },
      { action: "Fly to a spot",   touch: "Tap the spot",                  desktop: "Click the spot" },
      { action: "Fly by keys",     touch: "—",                             desktop: "WASD in screen directions (W = up)" },
      { action: "Focus a ship",    touch: "Tap it",                        desktop: "Click it (hover shows its stats)" },
      { action: "Start / stop firing", touch: "Double-tap it",             desktop: "Double-click it" },
      { action: "Pick up cargo",   touch: "Tap the ore",                  desktop: "Click the ore" },
      { action: "Fly (secondary)", touch: "—",                             desktop: "W A S D" },
      { action: "Change modules",  touch: "Fit button, drag a module onto the ship (or tap it, then tap a place)", desktop: "Fit button, drag a module onto the ship (or click, then click a place)" },
      { action: "Galaxy map",      touch: "Tap the map",                   desktop: "Click the map" },
    ],
  },

  // Flight view: 2D gameplay on one flat plane. The camera follows the ship.
  // Everything you can touch lives ON the plane and moves 1:1. Background layers sit deeper,
  // so they drift slower (parallax: 1 = moves with the world, 0 = fixed).
  spaceView: {
    shipScreenHeight: "≈ 10% of screen height (Micro). Most of the screen is open space to search.",
    // The depth layers (play plane, grit, debris, nebula, planets, stars) and their parallax: data/layers.json (GDD.layers).
    // GUI only: 1 art pixel = 2 real pixels on Full HD. Other screens: HUD.pixel in hud.js. The 3D world has a fixed camera angle; the player zooms between the limits of data/camera.json.
    screen: [960, 540], // GUI art pixels on a Full HD screen
    wrecksPerShip: 0.01, // found wrecks: 1 for every 100 living ships. Ships you destroy come on top
    rocksPerScreen: 2, // on a Full HD screen (1920×1080)
    rockSize: 2, // grid cells across at richness x1; a rock is rockSize × rich (3 at x1.5, 4 at x2). Any ship can pick any rock up. A Micro is 3 cells long.
  },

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

  // The history behind the world (docs/design/09-world.md). Told by story missions, never all at once.
  history: [
    { when: "About 12 billion years ago", name: "The First",       text: "Life starts early on one of the first rocky planets. Earth is 4.5 billion years old." },
    { when: "Billions of years",          name: "The Sunlighters", text: "That life evolves longer than anyone, learns to move stars, then to build whole solar systems." },
    { when: "Long ago",                   name: "The roads",       text: "They learn to cross black holes, leave bases beside some, and move on further than anyone can follow." },
    { when: "1 billion – a few million years ago", name: "The others", text: "Wenna, Krett, Oolm and Tesk evolve, each in its own galaxy. None can cross a black hole." },
    { when: "The last 50 000 years",      name: "The border wars", text: "Two species share each galaxy and fight where they meet: the Burn, the Scar." },
    { when: "Now",                        name: "Earth",           text: "Grey, cities on the oceans, everything comes from space. Nobody has met another species." },
    { when: "Your story",                 name: "You",             text: "A miner finds a Sunlighter base, crosses black holes, studies every species, and follows a dream." },
  ],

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

  // Between systems: jump at the edge, arrive at the edge of the next one (docs/design/05-energy-flight.md).
  travel: { jumpSeconds: 10, cellsPerJump: 1, crossSeconds: 78, cellPrice: 50, saveAfterCombat: 30 }, // crossSeconds = edge to edge in a Nano (Sol: 390 cells at 5 cells/s; the size comes from data/systems.json, the slowest ship 120 s). cellPrice: first value

  // The lab (docs/design/10-lab.md) lives in data/labgases.json, labmachines.json, labrecipes.json, labresearch.json and labtuning.json; GDD.lab is built from them at the end of this file.


  // NPC pilots, only in the Milky Way (docs/design/03-universe-zones.md).
  pilots: { perZone: { haven: [6, 10], frontier: [3, 5], badlands: [1, 2], void: [0, 0] }, lootSeconds: 10, xp: "share of damage" },

  skills: {
    pointsPerLevel: 1, // plus some from bosses and missions. Taking points back costs Lode, more each time.
    branches: ["Mining", "Combat", "Flight", "Build", "Trade", "Science"],
    keystones: [ // one per branch; each changes how you play
      { branch: "Mining",  name: "Mining robot", does: "A module: while on, it picks up the rocks near you by itself" },
      { branch: "Combat",  name: "Cloak",        does: "A module: 30 s invisible for 20 xenon from the lab; firing ends it" },
      { branch: "Flight",  name: "Free jumps",   does: "Jumps cost no fuel cell" },
      { branch: "Build",   name: "",             does: "Something that makes the lab more efficient; designed with the lab later" },
      { branch: "Trade",   name: "Earth and back", does: "Jump to Earth Station and from there back to where you were" },
      { branch: "Science", name: "Read alien chat", does: "Alien chat in plain English without research" },
    ],
  },

  // Human stations: one of four looks (station-sprites.js). Alien stations look like their species' ships.
  stations: {
    perSystem: 1, // at most
    size: 3000,   // px across on Full HD: 150 grid cells (1.1 km), 10 times the longest ship, more than a screen
    services: ["market", "garage", "contracts", "respawn"],
    looks: [
      { id: "wheel", name: "Wheel" },
      { id: "disc",  name: "Disc" },
      { id: "rings", name: "Twin Ring" },
      { id: "piers", name: "Open Docks" },
    ],
  },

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
      { id: "station", what: "Station (every maker), Sunlighter base", tris: 25000 }, { id: "module", what: "Module (2 × 2: four machine units)", tris: 800 }, { id: "gun", what: "Gun, thruster", tris: 300 },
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
      { id: "module",   family: "gear",     kinds: ["shield", "generator", "cargo", "repair", "pickup"], size: [0.9, 2],  budget: "module", note: "one per size of marks[].size; lamps show the level" },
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
  // When answered: apply it, move it to `decided`, log it in docs/decisions.md and delete it here.
  openQuestions: [
  ],
  // Answered design questions (full log with dates: docs/decisions.md)
  decided: [
    { q: "Which engine draws the 3D world?", a: "Unity 6.7 LTS with URP, for web, Android and iOS. The user wants Unity; three.js was rejected." },
    { q: "Game name?",                  a: "Galaxy Drifters." },
    { q: "Main goal?",                  a: "Own everything. About a year at 1 hour a day." },
    { q: "XP and levels?",              a: "Levels unlock ships and better modules." },
    { q: "Enemy strength?",             a: "Depends on the galaxy, never on the player." },
    { q: "What fills the year?",        a: "Story missions, contracts, bounties, hauling, named bosses. No ending: keep flying." },
    { q: "Story?",                      a: "You start above Earth. A Sunlighter base teaches only your ship to cross black holes. The Sunlighters are a dream you never reach." },
    { q: "Achievements?",               a: "Pictures for the player, like on Steam. They change nothing in the game." },
    { q: "Ship paints?",                a: "For all your ships. Three are bought, two are won in side threads." },
    { q: "Death penalty?",              a: "The ship and its cargo are lost. Lode, salvage and all modules stay. Get the ship back for 10% of its price, or take a free Nano." },
    { q: "Ships?",                      a: "11 ship classes with a fixed inner grid, laser slots and engine slots. Looks are separate from the grid." },
    { q: "Owning ships?",               a: "Own several, fly one. Switch at any station. Every ship remembers its own setup." },
    { q: "Where can you fit modules?",  a: "Anywhere outside combat. Only switching ships needs a station." },
    { q: "Travel between star systems?", a: "Edge jumps: 10 s and one fuel cell from the edge of one system to the next." },
    { q: "Crafting?",                   a: "Only in the lab on every ship: fuel cells and module parts, from gas." },
    { q: "Mandatory modules?",          a: "None. No bridge, no corridors. Any mix of modules flies." },
    { q: "Power?",                      a: "Every ship has some built in. Generators add power and a battery. An empty battery slows modules down, never stops them." },
    { q: "Module levels?",              a: "M1 to M4. Shield, Generator and Cargo grow from 1×1 to 2×2. Everything else stays 1×1." },
    { q: "Shared modules?",             a: "One module can be in the setups of many ships at once. Only selling removes it." },
    { q: "Repair?",                     a: "Free. Shields recharge even in combat (5 s pause after reaching zero), HP only outside combat." },
    { q: "Currency?",                   a: "Lode (purple crystal, LD). A second, premium currency, Antimatter, is shown in the HUD and spent on nothing yet." },
    { q: "Do Map / Build pause?",       a: "Never. The world keeps moving." },
    { q: "Art pipeline?",               a: "Blender builds every model from code (the kit in art/); AI models and checks renders. Game code adds paint, guns, fire and effects. No PixelLab for models." },
    { q: "Universe generation?",        a: "31 hexagon star systems in four galaxy shapes, by hand. The seed places ores and enemies." },
    { q: "Travel between galaxies?",    a: "Black holes, only for you, after the Sunlighter base." },
    { q: "Skills?",                     a: "One point per level on a hexagon board, keystones at the ends. Technology needs a level and a mission." },
    { q: "Other pilots?",               a: "NPC pilots live like players, never start a fight with you (only the one you hit fights back), share kills by damage." },
    { q: "Crew NPCs?",                  a: "Never. You are alone on your ship." },
    { q: "System effects?",             a: "Radiation drains shields (never the hull) in battlefield systems. Dark shortens how far you and the enemies see. The star never affects the ship." },
    { q: "Ore tiers?",                  a: "The galaxy's geography decides them (centre, arms, arm ends), not the zone." },
    { q: "Alien drops?",                a: "Like salvage: kept apart, never lost, never sold. They pay for alien modules." },
    { q: "Module parts?",               a: "Made in the lab. M3 needs 2, M4 needs 5, on top of Lode, ore and salvage." },
    { q: "Named bosses?",               a: "Two per galaxy: the Wakeful's Oru and the Quiet One, a Krett, a Wenna, an Oolm and a Tesk boss, and two of the Hush." },
    { q: "Keystones?",                  a: "Mining robot, Cloak, Free jumps, a lab one (later), Earth and back, Read alien chat." },
    { q: "Intro?",                      a: "30–60 s on the first start, skippable: an HR training of the mining office that teaches mining and fighting, made of scenes with the game's own 3D models." },
    { q: "Accounts?",                   a: "Nickname and password, or Google. No email, no email codes, no GitHub sign-in." },
    { q: "Sound and music?",            a: "Silent until M7." },
    { q: "Black-hole hexagon?",         a: "A normal system you fly through, the black hole in the middle (fly into it to cross); no station, few rocks, enemies around." },
    { q: "Fuel cells carried?",         a: "Yours, in the lab's cell store: 4 at the start, upgraded up to 100." },
    { q: "System names?",               a: "Keep the AI's first names for the 18 new systems; rename any later on the board." },
    { q: "Ores in a system?",          a: "Exactly two, nothing else; low tiers at the arm ends (and all around Sol), high tiers next to the black hole; one hot arm, one icy." },
    { q: "Rich systems?",              a: "Bigger rocks that give more: x1 arm end (2 cells), x1.5 middle (3 cells), x2 next to the black hole (4 cells); 70 pieces at x1." },
    { q: "Map?",                        a: "Few systems, one hexagon each, in the galaxy's shape: Milky Way and Ember 9 (two curved arms), Shroud 7 packed, Halo a ring of 6. One hexagon per galaxy is its black hole." },
    { q: "Heat?",                       a: "Engines run hot: top speed is 30% lower in a heat system." },
    { q: "Forgotten password?",         a: "No recovery: the server's copy is lost, the save on the device stays." },
    { q: "Camera?",                     a: "Fixed north-up, looking almost straight down with a slight perspective (about 24° tilt); the ship model turns and stays centred. Interior view is ship-up." },
    { q: "Art style?",                  a: "Dark industrial low poly 3D for the world: ships, modules, rocks, stations, planets. The GUI stays pixel art." },
    { q: "Ships in flight?",            a: "Live 3D models that turn freely on the flat play plane. Guns and engine fire are separate parts." },
    { q: "Ship colours?",               a: "Gunmetal and rust by default, then a paint with a main and an accent colour." },
    { q: "Fit screen?",                 a: "The ship's inside as a 3D model from above; the module grid is flat metal plates." },
    { q: "Fighting?",                   a: "Click a ship to focus it, double-click to start or stop firing. An angry enemy follows you until you are very far away." },
    { q: "Pixel size?",                 a: "GUI only: 2 real pixels on Full HD. The 3D world has a fixed camera angle; the player zooms with the wheel or a pinch." },
    { q: "Controls?",                   a: "Point-to-move: hold to steer toward the pointer, tap/click to fly to a spot, or the system map from afar. WASD on desktop flies in screen directions." },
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

// Numbers that left shipRules for the mechanic that reads them (data/combat.json, data/mining.json): the design pages and tools still look in shipRules.
{
  const one = topic => (window.GDD[topic] || []).find(e => e.id === 'default');
  const combat = one('combat'), mining = one('mining');
  if (combat) for (const k of ['hullRepair', 'laserRange', 'enemyForgets', 'shieldPause', 'combatSeconds']) window.GDD.shipRules[k] = combat[k];
  if (mining) window.GDD.shipRules.loot = { asteroid: mining.perRock };
  const fit = one('fit'), trade = one('trade'), levels = one('levels'), start = one('start'), R = window.GDD.shipRules;
  if (fit) { R.corePower = { base: fit.powerBase, perSlot: fit.powerPerSlot }; R.coreEnergy = fit.energy; R.minPower = fit.minPower; }
  if (trade) { R.resourceValue = trade.resourceValue; R.sellShare = trade.sellShare; }
  if (levels && window.GDD.xp) R.xp = Object.assign({ perLevel: levels.perLevel }, ...window.GDD.xp.map(e => ({ [e.id]: e.xp })));
  if (start) R.start = { coins: start.lode, ship: start.ship, modules: start.modules, fitting: start.fitting };
}
