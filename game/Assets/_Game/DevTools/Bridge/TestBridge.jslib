// The TestBridge's JavaScript side (dev builds only; docs/testing.md → TestBridge API): window.gd, for tools/play.js and Playwright.
// Every call runs C# at once (SendMessage is synchronous), and C# answers with one JSON text through GDBridge_Return.
var GDBridgeLib = {
  $GDBridge: { target: '', answer: null, frames: 0, waiting: [] },

  GDBridge_Start: function (target) {
    GDBridge.target = UTF8ToString(target);
    var call = function (method, arg) {
      GDBridge.answer = null;
      (typeof SendMessage === 'function' ? SendMessage : Module.SendMessage)(GDBridge.target, method, arg === undefined ? '' : String(arg));
      if (GDBridge.answer === null) throw new Error('gd.' + method + ': the game did not answer');
      var value = JSON.parse(GDBridge.answer);
      if (value && value.error) throw new Error('gd: ' + value.error);
      return value;
    };
    window.gd = {
      ready: false,
      state: function () { return call('OnState'); },
      command: function (command) { return call('OnCommand', typeof command === 'string' ? command : JSON.stringify(command)); },
      step: function (ticks) { return call('OnStep', ticks === undefined ? 1 : ticks); },
      log: function () { return call('OnLog'); },
      frames: function (n) {
        var until = GDBridge.frames + (n === undefined ? 1 : n);
        return new Promise(function (done) { GDBridge.waiting.push({ until: until, done: done }); });
      },
    };
  },

  GDBridge_Return: function (json) { GDBridge.answer = UTF8ToString(json); },

  GDBridge_Ready: function () { window.gd.ready = true; },

  GDBridge_Frame: function () {
    GDBridge.frames++;
    GDBridge.waiting = GDBridge.waiting.filter(function (w) {
      if (w.until > GDBridge.frames) return true;
      w.done(GDBridge.frames);
      return false;
    });
  },
};
autoAddDeps(GDBridgeLib, '$GDBridge');
mergeInto(LibraryManager.library, GDBridgeLib);
