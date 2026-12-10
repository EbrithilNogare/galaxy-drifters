# Quality: when is something done?

## Checked by the machine
`node tools/check.js` must pass. GitHub runs it on every push. It tests:
data without broken links or double ids · ship rules · the pace of the whole year · short docs that point to real files · pinned actions · the security guard.
Later (`docs/testing.md`): the Sim's `dotnet test`, the folder and dependency maps, assemblies. Unity code is also checked by GitHub's Unity check (`docs/operations.md`).

## Checked by looking (playtest every change)
1. **Works** on a phone (landscape, touch) and on desktop, with no errors in the console.
2. **Understandable** without explanation: a new player knows what to do within 10 seconds.
3. **Feels good:** every tap is answered at once by movement, light or sound.
4. **Readable:** ships, rocks and buttons stand out from the background. Fingers fit on the buttons.
5. **Fair:** the player can always see why they lost something.
6. **Fast:** 60 pictures per second on a normal phone.
7. **Starts fast, on a phone:** the first start takes at most **15 seconds**, a cached start at most **5 seconds**.
   Measured by the user's phone gate (an Android phone and an iPhone) and, for real players, by New Relic's `game_ready` event (`docs/operations.md`). If the gate fails even 15 s / 5 s, stop and ask the user.
8. **Small:** the web download stays inside the size budget below.
9. **Safe:** an old saved game still loads.

**Web size budget (AI's proposal, 20 MB gzip, not yet agreed by the user):** the gzip build that GitHub Pages serves is at most **20 MB** to download.
Today, with the spike's one ship, it is about 12.4 MB. `build-web` lists every file's size in its run summary; failing the run over the budget is not built yet.
When the game passes the budget, ask the user: shrink first (Addressables, textures, stripping) or raise it.

## Looking is part of done
Anything the player can see (a model, a screen, a button, an effect) is **not done until the AI has looked at it**: a picture taken by `node tools/unity.js shot`
or by `tools/play.js` (`docs/testing.md`), opened with the Read tool and judged against the list above. Green tests prove little: a build once passed every test and drew nothing.
Show the picture in the report. Models also follow `docs/design/06-art-style.md` → Check a model.

## Checked by thinking (before building)
- Does it help Build, Fly, Collect or Risk (`design/00-vision.md`)? If not, leave it out.
- Can it be data instead of code? Can something be removed in exchange?
- Does it fit its milestone in the roadmap (`gdd-data.js` → `roadmap`)?

## Not allowed
- A second way to do the same thing, copied code, code "for later".
- A change nobody asked for inside another task. Put it on the board instead.
- `TODO` in code without a board task: only `TODO(<task-id>)` of a task that exists. No README in every folder (`art/README.md` and `game/CLAUDE.md` are the only folder guides).
- A script in `package.json` that `CLAUDE.md` does not name. A `bin/` or `obj/` folder inside `game/`. Unused private C# code (IDE0051 and IDE0052 are errors in the Sim build).
  (`tools/check/layout.js` checks all of these but unused C# code, which comes with the Sim build; until then the reviewer holds it.)
- Saying "done" without having played it, or without looking at what the player sees.
