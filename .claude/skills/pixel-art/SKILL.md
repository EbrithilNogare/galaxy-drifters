---
name: pixel-art
description: Make or change any game picture or animation (ships, modules, resources, planets, effects) with PixelLab, and check that it looks right. Use before calling any PixelLab tool.
---

# Pixel art with PixelLab

PixelLab draws. You write the direction, check the result and show it to the user.
Style rules and the list of what PixelLab makes: `docs/design/06-art-style.md`. Read it first.

If the PixelLab tools are missing, say so and stop. Do not draw the picture by code instead.

## Budget: 2000 generations a month
A call costs the same whether it returns 1 picture or 64. So ask for many at once, and never fix by generating what code can fix.

| Tool | Generations |
|---|---|
| `create_image_pixflux`, `create_image_pixen` | 1. Drafts, planets, suns, nebulas |
| `create_image_pro_from_style` | 10 (15 from 129 to 170 px). Finals with our style. 32 px gives 64 pictures, 64 px gives 16, 128 px gives 4 |
| `edit_image` | 10. Only if code cannot do it |
| `create_sound_effect` | 1 for up to 1.6 s |
| Import, canvas size, workbench | Free |

Plan: 11 human and 2 Hush ships 300, 16 alien ships 370, modules and salvage 120, rocks in 3 sizes 30, 8 bosses 240, sky 40, intro film 150, sounds 100 (M7). **About 1 380 in total**, the rest stays in reserve.
- Draft with 1 generation until the idea works, then one final call. Pick the best of its pictures, also for later use.
- Colours, outline, mirroring, cleaning edges, turning, lamps and levels: by script, free.
- Draw half a ship and mirror it when only symmetry is missing.
- More than 100 generations in one session: ask first. Read the cost line that comes back, and write the balance on the board at the end.

## Which tool
The user rated a test of 18 lab pictures (2026-12-06): Pro 5 stars, Pro Flash 4.5, Pixflux 3, Room tool 2, Pixen 1.
- **Pixflux** (1 generation) by default. Its best results: black outline, medium shading, medium detail, `view: high top-down`. Not isometric.
- **Pro** (10 generations) when Pixflux cannot do it. At 128×128 it gives 4 candidates for 10, above 170 px only 1, so keep Pro canvases at 128 or below.
- Pixen and the room tool only when the user asks.
- The prompt matters more than the tool: say "flat orthographic top-down view, no perspective", where each thing sits (top-left, centre, bottom wall…), the frame, and the palette. With such a prompt the 1-generation tools came close to Pro.

## Steps
1. **Size:** take it from the sprite being replaced (ships: `SPRITES.FLEET` in `design/ship-sprites.js`). Round the canvas up to a multiple of 4.
2. **Reference:** export 1–4 finished sprites of the same kind as PNG and pass them as style images. This keeps the style the same; words alone do not.
3. **Prompt:** one object, "seen from straight above, nose up", black outline, light from the top-left, grey hull. No guns, no engine fire, no background.
4. **One test first.** Check `get_balance`, make one draft, and get the user's yes before making a whole set.
5. **Check** (below). At most 2 final calls per picture, then show the user the best one and say what is wrong.
6. **Save** to `assets/sprites/<kind>/<id>.png`. Add its PixelLab id and prompt to `assets/sprites/prompts.md`, so that it can be changed later.
7. When the user accepts it and nothing uses the code-drawn version, delete that version.

## Check
Look at the picture at 1× and enlarged, on the dark space background, beside two finished sprites.
- Really from straight above: no side walls, no tilt. PixelLab lists no such view for ships and objects, so this fails most often.
- Symmetric, nose up, still good when turned by 45°.
- Transparent background, no half-transparent edge pixels, no stray pixels.
- Same outline, light and pixel size as its neighbours.
- Recognisable at 1×.
- Ships: every laser and engine slot sits on the hull.

## Animations
Turning, engine thrust, gun aim, shield hits and breaking apart are done by game code. Use `animate_object` only for things that change shape, such as living Hush ships.
