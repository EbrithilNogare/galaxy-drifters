# The save

**What for:** carry the player from one session (and one device) to the next. Only what the player owns and has done is saved, never the world:
rocks, wrecks and enemies are made fresh from the seed when a system loads. So a save stays a few KB and loads at once.

## What is in it (version 6)
- `v`: the format version (upgrade steps bring an old save to today: `docs/architecture.md` → Save).
- Where (`at`): system id, position (x, y) and the class of the ship flown (`fly`, one of the owned ships).
- The pilot: Lode, Antimatter, XP, level and the shield of the ship flown. HP is saved in one place only: in `ships`, for the ship flown like for every other.
- **Owned ships** (`ships`): one per class (never two), each with its paint and its HP.
- **Setups** (`setups`): one per ship class, kept even while the class is not owned (`01-ship.md` → Garage and shared modules). A setup is a **fitting**: every placed module with kind, mark, cell, turned or not.
- **Module stock** (`stock`): the copies owned of each kind and mark, placed or not. One copy may sit in the setups of many ships, so the reader only checks that
  **no setup uses more copies of a kind and mark than are owned** (one ship cannot use the same copy twice).
- Cargo: a count per resource.
- **The lab** (`lab`, version 3, `docs/design/10-lab.md`): the level of every collector and machine, the gas in each tank (whole units: the part of a unit still gathering is not kept), the fuel cells and module parts,
  the queue (recipe ids, the first one is crafting) with the ticks it has left, the upgrade that runs (part, the level it brings, ticks left), the research that runs (topic, ticks left), the research done, the books and drops waiting,
  the zone it was in, and `t`, the unix second it was saved at, so the next start can tell how long the game was closed. The game works out the time away from the clock (the server's when there is one, at most the data's offline hours, 8) and runs it through the lab in one step.
  What does not fit today's data when it is loaded is made to fit (a level over the top, gas over the tank, an id the data lost: dropped), so a save from an older build never breaks the lab; the reader only checks the shape.
- **Missions** (`miss`, version 4, `08-progress.md` → Contracts): the main missions done (`done`, ids in story order), the pieces handed in for the current one (`p`), the contracts taken (`c`: `resource n done pay line`, joined by commas, at most 8),
  how many contracts were finished (`cd`) and what the HUD tracks (`tr`: `m`, `c0` to `c7`, or empty). The offers are not saved: a loaded game gets new ones. Loading drops unknown ids and keeps progress short of done.
- **Achievements** (`ach`, version 5, `09-world.md` → Achievements): the ids earned (`got`, joined by spaces, at most 32) and every number counted for them above zero (`n`: `id n` joined by commas, at most 24). Loading drops ids the data lost. A version 4 save gets nothing earned and nothing counted.
- **Left out until their features exist** (no guessed shape is frozen; each joins as the next version, with an upgrade step): skills learned, settings (the graphics choices are PlayerPrefs on the device, not the save). Expected size, from their data: skills (60) about 0.8 KB,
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
  (so a sum over the lists fits an int); Lode, Antimatter, XP, HP and shield at most 1 000 000 000. Ids are 1 to 32 characters of a-z, 0-9, `_` and `-`.
- Everything else is plain JSON fields with short names (`Core/Sim/Save.cs`): `at` {sys, x, y, fly}, `pilot` {lode, am (Antimatter), xp, level, shield}, `ships` [{id, paint, hp}], `setups` [{id, fit}], `stock`, `cargo`, `lab`.
- **The lab** is plain short strings too: `lv` and `mv` the levels of the collectors and of the machines, one digit each, in the order of `data/labgases.json` and of crafter, desk, rack, store (empty: a new lab); `gas` a comma list like the cargo;
  `cells`, `parts`, `qt` (ticks left of the first job) and numbers; `q`, `done`, `books`, `drops` words separated by one space (at most 16 jobs, 64 topics, no word twice except in the queue); `up` is `part level ticks`, `rs` is `topic ticks`
  (empty: nothing runs); `z` a zone id; `t` the unix seconds as text (it passes 2^31 in 2038). `A new lab` is every text empty and `t` "0": no time away.
- **Writing never produces a save the reader refuses:** `Save.Write(data, rules)` reads its own text back before it returns. The reader throws `FormatException` and nothing else.
- **Upgrade 5 → 6:** `pilot.coins` is called `pilot.lode` (the currency was renamed, same number) and `pilot.am` (Antimatter, 0) joins. Old saves in `tests/saves/` (one of every version) prove it.
- **Upgrade 3 → 4:** a version 3 save gets no missions done, no contracts, the main mission tracked. Nothing else changes.
- **Upgrade 2 → 3:** a version 2 save gets a new lab (every lab text empty). Nothing else changes.
- **Upgrade 1 → 2:** version 1 saved the Sim's world (only tests ever wrote it); it becomes a new pilot (500 Lode, a Nano, no modules) at the position of entity 1, the rest dropped.
  No version 2 save existed before this shape was fixed (task `save-format`), so it was changed once, before any release.

## Loading
A game starts from a save before its first tick, and what does not fit today's data or rules is made to fit, never refused: the level is worked out from the XP (the saved level is only a copy), XP stops one point short of level 1001;
the ship flown with a saved HP of 0 gets full HP, any other ship with HP 0 was lost in a fight (the garage sells it back; the free Nano is never lost), HP above the class's most comes down to it, a shield above what is fitted comes down to it; a module that no longer fits as placed (unknown module or mark, wrong slot, over another module, no free copy) is dropped from its setup;
a point outside the system (more than 100 000 cells from its centre each way) or a system the game does not lay out starts at the system's start point; the lab runs the time since `t` (above).
Writing brings every count back inside the limits above (Lode at most 1 000 000 000 and so on): a save at a limit that earns more loses what is over, never the save.

## Sync (the player's side)
The game always saves on the device first; with the CloudSave feature it also keeps a copy on the server (a guest copy per device, or the account's once signed in). Between two copies the newest wins, silently,
and the copy that lost is kept on the device as the backup (one backup; Settings → Account → Restore older copy swaps it with the game, after asking). The first sign-in on a device takes the account's copy when it has one:
signing in never sends this device's game over an account's. How the server keeps revisions and settles a conflict: `docs/architecture.md` → Server.

## Size (measured by script from `design/gdd-data.js`, 2026-12-10)
| Variant | Typical (3 ships) | Worst (all 11 ships packed with 1×1 modules, 606 placed) |
|---|---:|---:|
| A. Readable JSON objects per module | 1.9 KB | 32.7 KB |
| **B. JSON with short strings (chosen)** | **0.8 KB** | **3.9 KB** |
| C. Binary, base64 inside JSON | 0.6 KB | 2.2 KB |
B is 8× smaller than A in the worst case and only 1.7 KB more than C, while it stays readable in a text editor and in logs of tests.
**Cap: 16 KB** (16384 bytes of UTF-8) on the device and on the server (`MAX_SAVE_BYTES` in `server/src/save.ts`; a check keeps the two equal): 4× the worst case, room for the sections that come later.
Measured by the real writer (`SaveSizeTests`: 11 setups with 606 modules, all 32 kinds and marks in stock, full cargo, the lab at its fullest for today's data, the achievements' lists full of long ids): 5.2 KB, the lab 0.36 KB and the achievements 1 KB of it (a new lab 0.13 KB). The achievements' lists hold 32 ids and 24 counters; a test keeps the data inside them.
The most the reader allows of the lab (every list full of 32-letter ids, `SaveLabTests`) is 7.1 KB, so even that with the worst fleet stays under the cap.
