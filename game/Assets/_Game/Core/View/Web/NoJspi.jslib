// Turns WebAssembly JSPI off for this page before the game's wasm is made (docs/architecture.md → Today and planned, Platform/Web).
// Re-check after each Unity upgrade: remove this file (and NoJspi.cs) once Unity wraps touch input in WebAssembly.promising itself
// (test: one touch tap on the web build in headless Chrome; without this file Chrome shows "SuspendError: trying to suspend without WebAssembly.promising").
// Unity 6.7's web player wraps some of its imports as WebAssembly.Suspending when the browser has JSPI. A touch on the canvas runs a Unity frame at once
// (TouchHandler -> PreemptScheduledUnityFrame) straight from the browser's event, not through WebAssembly.promising, so Chrome throws
// "SuspendError: trying to suspend without WebAssembly.promising" and Unity shows its error alert after the first tap. JSPI is only needed for WebGPU;
// we draw with WebGL 2. Without it Unity's own fallback (identity promising and Suspending, JSPI_emulated) runs every call synchronously, as before JSPI.
// The postset runs when the framework loads, before the wasm is instantiated; the function itself does nothing (C# calls it once so the linker keeps it).
mergeInto(LibraryManager.library, {
  GD_NoJspi__postset:
    "try { delete WebAssembly['promising']; delete WebAssembly['Suspending']; } catch (e) {}" +
    "WebAssembly['JSPI_emulated'] = true; WebAssembly['promising'] = function (f) { return f; }; WebAssembly['Suspending'] = function (f) { return f; };",
  GD_NoJspi: function () {}
});
