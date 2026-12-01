// Metr0niks web app gate (kr0 2026-12-01). A classic script that runs before the page's own scripts: it keeps the page dark
// and holds the game loader back until account.js has walked the visitor through the warning and the sign-in choice.
// The Unity template starts the loader through window.HlGate when it exists (index.html: HlGate.then(start)); without the
// account layer (a local serve, itch) there is no gate and the game loads at once. If account.js never runs (a failed
// module load), the gate opens itself at DOMContentLoaded so a broken account layer never leaves a black page.
(function () {
  var open;
  var gate = new Promise(function (r) { open = r; });
  gate.open = function () { open(); };
  gate.claimed = false;
  window.HlGate = gate;
  document.documentElement.classList.add("hl-gate");
  var s = document.createElement("style");
  s.textContent = "html.hl-gate,html.hl-gate body{background:#000}html.hl-gate .page{visibility:hidden;opacity:0}";
  (document.head || document.documentElement).appendChild(s);
  document.addEventListener("DOMContentLoaded", function () {
    if (!gate.claimed) { document.documentElement.classList.remove("hl-gate"); open(); }
  });
})();
