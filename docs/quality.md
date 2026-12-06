# Quality: when is something done?

## Checked by the machine
`node tools/check.js` must pass. GitHub runs it on every push. It tests:
data without broken links or double ids · ship rules · the pace of the whole year · code structure (`architecture.md`) · short docs that point to real files.

## Checked by looking (playtest every change)
1. **Works** on a phone (landscape, touch) and on desktop, with no errors in the console.
2. **Understandable** without explanation: a new player knows what to do within 10 seconds.
3. **Feels good:** every tap is answered at once by movement, light or sound.
4. **Readable:** ships, rocks and buttons stand out from the background. Fingers fit on the buttons.
5. **Fair:** the player can always see why they lost something.
6. **Fast:** 60 pictures per second on a normal phone, first start under 5 seconds.
7. **Safe:** an old saved game still loads.

## Checked by thinking (before building)
- Does it help Build, Fly, Collect or Risk (`design/00-vision.md`)? If not, leave it out.
- Can it be data instead of code? Can something be removed in exchange?
- Does it fit its milestone in the roadmap (`gdd-data.js` → `roadmap`)?

## Not allowed
- A second way to do the same thing, copied code, code "for later".
- A change nobody asked for inside another task. Put it on the board instead.
- Saying "done" without having played it.
