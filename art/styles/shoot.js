// The pictures of design/two-looks.html: every scene in every look, and the two line methods side by side.
// python3 art/styles/pack.py <dir> && node art/styles/shoot.js <dir> leaves <dir> ready to publish with the page.
// Needs playwright's Chromium; it draws in software when there is no graphics chip.
const { chromium } = require('playwright');
const fs = require('fs');
const path = require('path');
const { pathToFileURL } = require('url');

const SCENES = ['battle', 'inside', 'yard'];
const LOOKS = ['today', 'p1', 'p2', 'p3', 'p4', 'p5', 'l1', 'l2', 'l3', 'l4', 'l5'];

(async () => {
  const dir = path.resolve(process.argv[2]);
  const design = path.join(__dirname, '../../design');
  fs.copyFileSync(path.join(design, 'two-looks.js'), path.join(dir, 'two-looks.js'));
  fs.copyFileSync(path.join(design, 'two-looks.html'), path.join(dir, 'index.html'));
  const scripts = [...SCENES.map(s => `scene_${s}.js`), 'two-looks.js'];
  const shell = path.join(dir, 'render.html');
  fs.writeFileSync(shell, '<!DOCTYPE html><canvas id="c"></canvas>' + scripts.map(s => `<script src="${s}"></script>`).join(''));
  fs.mkdirSync(path.join(dir, 'pics'), { recursive: true });

  const browser = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist', '--allow-file-access-from-files'] });
  const page = await browser.newPage();
  page.on('pageerror', e => { console.error(e.message); process.exitCode = 1; });
  await page.goto(pathToFileURL(shell).href);
  await page.evaluate(() => {
    Looks.init(document.getElementById('c'));
    // drawn at 2400 x 1350 and scaled down to 1600 x 900, for smooth edges
    window.shot = async (scene, look, screenLines) => {
      await Looks.load(scene);
      const c = document.getElementById('c');
      c.width = 2400;
      c.height = 1350;
      Looks.frame({ scene, look, width: c.width, height: c.height, samples: 4, toScreen: true, screenLines });
      const small = document.createElement('canvas');
      small.width = 1600;
      small.height = 900;
      const x = small.getContext('2d');
      x.imageSmoothingQuality = 'high';
      x.drawImage(c, 0, 0, small.width, small.height);
      return small;
    };
  });
  const save = (name, url) => fs.writeFileSync(path.join(dir, 'pics', name + '.webp'), Buffer.from(url.split(',')[1], 'base64'));
  for (const scene of SCENES) for (const look of LOOKS) {
    save(`${scene}_${look}`, await page.evaluate(async ([s, l]) => (await shot(s, l, false)).toDataURL('image/webp', 0.9), [scene, look]));
    console.log(scene, look);
  }
  save('lines', await page.evaluate(async () => {
    const out = document.createElement('canvas');
    out.width = 1810;
    out.height = 630;
    const x = out.getContext('2d');
    x.fillStyle = '#fff';
    x.fillRect(0, 0, out.width, out.height);
    for (const [i, screenLines] of [false, true].entries())
      x.drawImage(await shot('battle', 'l1', screenLines), 300, 300, 600, 420, i * 910, 0, 900, 630);
    return out.toDataURL('image/webp', 0.92);
  }));
  fs.rmSync(shell);
  await browser.close();
})();
