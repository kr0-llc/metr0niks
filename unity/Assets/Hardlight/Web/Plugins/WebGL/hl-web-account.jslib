// The WebGL bridge for the cloud save (TDD-D53): window.HlAccount (webapp/shell/account.js) as the game sees it. Same pattern as
// hl-web.jslib: C# polls, nothing is called back. Every call is wrapped; with no HlAccount on the page (itch, the self-hosted build)
// the state is 1 (guest) once 5 s have passed since the first call, and 0 (not ready) before.
mergeInto(LibraryManager.library, {
  // 0 not ready yet, 1 guest or no HlAccount, 2 signed in.
  HlAccountState: function () {
    try {
      var m = Module.hlAcct;
      if (!m) m = Module.hlAcct = { ready: false, hooked: false, t0: performance.now() };
      var A = window.HlAccount;
      if (!A) return (performance.now() - m.t0 > 5000) ? 1 : 0;
      if (!m.hooked) {
        m.hooked = true;
        var done = function () { m.ready = true; };
        if (A.ready && A.ready.then) A.ready.then(done, done); else done();
      }
      if (!m.ready) return 0;
      var s = A.state();
      return s && s.uid ? 2 : 1;
    } catch (e) { return 1; }
  },
  HlAccountUid: function () {
    var s = '';
    try { var A = window.HlAccount, st = A && A.state(); s = st && st.uid ? String(st.uid) : ''; } catch (e) { s = ''; }
    var n = lengthBytesUTF8(s) + 1, ptr = _malloc(n);
    stringToUTF8(s, ptr, n);
    return ptr;
  },
  HlAccountPendingJson: function () {
    try {
      var A = window.HlAccount, p = A && A.pending;
      var s = p && typeof p.json === 'string' ? p.json : '';
      var n = lengthBytesUTF8(s) + 1, ptr = _malloc(n);
      stringToUTF8(s, ptr, n);
      return ptr;
    } catch (e) { var z = _malloc(1); HEAPU8[z] = 0; return z; }
  },
  HlAccountPendingSavedAt: function () {
    try { var A = window.HlAccount, p = A && A.pending; return p && p.savedAt ? +p.savedAt : 0; } catch (e) { return 0; }
  },
  HlAccountWrite: function (slot, jsonPtr, build) {
    try {
      var A = window.HlAccount;
      if (A && A.writeSave) A.writeSave(UTF8ToString(slot), UTF8ToString(jsonPtr), UTF8ToString(build));
    } catch (e) { }
  },
  HlAccountGameStarted: function () {
    try { var A = window.HlAccount; if (A && A.gameStarted) A.gameStarted(); } catch (e) { }
  }
});
