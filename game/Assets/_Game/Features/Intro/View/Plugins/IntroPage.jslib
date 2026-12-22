// Asks the page whether a tool drives the browser (the intro film stays away then).
mergeInto(LibraryManager.library, {
    GD_IntroDriven: function () {
        return navigator.webdriver ? 1 : 0;
    }
});
