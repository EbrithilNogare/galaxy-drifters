// The Account screen's fields as a real HTML form over the canvas, so a password manager can fill and save them (docs/security.md → Accounts and passwords; C# side: PageForm.cs, looks: the template's style.css).
// The fields are see-through: the game draws their frames under them. Nothing here logs, stores or sends what is typed: C# reads it, and it is emptied when the form goes.
var GDPageFormLib = {
  $GDPageForm: {
    spec: '', form: null, inputs: [], submit: null, changed: 0, sent: 0, busy: false,

    // One field from its line of the page's text (AccountFields.Page): name, autocomplete, "secret" or "plain", the most characters, label.
    field: function (line) {
      var part = line.split('\t'), input = document.createElement('input');
      input.type = part[2] === 'secret' ? 'password' : 'text';
      input.name = part[0]; input.id = 'gd-' + part[0];
      input.setAttribute('autocomplete', part[1]);
      input.setAttribute('autocapitalize', 'none'); input.setAttribute('autocorrect', 'off');
      input.setAttribute('aria-label', part[4]);
      input.enterKeyHint = 'go';
      input.spellcheck = false;
      input.maxLength = parseInt(part[3], 10);
      return input;
    },

    open: function (spec) {
      var host = document.getElementById('game'), canvas = document.getElementById('unity-canvas');
      if (!host || !canvas) return -1;
      if (GDPageForm.form && GDPageForm.spec === spec) return 0; // the game made its screen again (a resize): what is typed stays
      GDPageForm.close();
      var lines = spec.split('\n'), head = lines[0].split('\t'), form = document.createElement('form');
      form.id = 'page-form'; form.name = head[0];
      form.method = 'post'; form.noValidate = true; form.hidden = true; // shown when it has its place
      if (head[2]) { // the account a changed password belongs to: for the password manager, not for the player
        var whose = GDPageForm.field('username\tusername\tplain\t64\t');
        whose.className = 'whose'; whose.value = head[2]; whose.readOnly = true; whose.tabIndex = -1; whose.setAttribute('aria-hidden', 'true');
        form.appendChild(whose);
      }
      GDPageForm.inputs = lines.slice(1).map(GDPageForm.field);
      GDPageForm.inputs.forEach(function (input) { form.appendChild(input); });
      var submit = GDPageForm.submit = document.createElement('button');
      submit.type = 'submit'; submit.textContent = head[1];
      form.appendChild(submit);
      var typed = function () { GDPageForm.changed = 1; };
      form.addEventListener('input', typed);
      form.addEventListener('change', typed);
      form.addEventListener('submit', function (e) { e.preventDefault(); if (!GDPageForm.busy) GDPageForm.sent = 1; });
      // Unity listens to the keys on the window: what is typed here must not reach it (boot.js keeps the keypress from it, which Unity takes before the page). A key let go still does, or one held before would stay down.
      form.addEventListener('keydown', function (e) {
        e.stopPropagation();
        if (e.key === 'Escape' && !e.isComposing) e.target.blur(); // the next one is the game's
      });
      ['paste', 'copy', 'cut'].forEach(function (name) { form.addEventListener(name, function (e) { e.stopPropagation(); }); });
      form.addEventListener('focusout', function (e) { if (!e.relatedTarget) window.scrollTo(0, 0); }); // iOS may leave the page pushed up by its keyboard
      canvas.addEventListener('pointerdown', GDPageForm.leave);
      canvas.after(form); // under the loader and the "turn your phone" plate
      GDPageForm.form = form; GDPageForm.spec = spec;
      return 1;
    },

    leave: function () {
      var active = document.activeElement;
      if (active && GDPageForm.form && GDPageForm.form.contains(active)) active.blur();
    },

    empty: function () { GDPageForm.inputs.forEach(function (input) { if (input.type === 'password') input.value = ''; }); },

    close: function () {
      if (!GDPageForm.form) return;
      document.getElementById('unity-canvas').removeEventListener('pointerdown', GDPageForm.leave);
      GDPageForm.form.remove();
      GDPageForm.empty();
      GDPageForm.form = null; GDPageForm.submit = null; GDPageForm.inputs = []; GDPageForm.spec = '';
      GDPageForm.changed = 0; GDPageForm.sent = 0; GDPageForm.busy = false;
    },
  },

  // 1 a new form, 0 the same page's form was open and stays, -1 this page cannot hold one.
  GD_PageFormOpen: function (spec) { return GDPageForm.open(UTF8ToString(spec)); },

  GD_PageFormClose: function () { GDPageForm.close(); },

  // Field `index` (the submit button after the last): its box in parts of the canvas, the space beside its text and its letters in parts of the canvas's height.
  GD_PageFormPlace: function (index, left, top, width, height, side, letters) {
    var el = GDPageForm.inputs[index] || GDPageForm.submit, canvas = document.getElementById('unity-canvas');
    if (!el) return;
    el.style.left = left * 100 + '%'; el.style.top = top * 100 + '%';
    el.style.width = width * 100 + '%'; el.style.height = height * 100 + '%';
    el.style.paddingLeft = el.style.paddingRight = side * canvas.clientHeight + 'px';
    var size = letters * canvas.clientHeight;
    if (window.matchMedia('(pointer: coarse)').matches) size = Math.max(16, size); // iOS zooms the page into a field with smaller letters
    el.style.fontSize = size + 'px';
    GDPageForm.form.hidden = false;
  },

  // Bit 0: sent since the last look; bit 1: typed or filled since then; from bit 2: which field has the keyboard, from 1.
  GD_PageFormLook: function () {
    var state = GDPageForm.sent | GDPageForm.changed << 1 | (GDPageForm.inputs.indexOf(document.activeElement) + 1) << 2;
    GDPageForm.sent = 0; GDPageForm.changed = 0;
    return state;
  },

  GD_PageFormValue: function (index) {
    var input = GDPageForm.inputs[index], text = input ? input.value : '', size = lengthBytesUTF8(text) + 1, at = _malloc(size); // Unity frees it
    stringToUTF8(text, at, size);
    return at;
  },

  GD_PageFormSet: function (index, text) { if (GDPageForm.inputs[index]) GDPageForm.inputs[index].value = UTF8ToString(text); },

  GD_PageFormFocus: function (index) { if (GDPageForm.inputs[index]) { GDPageForm.form.hidden = false; GDPageForm.inputs[index].focus({ preventScroll: true }); } },

  // The game's own button was pressed: the form is sent as if by its submit button, which is when a password manager looks.
  GD_PageFormSend: function () {
    if (!GDPageForm.form) return;
    if (GDPageForm.form.requestSubmit) GDPageForm.form.requestSubmit(GDPageForm.submit);
    else GDPageForm.submit.click();
  },

  GD_PageFormBusy: function (busy) {
    GDPageForm.busy = !!busy;
    GDPageForm.inputs.forEach(function (input) { input.readOnly = !!busy; });
  },

  GD_PageFormEmpty: function () { GDPageForm.empty(); },
};
autoAddDeps(GDPageFormLib, '$GDPageForm');
mergeInto(LibraryManager.library, GDPageFormLib);
