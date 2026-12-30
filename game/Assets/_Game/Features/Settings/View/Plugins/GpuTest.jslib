// The quick test of the graphics card (WebGLTemplates/GD/TemplateData/gpu-test.js), for GpuTest.cs: milliseconds for a million pixels of a fixed drawing; -1 when it cannot tell
// (no WebGL 2 for it, or a robot plays: tools/play.js must see the same picture on every machine).
mergeInto(LibraryManager.library, {
  GD_GpuTest: function (again) {
    try { return window.gdGpuTest ? window.gdGpuTest(!!again) : -1; } catch (e) { return -1; }
  }
});
