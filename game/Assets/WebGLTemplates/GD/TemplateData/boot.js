// Starts Unity and drives the loader and the fullscreen button. No inline script: docs/security.md.
(() => {
  const $ = id => document.getElementById(id);
  const game = $('game'), loader = $('loader'), line = $('loader-line'), error = $('loader-error'), button = $('fullscreen');

  // Fullscreen on the container (the button lives inside it); hidden where the browser has none (iPhone Safari).
  const doc = document, ask = game.requestFullscreen || game.webkitRequestFullscreen;
  const current = () => doc.fullscreenElement || doc.webkitFullscreenElement;
  if (ask && (doc.fullscreenEnabled || doc.webkitFullscreenEnabled)) {
    button.hidden = false;
    button.addEventListener('click', () => {
      if (current()) (doc.exitFullscreen || doc.webkitExitFullscreen).call(doc);
      else Promise.resolve(ask.call(game)).catch(() => {});
      button.blur(); // keys go back to the game
    });
  }

  const config = JSON.parse($('unity-config').textContent);
  // The player sees one fixed line; the detail goes to the console (docs/security.md).
  const fail = detail => {
    console.error(detail);
    error.textContent = 'Could not start. Reload the page.';
    error.hidden = false;
    loader.hidden = false; // also after a fatal error in a running game
  };
  config.showBanner = (message, type) => { if (type === 'error') fail(message); else console.warn(message); };

  if (typeof createUnityInstance !== 'function') fail('Build/*.loader.js did not load'); // the file is missing or blocked
  else createUnityInstance($('unity-canvas'), config, progress => { line.style.transform = `scaleX(${progress})`; })
    .then(() => { loader.hidden = true; })
    .catch(fail);
})();
