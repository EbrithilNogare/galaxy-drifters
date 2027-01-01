# Sound

What the player hears and how it is made. Numbers: `data/sounds.json` (which event plays what), `data/soundtuning.json`. Code: `Features/Sound` (View only). The sounds themselves: `art/sound/sounds.js`.

## Built
**The rule:** a sound may be heard 500 times an hour without getting on anyone's nerves. Quiet, dull, a soft start (at least 5 ms), next to nothing above 1 kHz, no bells, no whistles, nothing that pops out of the background.
**The second rule:** a sound for something that lasts is exactly as long as it: it begins and ends with it, also when that is cut short. One exception, the user's pick: the pick-up sound comes only at the end.

- **Music, "The belt starts":** seven layers that the game mixes, all from the notes A C D E G, so any two fit together. Smooth and dark: about 1 % of what the ear hears lies above 500 Hz.
  - Always: the air of a very big empty hall (`music`); in dark systems much quieter, with two deep tones that come and go (`music_deep`).
  - Calm: single soft tones, every 5 to 11 seconds another one (`music_tone`, `SoundTones.cs`), over slow warm chords that are hardly there (`music_warm`). Chance picks the tone, so it never repeats.
  - At a station: the warm chords come forward.
  - A hunter has seen you: a circle of soft notes begins at half speed (`music_seen`). Shots fall: it runs (`music_fight`). Many hunters: deep pushes under it (`music_hard`). These three keep step (`with`, `round` in `sounds.json`).
- **What goes on** is read by `MoodReader.cs`: calm, seen, fight, hard (`hardFrom` hunters), station, dark. A fight goes on for `fightHolds` seconds after its last shot. Each layer says how loud it is in each (`moods`, left out: silent) and how slowly it comes and goes (`rise`, `fall`).
- **Engines:** a low, airy push, as loud as the engines work.
- **Lasers:** a soft hum exactly while a beam burns, with the gap between two bursts; other ships' lasers too, quieter with distance.
- **A laser hits:** a shield trembles with an electric hum, a hull burns and crackles, each as long as the beam, then it dies away.
- **Collecting ore or salvage:** "Only the end": silence while the pieces fly, then one deep thud when they are in.
- **A ship breaks up,** or one of the Hush falls apart: one deep boom, as long as the explosion.
- **The Bell** of the Umbra: no ringing, one deep, dull stroke that swings and sinks like an engine that dies. It is over when the engines wake, after 3 s.
- **A heavy shot is coming** (the red lane of a Lance or a ram): deep air drawn in, swelling for exactly as long as the lane closes. When it burns, or a circle or a mine bursts: the same boom as an explosion, much quieter.
- **A star wakes** (the Hollow): the chord of the jump an octave lower, swelling over the whole warning, louder the nearer the star is.
- **The jump:** "Deep choir", a low chord that hums quietly while the drive charges (`ready`), swells as the ship flies off, holds as long as the flight lasts, and slides down for 3 s while the ship brakes or when the jump is cancelled.
- **A module or paint goes on:** short and deep.
- **Rest:** the same sound never comes twice within its gap, and gets quieter (down to half) the more often it comes, until it had a rest.
- **Distance:** others are heard up to `hear` pixels away (a little more than a screen), a little to the left or right.
- **Settings → Sound:** a slider 0 to 100 each for Master, Effects, Engines and Background; the change is heard while it is dragged, and it is kept in the save, so in the account. Another tab or window in front: silence. In a browser it starts with the first tap or key.
- **Made by code:** `node art/sound/sounds.js [name]` writes the files and prints how loud an ear finds each one and how much lies above 1 kHz. No recordings, nothing to credit.

## Planned
- Out for now (user, 2026-12-22): ship lost, drive charging, trade, something good, not possible, cloak, menu keys.
