<div align="center">

# Galaxy Drifters

**Fit your ship module by module, fly it across the stars, mine, salvage, trade and fight.**

A single-player top-down space game for phone and desktop browsers: dark industrial low poly 3D, pixel-art GUI.

[![0.1 started](https://img.shields.io/date/1796584848?label=0.1%20started&color=b8782e)](https://github.com/EbrithilNogare/galaxy-drifters/tree/v0.1)
[![Version 0.1.N](https://img.shields.io/github/commits-since/EbrithilNogare/galaxy-drifters/v0.1?label=version%200.1%2C%20build&color=b8782e)](docs/operations.md#versions)
[![Last commit](https://img.shields.io/github/last-commit/EbrithilNogare/galaxy-drifters)](https://github.com/EbrithilNogare/galaxy-drifters/commits/main)

[![Check](https://github.com/EbrithilNogare/galaxy-drifters/actions/workflows/check.yml/badge.svg)](https://github.com/EbrithilNogare/galaxy-drifters/actions/workflows/check.yml)
[![Unity check](https://github.com/EbrithilNogare/galaxy-drifters/actions/workflows/unity-check.yml/badge.svg)](https://github.com/EbrithilNogare/galaxy-drifters/actions/workflows/unity-check.yml)
[![License: CC BY-NC-ND 4.0](https://img.shields.io/badge/license-CC%20BY--NC--ND%204.0-lightgrey)](LICENSE)

### [▶ Open the current web build](https://ebrithilnogare.github.io/galaxy-drifters/)

### [⬇ Download the latest Android APK](https://github.com/EbrithilNogare/galaxy-drifters/releases/latest/download/galaxy-drifters.apk)

<img src="design/renders/station.webp" alt="A ring-shaped space station seen from above" width="720">

</div>

> [!NOTE]
> **Early.** The first slice is playable in the web build: fly the Nano around Earth Station, mine Iron, fight the Earth Mining crew, sell, fit a module, level up and run the lab. Everything else is still design.

## The game

You start as a new miner from Earth with one small ship.

- **Build your ship.** 11 ship classes. Modules go on an inner grid, engines below it, lasers outside.
- **Fly by pointing.** Hold to steer towards the pointer, tap to fly to a spot. No virtual stick.
- **Make a living.** Collect minerals and salvage, trade at stations for coins and modules.
- **Go further.** Danger zones, hostile ships, and a long way beyond the first stars.

| The Max Fighter | Inside a Max |
|:---:|:---:|
| <img src="design/renders/ship-maxf.webp" alt="The Max Fighter from above" width="420"> | <img src="design/renders/inside-max.webp" alt="The module grid inside a Max" width="420"> |

<sub>Pictures are Blender renders of the game's models, not screenshots.</sub>

## Where it is going

The game is built galaxy by galaxy, with no deadline: flight → collecting → fitting → trade → danger → the Milky Way, then further.

- [Roadmap](design/gdd-data.js) (`roadmap`)
- [How each mechanic works](docs/design/)
- Visual design document (`design/gdd.html`): clone the repository and open it in a browser

## How it is made

One person and an AI team (Claude Code). Models are built by code in Blender, the game rules are meant to be plain C# without Unity, and every change goes through automatic checks.

| Part | What |
|---|---|
| Game | Unity 6.7 LTS in [`game/`](game/), web first, Android and iOS later |
| Models | Blender by code, in [`art/`](art/) |
| Server | Cloudflare Worker + D1: guest saves written, accounts planned |
| Process | [The AI team](docs/agents.md), [architecture](docs/architecture.md), [quality bar](docs/quality.md) |

## Run the checks

Needs [Node.js](https://nodejs.org/) 22.

```sh
git clone https://github.com/EbrithilNogare/galaxy-drifters.git
cd galaxy-drifters
git config core.hooksPath .githooks
node tools/check.js
```

To work on the game itself, open `game/` in Unity 6.7 LTS. [`CLAUDE.md`](CLAUDE.md) is the guide to the repository.

## Feedback

Bug reports and feedback are welcome in [issues](https://github.com/EbrithilNogare/galaxy-drifters/issues).

## Licence and credits

© 2026 EbrithilNogare, [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/) ([`LICENSE`](LICENSE)). You may share it unchanged, for free, with credit; no changes, no selling. Work by others keeps its own licence: [credits](docs/credits.md).
