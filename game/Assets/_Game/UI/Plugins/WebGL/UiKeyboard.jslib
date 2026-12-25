// How much of the canvas's height the phone's on-screen keyboard covers, 0 to 1 (UiKeyboard.cs): the part of it below what the browser still shows.
mergeInto(LibraryManager.library, {
  GD_KeyboardCovered: function () {
    var seen = window.visualViewport, canvas = document.getElementById('unity-canvas');
    if (!seen || !canvas || seen.scale > 1.01) return 0; // zoomed in: what is not seen is not the keyboard's
    var box = canvas.getBoundingClientRect();
    return box.height > 0 ? Math.min(1, Math.max(0, (box.bottom - seen.offsetTop - seen.height) / box.height)) : 0;
  }
});
