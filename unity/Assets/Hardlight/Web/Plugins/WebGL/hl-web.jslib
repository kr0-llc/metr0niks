// The WebGL bridge for HlWeb (TDD-D44). C# calls HlWebPost with a route and a JSON string; fetch runs on the page and C# polls
// HlWebStatus(id): 0 pending, 1 ok, 2 failed. No callbacks cross the boundary, so nothing is marshalled back. Relative URLs, so the
// same build works on localhost and on the host. keepalive only when the caller asks (a page unload may cut a request; the body cap
// of a keepalive fetch is 64 KB, so only the small /api/event uses it).
mergeInto(LibraryManager.library, {
  HlWebPost: function (routePtr, jsonPtr, keepalive) {
    var route = UTF8ToString(routePtr), body = UTF8ToString(jsonPtr);
    if (!Module.hlWeb) Module.hlWeb = { next: 1, status: {} };
    var w = Module.hlWeb, id = w.next++;
    w.status[id] = 0;
    try {
      fetch(route, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: body, keepalive: !!keepalive })
        .then(function (r) { w.status[id] = r.ok ? 1 : 2; })
        .catch(function () { w.status[id] = 2; });
    } catch (e) { w.status[id] = 2; }
    return id;
  },
  HlWebStatus: function (id) {
    var w = Module.hlWeb;
    return w && w.status[id] !== undefined ? w.status[id] : 2;
  },
  // Esc in fullscreen: Keyboard Lock (Chrome, Edge) lets Esc reach Unity while fullscreen (holding Esc 2 s still exits). Browsers
  // without it (Firefox, Safari) eat Esc: leaving fullscreen, or losing pointer lock while the page has focus, counts as "Esc-like"
  // and C# polls HlWebTakeEscLike (returns and clears the count). Listeners install on the first call.
  // C# calls this just before it unlocks the cursor on its own (dev console, raid end, a menu): the pointer-lock loss that follows is
  // not an Esc for 500 ms.
  HlWebGameReleased: function () {
    if (!Module.hlWeb) Module.hlWeb = { next: 1, status: {} };
    Module.hlWeb.gameRel = performance.now();
  },
  $hlWebKeys: function () {
    if (!Module.hlWeb) Module.hlWeb = { next: 1, status: {} };
    var w = Module.hlWeb;
    if (!w.keys) {
      var lockedNow = !!document.pointerLockElement;
      w.keys = { esc: 0, locked: false, ptrLocked: lockedNow, ptrLockedAt: 0 };
      var k = w.keys, kb = navigator.keyboard;
      var hasLock = !!(kb && kb.lock && kb.unlock);
      // A tab regaining focus or visibility makes the browser drop or re-fire pointer lock and fullscreen events that are not an Esc:
      // note when focus or visibility last changed, and ignore Esc-like events for 700 ms after it and while the page is hidden.
      var focusAt = 0;
      var stamp = function () { focusAt = performance.now(); };
      window.addEventListener('blur', stamp);
      window.addEventListener('focus', stamp);
      document.addEventListener('visibilitychange', stamp);
      var quiet = function () { return document.visibilityState !== 'visible' || (focusAt && (performance.now() - focusAt) < 700); };
      var fsEl = function () { return document.fullscreenElement || document.webkitFullscreenElement; };
      var onFs = function () {
        if (fsEl()) {
          if (hasLock) { try { kb.lock(['Escape']).then(function () { k.locked = true; }).catch(function () { k.locked = false; }); } catch (e) { k.locked = false; } }
        } else {
          if (hasLock) { try { kb.unlock(); } catch (e) { } }
          if (!k.locked && !quiet()) k.esc++;
          k.locked = false;
        }
      };
      var zeroMove = function (e) {
        try {
          Object.defineProperty(e, 'movementX', { value: 0, configurable: true });
          Object.defineProperty(e, 'movementY', { value: 0, configurable: true });
        } catch (err) { }
      };
      var clearMove = function (e) {
        if (e.movementX || e.movementY) zeroMove(e);
      };
      // Unity WebGL reads e.movementX/Y on mousedown, mouseup and wheel too; zero them so clicks never inject cursor jumps.
      window.addEventListener('mousedown', clearMove, true);
      window.addEventListener('mouseup', clearMove, true);
      window.addEventListener('wheel', clearMove, true);
      // Drop pre-lock deltas, lock-entry center-warp spikes (< 60 ms), and single-event browser warp spikes (> 300 px).
      window.addEventListener('mousemove', function (e) {
        var mx = e.movementX, my = e.movementY;
        if (!mx && !my) return;
        if (!document.pointerLockElement || (k.ptrLockedAt && (performance.now() - k.ptrLockedAt) < 60)
            || !Number.isFinite(mx) || !Number.isFinite(my) || Math.abs(mx) > 300 || Math.abs(my) > 300) {
          zeroMove(e);
        }
      }, true);
      document.addEventListener('fullscreenchange', onFs);
      document.addEventListener('webkitfullscreenchange', onFs);
      document.addEventListener('pointerlockchange', function () {
        var was = k.ptrLocked;
        k.ptrLocked = !!document.pointerLockElement;
        k.ptrLockedAt = k.ptrLocked ? (!was ? performance.now() : k.ptrLockedAt) : 0;
        var mine = w.gameRel && (performance.now() - w.gameRel) < 500;   // the game released the pointer itself (HlWebGameReleased)
        if (!document.pointerLockElement && document.hasFocus() && !k.locked && !mine && !quiet()) k.esc++;
      });
      document.addEventListener('pointerlockerror', function () {
        k.ptrLocked = false;
        k.ptrLockedAt = 0;
      });
      if (fsEl()) onFs();
    }
    return w;
  },
  HlWebTakeEscLike__deps: ['$hlWebKeys'],
  HlWebTakeEscLike: function () {
    var w = hlWebKeys();
    var n = w.keys.esc; w.keys.esc = 0;
    return n;
  },
  HlWebPointerLocked__deps: ['$hlWebKeys'],
  HlWebPointerLocked: function () {
    var k = hlWebKeys().keys;
    return (document.pointerLockElement && (!k.ptrLockedAt || (performance.now() - k.ptrLockedAt) >= 50)) ? 1 : 0;
  }
});
