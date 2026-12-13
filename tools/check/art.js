/* Check topic: the 3D models (docs/design/06-art-style.md -> Check a model). Runs art/check_model.py on every model when Blender is on
   this computer: the planted faults must all be found (--selftest), and nothing may be found that art/check_baseline.txt does not
   list, nor may it list what is gone. The baseline may only shrink: every line must already be in the committed one.
   Without Blender (GitHub, cloud) it says so and checks only the baseline's shrinking. */
const fs = require('node:fs'), path = require('node:path'), { spawnSync } = require('node:child_process');
const { root, bad } = require('./ctx');

function blender() {
  const tries = [process.env.BLENDER, '/Applications/Blender.app/Contents/MacOS/Blender', 'C:\\Program Files\\Blender Foundation\\Blender 5.2\\blender.exe'];
  for (const t of tries) if (t && fs.existsSync(t)) return t;
  const which = spawnSync(process.platform === 'win32' ? 'where' : 'which', ['blender'], { encoding: 'utf8' });
  return which.status === 0 ? which.stdout.split(/\r?\n/)[0].trim() : null;
}

module.exports = () => {
  const base = path.join(root, 'art', 'check_baseline.txt');
  const lines = text => text.split('\n').filter(l => l.trim() && !l.startsWith('#'));
  const committed = spawnSync('git', ['show', 'HEAD:art/check_baseline.txt'], { cwd: root, encoding: 'utf8' });
  if (committed.status === 0 && fs.existsSync(base)) {
    const was = new Set(lines(committed.stdout));
    for (const l of lines(fs.readFileSync(base, 'utf8')))
      if (!was.has(l)) bad.push(`art/check_baseline.txt: "${l.replaceAll('\t', ' ')}" is new: the baseline may only shrink, fix the model instead`);
  }
  const exe = blender();
  if (!exe) { console.log('art: no Blender here, so the model checker did not run (set BLENDER to its path to run it)'); return; }
  const run = spawnSync(exe, ['-b', '--factory-startup', '-P', path.join(root, 'art', 'check_model.py'), '--', 'all', '--selftest', '--baseline', base],
                        { cwd: root, encoding: 'utf8', maxBuffer: 1 << 26 });
  const out = (run.stdout || '') + (run.stderr || '');
  if (!/CHECK_MODEL OK/.test(out)) {
    const keep = out.split('\n').filter(l => /^(SELFTEST|SUMMARY|BASELINE|  gone|\s*\d+ \w+ |CHECK_MODEL|Traceback|\w*Error)/.test(l)).slice(0, 25);
    bad.push('art/check_model.py found problems in the 3D models (blender -b --factory-startup -P art/check_model.py -- all --why):\n  ' + keep.join('\n  '));
  }
};
