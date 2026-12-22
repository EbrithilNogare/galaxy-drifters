# Sound

What the player hears and how it is made. Numbers: `data/sounds.json` (which event plays what), `data/soundtuning.json`. Code: `Features/Sound` (View only). The sounds themselves: `art/sound/sounds.js`.

## Built
**The rule:** a sound may be heard 500 times an hour without getting on anyone's nerves. Quiet, dull, a soft start (at least 5 ms), next to nothing above 1 kHz, no bells, no whistles, nothing that pops out of the background.

- **Music:** "Hollow pipe": noise that rings like a very long empty tube. It never changes, rises or stops; its end is blended into its start.
- **Engines:** a low, airy push that swells and fades with the ship's speed.
- **Lasers:** one soft hum for the whole fight, not a sound per shot; other ships' lasers too, quieter with distance.
- **Once per event:** ore picked up (three kinds, a little higher or lower each time), salvage, a ship breaking up, a hit by a rock or mine, the ship lost, the jump drive and the jump, trade, a module or paint put on, something good (mission, level, achievement, reward, skill, lab), something refused, the cloak, a key of the GUI.
- **Rest:** the same sound never comes twice within its gap, and gets quieter (down to half) the more often it comes, until it had a rest.
- **Distance:** others are heard up to `hear` pixels away (a little more than a screen), a little to the left or right.
- **Settings → Sound:** Sounds and Music, each Off, Quiet, Normal or Loud. Another tab or window in front: silence. In a browser it starts with the first tap or key.
- **Made by code:** `node art/sound/sounds.js [name]` writes the files and prints how loud an ear finds each one and how much lies above 1 kHz. No recordings, nothing to credit.
