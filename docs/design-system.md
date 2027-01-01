# §system — Design system of the GUI

Code: the game's kit `game/Assets/_Game/UI` (`Kit` is the factory a screen calls). Pictures of every part: `node tools/unity.js shot` → `out/unity/ui-1920x1080.png` (the kit on one sheet) and the screens' `out/unity/<screen>.png`; the design doc shows copies (`design/renders/gdd/`).
**The user chose this look** (decisions 2026-12-12 "GUI style": the style and colours of proposal "Console glass" on the old layout, plus "Corner brackets"). New screens are built from these parts; a missing part is added to the kit in the same style.

## The look
Flat, dark glass with thin lines of cyan light, as if projected by the ship's own consoles (the ship insides have the same thin cyan light strips). Flat first, hologram only where it has a job.
- **Notched frames** (decisions 2026-12-20, board 33 of the design canvas): the status panel and every menu screen have a chamfered, stepped outline (top-left and bottom-right corners cut, a 45 degree step in the top edge near the right and in the bottom edge near the left) with bold corner strokes, instead of rounded corners. Nothing else of the HUD changed.
- **A pattern per menu** (decisions 2026-12-22): behind a menu screen's content, thin lines a shade lighter than the panel, seen only when looked for: star chart (Missions, Map; the default), circuit traces (Settings, Trade), honeycomb (Achievements), blueprint marks (Fit, Garage), alien pages (Lab).
- **Glass panels:** a flat dark teal fill you see a little through, a 1-unit edge line in cyan, the top edge lit brighter. Every box has its top-left and bottom-right corners cut (5 units on panels and keys, 3-4 on small cards), twice as large on a phone (`Kit.CutOf`); only thin gauges are softened (`Kit.Track`).
- **Keys:** squares with two cut corners (top-left and bottom-right; the menu row stays hexagons), small glass boxes with a line icon and, in a desktop's menu row, the name under it. The key that is on (the open screen, the chosen tab or section) is **lit**: brighter fill, full cyan edge, a soft light round it. Keys of the station's own screens (Trade, Garage) are **amber** while docked.
- **Bars:** a dark track with a thin edge in the bar's colour, the fill in that colour with a soft light round it. **Stat rows** (the HUD's status and the Fit screen's numbers, round 3 picks "Icons, no names" + "Slanted" + "Numbers in the bar"): the stat's coloured icon, then a thick bar leaning forward with `value/max` inside, right-aligned so the slash stands in one column; the numbers dark over the fill, light over the track, and white with a dark rim while the fill's slanted end runs through them. No number on a bar ever jumps or floats (the one floating number: the pickup line in the world by the ship, "+45 Iron", which counts up and fades; the cargo bar counts with it and runs the repair's chevrons): a hit flashes the bar's edge white and leaves what it took pale on the track, draining after the fill; a repair runs thin chevrons through the fill with a soft light; a full hold turns the cargo row amber (icon, pulsing edge) with dark hazard stripes running through it (decisions 2026-12-13). On the Fit screen each row has ten even ticks, is full at the most the hull can reach and shows what the module in hand would change. On a card the words sit on a plain bar.
- **Corner brackets:** four L-shaped lines round what is framed: the trade desk, the Mining Office form, the Fit console (a menu screen has the notched frame instead). The same shape as the ore tap, so the tap teaches the GUI.
- **Hologram, how far:** glow only on what is lit (a lit key, a bar's fill, the level's number, a big price) and never on body text. No scanlines, no flicker, no gradients over text. Three go a little further (decisions 2026-12-13): the Lab room (displays that stand in it, gas in glass), the Map (a dark stage with a galaxy projected on it) and the Missions holo table (a flat cyan hologram with small real models over a 3D projector table in a dark room, amber for where to go now; plates on pins). Full hologram stays for later screens (decisions 2026-12-12).

## Layout (unchanged from the pixel GUI)
- **Top left:** one glass panel: the level's hexagon on the left, then four stat rows HP, Shield, Energy (the battery), Cargo. Lode and Antimatter under it, each a picture and a number; then the mission tracked.
- **Hexagons** (decisions 2026-12-13): the level, the menu keys and the map are hexagons standing on a point, in the Console glass colours.
- **Top right:** the hexagon map (ships as dots, the station a grey disc, one side of the rim, the one toward the station, in white), on a desktop the place name under it in the zone's colour. Pressing it opens the Map screen.
- **Menu row:** one row of hexagon keys left of the map, each an icon over its name (on a phone, and where the letters would be under 6 pixels, the icon alone): Fit (the hull plan), Lab, Missions, Settings (the gear); docked also Trade and Garage. The Map opens only from the map (decisions 2026-12-13). A new menu goes there; a new setting or list of the player's own goes into Settings as a section.
- **Level** (round 3 picks "Star classes" with the steps of "Orbits"): the XP to the next level is light running along the hexagon's edge from its top point; inside, the rank: the star of its class (data/ranks.json: seven classes M to O over levels 1 to 30, each a colour and a size; five more over 31 to 46, each a colour and a silhouette; so they are told apart at a glance) and on one orbit round it a small star for each step inside the class; the level's number small under them. No bar inside. A new class says "New rank" in the level-up note.
- **Ship markers** (round 3 pick "Corner brackets"): four corner brackets round a clicked ship in its colour (green ally, grey neutral, orange hostile, red under attack); a ship you may fight also gets its name and two thin bars, HP first and the shield under it, above the brackets; on a phone the name is as large as the HUD's words and the bars and corners grow with it.
- **Fit** (round 3 pick "ship centre stage", fully 3D since 2026-12-14): the numbers as two rows of four stat rows across the top; small floor keys at the left (Deck over a big number, Hull with a laser); in the middle the ship's real model in perspective from behind and above, cut open above the chosen deck, flat tiles with a lit edge on every place (cyan cells, teal engine tiles, red laser slots; orange where the module in hand fits, green where it snaps, red where it cannot go) and every fitted module standing on its cells as its 3D model; the modules owned at the right as a square grid of their models seen at an angle, with names.
- **Screens:** the game dimmed behind a nearly solid notched glass panel with its own faint pattern, the screen's icon and title top left, a cross top right. Tabs along the top (the Missions style), one level only (Settings: its sections are the tabs, each one list); a list longer than the page scrolls, one that fits does not. A panel is the full view, or (Settings) only as big as its content, centred, with a lighter dim so the game shows round it.

## Colours
| Colour | Means |
|---|---|
| Cyan (`#5fe0ff`) | The hologram: edges, lit keys, labels (dimmed), the map's "you" |
| Red, blue, yellow, orange bars | HP, shield, energy (the battery), cargo. Always these; XP is the cyan light along the level's edge |
| A star class's colour | The rank (data/ranks.json): only inside the level's hexagon |
| White / pale cyan | Text / icons |
| Grey-blue | Less important text |
| Ally green (`Palette.Ally`) | Friendly pilots: marker, name tag, map dots |
| Yellow | Achievements, titles of a reward |
| Purple-pink crystal | Lode (the currency) |
| Cyan ring with a bright core | Antimatter (the premium currency) |
| Lit (bright cyan) | Chosen: the open screen, the tab, the section, the row picked |
| Orange edge and text | A message to you, or what you aimed at (the ore tap, a module held over a slot, the lab's machine) |
| Amber | Docked: the station's own keys |
| Green / light red | Better or safe / worse or lost |
| Zone colour | The map's rim and the place name |

## Letters
Chakra Petch SemiBold (SIL Open Font License 1.1, `docs/credits.md`), the game's one typeface (chamfered corners that echo the brackets and hexagons), in TextMesh Pro as a distance field (sharp at every scale). Capitals, spaced 4%; only a player's name keeps its small letters (`UiText.Written`). A size is the height of the capitals: size 1 = 7 units (about 14 real pixels on Full HD); 2 for titles and phones (1.6 in the HUD), 3-4 for one thing per screen. Three looks: plain on glass, a soft dark rim over the world, a cyan glow for the big numbers.

## App icon
The Stencilled crate, drawn by code in `node tools/icons.js` (stencil strokes, no font): the 1024 icon every platform scales, Android's adaptive layers (`game/Assets/_Game/Art/Icon`, set by `ProjectSetup.Icons`), and the web page's favicons, touch icon and PWA manifest (`WebGLTemplates/GD/TemplateData`). Under 64 px only GD on orange.

## Units and phones
A Full HD screen is 960 × 540 GUI units (the old art pixels; `Pixel.Scale`), smaller on a desktop (`data/graphics.json` `desktopUi`, 0.66). The player's UI scale is a slider from 25% to 400% (`UiScale`); a new size must be kept within 10 seconds or the old one comes back. The HUD and each menu stop growing where their layout would no longer fit (`HudLeast`, `MenuLeast`). Phones (`Pixel.IsBig`) get larger parts; a tapped key is at least `data/hud.json` `phoneTapMin` units high.

## Parts (`Kit`)
| Part | Use |
|---|---|
| `Notch`, `Cut` | The notched panel (status panel, menu screens; sizes `Frames.NotchSmall` and `NotchBig`), a strip or label that is a square with two cut corners (currencies, the place name; every key is this shape too) |
| `Backdrop`, `Frames.Menu` | The pattern behind a menu screen: the screen calls `Backdrop.Show(root, MenuPattern.X)`, else it has the default; a new pattern is a tile drawn with `TilePen` in `MenuTiles.cs` |
| `Card`, `CardBrackets` | Panels, cards, rows of any size, two corners cut; corner brackets that follow them; styles `FrameStyle.Glass`, `Screen`, `Row`, `Key`, `Lit`, `Docked`, `Chosen`, `Field`, `Off`, `Tint(colour)` |
| `Button`, `HexButton`, `Tabs`, `KeyWidth` | Keys with a label and/or icon (a hexagon key: the HUD's menu); a row of tabs |
| `Slider`, `SliderRow` | A number the player drags: a slanted track lit up to it, a hexagon to hold, the number at the right (`UiSlider`); the row of a settings page with one |
| `Bar`, `StatRow` | Everything with a maximum; a stat with its icon, a slanted bar and its effects (`UiStatRow`) |
| `Text` | Every word (`UiText`, `UiFont`) |
| `Icon` | 24-unit line icons, 2-unit lines, round ends (`Icons`, drawn from SVG paths by `VectorArt`): Fit, Lab, Missions, Map, Settings, Trade, Garage, Achievements, Account, Graphics, Debug, Close, arrows, Cargo, Cell, Lock, Chevron, Lode, Antimatter, Hp, Shield, Energy, Power, Regen, Speed, Laser, Engine, Star, Jump (an arrow, turned toward where it leads), Stop, Dock (a station), Collect, Deliver, Hunt, Find (the kinds of order) |
| `Brackets`, `Glow`, `Rule`, `Banner`, `Dim` | Corner brackets, a soft light, a thin line, a label in a pill, the dark behind a screen |
| `Plate`, `Hex` | Hexagons pointed left and right (only proposal pictures use them now); `Frames.Hex`, `HexRing`, `HexGlow`: hexagons standing on a point (level, menu, map) |
| `UiScroll`, `UiInput`, `UiPan` | A list that scrolls, or a row of cards that slides sideways; a text field; a big canvas the player drags (the Universe map; it can zoom too) |

## Before drawing a new screen
Think like an art director, so that the game does not look made by AI:
1. Which **one question** does the player ask here? It gets the largest thing.
2. Show the thing itself (the ship, its plan, the rock), not a card about it.
3. Take away until it stops working, then put the last thing back.
4. Light has a job: it says "on", "yours" or "look here". Nothing glows for decoration.
5. Look at it at real size over black space **and** over the pale station, and on a phone.
