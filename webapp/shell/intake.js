// Metr0niks web app intake (TDD-D53). A classic script that runs before the page's own scripts: it catches the
// same-origin POSTs to /api/event, /api/raid and /api/feedback (the self-hosted server's intake, which Firebase
// Hosting does not have) and queues them until account.js hands them to Firestore (collection intake).
// Every other request goes through untouched.
(function () {
  var orig = window.fetch.bind(window), queue = [];
  var I = window.HlIntake = { queue: queue, sink: null };
  window.fetch = function (input, init) {
    var url = typeof input === "string" ? input : (input && input.url) || "";
    var method = String((init && init.method) || (input && input.method) || "GET").toUpperCase(), u;
    try { u = new URL(url, location.href); } catch (e) { return orig(input, init); }
    if (method !== "POST" || u.origin !== location.origin || !/^\/api\/(event|raid|feedback)$/.test(u.pathname)) return orig(input, init);
    var body = init && typeof init.body === "string" ? init.body : "";
    return new Promise(function (resolve) {
      var item = { route: u.pathname, body: body, done: function (ok) { resolve(new Response(null, { status: ok ? 204 : 503 })); } };
      if (I.sink) I.sink(item); else queue.push(item);
    });
  };
})();
