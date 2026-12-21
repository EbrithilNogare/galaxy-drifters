// The player's own calendar day for the daily reward (docs/design/08-progress.md → Daily reward): whole days since 1970-01-01 by the browser's local clock.
// Unity's DateTime.Now on WebGL often answers UTC, which would put the day's turn at the wrong midnight on the platform most players use.
mergeInto(LibraryManager.library, {
  GD_LocalDay: function () {
    return Math.floor((Date.now() - new Date().getTimezoneOffset() * 60000) / 86400000);
  }
});
