/* Sprites on a page: text and picture helpers shared by garage.html and gdd.html. Needs gdd-data.js, ship-sprites.js, ship-interiors.js, world-sprites.js. */
(function (root) {
  const S = root.SPRITES, fmt = n => Math.round(n).toString().replace(/\B(?=(\d{3})+$)/g, ' '), coins = n => n ? fmt(n) + (n === 1 ? ' coin' : ' coins') : 'Free';
  const store = new Map(), memo = (k, f) => { if (!store.has(k)) store.set(k, f()); return store.get(k); };
  /** Sprite as a canvas, made once per key. */
  const canvas = (key, make) => memo('c' + key, () => { const p = make(), c = document.createElement('canvas'); c.width = p.w; c.height = p.h; c.getContext('2d').putImageData(new ImageData(p.data, p.w, p.h), 0, 0); c.info = p; return c; });
  /** Sprite as <img> text. zoom = screen pixels per art pixel; 0 = size comes from the page's CSS. */
  const img = (key, make, zoom = 2, cls = '') => { const c = canvas(key, make), src = memo('u' + key, () => c.toDataURL()); return `<img class="px ${cls}" src="${src}" alt="" decoding="sync" draggable="false" ${zoom ? `width="${c.width * zoom}" height="${c.height * zoom}"` : ''}>`; };
  const paintOf = look => { const l = root.GDD.looks.find(l => l.id === look) || root.GDD.looks[0]; return { main: l.color, accent: l.accent }; };
  /** Pictures as [key, maker], to hand to canvas() or img(). o = { look | main, accent, guns, thrust, phase } */
  const ship = (id, o = {}) => ['ship' + id + JSON.stringify(o), () => S.pixels(id, { ...paintOf(o.look), ...o })];
  const floor = (id, f, look) => ['in' + id + f + look, () => S.inner(id, f, paintOf(look))];
  const module = (id, m = 1) => ['mod' + id + m, () => S.module(id, m)];
  root.SHIPVIEW = { fmt, coins, canvas, img, ship, floor, module };
})(window);
