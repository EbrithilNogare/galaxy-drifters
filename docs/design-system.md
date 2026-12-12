# §system — Design system of the GUI

Code: the game's kit `game/Assets/_Game/UI`, a port of `design/hud.js` (which stays the design doc's copy). Seen live in `gdd.html` → Design system.
**The user chose this look and likes it. Do not restyle it.** New screens are built from these parts, and a missing part is added in the same style.

## The look
Chunky pixel art made of hexagons, like a game console in an old cockpit.
- **Plates:** long hexagons, pointed left and right. Black outline, metal border that is light on top and darker below, dark blue inside, slightly see-through.
- **Bars:** full, strong colours with a light top edge, a dark bottom edge and hexagon notches. Name on the left and `value/max` on the right, on top of the bar, white with a black rim.
- **Level:** the large purple hexagon that the four bars grow out of. Lode (a purple crystal) and Antimatter (a cyan ring with a bright core) hang below it, each on its own small plate, one under the other.
- **Menu:** one row of hexagon buttons beside the map, with one-colour icons instead of words (white lines, softly filled): Fit (a wrench, a placeholder), Lab, Missions, Settings (the gear), and Trade and Garage over a station. A new menu goes there; a new setting or list of the player's own goes into Settings as a section.

## Colours
| Colour | Means |
|---|---|
| Red, blue, orange, purple bars | HP, shield, cargo, XP. Always these |
| White | Text |
| Blue-grey | Less important text |
| Yellow | Achievements, titles |
| Purple-pink | Lode (the currency) |
| Cyan | Antimatter (the premium currency) |
| Orange border and text | Chosen, or a message to you |
| Green / light red | Better or safe / worse or lost |
| Zone colour | Border of the map and the place name |

## Letters
Departure Mono, always capitals: 7 px per letter, 8 px high (the font file `game/Assets/_Game/UI/Fonts/DepartureMono-Regular.otf` in the game, `hud.js` → `FONT` in the design doc). Size 1 on desktop, size 2 for titles and for everything on phones, size 4 for one thing per screen. No other fonts.

## Parts
| Part | Use |
|---|---|
| `frame` | Hexagons and long hexagon plates |
| `card` | Cards and panels of any size: fixed corners, edges that grow. Corner 12 for panels, 6 for small cards |
| `bar` | Everything with a maximum |
| `button` + `icon` | The menu. A new icon is 24 × 24, one colour, 2 px lines, from the same library (`docs/credits.md`) or drawn like it |
| `stats` | Numbers of a ship, with what a module would change |
| `status`, `radar`, `target`, `focus`, `toast`, `badge` | Fixed parts of the flight screen, achievements. A number of the status block that changes flashes its bar (three flat steps) and floats a small +N or -N beside it; Lode count to the new number |

## Before drawing a new screen
Think like an art director, so that the game does not look made by AI:
1. Which **one question** does the player ask here? It gets the largest thing.
2. Show the thing itself (the ship, the rock), not a card about it.
3. Take away until it stops working, then put the last thing back.
4. No glow, no glass, no gradients, no decoration without a job.
5. Look at it at real size over black space **and** over the white station, and on a phone: nothing smaller than size 2 there.
