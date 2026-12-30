// Starts Unity and drives the loader and the fullscreen button (hidden while fullscreen). No inline script: docs/security.md.
(() => {
  const $ = id => document.getElementById(id);
  const game = $('game'), loader = $('loader'), line = $('loader-line'), error = $('loader-error'), button = $('fullscreen');

  // Fullscreen on the container (the button lives inside it); hidden where the browser has none (iPhone Safari).
  const doc = document, ask = game.requestFullscreen || game.webkitRequestFullscreen;
  const current = () => doc.fullscreenElement || doc.webkitFullscreenElement;
  if (ask && (doc.fullscreenEnabled || doc.webkitFullscreenEnabled)) {
    // The button enters fullscreen, and while the page is in it, leaves it (same place, another icon). On Android, fullscreen also locks landscape.
    const enter = $('fs-enter'), exit = $('fs-exit'), leave = doc.exitFullscreen || doc.webkitExitFullscreen;
    const orientation = screen.orientation;
    const change = () => {
      const on = !!current();
      enter.hidden = on; exit.hidden = !on;
      const label = on ? 'Exit fullscreen' : 'Fullscreen';
      button.title = label; button.setAttribute('aria-label', label);
      try {
        if (on) { if (orientation && orientation.lock) Promise.resolve(orientation.lock('landscape')).catch(() => {}); }
        else if (orientation && orientation.unlock) orientation.unlock();
      } catch (e) { /* no lock here (desktop, iPhone): nothing to do */ }
    };
    button.hidden = false;
    doc.addEventListener('fullscreenchange', change);
    doc.addEventListener('webkitfullscreenchange', change);
    button.addEventListener('click', () => {
      Promise.resolve(current() ? leave.call(doc) : ask.call(game)).catch(() => {});
      button.blur(); // keys go back to the game
    });
  }

  // The safe area as CSS variables for the page (the game reads it through SafeArea.jslib).
  const probe = $('safe-probe'), root = doc.documentElement.style;
  const insets = () => {
    const c = getComputedStyle(probe);
    root.setProperty('--safe-t', c.paddingTop); root.setProperty('--safe-r', c.paddingRight);
    root.setProperty('--safe-b', c.paddingBottom); root.setProperty('--safe-l', c.paddingLeft);
  };
  insets();
  window.addEventListener('resize', insets);
  window.addEventListener('orientationchange', insets);

  // Unity takes every keypress on the window before the page sees it, and a letter it takes is not written: those of the account form's fields (PageForm.jslib) are kept from it. Set before Unity's own listener.
  window.addEventListener('keypress', e => { if (e.target.closest && e.target.closest('#page-form')) e.stopImmediatePropagation(); }, true);

  const config = JSON.parse($('unity-config').textContent);
  // The player sees one fixed line; the detail goes to the console (docs/security.md).
  const fail = detail => {
    console.error(detail);
    error.textContent = 'Could not start. Reload the page.';
    error.hidden = false;
    loader.hidden = false; // also after a fatal error in a running game
  };
  // Unity writes its files (PlayerPrefs: the save) to IndexedDB by itself; without this it does it the old way and warns that JS_FileSystem_Sync() is deprecated.
  config.autoSyncPersistentDataPath = true;
  config.showBanner = (message, type) => { if (type === 'error') fail(message); else console.warn(message); };

  if (typeof createUnityInstance !== 'function') fail('Build/*.loader.js did not load'); // the file is missing or blocked
  else createUnityInstance($('unity-canvas'), config, progress => { line.style.transform = `scaleX(${progress})`; })
    .then(() => { loader.hidden = true; })
    .catch(fail);

  // The first start on this device: how fast is its graphics card (gpu-test.js)? While the files load; two frames first, so the page shows what it does.
  const note = $('loader-note');
  if (window.gdGpuTest && !window.gdGpuKnown()) {
    note.hidden = false;
    requestAnimationFrame(() => requestAnimationFrame(() => {
      try { window.gdGpuTest(false); } catch (e) { console.warn(e); }
      note.hidden = true;
    }));
  }
})();
