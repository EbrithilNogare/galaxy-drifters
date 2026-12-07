// Packs models/models.glb into models/models.js so index.html runs from file:// (no server).
// Run after Blender:  node blender/pack.js
const fs = require('fs'), path = require('path');
const dir = path.join(__dirname, '..', 'models');
const b64 = fs.readFileSync(path.join(dir, 'models.glb')).toString('base64');
fs.writeFileSync(path.join(dir, 'models.js'), 'window.MODELS_GLB="' + b64 + '";\n');
console.log('models.js', Math.round(b64.length / 1024), 'KB');
