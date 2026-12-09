# Modeler memory
Lessons about how to work here (not project facts: those go to their home). One line each: date — lesson. Under 60 lines.
2026-12-09 — Before building a small ship, test the 16 x 9 m lab against its plan by script (inner hull = plan minus 1 m wall, grid box clear): the Nano fails, so check this first, it decides the plan.
2026-12-09 — Only Blender 5.2 has a blender.exe (4.4/4.5 folders are empty). `export.py all` restamps every .glb (2 bytes of version): restore unrelated ones with `git show HEAD:<path> > <path>`; keep parts.glb and the ones that really changed (hush).
2026-12-09 — A deleted tracked file makes `node tools/check.js` fail (guard reads the working tree) until the orchestrator stages the deletion: prove the check by restoring the file for one run, then delete it again.
2026-12-09 — Frame check shots by the ship's own size (check.py): a long narrow ship needs zoom > .8 on the deck shot, a narrow pod needs a distance in cells, a small ship needs a shorter scale bar.
