# Playtester memory
Lessons about how to play and judge here (not project facts: those go to their home). One line each: date — pattern — how to spot it. Under 60 lines.
2026-12-12 — `npm run sim --png` / `play` fail with "browserType.launch: Executable doesn't exist" — run `npx playwright install chromium` once, rerun; sim `--png` only draws SVG maps, the real look is in `out/play/*/`. A machine check cannot catch it.
2026-12-12 — modal screens (Missions) hide the HUD, so a "dot lights on button" cannot be seen in snapshots taken while the modal is open — ask for a snapshot just before opening or after closing, or an expectation on the dot's state.
