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
 *  - Pictures: ship-sprites.js (outside), ship-interiors.js (floors), world-sprites.js (modules, rocks, sky), station-sprites.js.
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
      { id: "ts",        name: "TypeScript",        role: "Language, strict mode" },
      { id: "vite",      name: "Vite",              role: "Dev server + build, chosen for its PWA plugin" },
      { id: "pixi",      name: "PixiJS",            role: "Rendering: 2D sprites on the graphics card, crisp pixels, parallax layers" },
      { id: "dom",       name: "Plain DOM + CSS",   role: "Everything you click, read in a panel or type, over the canvas; pixel look from hud.js. Tiny signals, no React" },
      { id: "vitest",    name: "Vitest",            role: "Unit tests for pure game logic" },
      { id: "pwa",       name: "PWA",               role: "Installable web app, offline, landscape lock" },
      { id: "capacitor", name: "Capacitor (later)", role: "Wrap the same web build as Android / iOS app" },
      { id: "pages",     name: "GitHub Pages",      role: "Hosts the built game, free for a public repository" },
      { id: "worker",    name: "Cloudflare Workers + D1", role: "Accounts and cloud saves on the free plan; code in server/, deployed by GitHub Actions" },
      { id: "newrelic",  name: "New Relic",         role: "Logs and errors from the server and players' browsers; Claude reads them" },
    ],
    // Feature plugins. Remove one from frontend/src/features.config.ts and the game still runs.
    features: [
      { id: "flight",     deps: [],                    milestone: "M1", desc: "Thrust, turn, camera follow" },
      { id: "power",      deps: [],                    milestone: "M1", desc: "Built-in power, generators, batteries" },
      { id: "collect",    deps: ["flight"],            milestone: "M2", desc: "Every ship picks up rocks and salvage" },
      { id: "cargo",      deps: [],                    milestone: "M2", desc: "Inventory & holds" },
      { id: "fitting",    deps: [],                    milestone: "M3", desc: "Inner grid, laser slots, engine slots, shared modules" },
      { id: "stations",   deps: ["cargo"],             milestone: "M4", desc: "Docking, market, shipyard" },
      { id: "fleet",      deps: ["stations"],          milestone: "M4", desc: "Own several ships, switch at stations, paints" },
      { id: "levels",     deps: [],                    milestone: "M4", desc: "XP and levels unlock ships and modules" },
      { id: "contracts",  deps: ["stations"],          milestone: "M4", desc: "Endless jobs: collect, deliver, hunt" },
      { id: "zones",      deps: [],                    milestone: "M5", desc: "Haven / Frontier / Badlands / Void rules" },
      { id: "npc",        deps: ["flight", "zones"],   milestone: "M5", desc: "Enemies, AI states" },
      { id: "pilots",     deps: ["npc", "stations"],   milestone: "M5", desc: "NPC pilots who live like players, shared kills, chat" },
      { id: "combat",     deps: ["flight"],            milestone: "M5", desc: "Lasers, shields, HP" },
      { id: "respawn",    deps: ["stations"],          milestone: "M5", desc: "Ship loss, cargo loss, free Nano" },
      { id: "universe",   deps: ["power"],             milestone: "M6", desc: "Systems, regions, galaxies, edge jumps, black holes, map" },
      { id: "cloud-save", deps: [],                    milestone: "M6", desc: "Account, sign-in, save copied to the server for other devices" },
      { id: "lab",        deps: ["cargo"],             milestone: "M7", desc: "Gas, fuel cells, module parts, research" },
      { id: "skills",     deps: ["levels"],            milestone: "M7", desc: "Hexagon skill board, keystones" },
      { id: "species",    deps: ["npc", "universe"],   milestone: "M8", desc: "Alien species, their stations, ships, modules, fonts" },
      { id: "story",      deps: ["contracts"],         milestone: "M7", desc: "Story missions, the Sunlighter base, paints" },
      { id: "achievements", deps: [],                  milestone: "M7", desc: "Pictures for the player, no effect in the game" },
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
      { id: "status",  pos: "top-left",     name: "Level, HP, shield, cargo, XP, coins" },
      { id: "zone",    pos: "below the map", name: "Place name. Its border, and the map's, has the zone colour" },
      { id: "radar",   pos: "top-right",    name: "Map: ships, and the station as a grey circle. The map's side toward the station is light blue. Click = galaxy map" },
      { id: "station", pos: "menu, only at a station", name: "Trade (sell cargo, buy modules) · Garage (choose or buy a ship)" },
      { id: "menu",    pos: "left of the map", name: "Icons: Fit · Lab · Missions · Achievements · Account; at a station also Trade · Garage. Pointing at one shows its name" },
      { id: "target",  pos: "above a ship", name: "Name, shield and HP, when focused or hovered" },
    ],
    // Every screen of the playable space view, as text. Rules behind them: docs/design/*.md.
    screens: [
      { id: "fit", name: "Fit", open: "Fit button, anywhere outside combat", parts: [
        "The world (enemies too) zooms in on the ship, which turns nose up in the top two thirds of the screen. This is the only zoom in the game; the floor picture always has whole pixels.",
        "The lift beside the ship: Floor 2, Floor 1 from the top, Hull (outside, for lasers) at the bottom.",
        "The bottom third is the ship's own console, a steel plate with screws and three screens.",
        "Screen 1, stats: segment gauges for HP, shield, regen, cargo, speed, damage and power in use. What the held module (or the one under the pointer) would change shows on the bar: green segments gained, red lost, and the number beside it.",
        "Screen 2, drawers: one per kind of module, tabs in the kind's colour. Each module shows its picture, level, name and how many are free.",
        "Screen 3, the held module: name, kind, what it adds, its size in cells, its power, how many are free. Messages appear here too.",
        "Drag a module from a drawer onto the ship (or tap it, then tap a place). Places where it fits get an orange edge. Dropping it on a fitted module swaps them, if it fits; if not, the old one stays. Click a module on the ship to take it out.",
        "Buying is only in Trade." ] },
      { id: "lab", name: "Lab", open: "Lab button (flask), anywhere", parts: [
        "Left: the lab room picture, large, with its numbers on the machines: each tank's level (or the time left on its upgrade) and how full it is, the crafter's job and queue, the research topic and time left, the finished cells and parts on the racks.",
        "Click a machine, or a tab (Collect, Craft, Research), to open its part on the right; the chosen machine gets an orange outline.",
        "Collect: the four collectors with level, rate per hour and tank. The chosen one shows its next level, the cost (its own gas and coins), the level it needs, the time, and Upgrade.",
        "Craft: recipes with gas costs and time, an amount (- and +), Add to queue, the queue with progress; X takes a job out. Then the crafter's upgrade.",
        "Research: topics, where they come from and how long they take; a language needs its book. Start. Then the research desk's upgrade.",
        "Running now: the three slots, one upgrade, one craft and one research, each with what runs and the time left." ] },
      { id: "missions", name: "Missions (comms)", open: "Missions button, anywhere", parts: [
        "Tabs Active and Done on top. Under Active: Main, Side and Contracts one below the other. Done lists finished missions with what you learned. Long lists scroll (wheel, or drag on phones).",
        "Right: the message. The sender is a hologram (flat cyan pixels and scanlines, no glow) with name and relay delay; the delay grows with the galaxy, alien senders are translated by your lab.",
        "Under it a camera feed: the story picture, or the target, with a map pin of the place.",
        "The words arrive like a transmission. Then the goal with its progress and the reward: XP or coins, technology, paint. A discovery's reward shows as unknown until it is done.",
        "Set course points you to the place." ] },
      { id: "achievements", name: "Achievements", open: "Achievements button (cup), anywhere", parts: [
        "One big hexagon cut into six touching triangles, one per kind (Mining, Fight, Fleet, Travel, Missions, History), each facing its own edge, its empty cells tinted in the kind's colour, filled from the middle outward. The name and count sit beside each triangle. The grid is sized to the largest kind, never the other way round.",
        "The centre hexagon is your total. Gold = earned, orange edge = the three you are closest to.",
        "Click one to see it large on the right: name, line, kind, its bar and how much is left." ] },
      { id: "trade", name: "Trade", open: "Trade button, only at a station", parts: [
        "Left: your cargo; click a kind to sell it, or Sell all.",
        "Right: every module in levels M1 to M4, with price and how many you own. What you cannot afford yet (coins, or ore for M3 and M4) is dimmed." ] },
      { id: "garage", name: "Garage", open: "Garage button, only at a station", parts: [
        "All ship classes in two rows, small ships on top. Yours say Yours, the one you fly says Flying, the rest show their price.",
        "Click one of yours to fly it; click another to buy it." ] },
      { id: "map", name: "Galaxy map", open: "Click the small map", parts: [
        "Full screen: stars, systems coloured by zone, jump routes. Click anywhere to close." ] },
    ],
    controls: [
      { action: "Fly (main)",      touch: "Hold finger where to go",       desktop: "Hold left mouse where to go" },
      { action: "Fly to a spot",   touch: "Tap the spot",                  desktop: "Click the spot" },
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
    layers: [
      { id: "play",    name: "Play plane",    parallax: 1.0,  holds: "Ship, NPCs, rocks, wrecks, stations" },
      { id: "motes",   name: "Near motes",    parallax: 0.7,  holds: "Faint specks, gives speed feel" },
      { id: "nebula",  name: "Nebula",        parallax: 0.25, holds: "Coloured gas clouds" },
      { id: "planets", name: "Planets & sun", parallax: 0.06, holds: "Planets, star glow" },
      { id: "stars",   name: "Star field",    parallax: 0.01, holds: "Distant stars" },
    ],
    // Locked: 1 art pixel = 2 real pixels on Full HD, for the world and the GUI. Other screens: HUD.pixel in hud.js. No zoom.
    screen: [960, 540], // art pixels on a Full HD screen
    wrecksPerShip: 0.01, // found wrecks: 1 for every 100 living ships. Ships you destroy come on top
    rocksPerScreen: 2, // on a Full HD screen (1920×1080)
    rockSize: 32, // px. All rocks have this size, and any ship can pick them up. A Micro is 48 px.
  },

  // M1–M4. Modules with grows:true (shield, generator, cargo) get bigger: they use `size` and `grow`.
  // All others stay 1×1 and use `mult`. Power use = module use × cells. price multiplies the M1 price.
  marks: [
    { id: 1, name: "M1", level: 1,  size: [1, 1], grow: 1,   mult: 1.0, price: 1,  color: "#a9b3c4" },
    { id: 2, name: "M2", level: 5,  size: [1, 2], grow: 2.5, mult: 1.5, price: 20,  color: "#5fd17a" },
    { id: 3, name: "M3", level: 18, size: [2, 2], grow: 6,   mult: 2.2, price: 100, color: "#4aa8ff" },
    { id: 4, name: "M4", level: 42, size: [2, 2], grow: 10,  mult: 3.2, price: 1000, color: "#ffb03a" },
  ],

  // Ship classes. Inner space = floors × (w × h) cells. engines = total engine slots, split evenly over the
  // floors, always under the bottom row. level = needed to buy it (not to get a lost one back). outer = laser slots. speed = with no engines fitted.
  ships: [
    { id: "nano",  name: "Nano",            size: "Small", role: "Starter",     level: 1,  price: 0,       floors: 1, w: 1, h: 3, engines: 1, outer: 1,  hull: 100,  cargo: 200,   speed: 100, mass: 4 },
    { id: "micro", name: "Micro",           size: "Small", role: "Starter",     level: 1,  price: 5000,    floors: 1, w: 2, h: 3, engines: 1, outer: 1,  hull: 160,  cargo: 300,   speed: 100, mass: 6 },
    { id: "mili",  name: "Mili",            size: "Small", role: "All-round",   level: 3,  price: 30000,   floors: 1, w: 3, h: 3, engines: 1, outer: 2,  hull: 300,  cargo: 500,   speed: 100, mass: 10 },
    { id: "mids",  name: "Mid Speed",       size: "Mid",   role: "Speed",       level: 6,  price: 110000,  floors: 2, w: 2, h: 5, engines: 4, outer: 4,  hull: 400,  cargo: 600,   speed: 130, mass: 12 },
    { id: "midt",  name: "Mid Transporter", size: "Mid",   role: "Transporter", level: 10, price: 500000,  floors: 2, w: 3, h: 6, engines: 2, outer: 4,  hull: 700,  cargo: 5000,  speed: 85,  mass: 24 },
    { id: "bigs",  name: "Big Speed",       size: "Big",   role: "Speed",       level: 14, price: 900000,  floors: 2, w: 3, h: 7, engines: 6, outer: 6,  hull: 800,  cargo: 1000,  speed: 150, mass: 16 },
    { id: "bigt",  name: "Big Transporter", size: "Big",   role: "Transporter", level: 20, price: 1800000, floors: 2, w: 4, h: 8, engines: 4, outer: 6,  hull: 1500, cargo: 15000, speed: 75,  mass: 45 },
    { id: "max",   name: "Max",             size: "Max",   role: "All-round",   level: 25, price: 2800000, floors: 2, w: 5, h: 8, engines: 4, outer: 10, hull: 2400, cargo: 5000,  speed: 90,  mass: 50 },
    { id: "maxs",  name: "Max Speed",       size: "Max",   role: "Speed",       level: 30, price: 3800000, floors: 2, w: 4, h: 6, engines: 8, outer: 8,  hull: 1200, cargo: 1500,  speed: 180, mass: 19 },
    { id: "maxf",  name: "Max Fighter",     size: "Max",   role: "Fighter",     level: 35, price: 5200000, floors: 2, w: 4, h: 7, engines: 4, outer: 16, hull: 3000, cargo: 1500,  speed: 115, mass: 32 },
    { id: "maxt",  name: "Max Transporter", size: "Max",   role: "Transporter", level: 40, price: 7500000, floors: 3, w: 5, h: 9, engines: 6, outer: 8,  hull: 3500, cargo: 40000, speed: 65,  mass: 90 },
  ],
  // Paints for all your ships. price = bought at a station; from = the side thread whose last mission gives it (story-data.js).
  looks: [
    { id: "steel", name: "Steel", color: "#8b94a0", accent: "#b9c0c9" }, // from the start
    { id: "red",   name: "Wakeful", from: "wakeful", color: "#d8433a", accent: "#e6e2d8" },
    { id: "blue",  name: "Ocean",   price: 20000,  color: "#3f7fe0", accent: "#d8433a" },
    { id: "green", name: "Moss",    price: 50000,  color: "#4da365", accent: "#e3b04b" },
    { id: "sand",  name: "Sand",    price: 100000, color: "#d9a758", accent: "#8a4b34" },
    { id: "night", name: "Hush",    from: "hush",    color: "#4a5068", accent: "#a673e0" },
  ],

  shipRules: {
    corePower: { base: 2, perSlot: 1 },      // built-in power = base + perSlot × (engine slots + laser slots)
    coreEnergy: 60,                          // built-in battery
    minPower: 0.25,                          // with an empty battery, modules never run slower than this
    hullRepair: 0.02,                        // share of full HP per second, free, outside combat only
    laserRange: 430,                         // px, nearly half a Full HD screen
    enemyForgets: 3000,                      // px. An angry enemy follows you until you are this far away (3 screens)
    shieldPause: 5,                          // seconds without recharge after the shield reached zero
    combatSeconds: 10,                       // combat ends this long after the last hit
    sellShare: 0.5,                          // modules sell for half their price
    resourceValue: [0, 1, 2, 3, 5, 8],       // selling price per unit, by resource tier
    lostShare: 0.1,                          // a destroyed ship comes back for 10% of its price
    // Contracts. Each kind suits one ship role: collect = speed ships, deliver = transporters, hunt = fighters.
    contracts: { collect: 1.2,               // × the normal selling price
      deliver: 0.25,                         // coins per piece and 10 000 px
      hunt: 0.5 },                           // coins per HP and shield point of the enemy
    xp: { ore: 1, enemy: 8, boss: 50, contract: 40, perLevel: 55 }, // level n needs n × perLevel XP for the next one
    loot: { asteroid: 100 }, // pieces per rock. Ships have their own loot tables in factions
    start: { coins: 500, ship: "nano", modules: { "laser:1": 1, "thruster:1": 1, "shield:1": 1, "generator:1": 1, "cargo:1": 1 } },
  },

  categories: [
    { id: "defense",    name: "Defense",    color: "#5fb8ff" },
    { id: "power",      name: "Power",      color: "#ffd24a" },
    { id: "cargo",      name: "Cargo",      color: "#8fcf6a" },
    { id: "boost",      name: "Improvements", color: "#c78bff" },
    { id: "laser",      name: "Lasers",     color: "#ff6a5f" },
    { id: "engine",     name: "Engines",    color: "#4fd1c5" },
  ],
  // slot: inner (grid cells, may be rotated) | outer (laser slot) | engine. use = power per second and cell.
  // needs = raw resources paid on top of coins, per level. Nothing is mandatory: any mix of modules, or none, still flies.
  modules: [
    { id: "shield",    name: "Shield",          cat: "defense", slot: "inner",  grows: true, price: 200,  use: 1, out: { shield: 50, regen: 2 },
      needs: { 3: { cryonite: 200 }, 4: { cryonite: 400, nexium: 100 } }, note: "Takes hits first and recharges itself." },
    { id: "generator", name: "Generator",       cat: "power",   slot: "inner",  grows: true, price: 250,  use: 0, out: { power: 4, energy: 60 },
      needs: { 3: { aurelite: 200 }, 4: { aurelite: 400, nexium: 100 } }, note: "Makes power and stores it in its own battery." },
    { id: "cargo",     name: "Cargo",           cat: "cargo",   slot: "inner",  grows: true, price: 150,  use: 0, out: { cargo: 500 },
      needs: { 3: { titanium: 200 }, 4: { titanium: 400, core: 10 } }, note: "More space for what you collect." },
    { id: "repair",    name: "Repair Bot",      cat: "boost",   slot: "inner",  price: 300,  use: 0, out: { repair: 100 },
      needs: { 3: { boards: 10 }, 4: { boards: 20, relic: 5 } },       note: "Faster HP repair outside combat." },
    { id: "pickup",    name: "Pickup Booster",  cat: "boost",   slot: "inner",  price: 250,  use: 0, out: { pickup: 50 },
      needs: { 3: { copper: 200 }, 4: { copper: 400, voidglass: 100 } },  note: "Faster cargo pickup." },
    { id: "laser",     name: "Pulse Laser",     cat: "laser",   slot: "outer",  price: 300,  use: 2, out: { dps: 20 },
      needs: { 3: { lens: 10 }, 4: { lens: 20, pyrax: 100 } },  note: "The standard gun." },
    { id: "heavy",     name: "Heavy Laser",     cat: "laser",   slot: "outer",  price: 1200, use: 4, out: { dps: 36 },
      needs: { 3: { pyrax: 100 }, 4: { pyrax: 200, voidglass: 100 } },    note: "Hits harder, needs more power." },
    { id: "thruster",  name: "Thruster",        cat: "engine",  slot: "engine", price: 300,  use: 2, out: { thrust: 240 },
      needs: { 3: { titanium: 100 }, 4: { titanium: 200, voidglass: 100 } }, note: "Adds speed: thrust ÷ ship mass." },
  ],

  // Ore is sold for coins or paid for M3 and M4 modules. Salvage is kept apart from cargo, never lost and never sold: it only pays for modules.
  // src: asteroid (rocks in space) | salvage (sucked out of destroyed ships, see factions[].ships[].loot)
  resources: [
    { id: "iron",      name: "Iron",            src: "asteroid", tier: 1, real: true,  color: "#f04a10", where: "Every belt" },
    { id: "cobalt",    name: "Cobalt",          src: "asteroid", tier: 1, real: true,  color: "#0a22e8", where: "Every belt" },
    { id: "copper",    name: "Copper",          src: "asteroid", tier: 2, real: true,  color: "#07cfb3", where: "Frontier belts" },
    { id: "quartz",    name: "Rose Quartz",     src: "asteroid", tier: 2, real: true,  color: "#ff6dca", where: "Rocky moons, belts" },
    { id: "titanium",  name: "Titanium",        src: "asteroid", tier: 2, real: true,  color: "#e6eaee", where: "Frontier belts" },
    { id: "aurelite",  name: "Aurelite",        src: "asteroid", tier: 3, real: false, color: "#f0bc00", where: "Hot inner belts" },
    { id: "cryonite",  name: "Cryonite",        src: "asteroid", tier: 3, real: false, color: "#128df9", where: "Icy outer belts" },
    { id: "pyrax",     name: "Pyrax",           src: "asteroid", tier: 4, real: false, color: "#70fe04", where: "Badlands" },
    { id: "voidglass", name: "Voidglass",       src: "asteroid", tier: 4, real: false, color: "#a816fd", where: "Deep Void" },
    { id: "nexium",    name: "Nexium",          src: "asteroid", tier: 5, real: false, color: "#089a30", where: "Relic fields" },

    { id: "scrap",     name: "Scrap",           src: "salvage",  tier: 1, real: true,  color: "#b08a6c", where: "Small Wakeful ships, the Hush" },
    { id: "boards",    name: "Circuit Boards",  src: "salvage",  tier: 2, real: true,  color: "#3fae6a", where: "Big Wakeful ships" },
    { id: "lens",      name: "Pulse Lens",      src: "salvage",  tier: 3, real: false, color: "#ff5a36", where: "Big Wakeful ships" },
    { id: "core",      name: "Flux Core",       src: "salvage",  tier: 4, real: false, color: "#ff4fd8", where: "The Wakeful, bosses" },
    { id: "relic",     name: "Relic Fragment",  src: "salvage",  tier: 5, real: false, color: "#ffd36b", where: "Bosses only" },
  ],

  stars: [
    { id: "yellow", name: "Yellow star", color: "#ffe28a" },
    { id: "red",    name: "Red dwarf",   color: "#ff7a5a" },
    { id: "blue",   name: "Blue giant",  color: "#9fd2ff" },
    { id: "white",  name: "White dwarf", color: "#f4f6ff" },
    { id: "pulsar", name: "Pulsar",      color: "#c9e6ff" },
    { id: "brown",  name: "Brown dwarf", color: "#8a4a3a" },
  ],

  zones: [
    { id: "haven",    name: "Haven",     color: "#3fd6a8", npcs: "none",    weapons: false, tiers: [1],
      rule: "Weapons locked. Trade, repair, build, respawn." },
    { id: "frontier", name: "Frontier",  color: "#f2b84b", npcs: "neutral", weapons: true,  tiers: [1, 2, 3],
      rule: "Pilots never fight you. Enemies ignore you until you shoot." },
    { id: "badlands", name: "Badlands",  color: "#ff5a4f", npcs: "hostile", weapons: true,  tiers: [3, 4, 5],
      rule: "NPCs attack the moment their sensors see you." },
    { id: "void",     name: "Deep Void", color: "#a070ff", npcs: "hostile", weapons: true,  tiers: [4, 5],
      rule: "Around burned-out stars. No sunlight. The Hush hunts in packs." },
  ],

  // like = fights like this ship class (for ships the player cannot buy).
  // loot = what a destroyed ship always gives, [from, to] pieces of salvage: 1–3 from small and mid ships, 10–15 from big ones and bosses. Tier 5 only from bosses.
  factions: [
    { id: "pilots",  name: "Earth pilots",      stance: "pilot",     zone: "frontier",
      pal: { hull: "#8f8578", stripe: "#ff8a2a" }, note: "Miners and haulers from Earth. They never fight you, and you cannot shoot them.",
      ships: [
        { id: "micro", loot: {} },
        { id: "midt", loot: {} },
        { id: "maxt", loot: {} },
      ] },
    { id: "raiders", name: "The Wakeful",       stance: "hostile",   zone: "badlands",
      pal: { hull: "#6f4b44", stripe: "#ff4a3d" }, note: "Miners who left the companies and took the ships. They never dock again.",
      ships: [
        { id: "mili", loot: { scrap: [1, 3] } },
        { id: "bigs", loot: { boards: [6, 9], lens: [4, 6] } },
        { id: "maxf", boss: true, loot: { core: [6, 9], relic: [4, 6] } },
      ] },
    { id: "hush",    name: "The Hush",          stance: "hostile",   zone: "void",
      pal: { hull: "#4a3560", stripe: "#ff4fd8" }, note: "Life in dark matter. It comes out around burned-out stars.",
      ships: [
        { id: "drone", like: "nano", loot: { scrap: [1, 3] } },
        { id: "hive", like: "max", boss: true, loot: { core: [4, 6], relic: [6, 9] } },
      ] },
  ],

  universe: {
    // ores = mineral tiers found there. enemies = how strong they are there (× HP and damage), never depends on the player. stationAway = px from the rocks to a station, jumps included.
    galaxies: [
      { id: "milky", name: "Milky Way",   shape: "spiral",     zones: ["haven", "frontier", "badlands"],    ores: [1, 2],    enemies: 0.5, stationAway: 6000, note: "Ours. Start, Earth" },
      { id: "ember",  name: "Ember Reach", shape: "barred",     zones: ["frontier", "badlands"], ores: [2, 3],    enemies: 1.5, stationAway: 12000, note: "Krett and Wenna" },
      { id: "shroud", name: "Shroud",      shape: "irregular",  zones: ["badlands", "void"],     ores: [3, 4],    enemies: 4, stationAway: 20000, note: "Oolm, Tesk, the Hush" },
      { id: "halo",   name: "The Halo",    shape: "ring",       zones: ["void"],                 ores: [4, 5],    enemies: 5, stationAway: 30000, note: "Built by the Sunlighters. The Hush" },
    ],
    // Placed by hand. The seed only places ores and enemies. own = who owns it; rule = only in some of its systems; at = [column, row] of its centre on the map of all galaxies.
    regions: [
      { id: "sol",     galaxy: "milky", name: "Sol",         kind: "core",        own: "people",  zone: "haven",    systems: 4, home: "iron",     only: "Earth Station above a grey Earth. The Moon, Mars, the asteroid belt" , at: [1, 4] },
      { id: "narrows", galaxy: "milky", name: "The Narrows", kind: "core",        own: "people",  zone: "frontier", systems: 4, home: "copper",   only: "The first stars after Sol. Titanium too" , at: [2, 6] },
      { id: "fence",   galaxy: "milky", name: "The Fence",   kind: "border",      own: "people",  zone: "frontier", systems: 4, home: "quartz",   only: "Wakeful raiders. A system too perfect to be natural hides the Sunlighter base" , at: [3, 2] },
      { id: "kilns",   galaxy: "ember",  name: "The Kilns",   kind: "shared",      own: "nobody",  zone: "frontier", systems: 4, home: "aurelite", rule: "heat", only: "Out of the Drain. A Krett and a Wenna station side by side" , at: [8, 4] },
      { id: "trikk",   galaxy: "ember",  name: "Trikk",       kind: "domain",      own: "krett",   zone: "badlands", systems: 4, home: "lens",     rule: "heat", only: "Krett packs and their boss" , at: [9, 2] },
      { id: "wehla",   galaxy: "ember",  name: "Wehla",       kind: "domain",      own: "wenna",   zone: "frontier", systems: 5, home: "cryonite", only: "Wenna webs around the richest rocks" , at: [9, 6] },
      { id: "burn",    galaxy: "ember",  name: "The Burn",    kind: "battlefield", own: "nobody",  zone: "badlands", systems: 4, home: "core",     rule: "radiation", only: "Where the Krett and Wenna fight. The black hole to Shroud" , at: [11, 4] },
      { id: "scar",    galaxy: "shroud", name: "The Scar",    kind: "battlefield", own: "nobody",  zone: "badlands", systems: 4, home: "pyrax",    rule: "radiation", only: "Out of the Swallow into the Oolm–Tesk war. A pulsar" , at: [16, 4] },
      { id: "lohun",   galaxy: "shroud", name: "Lohun",       kind: "domain",      own: "oolm",    zone: "badlands", systems: 5, rule: "dark", only: "Brown dwarfs. Oolm Gel" , at: [17, 2] },
      { id: "setik",   galaxy: "shroud", name: "Setik",       kind: "domain",      own: "tesk",    zone: "frontier", systems: 5, only: "The best market. Books in every language. The Seal Key" , at: [17, 6] },
      { id: "dark",    galaxy: "shroud", name: "—",           kind: "dark",        own: "hush",    zone: "void",     systems: 5, home: "voidglass", rule: "dark", only: "Burned-out stars. The Hush" , at: [19, 4] },
      { id: "berth",   galaxy: "halo",   name: "The Berth",   kind: "wild",        own: "nobody",  zone: "void",     systems: 6, home: "nexium", rule: "dark", only: "A second Sunlighter base. The Hush hive feeds here" , at: [24, 4] },
      { id: "halo",    galaxy: "halo",   name: "The Halo",    kind: "built",       own: "nobody",  zone: "void",     systems: 3, rule: "dark", only: "Perfect systems, nobody home. The last star map points further" , at: [26, 4] },
    ],
    blackHoles: [
      { name: "The Drain",   from: "milky", to: "ember",  opens: "After the Sunlighter base" , at: [5.5, 4.5] },
      { name: "The Swallow", from: "ember",  to: "shroud", opens: "Open once you can cross" , at: [13.5, 4.5] },
      { name: "The Leaving", from: "shroud", to: "halo",   opens: "Needs the Seal Key" , at: [21.5, 4.5] },
    ],
    oresPerSystem: 2, // at most. Other ores mean flying to another star system.
    // The start: our real Solar System (au = real distance from the Sun).
    homeSystem: {
      ores: ["iron", "cobalt"],
      name: "Sol", star: "yellow",
      bodies: [
        { name: "Mercury",  type: "rocky",  au: 0.39 },
        { name: "Venus",    type: "rocky",  au: 0.72 },
        { name: "Earth",    type: "terran", au: 1.0, station: "disc" },
        { name: "Mars",     type: "rocky",  au: 1.52 },
        { name: "The Belt", type: "belt",   au: 2.7 },
        { name: "Jupiter",  type: "gas",    au: 5.2 },
        { name: "Saturn",   type: "gas",    au: 9.5 },
      ],
    },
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

  // Alien species. ships: scout, worker, warship, carrier, boss (pictures later, PixelLab). Modules: 2 each for now.
  species: [
    { id: "krett", name: "Krett", galaxy: "ember",  grown: false, accent: "#8ce0c8", hull: ["#16222a", "#2c4450", "#4a6c78"], look: "Triangles and blades of pale crystal", learn: "One pack calls the next", drop: "Krett Teeth", modules: ["Shard Laser: shots split in two"] },
    { id: "wenna", name: "Wenna", galaxy: "ember",  grown: true,  accent: "#d8b0f0", hull: ["#262434", "#433e5a", "#686284"], look: "Threads and webs spun between rocks", learn: "Webs slow you near rich rocks", drop: "Wenna Silk", modules: ["Silk Cargo: cargo that weighs nothing"] },
    { id: "oolm",  name: "Oolm",  galaxy: "shroud", grown: true,  accent: "#c8d47a", hull: ["#1c2a1c", "#36502e", "#5c7c44"], look: "Soft jellies that pulse and split", learn: "Turn your lights off and they drift past", drop: "Oolm Gel", modules: ["Lightless Drive: quiet, harder to see"] },
    { id: "tesk",  name: "Tesk",  galaxy: "shroud", grown: false, accent: "#a0c0ff", hull: ["#1c2230", "#343e54", "#56627c"], look: "Squares inside squares, turned on a corner", learn: "Their prices move; a toll on every jump", drop: "the Seal Key (sold)", modules: ["Vault Cargo: survives your death"] },
    { id: "hush",  name: "The Hush", galaxy: "shroud", grown: null, accent: "#d070a0", hull: ["#140e1c", "#2a1f3a", "#463458"], look: "Other ships stuck together", learn: "Life in dark matter. Every species fears it", drop: "Voidglass", modules: [] },
  ],

  // Between systems: jump at the edge, arrive at the edge of the next one (docs/design/05-energy-flight.md).
  travel: { jumpSeconds: 10, cellsPerJump: 1, cellsMax: 100, crossSeconds: 60, cellPrice: 50, saveAfterCombat: 30 }, // crossSeconds = edge to edge in a Nano. cellPrice: first value

  // On every ship, not a module (docs/design/10-lab.md). Times are first values.
  lab: {
    // One collector per gas, each with its own level. rate = per hour, tank = how much it holds; index = level - 1. The place changes the rate.
    collectors: [
      { gas: "hydrogen", name: "Hydrogen", color: "#c8d0dc", opens: 1, rate: [60, 90, 130, 180, 240], tank: [500, 800, 1200, 1800, 2500] },
      { gas: "helium", name: "Helium", color: "#ffd24a", opens: 1, rate: [30, 45, 65, 90, 120], tank: [300, 500, 800, 1200, 1800] },
      { gas: "neon", name: "Neon", color: "#ff9f3a", opens: 8, rate: [10, 16, 24, 34, 46], tank: [150, 250, 400, 600, 900] },
      { gas: "xenon", name: "Xenon", color: "#c58cff", opens: 15, rate: [4, 6, 9, 13, 18], tank: [60, 100, 160, 240, 360] },
    ],
    // Upgrades take time; only one runs at a time in the whole lab. index = the new level - 2. gas: a collector pays in its own gas, a machine in helium.
    upgrade: { coins: [5000, 15000, 40000, 100000], gas: [100, 250, 600, 1500], minutes: [10, 30, 120, 360], level: [1, 5, 10, 20] },
    machines: [
      { id: "crafter", name: "Crafter", does: "-15% craft time per level" },
      { id: "desk", name: "Research desk", does: "-20% research time per level" },
      { id: "rack", name: "Queue rack", does: "+1 queue slot per level" },
    ],
    queue: 3, // crafting queue at the start; research runs one topic at a time
    crafts: [
      { id: "cell", name: "Fuel cell", minutes: 2, cost: { hydrogen: 40, helium: 10 } },
      { id: "parts", name: "Module parts", minutes: 20, cost: { helium: 20, neon: 10 } },
    ],
    research: [
      { id: "krett", name: "Krett language", from: "book", minutes: 240 },
      { id: "wenna", name: "Wenna language", from: "book", minutes: 240 },
      { id: "shard", name: "Crystal shard", from: "drop", minutes: 45 },
      { id: "faster", name: "Faster collecting", from: "lab", minutes: 120 },
    ],
    offlineHours: 8,
  },


  // NPC pilots, only in the Milky Way (docs/design/03-universe-zones.md).
  pilots: { perZone: { haven: [6, 10], frontier: [3, 5], badlands: [1, 2], void: [0, 0] }, lootSeconds: 10, xp: "share of damage" },

  skills: {
    pointsPerLevel: 1, // plus some from bosses and missions. Taking points back costs coins, more each time.
    branches: ["Mining", "Combat", "Flight", "Build", "Trade", "Science"],
    keystones: ["Free jumps", "Earth and back", "Read alien chat"], // three more to find
  },

  // Human stations: one of four looks (station-sprites.js). Alien stations look like their species' ships.
  stations: {
    perSystem: 1, // at most
    size: 1568,   // px across, 10 times the longest ship
    services: ["market", "garage", "contracts", "respawn"],
    looks: [
      { id: "wheel", name: "Wheel" },
      { id: "disc",  name: "Disc" },
      { id: "rings", name: "Twin Ring" },
      { id: "piers", name: "Open Docks" },
    ],
  },

  // Waiting for the user, answered on the Questions page (design/questions.html). rec = the recommended option.
  // When answered: apply it, move it to `decided`, log it in docs/decisions.md and delete it here.
  openQuestions: [
    { id: "effects", q: "What do the region effects do?", why: "Regions carry heat, radiation or dark, but 'no heat system' was decided and you wrote that stars must never block or affect the ship. Nothing says what heat or dark does.", options: [
      { a: "Only radiation, in the two battlefields (hull burns, shields stop it). Heat is removed. Dark is only a darker background. The star is always just a picture.", rec: true },
      { a: "Keep all three: heat halves shield recharge, dark shrinks the map corner to laser range, radiation as decided. Still nothing from the star itself." },
      { a: "No effects at all: regions differ only by ores, enemies and their look." } ] },
    { id: "tiers", q: "Who decides how good the ore is: the galaxy or the zone?", why: "Galaxies give ore tiers (Milky Way 1–2) and zones give other tiers (Badlands 3–5). The Fence in the Milky Way is Badlands, so the two disagree.", options: [
      { a: "The galaxy gives the tiers; inside a galaxy the higher one lives in its more dangerous zones. The zones' own tiers are removed.", rec: true },
      { a: "The zone gives the tiers everywhere, so the Milky Way badlands already hold tier 3–5 ore." } ] },
    { id: "homes", q: "What does each of the 13 regions hold?", why: "The doc says every region is home of one ore, one module and one boss lair, but there are 10 minerals, 8 bosses and 8 alien modules.", options: [
      { a: "Each mineral has one home region (Sol iron and cobalt, Narrows copper and titanium, Fence quartz, Kilns aurelite, Wehla cryonite, Scar pyrax, the Hush region voidglass, Berth nexium). Each species' home region sells its modules. 8 regions hold a boss lair. Every region keeps a clue and a charting achievement.", rec: true },
      { a: "Keep the rule as written: 3 more minerals, 13 region modules and 5 more bosses." } ] },
    { id: "drops", q: "What are alien drops (Krett Teeth, Wenna Silk, Oolm Gel)?", why: "Species drop them, the lab researches what they are for and where they sell best, and missions ask for them, but they are in no list.", options: [
      { a: "A third kind of resource: they sit in the cargo and can be lost, they sell for coins (best price found by research), contracts and missions ask for them, and alien modules cost them like human modules cost salvage.", rec: true },
      { a: "Treat them like salvage: kept apart, never lost, never sold, only for alien modules. Research then only tells what they are for." },
      { a: "No alien drops: aliens drop the normal salvage." } ] },
    { id: "parts", q: "What are the lab's module parts for?", why: "The lab crafts them, but no module asks for them.", options: [
      { a: "M3 and M4 modules also need module parts: 2 for M3, 5 for M4, on top of coins, ore and salvage.", rec: true },
      { a: "Only alien modules need them." },
      { a: "Remove module parts: the lab makes fuel cells and researches." } ] },
    { id: "alienmods", q: "Each species has one alien module in the data, the doc says two. Which second ones?", why: "Now: Shard Laser (Krett), Silk Cargo (Wenna), Lightless Drive (Oolm), Vault Cargo (Tesk).", options: [
      { a: "Add Prism Plate (Krett: sends a fifth of laser damage back), Web Spinner (Wenna: enemies near you fly at half speed), Budding Bot (Oolm: repairs HP slowly even in combat), Ledger (Tesk: sell cargo anywhere for 70%).", rec: true },
      { a: "One per species for now; the second ones later, with the species' milestone." } ] },
    { id: "bosses", q: "Who are the 8 named bosses, 2 per galaxy?", why: "Decided: 2 per galaxy. Only the Wakeful and the Hush have a boss ship in the data.", options: [
      { a: "Milky Way: Oru and the Quiet One (Wakeful, the Fence). Ember: a Krett boss (Trikk) and a Wenna boss (Wehla). Shroud: an Oolm boss (Lohun) and a Tesk boss (Setik). Halo: the Hive (Berth) and a second Hush boss (the Halo). Names and pictures with each galaxy.", rec: true },
      { a: "The same, but the second Hush boss lives in the Hush region of Shroud and the Halo keeps only the Hive (Shroud 3, Halo 1)." } ] },
    { id: "hollow", q: "The Hush region in Shroud has no name yet. Which one?", options: [
      { a: "The Hollow", rec: true }, { a: "The Quiet" }, { a: "The Ash" } ] },
    { id: "key-mining", q: "Keystone of the Mining branch?", why: "Keystones change how you play. Known: Free jumps (Flight), Earth and back (Trade), Read alien chat (Science).", options: [
      { a: "One click picks up every rock on the screen, one after another.", rec: true },
      { a: "Rocks show on the map corner." },
      { a: "Pick up rocks from where you are, without flying to them." } ] },
    { id: "key-combat", q: "Keystone of the Combat branch?", options: [
      { a: "Your lasers fire by themselves at any ship that attacks you.", rec: true },
      { a: "The shield never waits after reaching zero." },
      { a: "Enemies give up on you at half the distance." } ] },
    { id: "key-build", q: "Keystone of the Build branch?", options: [
      { a: "Modules can be swapped in combat too.", rec: true },
      { a: "Every ship gets one more laser slot." },
      { a: "The 1-wide Nano can fit growing modules at M3 and M4." } ] },
    { id: "intro", q: "How is the 30–60 s intro shown, now that there is no title screen?", options: [
      { a: "No film: the first flight starts at once, and Earth Station Control's first message in the comms hologram says the same in a few lines.", rec: true },
      { a: "A 30–60 s film before the first flight, skippable, only on the first start." },
      { a: "A film you can watch any time from the history page, never forced." } ] },
    { id: "rotation", q: "How do ship sprites turn?", why: "Turned pixel sprites shimmer. The architecture leaves it for M1.", options: [
      { a: "Decide by eye with a one-page test (both ways side by side), like the HTML panel test.", rec: true },
      { a: "Free turning with nearest-neighbour pixels; accept the shimmer." },
      { a: "Snap to 32 directions, each drawn crisp." } ] },
    { id: "sound", q: "Sound and music?", why: "You plan to test PixelLab's music first.", options: [
      { a: "PixelLab for sound effects and music, if its music passes your test; otherwise a free licensed library for music, credited.", rec: true },
      { a: "PixelLab effects, music always from a free licensed library." },
      { a: "Silent until M7." } ] },
    { id: "email", q: "Which free email sender for the 6-digit codes?", options: [
      { a: "Our own domain (about $10 a year) and Resend's free plan (3 000 emails a month).", rec: true },
      { a: "Our own domain and Brevo's free plan (300 a day)." },
      { a: "Cloudflare's own sender ($5 a month plan; breaks 'no paid services')." } ] },
    { id: "github", q: "Sign in with GitHub too?", options: [
      { a: "No: email and Google are enough; most players have no GitHub account.", rec: true },
      { a: "Yes, it is free and helps testers." } ] },
  ],
  // Answered design questions (full log with dates: docs/decisions.md)
  decided: [
    { q: "Game name?",                  a: "Galaxy Drifters." },
    { q: "Main goal?",                  a: "Own everything. About a year at 1 hour a day." },
    { q: "XP and levels?",              a: "Levels unlock ships and better modules." },
    { q: "Enemy strength?",             a: "Depends on the galaxy, never on the player." },
    { q: "What fills the year?",        a: "Story missions, contracts, bounties, hauling, named bosses. No ending: keep flying." },
    { q: "Story?",                      a: "You start above Earth. A Sunlighter base teaches only your ship to cross black holes. The Sunlighters are a dream you never reach." },
    { q: "Achievements?",               a: "Pictures for the player, like on Steam. They change nothing in the game." },
    { q: "Ship paints?",                a: "For all your ships. Three are bought, two are won in side threads." },
    { q: "Death penalty?",              a: "The ship and its cargo are lost. Coins, salvage and all modules stay. Get the ship back for 10% of its price, or take a free Nano." },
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
    { q: "Currency?",                   a: "Coins." },
    { q: "Do Map / Build pause?",       a: "Never. The world keeps moving." },
    { q: "Art pipeline?",               a: "PixelLab makes most pictures. AI gives direction and checks them. Game code adds paint, guns, fire and effects." },
    { q: "Universe generation?",        a: "Galaxies, regions and systems by hand. The seed places ores and enemies." },
    { q: "Travel between galaxies?",    a: "Black holes, only for you, after the Sunlighter base." },
    { q: "Skills?",                     a: "One point per level on a hexagon board, keystones at the ends. Technology needs a level and a mission." },
    { q: "Other pilots?",               a: "NPC pilots live like players, never fight you, share kills by damage." },
    { q: "Crew NPCs?",                  a: "Never. You are alone on your ship." },
    { q: "Heat system?",                a: "Not in v1." },
    { q: "Camera?",                     a: "Fixed north-up; the ship sprite rotates and stays centred. Interior view is ship-up." },
    { q: "Art style?",                  a: "Outlined top-down pixel art for everything: ships, modules, rocks, stations, planets. 16 px per grid cell." },
    { q: "Ships in flight?",            a: "The same pixel sprites, turned on the flat play plane. Guns and engine fire are separate layers." },
    { q: "Ship colours?",               a: "Grey by default, then a paint with a main and an accent colour." },
    { q: "Fighting?",                   a: "Click a ship to focus it, double-click to start or stop firing. An angry enemy follows you until you are very far away." },
    { q: "Pixel size?",                 a: "Locked for everything, GUI included: 2 real pixels on Full HD. No zoom." },
    { q: "Controls?",                   a: "Point-to-move: hold to steer toward the pointer, tap/click to fly to a spot. WASD only secondary." },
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
    { id: "M6", name: "Universe",     goal: "Regions, edge jumps, the Sunlighter base, black holes, galaxy map, save/load." },
    { id: "M7", name: "Depth",        goal: "The lab, skills, story missions, the Milky Way complete." },
    { id: "M8", name: "Ember",        goal: "Krett and Wenna, their stations, the Burn." },
    { id: "M9", name: "Shroud",       goal: "Oolm, Tesk, the Scar, the Hush." },
    { id: "M10", name: "Halo",        goal: "The Halo, M4 modules, relics, polish." },
  ],
};
