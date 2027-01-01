<div align="center">

# Galaxy Drifters

**Fit your ship module by module, fly it across the stars, mine, trade, fight, and find out who built the Halo.**

A single-player top-down space game for phone and desktop: dark industrial low poly 3D, played in the browser or on Android.

[![0.1 started](https://img.shields.io/date/1796584848?label=0.1%20started&color=b8782e)](https://github.com/EbrithilNogare/galaxy-drifters/tree/v0.1)
[![Version 0.1.N](https://img.shields.io/github/commits-since/EbrithilNogare/galaxy-drifters/v0.1?label=version%200.1%2C%20build&color=b8782e)](docs/operations.md#versions)
[![Last commit](https://img.shields.io/github/last-commit/EbrithilNogare/galaxy-drifters)](https://github.com/EbrithilNogare/galaxy-drifters/commits/main)

[![Check](https://github.com/EbrithilNogare/galaxy-drifters/actions/workflows/check.yml/badge.svg)](https://github.com/EbrithilNogare/galaxy-drifters/actions/workflows/check.yml)
[![Unity check](https://github.com/EbrithilNogare/galaxy-drifters/actions/workflows/unity-check.yml/badge.svg)](https://github.com/EbrithilNogare/galaxy-drifters/actions/workflows/unity-check.yml)
[![License: CC BY-NC-ND 4.0](https://img.shields.io/badge/license-CC%20BY--NC--ND%204.0-lightgrey)](LICENSE)

### [▶ Play it in the browser](https://ebrithilnogare.github.io/galaxy-drifters/)

### [⬇ Download the latest Android APK](https://github.com/EbrithilNogare/galaxy-drifters/releases/latest/download/galaxy-drifters.apk)

<img src="design/renders/gdd/flight.webp" alt="A small mining ship beside the ring of Earth Station, with other ships around it" width="860">

</div>

> [!NOTE]
> **In the making.** Three of the four galaxies can be played from start to end: the Milky Way, the Ember Reach and Shroud. The last one, the Halo, comes next. Numbers and looks still change.

## The game

You start as a new miner from Earth with one small ship and an order from Earth Control.

- **Build your ship.** 11 ship classes, from the tiny Nano up to the Max. Every module takes real room on the decks inside; engines go below them, lasers outside.
- **Fly by pointing.** Hold to steer towards the pointer, tap to fly to a spot. No virtual stick.
- **Make a living.** Mine ore, take contracts, sell at the stations, and run the lab that travels with you, also while the game is closed.
- **Meet the others.** Each alien race has its own home, ships and modules. Most trade with you only once you have learned their language from the pieces of their books.
- **Be careful.** Some systems are dark, some are webbed, and some enemies hunt by sound. Eight named bosses wait in their lairs.

| Fit modules into the decks of your ship | Choose a ship and its paint in the Garage |
|:---:|:---:|
| <img src="design/renders/gdd/fit.webp" alt="The Fit screen: the decks of a Max Fighter seen from above, with modules in its grid" width="420"> | <img src="design/renders/gdd/garage.webp" alt="The Garage: a ship on the dock beside a rack of paints" width="420"> |
| **Fight for your hold** | **Take an order and see where it leads** |
| <img src="design/renders/gdd/flight-fight.webp" alt="Two ships with their shields up in a fight near a station" width="420"> | <img src="design/renders/gdd/missions.webp" alt="The Missions screen: a holographic table with the way to the goal" width="420"> |

<sub>All pictures are screens of the game.</sub>

## Where it is going

The game is built galaxy by galaxy, with no deadline.

- [x] **The Milky Way:** the first hours, pilots, pirates and the way through the black hole
- [x] **The Ember Reach:** the Krett and the Wenna, and the war zone between them
- [x] **Shroud:** the Oolm, the Tesk and the Umbra, dark systems, and the Hush
- [ ] **The Halo:** who built all this, the last boss and the best modules

How each mechanic works is written down in [`docs/design/`](docs/design/).

## How it is made

One person and an AI team ([Claude Code](https://claude.com/claude-code)). Every 3D model is built by code in Blender. The rules of the game are plain C# that runs without Unity, so an AI player can play hours of it in seconds, and every change goes through automatic checks.

| Part | What |
|---|---|
| Game | Unity 6.7 LTS in [`game/`](game/): web and Android |
| Models | Blender by code, in [`art/`](art/) |
| Numbers | One JSON file per topic, in [`data/`](data/) |
| Server | Cloudflare Worker and D1 for saves and accounts, in [`server/`](server/) |
| Process | [The AI team](docs/agents.md), [architecture](docs/architecture.md), [quality bar](docs/quality.md) |

## Run the checks

Needs [Node.js](https://nodejs.org/) 22 and the [.NET SDK](https://dotnet.microsoft.com/) 10.

```sh
git clone https://github.com/EbrithilNogare/galaxy-drifters.git
cd galaxy-drifters
npm ci
git config core.hooksPath .githooks
node tools/check.js
```

To work on the game itself, open `game/` in Unity 6.7 LTS. [`CLAUDE.md`](CLAUDE.md) is the guide to the repository.

## Feedback

Bug reports and feedback are welcome in [issues](https://github.com/EbrithilNogare/galaxy-drifters/issues).

## Licence and credits

© 2026–2027 EbrithilNogare, [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/) ([`LICENSE`](LICENSE)). You may share it unchanged, for free, with credit; no changes, no selling. Work by others keeps its own licence: [credits](docs/credits.md).
