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
  }
});
