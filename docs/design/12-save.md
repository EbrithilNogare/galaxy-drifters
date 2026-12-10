# The save

**What for:** carry the player from one session (and one device) to the next. Only what the player owns and has done is saved, never the world:
rocks, wrecks and enemies are made fresh from the seed when a system loads. So a save stays a few KB and loads at once.

## What is in it
- `v`: the format version (upgrade steps bring an old save to today: `docs/architecture.md` → Save).
- Where: system id, position (x, y) and the ship flown.
- The pilot: coins, XP, level, HP and shield of the ship flown.
- Owned ships: each with its paint, its HP and its **fitting** (every placed module: kind, mark, cell, turned or not).
- Module stock (unplaced modules): a count per kind and mark.
- Cargo: a count per resource.
- Skills learned, lab state (machine levels, the running craft and research with time left), achievements, mission progress, settings.

## Format: JSON with short strings for what repeats
A JSON object, so it stays readable and the strict reader and the upgrade steps keep working, but the big repeated parts are short strings:
- **A fitting** is one string: per module a letter for the kind (upper case = as placed, lower case = turned), its mark digit and its cell as 2 base-36 digits
  (floor × w × h + row × w + column). `A100b201C302` = kind A mark 1 in cell 00, kind B mark 2 turned in cell 01, kind C mark 3 in cell 02.
  The kind letters come from the data (`modules[]` order is never reused: a new kind gets the next letter), so a renamed module keeps its saves.
- **Stock** is `A1n A2n …` (kind, mark, count), **cargo** a comma list in `resources[]` order.
- Everything else is plain JSON fields with short names.

## Size (measured by script from `design/gdd-data.js`, 2026-12-10)
| Variant | Typical (3 ships) | Worst (all 11 ships packed with 1×1 modules, 606 placed) |
|---|---:|---:|
| A. Readable JSON objects per module | 1.9 KB | 32.7 KB |
| **B. JSON with short strings (chosen)** | **0.8 KB** | **3.9 KB** |
| C. Binary, base64 inside JSON | 0.6 KB | 2.2 KB |
B is 8× smaller than A in the worst case and only 1.7 KB more than C, while it stays readable in a text editor and in logs of tests.
**Cap: 16 KB** on the device and on the server (4× the worst case, room for skills, lab and missions as they grow).
