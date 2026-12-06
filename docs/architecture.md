# §tech — Architecture (planned, no code yet)

**The idea:** a small core, data that describes everything in the game, and features that plug in. Adding a ship or a module means adding data.
Adding a mechanic means adding one folder. `node tools/check.js` enforces the rules marked ✓.

## Stack
- **TypeScript** (strict) + **Vite**, **Vitest** for game logic.
- **three.js**: perspective camera looking straight down, sprites from `assets/sprites/` (PixelLab) painted into `CanvasTexture`s, `NearestFilter`, one locked pixel size (`HUD.pixel`), no zoom. Additive sprites for glow.
- **UI: plain DOM + CSS**, no React ✓. A tiny in-house `signal()` (≈50 lines) + `h()` helper. If UI grows complex: Lit.
- **PWA** (`vite-plugin-pwa`): installable, offline, landscape. **Capacitor** later for the store apps.
- Save: one `SaveStore` interface, with a version number and an upgrade step for old saves.

## Folders and who may use whom ✓

| Folder | Holds | May import |
|---|---|---|
| `src/core/` | Loop, world, event bus, save, random numbers, feature loader | `core` |
| `src/data/` | All lists and numbers. No logic | `data` |
| `src/ui/` | DOM kit, input, buttons, panels | `core`, `ui` |
| `src/render/` | three.js scene, camera, textures. The only place that imports `three` | `core`, `data`, `render` |
| `src/features/<name>/` | One mechanic each | everything above and itself, **never another feature** |
| `src/main.ts`, `src/features.config.ts` | Start the game, list the features that are on | everything |

Files in a feature:

| File | Holds | May touch |
|---|---|---|
| `index.ts` ✓ | `defineFeature({ id, deps, install })`: registers the rest | all of the feature |
| `rules.ts`, `system.ts` | Pure logic | `core`, `data`. No `ui`, `render` or `document` ✓ |
| `view.ts` | What the player sees | `ui`, `render` |
| `*.test.ts` ✓ | Tests for the rules | |

Features talk through the **event bus** (`ship.destroyed`, `cargo.sold`…) and shared components. Remove a line in `features.config.ts` → the mechanic is gone and the game still runs.

## How to add things

| New… | Do this |
|---|---|
| Module, ship, mineral, enemy, galaxy | One entry in the data + one picture. If it needs an `if` with its id in the code, the data is missing a field: add the field |
| Contract, boss, story chapter | One entry in the data |
| Mechanic | One folder in `src/features/`, one line in `features.config.ts`, one entry in `tech.features` |
| Screen | `view.ts` of the feature that owns it, made from `src/ui/` parts |

## Rules
- Fixed time step (30 Hz), rendering interpolates. Rendering reads the game state, never owns it.
- Random numbers come from `core/random` (seeded), never `Math.random()` ✓. The same seed places the same ores and enemies.
- Numbers about the game live in the data, not in the code.
- At most 300 lines per file ✓. Split before that.
- In M1 `design/gdd-data.js` moves to `src/data/`, split by topic, and `ship-rules.js` into its features. The design pages then read those, so each number still exists once.
