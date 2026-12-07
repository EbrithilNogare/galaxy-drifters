/* WORLD SPRITES — modules, resources, rocks, planets and Hush ships in the same pixel art as the ships.
 * Needs gdd-data.js and ship-sprites.js. Every function returns { w, h, data } (RGBA). Same pixel size everywhere: 1 grid cell = 16 px. */
(function (root) {
  const { Ship, ramp, palette, paintInto, FLEET, pixels } = root.SPRITES, D = root.GDD, K6 = Array(6).fill([7, 7, 12]);
  const rng = seed => { let s = (Math.abs(seed | 0) * 7919 + 101) % 2147483646 + 1; for (let i = 0; i < 4; i++) s = s * 16807 % 2147483647; return () => (s = s * 16807 % 2147483647) / 2147483647; };
  /** Finished picture. extra = own colour groups { N: '#hex' }. */
  const out = (s, extra = {}, paint) => ({ w: s.w, h: s.h, data: paintInto(s, { ...palette(paint), ...Object.fromEntries(Object.entries(extra).map(([k, v]) => [k, ramp(v)])), K: K6 }) });
  const circle = (x, y, r, n = 28) => Array.from({ length: n }, (_, i) => [x + Math.cos((i + .5) / n * 6.2832) * r, y + Math.sin((i + .5) / n * 6.2832) * r]);

  /* ---------- modules: machines seen from above. Bottom strip = level lamps M1–M4 ---------- */
  const big = s => s.w === 32;
  const MODULES = {
    shield(s, m) { // blue field emitter
      if (big(s)) { s.box(4, 2, 24, 24, { g: 'M', t: 2, round: 7 }); s.box(6, 4, 20, 20, { g: 'S', t: 2, round: 6, mode: 'dome' }); s.box(11, 9, 10, 10, { g: 'S', t: 4, round: 3, mode: 'dome' });
        if (m === 4) { for (const y of [2, 21]) s.box(2, y, 5, 5, { g: 'S', t: 4, round: 1 }); s.fill(14, 12, 4, 4, 'S', 5); } return; }
      for (let y = 2; y + 10 < s.h; y += 14) { s.box(2, y, 12, 10, { g: 'M', t: 2, round: 3 }); s.box(4, y + 1, 8, 8, { g: 'S', t: 3, round: 2, mode: 'dome' }); s.fill(6, y + 3, 2, 2, 'S', 5); }
      if (s.h > 16) s.box(5, 12, 6, 3, { g: 'S', t: 4, mode: 'flat' });
    },
    generator(s, m) { // yellow reactor with battery cells
      const cell = (x, y, w, h) => { s.box(x, y, w, h, { g: 'D', t: 4 }); for (let b = y + 1; b < y + h - 1; b += 2) s.fill(x + 1, b, w - 2, 1, 'U', 4); };
      if (big(s)) { cell(2, 2, 6, 24); s.box(9, 3, 14, 22, { g: 'M', t: 2, round: 4 }); s.box(10, 7, 12, 14, { g: 'U', t: 3, round: 4, mode: 'dome' }); s.box(13, 11, 6, 6, { g: 'U', t: 5, round: 2, mode: 'flat' });
        if (m === 4) { s.box(10, 3, 12, 3, { g: 'U', t: 4 }); s.box(10, 22, 12, 3, { g: 'U', t: 4 }); } return; }
      if (s.h > 16) { s.box(2, 2, 12, 12, { g: 'M', t: 2, round: 3 }); s.box(4, 4, 8, 8, { g: 'U', t: 3, round: 2, mode: 'dome' }); s.fill(7, 7, 2, 2, 'U', 5); cell(2, 16, 5, 11); return; }
      cell(2, 2, 3, 10); s.box(5, 2, 6, 10, { g: 'U', t: 3, round: 2, mode: 'dome' }); s.fill(7, 5, 2, 3, 'U', 5);
    },
    cargo(s, m) { // crates
      const crate = (x, y, w, h, t = 3) => { s.box(x, y, w, h, { g: 'R', t }); for (let a = x + 2; a < x + w - 1; a += 3) s.tone(a, y + 1, 1, h - 2, -1); };
      if (big(s) && m === 4) { crate(2, 2, 28, 24, 3); s.box(2, 11, 28, 5, { g: 'M', t: 3 }); s.box(12, 2, 8, 24, { g: 'M', t: 3 }); s.box(13, 10, 6, 7, { g: 'U', t: 3, round: 1 }); s.fill(15, 12, 2, 3, 'K', 0); return; }
      if (big(s)) { crate(2, 2, 13, 11); crate(2, 15, 13, 11, 2); s.fill(6, 6, 4, 3, 'R', 5); s.fill(6, 19, 4, 3, 'R', 5); return; }
      if (s.h > 16) { crate(2, 2, 12, 25); s.fill(2, 8, 12, 1, 'R', 5); s.fill(2, 20, 12, 1, 'R', 5); s.box(5, 12, 6, 5, { g: 'R', t: 5 }); return; }
      crate(2, 2, 12, 10); s.box(5, 5, 6, 4, { g: 'R', t: 5 });
    },
    repair(s) { // round robot with two arms
      s.box(2, 6, 3, 6, { g: 'M', t: 4 }); s.fill(2, 10, 3, 2, 'V', 4); s.box(4, 3, 8, 9, { g: 'V', t: 3, round: 2, mode: 'dome' }); s.fill(5, 6, 6, 3, 'K', 0); s.fill(6, 7, 1, 1, 'E', 5); s.box(7, 1, 2, 2, { g: 'M', t: 4, mode: 'flat' });
    },
    pickup(s) { // magnet pulling a speck in
      s.part([[2, 4], [6, 4], [6, 8], [8, 9], [8, 12], [5, 12], [2, 9]], { g: 'V', t: 3 }); s.fill(2, 4, 4, 2, 'M', 5); s.box(7, 2, 2, 2, { g: 'U', t: 4, mode: 'flat' });
    },
    laser(s) { s.fill(2, 2, 12, 9, 'D', 1); for (const x of [4, 10]) { s.box(x, 2, 2, 5, { g: 'M', t: 5, mode: 'flat' }); s.fill(x, 2, 2, 1, 'L', 4); } s.box(3, 6, 10, 5, { g: 'M', t: 3, round: 1, mode: 'dome' }); s.fill(7, 8, 2, 2, 'L', 3); },
    heavy(s) { s.fill(2, 2, 12, 9, 'D', 1); s.box(6, 2, 4, 6, { g: 'M', t: 4, mode: 'tube' }); s.fill(6, 2, 4, 2, 'L', 4); s.box(3, 6, 10, 5, { g: 'L', t: 2, round: 1 }); s.fill(6, 8, 4, 1, 'M', 5); },
    thruster(s) { s.box(4, 1, 8, 4, { g: 'M', t: 3 }); s.part([[5, 5], [11, 5], [14, 12], [2, 12]], { g: 'W', t: 2, mode: 'tube' }); s.fill(3, 10, 10, 1, 'E', 3); s.fill(4, 11, 8, 1, 'E', 5); },
  };
  const COLORS = { S: '#4d9ff0', U: '#f0b429', R: '#6fae52', V: '#a673e0', W: '#3fa99f' };
  function module(id, m = 1) {
    const d = D.modules.find(x => x.id === id), mark = D.marks.find(x => x.id === m), [w, h] = d.grows ? mark.size : [1, 1], s = new Ship(w * 16, h * 16);
    s.box(1, 1, s.w - 2, s.h - 2, { g: 'D', t: 2, round: 1 }); MODULES[id](s, m);
    s.finish(() => { s.fill(2, s.h - 5, s.w - 4, 3, 'K', 0); const x = s.w / 2 - (m * 3 - 1) / 2 | 0; for (let i = 0; i < m; i++) s.fill(x + i * 3, s.h - 4, 2, 2, 'Z', 4);
      const W = s.w - 2, H = s.h - 2; s.fill(2, 1, W - 2, 1, 'M', 4); s.fill(1, 2, 1, H - 2, 'M', 3); s.fill(W, 2, 1, H - 2, 'M', 2); s.fill(2, H, W - 2, 1, 'M', 2); }); // light frame
    return out(s, { ...COLORS, Z: mark.color });
  }

  /* ---------- minerals: 4 rocks of 32×32 px from the user's picture. Same rocks for every mineral, only the glowing veins change colour ---------- */
  const STONE = '000000 050605 0c0d0c 121312 161616 181918 1d1d1d 212120 252625 2a2a29 2d2e2d 313232 343535 383939 3d3d3d 424141 454646 494a4b 4f5051 555557 595a5c 5f6062 68696b 717275 7b7c80 86878c 929298'.split(' '); // A, B, C… in ROCKS; a–l = vein, dark edge to bright core; . = empty
  const VEINS = { // colour stops, dark edge to bright core
    iron: '3e1408 4f2523 5c180e 741405 8a1302 9f1701 b51c01 cd2600 e33700 f35901 f68701 f7b801',
    copper: '063232 077b6e 07cfb3 60e0ce c8f4ee',
    cobalt: '060a40 081a9c 0a22e8 3a5cff a4b6ff',
    quartz: '3d1d37 96427b ff6dca ffa2dd ffdff3',
    titanium: '33363d 878b92 e6eaee f4f7fa ffffff',
    aurelite: '372b0c 8a6a00 f0bc00 ffdc3c fff6b8',
    cryonite: '092442 0d5496 128df9 4cb4ff cbe6fe',
    pyrax: '1d3d0c 439608 70fe04 a3fe5e e0ffc8',
    voidglass: '2a0a43 640f99 a816fd c76afe ecccff',
    nexium: '04240f 065c22 089a30 1fe060 b0ffc4',
  };
  const ROCKS = [
    '................AAA.........................AAAAFXXAA..AA.................AA00VYZNKPGABZZA..............AAZ0TUUVQKWGGffQZMA............AAVLNOUU0QTNdeieQZMNA..........AVMLMNNZZVNUDdigP0LDENA........AMMMMZZYMZOXXPckgQ0LDEIWA.......AMMMZUGZMMZTGdike0MMMEFZSA.....ALWMVFGFRMLZFghjgQ0LYLLEFTA....AMMHMVIITLMYHfjljgQ0NDQDEFHA...AMMLLLLZZMLZEbfligR0LEEQQFFHA...AMLZZZLLLLZFbhlljgS0MEFFQLEAA..AMMWYFFLLLXDgglliiR0LNEEEFKEA..AJMLWFFFLLXFgllliggR0LNQEFGKEMA.ALLLVPLMRZFdfllhhRZ0LMLKQENNEMA.AMMLWVLLYFbglllhiPZLLMMEPOKKFFKAAALMLLLYFffllillfPTTKLMMEOEEFFKA.AMMMLZFbglljglljeFTSLLMEEMEFEA...AELYIbbgljggghlifGJUULLLLEEA....ADLYGHgjjh00dglkiffEESSTEEEA....ALYFGfkkhf0QZDikiiiffDFFRSDA....ALXFfjkkfU0MLXDfigdddhhhFECA...ALYDbfjihX0NLLYDfiiRSddeefcdA...AXIbfkkgS0LMDLMWHeiJVLIIAAggfA..AMHbiihT0LMMDEMVHehdVVUULAAAgcA.AWHAiiO0LEMMMMNNTBhdHVIJDA..ABa..AAeieRVNEDMMMGGTBhfHNJJQA........AefAVEEEEAMPSVKTagDSJIPA........cefaAREGIDDDOEKKPAAARIOA........cAa.ANNAAAIIEMGFPA.AARCA.......aa....AA...AAAAPPAA..AAA.......................AAAA...........',
    '..........AAA...AAAA....................AAYYYAAA00WA....AA.............AZZTTTTZZ0SXAA..A00A............ANM0STTUVVZEGABAT0LLA..........AMZJN00SU0P0FbeegS0LLOA........AMMMDNN00NOZFcdhhF0LMEPA........AMLLNGHIBNMZFhifhE0LMEFNA......AMLLYLLGHHM0VFhieCZ0MMEFSHA....AMMSZZZLLMMM0Dddhh00LLCMFETA....AMVZZJ0ZLLL0QFehhh0KKMLLLFEA...AMMVONKSYLM0GFbhlgPDVVKIKKEFA...AMMVLMEDLL0DbbdllldaEFVTLJEAA..ALMMWEEIIVL0FbchlllgghddGTREA...ELFLQUHJUNL0FchllghiihhdeDCHA..AOGFMLSWWMNZFFhllgTTEFhhhggdCA..AOJFLLLLLMZGGgllgSW0OVFAAggeeA..AOJFLLMLM0GFgllgS00LMMLVRBdeeeA.AAMLLSSLXGGgllhS0LLLMMMNNSLAAAca.ALLXRRMXJgllhRZZMMMFFMMFFGHA.Aa.ANM0RRZFdhkhSYZLMMMFFMMFFFHA....AYFMOOTJfjiRZYMMMMMFMNFLLFHA....ANENLZDfiiQY0MMJEDMMMEFLMFA.....AIMNZDeiiPR0LMJKEKMMEEEEFEA.....AJMZDfgibR0MMLFEEFMMEEKEFA......AKWFFfif00MMMFEEEEJLMLLEOA.......AEFeidHZLMNDHEEEJKEEEEEOA.......AAeidM0NMEOEEMMMJDEFEFENA........bgAANUNEEEEEMMMAEEEMFGLA.......afaaANKDDAAEEEDDEAAAELLAA.......ae..AAKOOAAAAPPEEA..AAAA.......aaA...AAAA...AAAHHA............................AAAA............',
    '........AAA............................ASWYA..AAA......AAAA...........AWVVU0AA0SKA.....AYYA...........AXQKXU0000TA...AAYYZMA........AAIHSWO0RSLWXGA.DXSYT0KA.......A0N0OR000EKQKVEAAdCUUU0IOA.....AMNM0WMDDDNP00OQAAddOY0WEPA.....ALM0IJNMGO0TCXOPAAhdK0YKFFOA...AJYMIIIMM000NNNOPAAhdK0MMEEEA...AcFSSSSLMMMMNNNOOAeeddSZLLEEP..AAFieIIITRTLJNNNNEDfhhcSZLLEEA..BdgiiihhJHGSPNNNNEfehec0VLLMEM....AggjhhiddFFTTUNDfljeXQQLKMFQA....AYccihilhgFGGGffleWWPLMEMEQA....AMV0DDcdhkihdeefleWMMMMEEEQA...AAMLKZZUDcfhhlhhhheWNMMMEFEA....AMMLPNLMMWVCCdhhlhfRXLMEEIEA...AQLFMOUULMMLUUDddhhhhFYLEEIIA...AQLFLYFEULMMUUChhhhihFYNEEEEA...AQELXEFFEVLUFDhleeeiiiDTTEEEA...ANMMMEEEEMUFGhihMTUaiihFFQREA...ACNEEMEEMNFfgiiN0TUDDehheFUEA....ADFEEMMMDfjiiMXNMMYWCijfgBBA....ADELHLMCefjJMVOOJJKQZDgggcA......AEEJRCeeiHOWJKKJJLLLDCdddecA....AVISDefiDSVKJKKLLLEEMUFA.AdcA...AJREdeieXJJKDELLLDEEFNAA..AAH...AHREeiAMLKKEEELEEEEONAA..........AAAehAAUKKLLKFDEAAAAA............AeeA.AASKKEFFAA.................AeA...AAVMEFAA...................A......AAAA...............',
    '.................AAAAA...................AAAA....A00SSAA................ARYZGA..AZ0P00RRAA.............AZR0DEAA.AVVLLL00PPA...........AMMSWEEPBAAUULLLLP00RAA........AZMMQ0DDOJBAUUNKULMML0TMA......AMNMGL0ZEbbcA0MMMJJMMNL0ZNA.....AMMHHMML0FbgdZMMLKGGGKVL0UA....AMMHFFMML0CfgdZLMLLIIMMMMMUA...AMMMMNZZLL0CffdZLLLLKTLLSSSCB..ANMMMM0DDLL0PeldTTTKLZSTUPBBA..ATNGGML0LLM0RbfjeHGGSTQFFFdcC...ATJGGMMZLMLZLbfhieeecccjffdbBF..AWHFGMMNLLL0LbfjjlhhiiecccdcdDA.AWIKLMMLLLMVIdiligPPLKV0PKKDDQRAACVKLLLLTUTFIglliRZZ00LMZWWNNEQA.AMVVLLRHHKfhhllgSZLLLLMMMMNEEQA..AGHSSFeechhhhjfRZLLLLLMMMEEVIA...AAFEgiiddPPhjffO0LLLEFFNEPBA....AChhiebWWXXRhkfO0KLMEEEMEQA....BehhHHVULLLLYKigOXYLLEEMMEEA..AcffCC00NILMLLYLfhfGXLLLMMENEA..AeAA00LMMOFFMLMNchffFVKLMIENDA...A.ALLMMMEHHTLL0KeigfFWLLHLEDA.....AAFNMMUXWHLMLXKehfeDIVLMFDA......AAEMULLLMMHMMYDhgdeFDTDEFA.......AENEJIHWVHMMLXDifeeJIQEPA........AEEEEFEEJMMNMWCfefcdBROA........AREEEEFFEEEEFEWFaAAdeBQA........FAQPAAAAAEEEEELQaA.AAAA..........AAA.....AAOPQQAA..........................AAAAA..........',
  ];
  const rgb = h => [0, 2, 4].map(i => parseInt(h.slice(i, i + 2), 16));
  function mineral(id, shape) {
    const stops = VEINS[id].split(' ').map(rgb), at = stops.length === 12 ? null : [0, .36, .66, .84, 1], data = new Uint8ClampedArray(32 * 32 * 4);
    const heat = Array.from({ length: 12 }, (_, i) => { if (!at) return stops[i]; const t = i / 11; let k = 0; while (k < 3 && t > at[k + 1]) k++; const u = (t - at[k]) / (at[k + 1] - at[k]); return stops[k].map((v, n) => Math.round(v + (stops[k + 1][n] - v) * u)); });
    [...ROCKS[shape]].forEach((ch, i) => { if (ch !== '.') data.set([...(ch >= 'a' ? heat[ch.charCodeAt(0) - 97] : rgb(STONE['ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789'.indexOf(ch)])), 255], i * 4); });
    return { w: 32, h: 32, data };
  }

  /** For the pickup animation: the vein pixels [x, y, colour] and the stone plates between them, each as its own 32×32 picture. */
  function breakUp(id, shape) {
    const p = mineral(id, shape), s = ROCKS[shape], N = 32, own = new Int8Array(N * N).fill(-1), veins = [], seeds = [], stone = i => s[i] !== '.' && s[i] < 'a', r = rng(shape + 5);
    const near = i => [i % N && i - 1, i % N < N - 1 && i + 1, i >= N && i - N, i < N * N - N && i + N].filter(j => j !== false && j !== 0);
    const seen = new Set();
    for (let i = 0; i < N * N; i++) if (stone(i) && s[i] !== 'A' && !seen.has(i)) { const q = [i]; seen.add(i); for (const k of q) for (const j of near(k)) if (stone(j) && s[j] !== 'A' && !seen.has(j)) { seen.add(j); q.push(j); } if (q.length > 14) for (let n = Math.ceil(q.length / 95); n; n--) seeds.push(q[r() * q.length | 0]); }
    const queue = seeds.map((i, k) => (own[i] = k, i)); for (const i of queue) for (const j of near(i)) if (stone(j) && own[j] < 0) { own[j] = own[i]; queue.push(j); }
    for (let i = 0; i < N * N; i++) if (s[i] >= 'a') veins.push([i % N, i / N | 0, `rgb(${p.data.slice(i * 4, i * 4 + 3).join()})`]);
    const pieces = seeds.map((_, k) => { const data = new Uint8ClampedArray(N * N * 4); let x = 0, y = 0, n = 0; for (let i = 0; i < N * N; i++) if (own[i] === k) { data.set(p.data.slice(i * 4, i * 4 + 4), i * 4); x += i % N; y += i / N | 0; n++; } return { w: N, h: N, data, x: x / n, y: y / n, n }; }).filter(q => q.n > 5);
    return { veins, pieces };
  }

  /* ---------- resource icons, 16×16 ---------- */
  const ICONS = {
    boards(s) { s.box(2, 3, 12, 10, { g: 'O' }); s.box(5, 5, 5, 5, { g: 'D', t: 2 }); s.fill(3, 11, 9, 1, 'Y', 4); s.fill(12, 5, 1, 4, 'Y', 4); },
    scrap(s) { s.part([[1, 10], [10, 1], [15, 6], [12, 7], [12, 9], [9, 9], [9, 12], [6, 15]], { g: 'O' }); for (const i of [0, 1, 2]) s.fill(4 + i * 3, 9 - i * 3, 2, 2, 'K', 0); s.box(11, 11, 4, 4, { g: 'M' }); s.fill(12, 12, 2, 2, 'K', 0); },
    lens(s) { s.part([[8, 1], [11, 4], [12, 8], [11, 12], [8, 15], [5, 12], [4, 8], [5, 4]], { g: 'O', t: 3 }); s.fill(6, 4, 2, 7, 'O', 5); s.fill(9, 10, 1, 2, 'O', 1); for (const y of [1, 12]) s.box(3, y, 10, 3, { g: 'M', t: 4 }); },
    core(s) { s.part(circle(8, 8, 6.5, 8), { g: 'M', t: 2 }); s.part(circle(8, 8, 4.4, 10), { g: 'O', t: 3, mode: 'dome' }); s.fill(7, 6, 2, 4, 'O', 5); for (const [x, y] of [[7, 1], [7, 13], [1, 7], [13, 7]]) s.fill(x, y, 2, 2, 'D', 4); },
    teeth(s) { s.part([[8, 1], [12, 14], [8, 11], [4, 14]], { g: 'O', t: 3 }); s.fill(7, 4, 2, 6, 'O', 5); },
    silk(s) { s.part(circle(8, 8, 6.5, 10), { g: 'O', t: 1 }); for (const y of [4, 7, 10]) s.fill(3, y, 10, 1, 'O', 5); },
    gel(s) { s.part(circle(8, 9, 6, 10), { g: 'O', mode: 'dome' }); s.fill(6, 6, 2, 2, 'O', 5); },
    glyphs(s) { s.part([[8, 1], [15, 8], [8, 15], [1, 8]], { g: 'O', t: 2 }); s.box(6, 6, 4, 4, { g: 'M' }); },
    relic(s) { s.part([[8, 1], [13, 6], [11, 14], [5, 14], [3, 6]], { g: 'O', mode: 'dome' }); s.box(6, 5, 4, 5, { g: 'E', t: 4, round: 1 }); },
  };
  /** Picture of a resource. Minerals are 32×32 rocks in 4 shapes, the rest are 16×16 icons. */
  function resource(id, shape = 0) {
    if (VEINS[id]) return mineral(id, shape);
    const r = D.resources.find(x => x.id === id), s = new Ship(16, 16);
    ICONS[id](s); s.outline(); return out(s, { O: r.color });
  }

  /* ---------- the Hush: living ships made of other ships ---------- */
  FLEET.drone = { look: 'Hush drone', size: [32, 32], draw(s) {
    s.part([[13, 12], [4, 3], [1, 10], [3, 18], [5, 12], [11, 20]], { g: 'A' }); s.part([[10, 18], [4, 22], [5, 30], [8, 24], [13, 24]], { g: 'B' });
    s.hull([[16, 5], [12, 8], [9, 16], [12, 25], [16, 28]], { mode: 'dome' }); s.box(12, 11, 2, 2, { g: 'B', t: 5, mode: 'flat' }); s.mid(4, 18, 5, { g: 'B', t: 4, mode: 'dome' }); } };
  FLEET.hive = { look: 'Hush mother ship', size: [84, 92], draw(s) {
    s.part([[34, 30], [14, 4], [8, 2], [4, 18], [8, 30], [12, 20], [28, 46]], { g: 'A' }); s.part([[28, 46], [6, 40], [2, 54], [6, 70], [10, 56], [30, 64]], { g: 'A', t: 2 }); s.part([[30, 62], [16, 72], [14, 90], [20, 80], [36, 78]], { g: 'B', t: 2 });
    s.hull([[42, 14], [32, 20], [24, 40], [26, 62], [34, 80], [42, 86]], { mode: 'dome' }); s.plates(24, 18, 18, 64, 9, 3); for (const [x, y, r] of [[31, 30, 5], [28, 46, 6], [32, 64, 5]]) s.part(circle(x, y, r, 12), { g: 'B', t: 3, mode: 'dome' });
    s.mid(12, 38, 20, { g: 'B', t: 4, mode: 'dome', round: 4 }); s.mid(4, 43, 10, { g: 'K', t: 0, mode: 'flat' }); } };

  /* ---------- shield ---------- */
  /** Radius of a ship's shield ball. */
  const shieldSize = id => { const [w, h] = FLEET[id].size; return Math.round(Math.max(w, h) * .56) + 4; };
  const SHIELD = [[38, 104, 214, 70], [52, 150, 240, 120], [98, 205, 255, 175], [190, 240, 255, 225], [255, 255, 255, 250]];
  /** The only part of a shield you see: hexagons on a ball of radius r, around the hit. a = direction of the hit, t = 0 (hit) to 1 (gone). */
  function shieldHit(r, a, t) {
    const N = r * 2 + 4, c = N / 2, data = new Uint8ClampedArray(N * N * 4), up = .42, C = [Math.cos(a) * Math.cos(up), Math.sin(a) * Math.cos(up), Math.sin(up)], U = [-Math.sin(a), Math.cos(a), 0], V = [-Math.cos(a) * Math.sin(up), -Math.sin(a) * Math.sin(up), Math.cos(up)];
    const s = 6.5, reach = Math.min(r * .95, 24 + r * .3), cell = new Int32Array(N * N), far = new Float32Array(N * N);
    for (let y = 0, i = 0; y < N; y++) for (let x = 0; x < N; x++, i++) {
      const u = (x + .5 - c) / r, v = (y + .5 - c) / r, q = u * u + v * v; if (q > 1) continue;
      const z = Math.sqrt(1 - q), g = Math.acos(Math.min(1, u * C[0] + v * C[1] + z * C[2])), k = r * (g < .001 ? 1 : g / Math.sin(g)), X = (u * U[0] + v * U[1]) * k, Y = (u * V[0] + v * V[1] + z * V[2]) * k;
      let A = (X * .57735 - Y / 3) / s, B = Y * .66667 / s, a0 = Math.round(A), b0 = Math.round(B), c0 = Math.round(-A - B); const da = Math.abs(a0 - A), db = Math.abs(b0 - B), dc = Math.abs(c0 + A + B); if (da > db && da > dc) a0 = -b0 - c0; else if (db > dc) b0 = -a0 - c0;
      const d = Math.hypot(s * 1.732 * (a0 + b0 / 2), s * 1.5 * b0); if (d > reach) continue; cell[i] = (a0 + 50) * 100 + b0 + 50; far[i] = d / reach;
    }
    for (let i = 0; i < N * N; i++) if (cell[i]) {
      const d = far[i], wave = Math.max(0, 1 - Math.abs(d - t * 1.5) * 3.2), p = (1 - d * .75) * (1 - t) ** 1.3 * 2.6 + wave * 1.5 * (1 - t) - d * .5; if (p < .12) continue;
      const lit = cell[i - 1] !== cell[i] || cell[i - N] !== cell[i], dark = !lit && (cell[i + 1] !== cell[i] || cell[i + N] !== cell[i]); // raised edge, light from the top left
      data.set(SHIELD[Math.max(0, Math.min(4, Math.round(p) + (lit ? 1 : dark ? -1 : 0)))], i * 4); if (dark && p < 1.5) data[i * 4 + 3] = 40;
    }
    return { w: N, h: N, data };
  }

  /* ---------- sky: planets, suns, black hole, nebula ---------- */
  const noise = seed => { const at = (x, y) => { let h = (Math.imul(x, 374761393) + Math.imul(y, 668265263) + Math.imul(seed, 1274126177)) | 0; h = Math.imul(h ^ h >>> 13, 1103515245); h = Math.imul(h ^ h >>> 15, 1540483477); return ((h ^ h >>> 13) >>> 0) / 4294967296; }; const v = (x, y) => { const a = Math.floor(x), b = Math.floor(y), u = x - a, w = y - b, f = t => t * t * (3 - 2 * t); return (at(a, b) * (1 - f(u)) + at(a + 1, b) * f(u)) * (1 - f(w)) + (at(a, b + 1) * (1 - f(u)) + at(a + 1, b + 1) * f(u)) * f(w); }; return (x, y) => v(x, y) * .65 + v(x * 2.1, y * 2.1) * .35; };
  const WORLDS = { rocky: ['#a5785c', '#7d5a4a'], terran: ['#3f7fc4', '#5fa654'], gas: ['#d9a066', '#b5704a'], ice: ['#a9d8ee', '#e6f4fa'] };
  function planet(type, r, seed = 3, lx = -.6, ly = -.5) {
    const ring = type === 'gas', W = Math.ceil(ring ? r * 3.3 : r * 2) + 4, s = new Ship(W + W % 2, Math.ceil(r) * 2 + 4), c = s.c, cy = s.h / 2, n = noise(seed);
    for (let y = 0; y < s.h; y++) for (let x = 0; x < s.w; x++) { const u = (x + .5 - c) / r, v = (y + .5 - cy) / r, q = u * u + v * v; if (q < 1) {
      const l = -(u * -lx + v * -ly) + Math.sqrt(1 - q) * .55, k = ring ? n(v * 5 + u * .4, 1) : n(u * 2.4 + 5, v * 2.4 + 5), land = k > (type === 'terran' ? .54 : .5), cloud = type === 'terran' && n(u * 3 + 20, v * 6 + 9) > .66;
      s.set(x, y, cloud ? 'M' : land ? 'O' : 'N', Math.round(1.6 + l * 2.6) + (cloud ? 1 : 0)); } }
    if (ring) for (let y = 0; y < s.h; y++) for (let x = 0; x < s.w; x++) { const u = (x + .5 - c) / r, v = (y + .5 - cy - u * r * .12) / r * 3.6, q = Math.hypot(u, v); if (q > 1.18 && q < 1.6 && (v > 0 || !s.has(x, y))) s.set(x, y, 'P', q > 1.36 && q < 1.42 ? 0 : q < 1.36 ? 3 : 2); }
    s.outline(); return out(s, { N: WORLDS[type][0], O: WORLDS[type][1], P: '#d8bd92' });
  }
  function sun(r, color = '#ffd86b') { const R = Math.ceil(r * 1.5), s = new Ship(R * 2, R * 2), p = { O: color }; for (let y = 0; y < s.h; y++) for (let x = 0; x < s.w; x++) { const d = Math.hypot(x + .5 - R, y + .5 - R) / r, a = Math.atan2(y - R, x - R), f = 1.1 + Math.sin(a * 9) * .06 + Math.sin(a * 5 + 1) * .07; if (d < f) s.set(x, y, 'O', d < .55 ? 5 : d < .82 ? 4 : d < 1 ? 3 : 2); } return out(s, p); }
  function blackHole(r) { const W = Math.ceil(r * 5), s = new Ship(W + W % 2, Math.ceil(r * 2.6)), c = s.c, m = s.h / 2; for (let y = 0; y < s.h; y++) for (let x = 0; x < s.w; x++) { const u = (x + .5 - c) / r, v = (y + .5 - m) / r, q = Math.hypot(u, v), d = Math.hypot(u, v * 4); if (q < 1) s.set(x, y, 'K', 0); else if (q < 1.22) s.set(x, y, 'O', q < 1.1 ? 5 : 3); if (d > 1.3 && d < 2.45 && (v > 0 || q > 1.2)) s.set(x, y, 'O', d < 1.6 ? 5 : d < 1.9 ? 4 : d < 2.2 ? 3 : 2); } return out(s, { O: '#e8873a' }); }
  /** Gas cloud in three flat steps, see-through. */
  function nebula(w, h, color, seed = 1) { const n = noise(seed), p = ramp(color), data = new Uint8ClampedArray(w * h * 4); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const X = x >> 1, Y = y >> 1, u = X * 4 / w - 1, v = Y * 4 / h - 1, k = n(X / 11, Y / 11) * 1.25 - (u * u + v * v) * .62; if (k > .22) data.set([...p[k > .6 ? 3 : k > .42 ? 2 : 1], k > .6 ? 72 : k > .42 ? 56 : 40], (y * w + x) * 4); } return { w, h, data }; }
  /** A destroyed ship: dark, with pieces missing. */
  function wreck(id, seed = 1, o = {}) { const p = pixels(id, o), n = noise(seed); for (let y = 0; y < p.h; y++) for (let x = 0; x < p.w; x++) { const i = (y * p.w + x) * 4, k = n(x / 7, y / 7); if (k > .68) p.data[i + 3] = 0; else if (k > .61) p.data.set([12, 10, 16], i); else for (let c = 0; c < 3; c++) p.data[i + c] *= .78; } return p; }
  /** Cut any picture into count pieces, each on its own canvas-sized picture. x, y = middle of the piece. */
  function shatter(p, count, seed = 1) {
    const r = rng(seed), n = noise(seed + 9), solid = []; for (let i = 0; i < p.w * p.h; i++) if (p.data[i * 4 + 3]) solid.push(i);
    const S = Array.from({ length: count }, () => { const i = solid[r() * solid.length | 0]; return { X: i % p.w, Y: i / p.w | 0, data: new Uint8ClampedArray(p.data.length), x: 0, y: 0, n: 0 }; });
    for (const i of solid) { const x = i % p.w, y = i / p.w | 0, u = x + n(x / 5, y / 5) * 9, v = y + n(x / 5 + 30, y / 5) * 9; let b = S[0], m = 1e9; for (const s of S) { const d = Math.hypot(u - s.X - 4, v - s.Y - 4); if (d < m) { m = d; b = s; } } b.data.set(p.data.subarray(i * 4, i * 4 + 4), i * 4); b.x += x; b.y += y; b.n++; }
    return S.filter(s => s.n > 5).map(s => ({ w: p.w, h: p.h, data: s.data, x: s.x / s.n, y: s.y / s.n, n: s.n }));
  }

  Object.assign(root.SPRITES, { module, resource, breakUp, shatter, shieldSize, shieldHit, planet, sun, blackHole, nebula, wreck, rng });
})(typeof window !== 'undefined' ? window : globalThis);
