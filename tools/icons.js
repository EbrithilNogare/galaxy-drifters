#!/usr/bin/env node
// The game icon in every size, drawn by code (the Stencilled crate logo, docs/design-system.md → App icon): node tools/icons.js
// Writes the Unity icon textures (Art/Icon: ProjectSetup.Icons puts them into the Player settings) and the web page's icons and manifest.
// The letters are drawn as stencil strokes here, so no font is needed and small sizes stay sharp.
'use strict';
const fs = require('fs');
const path = require('path');
const sharp = require('sharp');

const ROOT = path.join(__dirname, '..');
const UNITY = path.join(ROOT, 'game/Assets/_Game/Art/Icon');
const WEB = path.join(ROOT, 'game/Assets/WebGLTemplates/GD/TemplateData');
const OR = '#ff9f3a', DK = '#0b0e14', INK = '#10151e', RIM = '#bd6410', RIVET = '#7a3c06';

// GD as stencil strokes in a box (x, y = top left of the strokes' outer edge, w, h), stroke t; gaps = the stencil bridges.
function gd(x, y, w, h, t, gaps) {
  const gw = w * 0.47, sp = w - 2 * gw, h2 = t / 2;
  const L = x + h2, T = y + h2, B = y + h - h2, r = Math.min(gw, h) * 0.28;
  const R1 = x + gw - h2, M = y + h * 0.54;
  const g = `M${R1} ${T}H${L + r}A${r} ${r} 0 0 0 ${L} ${T + r}V${B - r}A${r} ${r} 0 0 0 ${L + r} ${B}H${R1 - r}A${r} ${r} 0 0 0 ${R1} ${B - r}V${M}H${x + gw * 0.52}`;
  const dx = x + gw + sp, DL = dx + h2, DR = dx + gw - h2, R = Math.min(gw * 0.42, h * 0.3), cut = gaps ? t * 0.42 : 0;
  const d = `M${DL} ${y}V${y + h}M${DL + h2 + cut} ${T}H${DR - R}A${R} ${R} 0 0 1 ${DR} ${T + R}V${B - R}A${R} ${R} 0 0 1 ${DR - R} ${B}H${DL + h2 + cut}`;
  let mask = '';
  if (gaps) { // G: one bridge through the top bar
    const c = t * 0.42, top = x + gw * 0.5;
    mask = `<mask id="st" maskUnits="userSpaceOnUse"><rect x="-999" y="-999" width="2999" height="2999" fill="#fff"/>` +
      `<rect x="${top}" y="${y - 1}" width="${c}" height="${t + 2}" fill="#000"/></mask>`;
  }
  return `${mask}<g${gaps ? ' mask="url(#st)"' : ''} fill="none" stroke="${INK}" stroke-width="${t}" stroke-linejoin="miter">` +
    `<path d="${g}" stroke-linecap="butt"/><path d="${d}" stroke-linecap="butt"/></g>`;
}

// The freight line in square stencil-cut capitals: glyphs as polylines on a 4 x 6 grid.
const GLYPH = {
  O: ['0,0 4,0 4,6 0,6 0,0'], R: ['0,6 0,0 4,0 4,3 0,3', '2,3 4,6'], E: ['4,0 0,0 0,6 4,6', '0,3 3,3'],
  C: ['4,0 0,0 0,6 4,6'], L: ['0,0 0,6 4,6'], A: ['0,6 0,0 4,0 4,6', '0,3 4,3'],
  S: ['4,0 0,0 0,3 4,3 4,6 0,6'], 3: ['0,0 4,0 4,6 0,6', '1,3 4,3'], '·': [], ' ': [],
};
function freight(text, cx, cy, h, color) {
  const u = h / 6, adv = 4 * u + 2.6 * u, sw = u * 1.05;
  const width = [...text].reduce((s, ch) => s + (ch === ' ' ? 1.6 * u : ch === '·' ? 2.4 * u : adv), 0) - 2.6 * u;
  let x = cx - width / 2, out = '';
  const y0 = cy - h / 2;
  for (const ch of text) {
    if (ch === ' ') { x += 1.6 * u; continue; }
    if (ch === '·') { out += `<rect x="${x}" y="${cy - sw / 2}" width="${sw}" height="${sw}" fill="${color}"/>`; x += 2.4 * u; continue; }
    for (const line of GLYPH[ch]) {
      const pts = line.split(' ').map(p => p.split(',').map(Number)).map(([a, b]) => `${x + a * u},${y0 + b * u}`).join(' ');
      out += `<polyline points="${pts}" fill="none" stroke="${color}" stroke-width="${sw}" stroke-linecap="square" stroke-linejoin="miter"/>`;
    }
    x += adv;
  }
  return out;
}

// Hazard stripes along the foot, from y to the bottom of a box `size` wide.
function stripes(y, size, step) {
  let s = `<rect x="0" y="${y}" width="${size}" height="${size - y}" fill="${OR}"/>`;
  const hgt = size - y;
  for (let i = -3; i * step < size + hgt; i++) {
    const a = i * step;
    s += `<polygon points="${a},${size} ${a + step / 2},${size} ${a + step / 2 + hgt},${y} ${a + hgt},${y}" fill="${DK}"/>`;
  }
  return s;
}

const svg = (size, body, bg = OR) => Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="${size}" height="${size}" viewBox="0 0 100 100">` +
  (bg ? `<rect width="100" height="100" fill="${bg}"/>` : '') + body + '</svg>');

// The crate side, as picked: frame, rivets, GD, freight line, stripes. Below 64 px only GD on orange.
function crate(px) {
  if (px < 64) return svg(px, gd(14, 22, 72, 56, 13, false));
  const rivets = [[12, 12], [88, 12], [12, 74], [88, 74]].map(([a, b]) => `<circle cx="${a}" cy="${b}" r="1.3" fill="${RIVET}"/>`).join('');
  return svg(px, stripes(86, 100, 10) + `<rect x="7" y="7" width="86" height="72" fill="none" stroke="${RIM}" stroke-width="1.8"/>` + rivets +
    gd(24, 24, 52, 34, 8, true) + (px >= 128 ? freight('ORE · CLASS 3', 50, 67, 4.4, INK) : ''));
}

// Adaptive layers (Android, the PWA's maskable icon): the background fills edge to edge; the foreground keeps to the middle circle every mask shows.
const adaptiveBg = px => svg(px, stripes(80, 100, 9));
const adaptiveFg = (px, bg) => svg(px, gd(29, 35, 42, 27, 6.8, true) + freight('ORE · CLASS 3', 50, 69, 3.6, INK), bg);

async function png(buf, file) { await sharp(buf).png({ compressionLevel: 9 }).toFile(file); return file; }

async function main() {
  fs.mkdirSync(UNITY, { recursive: true });
  const out = [];
  out.push(await png(crate(1024), path.join(UNITY, 'icon.png')));
  out.push(await png(adaptiveBg(432), path.join(UNITY, 'icon_adaptive_bg.png')));
  out.push(await png(adaptiveFg(432, null), path.join(UNITY, 'icon_adaptive_fg.png')));
  for (const px of [16, 32, 180, 192, 512]) out.push(await png(crate(px), path.join(WEB, `icon-${px}.png`)));
  const mask = await sharp(adaptiveBg(512)).composite([{ input: await sharp(adaptiveFg(512, null)).png().toBuffer() }]).png().toBuffer();
  out.push(await png(mask, path.join(WEB, 'icon-maskable.png')));
  const manifest = {
    name: 'Galaxy Drifters', short_name: 'Drifters', start_url: '../', scope: '../', display: 'fullscreen', orientation: 'landscape',
    background_color: '#07070c', theme_color: '#07070c',
    icons: [
      { src: 'icon-192.png', sizes: '192x192', type: 'image/png', purpose: 'any' },
      { src: 'icon-512.png', sizes: '512x512', type: 'image/png', purpose: 'any' },
      { src: 'icon-maskable.png', sizes: '512x512', type: 'image/png', purpose: 'maskable' },
    ],
  };
  fs.writeFileSync(path.join(WEB, 'manifest.webmanifest'), JSON.stringify(manifest, null, 2) + '\n');
  out.push(path.join(WEB, 'manifest.webmanifest'));
  for (const f of out) console.log(path.relative(ROOT, f));
}

if (require.main === module) main().catch(e => { console.error(e); process.exit(1); });
module.exports = { crate, adaptiveBg, adaptiveFg };
