# Lamps: six render paths compared (board card lights-compare)

Decision 2026-12-18 "Lamps light the whole game": lamps everywhere, no shadows; the user picks the render path from these pictures.
Contact sheets: `lab-sheet.webp`, `ship-sheet.webp` (1-6 in a 3 x 2 grid). Single pictures: `<scene>-<variant>.webp`, 1920 x 1080.

- **lab**: the Lab screen's room and camera (data/labview.json), gas stacks at levels 7/5/3/1, fills .8/.55/.4/.2, tinted as the screen tints them.
- **ship**: the Nano as the Fit screen shows floor 1 (data/fit.json viewAngle 80, field of view 26, the hull cut by an oblique near plane).
- Same for every picture: the game's sun, ambient, reflections and grade (data/light.json), MSAA 4, render scale 1 (the desktop settings).

Made by `GD.Proposals.LightsR6.Render` (game/Assets/_Game/Editor/Proposals/Lights). Run it with the Unity binary and graphics on, not with `node tools/unity.js run`, which runs -nographics:
`Unity -batchmode -projectPath game -executeMethod GD.Proposals.LightsR6.Render -quit`. It writes PNGs and report.txt to out/unity/lights-compare; sharp turned them into webp (quality 85).

## The lamps

- One rule for every real-time lamp: **intensity = 0.0796 x range²**. The range is in world units (metres / 7.27 per cell); colour and range per kind come from lamps.json.
- The rule starts from the bake's own factor: a least-squares fit of the formula to the baked colours gives 0.0694. Fit error: 8.8 % on the Nano, 63.5 % on the lab.
- The lab fits badly, probably because Blender also baked light from the glowing materials. I did not check that.
- Then I scaled the factor until the real-time lamps add as much mean light to the picture as the baked ones: lab 0.0696, ship 0.0910. The rule uses their geometric mean.
- No shadows anywhere. The sun and the ambient are the same as today.

## Cost table

Render times: median of 30 renders at 1920 x 1080 in the **Editor on Metal (Apple M4 Pro)**, including a one-pixel read-back to wait for the GPU. This is not a phone number.
Across 7 full runs the same variant moved by up to about 1 ms (lab 1: 1.1 to 2.2 ms). A difference under about 1 ms means nothing here.

| # | Variant | WebGL (web build) | Android | iOS | MSAA | Light limit on one big mesh | Shader work in GD/Model | Size / triangles | ms lab / ship |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Forward, today | yes | yes | yes | kept | no lamps | none | today: lab 15 012 tris, Nano 7 066 drawn | 1.8 / 1.7 |
| 2 | Forward + real-time lamps | yes | yes | yes | kept | **8 per object** (URP's most). lab_room is reached by 10 lamps, so 2 are dropped. The Nano's floor mesh is reached by 23, 8 used: the side rooms stay dark (compare 3). 37 of 109 ship meshes are reached by more than 8 | ForwardLit: `_ADDITIONAL_LIGHTS` + the light loop, 2 variants | same | 3.2 / 2.1 |
| 3 | Forward+ | yes by code: no fallback, light data in uniform buffers. 32 visible lights; 16 on GLES 3.0 low-end. Not tried in a browser | yes (Vulkan or GLES) | yes | kept | none per object. Per camera: 32 on web and phones, 256 on desktop | + `_CLUSTER_LIGHT_LOOP`, 4 variants. URP's keyword prefiltering on Mobile_RPAsset must allow it | same | 2.9 / 2.3 |
| 4 | Deferred | **no**: on OpenGL ES (WebGL 2) URP silently draws Forward, so variant 2's limits apply | Vulkan yes, GLES falls back to Forward | yes | **lost** | none | + a UniversalGBuffer pass (target 4.5, never on GLES), 8 variants (normals oct, render pass, rendering layers). The Forward pass stays for the fallback | same | 3.1 / 2.5 |
| 5 | Baked into COLOR_0 | yes | yes | yes | kept | none (nothing in real time) | COLOR_0 read as light. The AO needs a new home (alpha or UV2): no keyword | lab file 1 432 KB for **one pose**. lab.glb is 616 KB (+ lab_parts.glb 1 340 KB) for every level. 18 099 tris. Nano floor 1 alone: 1 480 KB, 19 524 tris (was 6 312) | 1.9 / 1.8 |
| 6 | Baked + Forward+ for what changes | as 3 | as 3 | as 3 | kept | as 3 (4 gas lamps) | 3 + 5 together | as 5 | 2.2 / 1.9* |

\* On the ship nothing moves, so 6 is drawn like 5.

## What I checked in URP 17.7.0's own code

The package's Documentation~ only points to the online manual, so I read the source in game/Library/PackageCache.

- **Deferred on WebGL.** `DeferredLights.IsRuntimeSupportedThisFrame()` is false when `DeferredConfig.IsOpenGL`, which means OpenGLCore or OpenGLES3. `UniversalRenderer.renderingModeActual` then returns Forward (and Deferred+ returns Forward+). URP's own Lit GBuffer pass has `#pragma exclude_renderers gles3 glcore`.
- **Deferred and MSAA.** `supportedRenderingFeatures.msaa = !supportedRenderingFeatures.deferredLighting` (UniversalRenderer.cs).
- **Forward+.** `renderingModeActual` keeps Forward+ everywhere. `RenderingUtils.useStructuredBuffer` is false on OpenGLES3 ("On WebGL and GL older than 4.3, SSBOs are not supported"), so the light data goes in uniform buffers.
- **Light limits.** Input.hlsl `MAX_VISIBLE_LIGHTS` is 32 for GLES3, WebGL and mobile, 16 for GLES 3.0 low-end and 256 for desktop (ShaderConfig.cs). Forward: `UniversalRenderPipeline.maxPerObjectLights => 8`.

## What the pictures show (read before choosing)

- **2 vs 3.** Forward's 8-per-object cut is visible on the ship: the warm side rooms are unlit in 2 and lit in 3. 3 and 4 look the same.
- **Glass and liquids.** Real-time lamps also light the see-through glass and liquid, so the tanks glow from inside in 2-4. The bake cannot do that: those materials ignore COLOR_0.
- **The bake as delivered (5) has no AO.** COLOR_0 now holds the lamps instead.
- Blender's lamps have no range, so the baked light covers everything evenly. A third of the Nano floor's corners clip at 1.0 (16-bit colours). The ship looks flat and bright compared with the light pools of 2-4.
- **Lab 6** is the bake minus the gas lamps, each corner computed with the lab's own fit factor, plus real-time gas lamps. Clipped corners and the poor lab fit leave small errors. If 6 is chosen, bake the room without the gas lamps.
- Forward+ and Deferred both work with the Fit screen's oblique near-plane cut.
