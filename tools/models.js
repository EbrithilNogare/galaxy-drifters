// The Models page's data (docs/design/06-art-style.md -> Model spec): reads art/specs/*.md and the pictures in design/renders/spec/
// node tools/models.js pack <dir>   writes <dir>/models.json, <dir>/renders/*.webp and <dir>/index.html (design/models.html) to publish with publish_files
// node tools/models.js list         every spec and whether it has both pictures
const fs = require('fs'), path = require('path');
const root = path.join(__dirname, '..'), specs = path.join(root, 'art', 'specs'), pics = path.join(root, 'design', 'renders', 'spec');
const load = () => fs.readdirSync(specs).filter(f => f.endsWith('.md')).sort().map(f => {
  const t = fs.readFileSync(path.join(specs, f), 'utf8'), m = t.match(/^---\n([\s\S]*?)\n---\n([\s\S]*)$/);
  if (!m) throw new Error(f + ': no front matter');
  const meta = {}; m[1].split('\n').forEach(l => { const i = l.indexOf(':'); if (i > 0) meta[l.slice(0, i).trim()] = l.slice(i + 1).trim(); });
  if (meta.id + '.md' !== f) throw new Error(f + ': id must match the file name');
  return { ...meta, spec: m[2].trim(), q: fs.existsSync(path.join(pics, meta.id + '_q.webp')), top: fs.existsSync(path.join(pics, meta.id + '_top.webp')) };
});
const [cmd, out] = process.argv.slice(2), models = load();
if (cmd === 'list') models.forEach(m => console.log(m.id.padEnd(24), m.q && m.top ? 'pictures ok' : 'PICTURES MISSING'));
else if (cmd === 'pack' && out) {
  fs.mkdirSync(path.join(out, 'renders'), { recursive: true });
  fs.writeFileSync(path.join(out, 'models.json'), JSON.stringify(models.map(m => ({ id: m.id, name: m.name, family: m.family, code: m.code, source: m.source || '', spec: m.spec, q: m.q, top: m.top }))));
  fs.copyFileSync(path.join(root, 'design', 'models.html'), path.join(out, 'index.html'));
  fs.readdirSync(pics).filter(f => f.endsWith('.webp')).forEach(f => fs.copyFileSync(path.join(pics, f), path.join(out, 'renders', f)));
  console.log('packed', models.length, 'models into', out);
} else { console.log('usage: node tools/models.js list | pack <dir>'); process.exit(1); }
