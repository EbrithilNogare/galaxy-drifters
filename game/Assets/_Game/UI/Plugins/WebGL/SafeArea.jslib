// The browser's safe area (notch, rounded corners, gesture bar) in canvas pixels: edge 0 left, 1 top, 2 right, 3 bottom.
// The page (TemplateData/style.css) measures env(safe-area-inset-*) on #safe-probe and also exposes it as the CSS variables --safe-l/-t/-r/-b.
// Read again only when the window turns or resizes: SafeInset.Now asks every frame.
mergeInto(LibraryManager.library, {
  GD_SafeArea: function (edge) {
    var s = Module.gdSafe;
    if (!s) {
      s = Module.gdSafe = { v: [0, 0, 0, 0], dirty: true };
      var mark = function () { s.dirty = true; };
      window.addEventListener('resize', mark);
      window.addEventListener('orientationchange', mark);
      document.addEventListener('fullscreenchange', mark);
    }
    if (s.dirty) {
      s.dirty = false;
      var probe = document.getElementById('safe-probe'), canvas = document.getElementById('unity-canvas');
      if (probe && canvas && canvas.clientWidth > 0) {
        var c = getComputedStyle(probe), k = canvas.width / canvas.clientWidth;
        s.v = [c.paddingLeft, c.paddingTop, c.paddingRight, c.paddingBottom].map(function (p) { return Math.round((parseFloat(p) || 0) * k); });
      }
    }
    return s.v[edge] | 0;
  }
});
