# The save

**What for:** carry the player from one session (and one device) to the next. Only what the player owns and has done is saved, never the world:
rocks, wrecks and enemies are made fresh from the seed when a system loads. So a save stays a few KB and loads at once.

## What is in it (version 2)
- `v`: the format version (upgrade steps bring an old save to today: `docs/architecture.md` → Save).
- Where (`at`): system id, position (x, y) and the class of the ship flown (`fly`, one of the owned ships).
- The pilot: coins, XP, level and the shield of the ship flown. HP is saved in one place only: in `ships`, for the ship flown like for every other.
- **Owned ships** (`ships`): one per class (never two), each with its paint and its HP.
- **Setups** (`setups`): one per ship class, kept even while the class is not owned (`01-ship.md` → Garage and shared modules). A setup is a **fitting**: every placed module with kind, mark, cell, turned or not.
- **Module stock** (`stock`): the copies owned of each kind and mark, placed or not. One copy may sit in the setups of many ships, so the reader only checks that
  **no setup uses more copies of a kind and mark than are owned** (one ship cannot use the same copy twice).
- Cargo: a count per resource.
- **Left out until their features exist** (no guessed shape is frozen; each joins as the next version, with an upgrade step): skills learned, lab state (machine levels, the running
  craft and research with time left), achievements, mission progress, settings. Expected size, from their data: skills (60) about 0.8 KB, lab 0.2 KB, achievements (100) about 1.7 KB,
  missions (30 active, 100 done) about 2.3 KB, settings 0.3 KB: about 5 KB together, so the worst case with all of them stays under 10 KB.

## Format: JSON with short strings for what repeats
A JSON object, so it stays readable and the strict reader and the upgrade steps keep working, but the big repeated parts are short strings:
- **A fitting** is one string: per module a letter for the kind (upper case = as placed, lower case = turned), its mark digit and its cell as 2 base-36 digits
  (floor × w × h + row × w + column). `A100b101C102` = kind A mark 1 in cell 00, kind B mark 1 turned in cell 01, kind C mark 1 in cell 02.
  The kind letters come from the data (`modules[]` order is never reused: a new kind gets the next letter), so a renamed module keeps its saves.
  The cell numbers go on after the inner grid: the engine slots (index 0 up), then the laser slots, so every placed module has one cell and a fitting is 4 characters per module
  (606 in the worst case below includes the engines and the lasers). Base 36 is lower case; the reader checks that the cell exists on that ship and fits the module's slot.
  **The cell is the anchor only:** a Shield, Generator or Cargo from M2 up takes more than one cell (`marks[].size`). The save does not check footprints or overlaps: that is the fitting feature's job.
- **Stock** is `A1n A2n …` (kind, mark, count: `A11 B34`), **cargo** a comma list in `resources[]` order, the zeros at the end left out. A stock or cargo count is at most 10 000 000
  (so a sum over the lists fits an int); coins, XP, HP and shield at most 1 000 000 000. Ids are 1 to 32 characters of a-z, 0-9, `_` and `-`.
- Everything else is plain JSON fields with short names (`Core/Sim/Save.cs`): `at` {sys, x, y, fly}, `pilot` {coins, xp, level, shield}, `ships` [{id, paint, hp}], `setups` [{id, fit}], `stock`, `cargo`.
- **Writing never produces a save the reader refuses:** `Save.Write(data, rules)` reads its own text back before it returns. The reader throws `FormatException` and nothing else.
- **Upgrade 1 → 2:** version 1 saved the Sim's world (only tests ever wrote it); it becomes a new pilot (500 coins, a Nano, no modules) at the position of entity 1, the rest dropped.
  No version 2 save existed before this shape was fixed (task `save-format`), so it was changed once, before any release.

## Size (measured by script from `design/gdd-data.js`, 2026-12-10)
| Variant | Typical (3 ships) | Worst (all 11 ships packed with 1×1 modules, 606 placed) |
|---|---:|---:|
| A. Readable JSON objects per module | 1.9 KB | 32.7 KB |
| **B. JSON with short strings (chosen)** | **0.8 KB** | **3.9 KB** |
| C. Binary, base64 inside JSON | 0.6 KB | 2.2 KB |
B is 8× smaller than A in the worst case and only 1.7 KB more than C, while it stays readable in a text editor and in logs of tests.
**Cap: 16 KB** (16384 bytes of UTF-8) on the device and on the server (`MAX_SAVE_BYTES` in `server/src/save.ts`; a check keeps the two equal): 4× the worst case, room for the sections that come later.
Measured by the real writer (`SaveSizeTests`: 11 setups with 606 modules, all 32 kinds and marks in stock, full cargo): 3.7 KB.
