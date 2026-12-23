// The Models page's data (docs/design/06-art-style.md -> Model spec): reads art/specs/*.md and the pictures in design/renders/spec/
// node tools/models.js pack <dir>   writes <dir>/models.json, two picture sheets <dir>/q.webp and top.webp (480 x 360 tiles, 10 per row, in models.json order) and <dir>/index.html (design/models.html) to publish with publish_files
// node tools/models.js list         every spec and whether it has both pictures
const fs = require('fs'), path = require('path');
const root = path.join(__dirname, '..'), specs = path.join(root, 'art', 'specs'), pics = path.join(root, 'design', 'renders', 'spec');
const load = () => fs.readdirSync(specs).filter(f => f.endsWith('.md')).sort().map(f => {
  const t = fs.readFileSync(path.join(specs, f), 'utf8').replace(/\r\n/g, '\n'), m = t.match(/^---\n([\s\S]*?)\n---\n([\s\S]*)$/);
  if (!m) throw new Error(f + ': no front matter');
  const meta = {}; m[1].split('\n').forEach(l => { const i = l.indexOf(':'); if (i > 0) meta[l.slice(0, i).trim()] = l.slice(i + 1).trim(); });
  if (meta.id + '.md' !== f) throw new Error(f + ': id must match the file name');
  return { ...meta, spec: m[2].trim(), q: fs.existsSync(path.join(pics, meta.id + '_q.webp')), top: fs.existsSync(path.join(pics, meta.id + '_top.webp')) };
});
const [cmd, out] = process.argv.slice(2), models = load();
if (cmd === 'list') models.forEach(m => console.log(m.id.padEnd(24), m.q && m.top ? 'pictures ok' : 'PICTURES MISSING'));
else if (cmd === 'pack' && out) {
  fs.mkdirSync(out, { recursive: true });
  fs.writeFileSync(path.join(out, 'models.json'), JSON.stringify(models.map((m, i) => ({ i, id: m.id, name: m.name, family: m.family, code: m.code, source: m.source || '', spec: m.spec, q: m.q, top: m.top }))));
  fs.copyFileSync(path.join(root, 'design', 'models.html'), path.join(out, 'index.html'));
  const py = "import sys,os\nfrom PIL import Image\nout,pics=sys.argv[1:3];ids=sys.argv[3:]\nfor v in ('q','top'):\n  W=10;H=(len(ids)+W-1)//W;sh=Image.new('RGB',(W*480,H*360),(7,8,11))\n  for i,m in enumerate(ids):\n    p=os.path.join(pics,m+'_'+v+'.webp')\n    if os.path.exists(p): sh.paste(Image.open(p).convert('RGB').resize((480,360)),(i%W*480,i//W*360))\n  sh.save(os.path.join(out,v+'.webp'),quality=70,method=6)\n";
  require('child_process').execFileSync(process.platform === 'win32' ? 'python' : 'python3', ['-c', py, out, pics, ...models.map(m => m.id)], { stdio: 'inherit' });
  console.log('packed', models.length, 'models into', out);
} else { console.log('usage: node tools/models.js list | pack <dir>'); process.exit(1); }
