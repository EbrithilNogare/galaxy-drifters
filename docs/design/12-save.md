# The save

What is saved, its format, upgrades, loading, sync and size. Code: `Core/Sim/Save*.cs`, `GameSave.cs`, `Features/CloudSave`; old saves that must keep loading: `tests/saves/`. Server side: `docs/architecture.md` → Server.

## Built
**What for:** carry the player from one session (and device) to the next. Only what the player owns and has done is saved, never the world: rocks, wrecks and enemies are made fresh from the seed when a system loads.

### What is in it (version 24)
- `v`: the format version. Upgrade steps bring an old save to today (`docs/architecture.md` → Save).
- `at`: system id, position (x, y), the class flown (`fly`) and which way it points (`head`, optional); `back`: where the jump to Earth of the skill Earth and back began (optional).
- `pilot`: Lode, Antimatter (`am`), XP, level, shield of the ship flown, `jump` 1 when the pilot owns the jump drive (version 10, `05-energy-flight.md`). HP is saved only in `ships`.
- `ships`: one per owned class (`id`, `paint`, `hp`); a ship with HP 0 that is not flown was lost, and `back` (version 20, only on a lost one) is the unix second it is whole again. `paint` is the paint it wears.
- `paints` (version 8, `01-ship.md` → Paints): the ids of the paints owned, space-separated (at most 20); a paint works on every ship.
- `setups`: one per ship class, kept even while the class is not owned. A setup is a **fitting**.
- `stock`: copies owned of each module kind and mark, placed or not. One copy may sit in the setups of many ships; the reader only checks that no setup uses more copies than owned.
- `cargo`: a count per resource.
- `lab` (version 3, `10-lab.md`): collector and machine levels, gas per tank (whole units), cells, parts, the queue and ticks left, the running upgrade and research, finished research, books and drops waiting, the zone, and `t` (unix second saved) so the next start knows how long the game was closed (at most 8 h). When the lab and the real time are a minute or more apart, `t` is the time the lab has worked to. An empty tank stays empty: tanks the gas list leaves out hold nothing, and only a new lab gets its start gas.
- `miss` (version 4, `08-progress.md`): missions done (main and side ones in one list), pieces handed in for the current main one, and for side collects (`parts`, "glass-hums 120", version 19; no key when none), contracts taken (at most 8; a Deliver one has two more words: its system and whether the goods are aboard; a Hunt one is six words of its own, "foe n done pay line system": the enemy instead of a resource and the system it is in), contracts finished, what the HUD tracks (a bounty as "b:id", a side mission as "s:id" since version 18), the step of the teaching chain (`st`, version 7). Offers are not saved.
- `ach` (version 5, `08-progress.md`): ids earned (at most 40 since version 21) and counters above zero (at most 32).
- `daily` (version 9, `08-progress.md`): calendar day numbers of the player's own clock (days since 1970; `b` the first start, `s` the latest seen, `t` the day the last reward was taken, `n` its place in the row), `w` a reward waits, `u` the first main mission is done. A new save is all zeros.
- `lairs` (version 12, `03-universe-zones.md` → Lairs; no key when no boss is away): each boss that is away and the unix second it died, "oru 1765431000,quiet 1765432000" (at most 8, none twice).
- `skills` (version 13, `08-progress.md` → Skills; no key when there is nothing): "skills learned,what gave a point once,resets", ids separated by spaces (at most 128 and 64). A boss away in `lairs` or a mission done in `miss` counts as a giver too, so an old save gets its points.
- `snd` (version 14, numbers since 16, `14-sound.md`; no key when never changed): the volumes 0 to 100 of master, effects, engines and background, "100 60 35 60".
- `pieces` (version 15, `09-world.md` → Languages; no key when none): the pieces of alien books found by race, "krett 37". `finds`: the places they lay in that are empty, each with the unix second it was emptied, 0 for ever ("swallow-1 1765431000,swallow-archive 0"; at most 64).
- `bounties` (version 17, `08-progress.md` → Named bounties; no key when there are none): "taken taken,won won", bounty ids (at most 16 of each, none twice). An id this version does not know is kept as it is.
- `keys` (version 23, `04-combat-death.md` → Keys in a fight; no key when none): the shot chosen, then each fight key and its charges in the player's order, "boost1,cell 3,boost1 57" (at most 24 keys, none twice). A key this version does not know is kept as it is.
- Not saved: the graphics choices (PlayerPrefs on the device).

### Format: JSON with short strings for what repeats
- **A fitting** is one string: per module a letter for the kind (upper case = as placed, lower case = turned), its mark digit and its cell as 2 base-36 digits. `A100b101C102` = kind A mark 1 in cell 00, kind B mark 1 turned in cell 01, kind C mark 1 in cell 02. The letter of a kind is its `letter` in `data/modules.json` (A to Z, so 26 kinds at most); it is never changed and never given to another kind, not even when a module is gone (G was the Heavy Laser; `SaveSizeTests` holds the list). Cell numbers continue after the inner grid: engine slots, then laser slots. The cell is the anchor only; footprints and overlaps are checked by Fit when it loads.
- **Stock** is `A1n A2n …` (kind, mark, count). **Cargo** is a comma list in `resources[]` order, trailing zeros left out. Counts at most 10 000 000; Lode, Antimatter, XP, HP and shield at most 1 000 000 000. Ids are 1–32 characters of a-z, 0-9, `_`, `-`.
- **The lab** is short strings too (`lv`, `mv` one character per level, 0–9 then `a` for 10; `gas` a comma list; `q`, `done`, `books`, `drops` space-separated words; `up` = `part level ticks`; `rs` = `topic ticks`; `z` zone id; `t` unix seconds as text). A new lab is every text empty and `t` "0".
- `Save.Write` reads its own text back before it returns; the reader throws `FormatException` and nothing else.
- **Upgrades:** 1→2 (the Sim's world becomes a new pilot), 2→3 (new lab), 3→4 (no missions done), 4→5 (nothing earned), 5→6 (`pilot.coins` renamed `pilot.lode`, `pilot.am` joins), 6→7 (`miss.st` 1000: the Night shift chain counts as done), 7→8 (`paints` "steel"), 8→9 (`daily` fresh, unlocked when a main mission is done), 9→10 (`pilot.jump` 0: no drive), 10→11 (a lab level may be 10; nothing else changes), 11→12 (no boss is away; nothing changes), 12→13 (no skills; nothing changes), 13→14 (no sound settings), 14→15 (no book pieces), 15→16 (the volumes become numbers), 16→17 (no bounties; nothing changes), 17→18 (the HUD may track a side mission, `miss.tr` "s:id"; nothing changes), 18→19 (six missions of Shroud run beside the story: when `miss.p` belonged to one of them, its pieces move to `miss.parts` and a tracked "m" follows it), 19→20 (`ships[].back`; nothing else changes), 20→21 (room for 40 achievements; nothing changes), 21→22 (every Heavy Laser, owned or fitted, becomes a Laser of its level in the same slot, and the pilot gets the difference in price for each), 22→23 (no fight keys; nothing changes), 23→24 (the Prism Plate has one level: every plate, owned or fitted, becomes it, a setup keeps only its first one while the others stay owned, and the pilot gets 2000000 Lode for each M4 plate, the difference in price; the Krett Teeth and module parts an M4 cost on top are not given back). Old saves in `tests/saves/` prove each.

### Loading
A game starts from a save before its first tick. What does not fit today's data or rules is made to fit, never refused:
- a ship class this version does not know (gone from the data, or added by a newer version) is kept aside: the game does not see it, and the ship and its fitting are written back on every save (at most 16 of each; a module of that fitting sold in the meantime is left out). If it was the ship flown, another owned ship (else the free one) is flown as built, getting an owned engine only when it has none; `SaveData.Notes` says what happened. A module letter this version does not know in the stock or a known ship's fitting makes the whole save unreadable, as a newer format does;
- level is worked out from XP; XP stops one point short of level 1001;
- the ship flown with saved HP 0 gets full HP; HP above the class's most, or a shield above what is fitted, comes down to it;
- a module that no longer fits (unknown, wrong slot, overlap, no free copy, a level it does not come at, more of it than a ship carries) is dropped from its setup;
- a contract with a resource, a destination or an enemy in a system that this version does not know is dropped;
- a paint, an achievement, a counted number or a finished mission that this version does not know is not in the game, but it is written back as long as the save has room, so a newer version finds it again (the free paint, `steel`, is always owned); a ship wearing a paint not owned wears the free one;
- a position outside the system's circle starts on the rim; an unknown system starts at the system's start point;
- the lab runs the time since `t`;
- a lost ship is whole again when its second is over; one without a second (an older save), or with one more than an hour ahead (the clock was set back), waits an hour from the load;
- a boss stays away for what is left of its time since it died (the second is noted once, when it dies); a death in the future counts as one just now, an unknown lair is dropped. Every system carries the deaths along until their time is over.
Writing brings every count back inside the limits: a save at a limit that earns more loses what is over, never the save.

### Sync (the player's side)
- The game always saves on the device first: every 15 s while playing, when the page or app is left, and at quit.
- With the CloudSave feature it also keeps a copy on the server (a guest copy per device, or the account's once signed in). The newest copy wins, silently; the copy that lost stays on the device as the one backup (Settings → Account → Restore older copy swaps it, after asking). The first sign-in on a device takes the account's copy when it has one: signing in never sends this device's game over an account's. The first upload of a session goes 10 s after the first change; later ones are 300 s apart. A failed start GET is asked again (back-off, at most 4 tries); nothing is uploaded until the start answer is known. A late answer of 404 uploads the device save; a late 200 never replaces the running game and uploads nothing this session.
- Signing in sets this device's own game aside (with its older copy). When the sign-in ends (Sign out, Sign out everywhere, a session the server ended, its last day, a deleted account), that game comes back and the game starts again from it. It is a new game when there was none, when the server moved it into the account, or when it filled an account that had no save. A kept game that cannot be read gives a new game and one warning; its text stays as the older copy.
- An account's game is never playable signed out. Sign out uploads it first. What did not reach the server stays on the device out of reach, and the next sign-in to that account brings it back for the usual check. After a deleted account nothing of its game stays.
- Each server copy, guest or account, has a revision (the guest's is its updated time). A PUT names the revision it replaces (`X-Base-Revision`, 0 for none). When another save got there first the server answers 409 and keeps its copy; the game fetches it and the newest wins as above, the loser becoming the backup. A server copy equal to the device save is no conflict. A guest PUT without the header, from an older game, is stored as it comes.
- On the web only one tab syncs: the first takes a Web Lock. A tab opened after it plays but neither fetches nor uploads until it is reloaded with the first one closed, and Account says so where the last cloud copy stands. The device save is one for all tabs: the last to write it wins.

### Size
**Cap: 16 KB** (16384 bytes of UTF-8) on the device and on the server (`MAX_SAVE_BYTES` in `server/src/save.ts`; a check keeps the two equal). Measured by the real writer (`SaveSizeTests`: 11 setups with 606 modules, full stock and cargo, fullest lab, long achievement ids): 5.3 KB, plus at most 160 bytes for `lairs`. The most the reader allows of the lab is 7.1 KB, so even that with the worst fleet stays under the cap.

## Planned
- Each of these joins as the next version, with an upgrade step; no guessed shape is frozen before its feature exists:
  - **settings** (GUI choices in the save instead of the device), about 0.3 KB;
  - **missions** at full size (30 active, 100 done), about 2.3 KB;
- Together about 5 KB; the worst case with everything stays under 10 KB, inside the 16 KB cap.
- Other systems than Sol in `at.sys` once they can be flown.
