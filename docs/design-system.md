# §system — Design system of the GUI

Code: the game's kit `game/Assets/_Game/UI` (`Kit` is the factory a screen calls). Pictures of every part: `node tools/unity.js shot` → `out/unity/ui-1920x1080.png` (the kit on one sheet) and the screens' `out/unity/<screen>.png`; the design doc shows copies (`gdd.html` → Design system).
**The user chose this look** (decisions 2026-12-12 "GUI style": the style and colours of proposal "Console glass" on the old layout, plus "Corner brackets"). New screens are built from these parts; a missing part is added to the kit in the same style.

## The look
Flat, dark glass with thin lines of cyan light, as if projected by the ship's own consoles (the ship insides have the same thin cyan light strips). Flat first, hologram only where it has a job.
- **Glass panels:** a flat dark teal fill you see a little through, a 1-unit edge line in cyan, the top edge lit brighter. Corners slightly round (6 units on panels, 4 on keys and cards, 2-3 on rows).
- **Keys:** small glass boxes with a line icon and, in the menu row, the name under it. The key that is on (the open screen, the chosen tab or section) is **lit**: brighter fill, full cyan edge, a soft light round it. Keys of the station's own screens (Trade, Garage) are **amber** while docked.
- **Bars:** a dark track with a thin edge in the bar's colour, the fill in that colour with a soft light round it. In the HUD they are thin, the name left of the track and `value/max` right of it; on a card the words sit on the bar. HP and the shield never show a number that jumps or floats: what a hit took stays pale on the track and drains after the fill, a repair puts a soft light on the fill (decisions 2026-12-13).
- **Corner brackets:** four L-shaped lines round what is framed: menu screens, the trade desk, the Mining Office form, the Fit console. The same shape as the ore tap, so the tap teaches the GUI.
- **Hologram, how far:** glow only on what is lit (a lit key, a bar's fill, the level's number, a big price) and never on body text. No scanlines, no flicker, no gradients over text. The next step toward hologram (Holo table, Full hologram) is kept for later screens (decisions 2026-12-12); the Lab room (plates on pins over the 3D machines, gas in glass) and the Map (a dark stage with a galaxy projected on it) are the first to go a little further (decisions 2026-12-13).

## Layout (unchanged from the pixel GUI)
- **Top left:** one glass panel: the level (below) on the left, four thin bars HP, Shield, Cargo, XP. Lode and Antimatter under it, each a picture and a number; then the mission tracked.
- **Top right:** the round map (ships as dots, the station a grey disc, the arc of the rim toward the station lit), the place name under it in the zone's colour, and "Docked" in amber over a station. Pressing it opens the Map screen.
- **Menu row:** one row of keys left of the map: Fit (the hull plan), Lab, Missions, Settings (the gear); docked also Trade and Garage. The Map opens only from the round map (decisions 2026-12-13). A new menu goes there; a new setting or list of the player's own goes into Settings as a section.
- **Level:** a ring of light round the number, filled as far as the XP has come; under the number up to three chevrons, the pilot's grade (one more every ten levels). Chosen 2026-12-13 over a licence card and a hexagon seal (`out/unity/level-badge-variants.png`).
- **Screens:** the game dimmed behind a nearly solid glass panel with corner brackets, the screen's icon and title top left, Close (Fly on Fit) top right. Tabs along the top (the Missions style), one level only (Settings: its sections are the tabs, each one list); a list longer than the page scrolls, one that fits does not.

## Colours
| Colour | Means |
|---|---|
| Cyan (`#5fe0ff`) | The hologram: edges, lit keys, labels (dimmed), the map's "you" |
| Red, blue, orange, purple bars | HP, shield, cargo, XP. Always these |
| White / pale cyan | Text / icons |
| Grey-blue | Less important text |
| Yellow | Achievements, titles of a reward |
| Purple-pink crystal | Lode (the currency) |
| Cyan ring with a bright core | Antimatter (the premium currency) |
| Lit (bright cyan) | Chosen: the open screen, the tab, the section, the row picked |
| Orange edge and text | A message to you, or what you aimed at (the ore tap, a module held over a slot, the lab's machine) |
| Amber | Docked: the station's own keys |
| Green / light red | Better or safe / worse or lost |
| Zone colour | The map's rim and the place name |

## Letters
Inter SemiBold (v4.001, SIL Open Font License 1.1, `docs/credits.md`), the game's one typeface, in TextMesh Pro as a distance field (sharp at every scale). Always capitals, spaced 4%. A size is the height of the capitals: size 1 = 7 units (about 14 real pixels on Full HD); 2 for titles and phones (1.6 in the HUD), 3-4 for one thing per screen. Three looks: plain on glass, a soft dark rim over the world, a cyan glow for the big numbers.

## Units and phones
A Full HD screen is 960 × 540 GUI units (the old art pixels; `Pixel.Scale`), smaller on a desktop (`data/graphics.json` `desktopUi`). Phones (`Pixel.IsBig`) get larger parts; a tapped key is at least `data/hud.json` `phoneTapMin` units high.

## Parts (`Kit`)
| Part | Use |
|---|---|
| `Card` | Panels, cards, rows of any size; styles `FrameStyle.Glass`, `Screen`, `Row`, `Key`, `Lit`, `Docked`, `Chosen`, `Field`, `Off`, `Tint(colour)` |
| `Button`, `Tabs`, `KeyWidth` | Keys with a label and/or icon; a row of tabs |
| `Bar` | Everything with a maximum |
| `Text` | Every word (`UiText`, `UiFont`) |
| `Icon` | 24-unit line icons, 2-unit lines, round ends (`Icons`, drawn from SVG paths by `VectorArt`): Fit, Lab, Missions, Map, Settings, Trade, Garage, Achievements, Account, Graphics, Debug, Close, arrows, Cargo, Cell, Lock, Chevron, Lode, Antimatter |
| `Brackets`, `Glow`, `Rule`, `Banner`, `Dim` | Corner brackets, a soft light, a thin line, a label in a pill, the dark behind a screen |
| `Plate`, `Hex` | Hexagons: the achievements' honeycomb |
| `UiScroll`, `UiInput`, `UiPan` | A list that scrolls; a text field; a big canvas the player drags and zooms (the Universe map) |

## Before drawing a new screen
Think like an art director, so that the game does not look made by AI:
1. Which **one question** does the player ask here? It gets the largest thing.
2. Show the thing itself (the ship, its plan, the rock), not a card about it.
3. Take away until it stops working, then put the last thing back.
4. Light has a job: it says "on", "yours" or "look here". Nothing glows for decoration.
5. Look at it at real size over black space **and** over the pale station, and on a phone.
