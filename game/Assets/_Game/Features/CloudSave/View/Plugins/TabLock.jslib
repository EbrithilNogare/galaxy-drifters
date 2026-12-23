// Which tab keeps the cloud copy (docs/design/12-save.md → Sync): the first tab of the game to take the Web Lock holds it until its page goes.
// The answer is 0 still asking, 1 this tab, 2 another tab (TabLock.cs → TabState). A browser without Web Locks, or that refuses them or does not answer in 3 seconds: this tab.
mergeInto(LibraryManager.library, {
  GD_SaveTab: function () {
    if (window.gdSaveTab === undefined) {
      window.gdSaveTab = 0;
      setTimeout(function () { if (!window.gdSaveTab) window.gdSaveTab = 1; }, 3000); // the device save waits for this answer: a browser that never gives one must not stop it
      if (navigator.locks && navigator.locks.request) {
        navigator.locks.request('gd-save', { ifAvailable: true }, function (lock) {
          window.gdSaveTab = lock ? 1 : 2;
          if (lock) return new Promise(function () {}); // never settles: held as long as the page lives
        }).catch(function () { window.gdSaveTab = 1; });
      } else window.gdSaveTab = 1;
    }
    return window.gdSaveTab;
  }
});
