/* Check topic: world (game/CLAUDE.md → What belongs to a thing in the world lives in the world). A label, bracket, bar or warning that follows a ship, rock, station or place is a 3D object
   (a world-space canvas through Core/View ShipLabels), never a screen-space canvas moved every frame from a world point: it would flicker against the thing it marks. So a View file
   (Features/<F>/View, Core/View, App/, UI/; the tests and the editor's pictures are not View code) may not call WorldToScreenPoint or WorldToViewportPoint, nor project by hand with worldToCameraMatrix or projectionMatrix, except the files below, each for a reason.
   It does not catch dot products with cam.transform.right/up (RimArrow's angle, a legitimate one) nor files outside those folders. */
const path = require('node:path');
const { root, bad, read, files, short } = require('./ctx');

const GAME = path.join(root, 'game/Assets/_Game');
const CALL = /\bWorldTo(Screen|Viewport)Point\b|\b(worldToCameraMatrix|projectionMatrix)\b/;
const IN_VIEW = /^(Core|Features\/[^/]+)\/View\/(?!(.*\/)?Tests\/)/;   // relative to _Game; Tests/ folders are tests
const MARKS = /^(Core\/View|Features\/[^/]+\/View|App|UI)\/(?!(.*\/)?Tests\/)/;   // where the projection rule holds

/* The files that need the call, and why none of them marks a thing in the world. */
const ALLOWED = {
  'Core/View/ShipLabels.cs': 'only tests whether a label\'s ship is on the screen; the label itself is a world-space canvas',
  'Core/View/ShipPicture.cs': 'Where(): a point of the ship in its own picture (a screen that shows a 3D picture), not in the world scene',
  'Core/View/Showroom.cs': 'the mirror floor and the shadows of a menu\'s 3D picture are drawn by cameras of its own; it marks nothing on the screen',
  'Features/Fit/View/FitPicture.cs': 'measures the ship inside the Fit screen\'s own picture to frame it',
  'Features/Fit/View/FitStore.cs': 'drag of a module on the Fit screen: a point of the picture to a point of the GUI, screen to screen',
  'Features/Lab/View/LabPicture.cs': 'frames the Lab room inside its own picture',
};

/* The problem of one View file's text, or null. Comments are not code. */
const problem = (rel, text) => !ALLOWED[rel] && CALL.test(text.replace(/\/\/.*$/gm, '').replace(/\/\*[\s\S]*?\*\//g, ''))
  ? `${rel} calls WorldToScreenPoint/WorldToViewportPoint or projects by hand (worldToCameraMatrix, projectionMatrix): what follows a thing in the world is a world-space object (Core/View ShipLabels, WorldBrackets), not a screen canvas moved every frame (game/CLAUDE.md); a picture or a screen-edge arrow goes on the allow-list in tools/check/world.js with its reason`
  : null;

/* Colours of the maps' dots and of "chosen" are named in UI/Palette.cs (DotOf, Chosen, Neutral), never typed in a View file. */
const COLOUR = /#(ff9f3a|aab4c4|c8d0dc)\b/i;
const colourProblem = (rel, text) => IN_VIEW.test(rel) && COLOUR.test(text)
  ? `${rel} types a palette colour (#ff9f3a, #aab4c4, #c8d0dc): use Palette.Chosen / Palette.DotOf / Palette.Neutral` : null;

module.exports = () => {
  const all = files(GAME, /\.cs$/);
  for (const f of all) {
    const rel = path.relative(GAME, f).replaceAll('\\', '/');
    const found = colourProblem(rel, read(f));
    if (found) bad.push(found);
  }
  if (!colourProblem('Features/Map/View/X.cs', 'Palette.Hex("#ff9f3a")')) bad.push('tools/check/world.js: a typed palette colour in a View file is not caught');
  for (const f of all) {
    const rel = path.relative(GAME, f).replaceAll('\\', '/');
    if (!MARKS.test(rel)) continue;
    const found = problem(rel, read(f));
    if (found) bad.push(found);
  }
  for (const rel of Object.keys(ALLOWED)) if (!all.some(f => short(f).endsWith(rel))) bad.push(`tools/check/world.js: ${rel} is on the allow-list but does not exist (delete the line)`);
  /* The check itself: a screen mark moved from a world point fails, a file on the list or a comment passes. */
  if (!problem('Features/Mining/View/Marks.cs', 'var a = cam.WorldToScreenPoint(rock.position);')) bad.push('tools/check/world.js: a WorldToScreenPoint in a View file is not caught');
  if (!problem('UI/Marks.cs', 'var m = cam.worldToCameraMatrix;') || !problem('App/View/Marks.cs', 'cam.projectionMatrix.MultiplyPoint(p)')) bad.push('tools/check/world.js: a hand projection is not caught');
  if (problem('Features/Mining/View/Marks.cs', '// no cam.WorldToScreenPoint here')) bad.push('tools/check/world.js: a comment is taken for a call');
  if (problem('Core/View/ShipLabels.cs', 'cam.WorldToViewportPoint(p)')) bad.push('tools/check/world.js: a file on the allow-list is reported');
};
