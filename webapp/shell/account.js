// Metr0niks web app account layer (TDD-D53). Loaded by the staged index.html before the game loader runs.
//
// Two modes:
//   guest  - no sign-in; the game saves in the browser (IndexedDB) as it does today. Reports still go to Firestore.
//   google - Google sign-in through Firebase Auth; the save also lives in Firestore at users/{uid}/saves/player-0,
//            so it follows the player to any browser.
//
// The game talks to this file only through window.HlAccount (the Unity jslib bridge is the next slice):
//   HlAccount.ready             Promise, resolves once the sign-in state is known (guest at once without a config)
//   HlAccount.state()           { mode: "guest" | "google", uid, name } (uid "" for a guest)
//   HlAccount.pending           the cloud save fetched while the game loaded: { json, savedAt (ms), build } or null
//   HlAccount.loadSave(slot)    Promise<{ json, savedAt, build } | null>
//   HlAccount.writeSave(slot, json, build)  Promise<boolean>; writes are coalesced, at most one every 5 s per slot
//   HlAccount.signIn() / signOut()
//   HlAccount.onChange(fn)      fn(state) after every sign-in or sign-out
import { firebaseConfig } from "./firebase-config.js";

const SDK = "https://www.gstatic.com/firebasejs/11.0.2/";
const SLOT_RE = /^player-[0-9]$/;
const MAX_JSON = 900000;
const MIN_GAP_MS = 5000;

const listeners = [];
let st = { mode: "guest", uid: "", name: "" };
let fb = null; // { auth, db, a: auth module, f: firestore module }
let gameStarted = false;

function configured() {
  return firebaseConfig && firebaseConfig.apiKey && firebaseConfig.apiKey !== "REPLACE_ME";
}

function emit() { for (const fn of listeners) { try { fn(state()); } catch (e) { console.warn("[account]", e); } } render(); }
function state() { return { mode: st.mode, uid: st.uid, name: st.name }; }

// ---- reports (usage events, raid telemetry, feedback) caught by intake.js go to Firestore: intake/{auto id}
const CAPS = { "/api/event": 4096, "/api/raid": 900000, "/api/feedback": 900000 };
function setSink(fn) {
  const I = window.HlIntake; if (!I) return;
  I.sink = fn;
  for (const item of I.queue.splice(0)) fn(item);
}
// The feedback screenshot is a full-size PNG (up to 4 MB); a Firestore document holds 1 MB, so it is redrawn smaller.
async function shrinkShot(b64) {
  try {
    const img = new Image(); img.src = "data:image/png;base64," + b64; await img.decode();
    for (const w of [1280, 960, 720, 480]) {
      const c = document.createElement("canvas"); const k = Math.min(1, w / img.naturalWidth);
      c.width = Math.round(img.naturalWidth * k); c.height = Math.round(img.naturalHeight * k);
      c.getContext("2d").drawImage(img, 0, 0, c.width, c.height);
      const out = c.toDataURL("image/png").split(",")[1];
      if (out.length < 700000) return out;
    }
  } catch (e) { console.warn("[account] screenshot", e); }
  return null;
}
async function sendReport(item) {
  if (!fb) { item.done(false); return; }
  try {
    let body = item.body;
    const j = JSON.parse(body);
    if (j && typeof j === "object") {
      if (!j.surface || j.surface === "web") j.surface = "firebase";
      if (item.route === "/api/feedback" && typeof j.shot === "string" && j.shot.length > 700000) {
        const small = await shrinkShot(j.shot); if (small) j.shot = small; else delete j.shot;
      }
      body = JSON.stringify(j);
    }
    if (body.length > CAPS[item.route]) { item.done(false); return; }
    // The SDK keeps retrying a write it cannot deliver (offline, no database), so the game is told "failed" after 20 s.
    const write = fb.f.addDoc(fb.f.collection(fb.db, "intake"), { route: item.route, body, uid: st.uid || "", received: fb.f.serverTimestamp() });
    const ok = await Promise.race([write.then(() => true), new Promise((r) => setTimeout(() => r(false), 20000))]);
    item.done(ok);
  } catch (e) { console.warn("[account] report not sent", item.route, e); item.done(false); }
}

async function boot() {
  if (!configured()) { setSink((item) => item.done(false)); render(); return; }
  try {
    const [app, a, f] = await Promise.all([
      import(SDK + "firebase-app.js"), import(SDK + "firebase-auth.js"), import(SDK + "firebase-firestore.js")
    ]);
    const fbApp = app.initializeApp(firebaseConfig);
    const auth = a.getAuth(fbApp);
    await a.setPersistence(auth, a.browserLocalPersistence);
    fb = { auth, db: f.getFirestore(fbApp), a, f };
    setSink(sendReport);
    await new Promise((resolve) => {
      let first = true;
      a.onAuthStateChanged(auth, async (user) => {
        const was = st.uid;
        st = user ? { mode: "google", uid: user.uid, name: user.displayName || user.email || "pilot" } : { mode: "guest", uid: "", name: "" };
        if (st.uid && st.uid !== was) {
          try { HlAccount.pending = await loadSave("player-0"); } catch (e) { HlAccount.pending = null; console.warn("[account] cloud load", e); }
        }
        if (!st.uid) HlAccount.pending = null;
        const boot = first;
        if (first) { first = false; resolve(); }
        emit();
        if (!boot && gameStarted && st.uid !== was) { if (st.uid) notice("Signed in. Reload to play from your cloud save."); else if (!signingOut) { signingOut = true; clearLocalSave().then(() => location.reload()); } }
      });
    });
  } catch (e) {
    console.warn("[account] Firebase did not start; guest only", e);
    fb = null; setSink((item) => item.done(false)); st = { mode: "guest", uid: "", name: "" }; render();
  }
}

async function loadSave(slot) {
  if (!fb || !st.uid || !SLOT_RE.test(slot)) return null;
  const snap = await fb.f.getDoc(fb.f.doc(fb.db, "users", st.uid, "saves", slot));
  if (!snap.exists()) return null;
  const d = snap.data();
  return { json: String(d.json || ""), savedAt: d.savedAt && d.savedAt.toMillis ? d.savedAt.toMillis() : 0, build: String(d.build || "") };
}

const queued = {}; // slot -> { json, build, timer, last, resolvers }
function writeSave(slot, json, build) {
  if (!fb || !st.uid || !SLOT_RE.test(slot)) return Promise.resolve(false);
  json = String(json || "");
  if (json.length === 0 || json.length > MAX_JSON) { console.warn("[account] save size out of range", json.length); return Promise.resolve(false); }
  const q = queued[slot] || (queued[slot] = { last: 0, resolvers: [] });
  q.json = json; q.build = String(build || "").slice(0, 64);
  return new Promise((resolve) => {
    q.resolvers.push(resolve);
    if (q.timer) return;
    const wait = Math.max(0, q.last + MIN_GAP_MS - Date.now());
    q.timer = setTimeout(async () => {
      q.timer = null; q.last = Date.now();
      const rs = q.resolvers.splice(0), body = q.json;
      let ok = false;
      try {
        await fb.f.setDoc(fb.f.doc(fb.db, "users", st.uid, "saves", slot),
          { json: body, bytes: body.length, build: q.build, v: 1, savedAt: fb.f.serverTimestamp() });
        ok = true;
      } catch (e) { console.warn("[account] cloud save failed", e); }
      for (const r of rs) r(ok);
      render(ok ? "saved" : "failed");
    }, wait);
  });
}

async function signIn() {
  if (!fb) return false;
  try { await fb.a.signInWithPopup(fb.auth, new fb.a.GoogleAuthProvider()); return true; }
  catch (e) {
    if (e && e.code !== "auth/popup-closed-by-user" && e.code !== "auth/cancelled-popup-request")
      notice(e.code === "auth/operation-not-allowed" ? "Google sign-in is not switched on yet. Play as a guest for now." : "Sign-in failed: " + (e.code || e.message));
    return false;
  }
}

// ---- the gate (kr0 2026-12-01). Every page load: the page stays dark (gate.js), the warning glitches in from the dark and
// the visitor has to press I'M OK WITH LESS; the card then glitches over to the sign-in choice; once they pick, the page
// glitches in and only then does the game start loading (window.HlGate). Nothing is remembered between loads, and signing
// out reloads the page, so the whole walk starts again from the warning.
const ITCH_URL = "https://kr0nies.itch.io/metr0niks";
const gate = window.HlGate;
if (gate) gate.claimed = true;
const calm = () => window.matchMedia && matchMedia("(prefers-reduced-motion: reduce)").matches;
function glitch(el) { el.classList.remove("hl-glitch"); void el.offsetWidth; el.classList.add("hl-glitch"); }
function openGate() {
  document.documentElement.classList.remove("hl-gate");
  const page = document.getElementById("page");
  if (page && !calm()) glitch(page);
  if (gate) gate.open();
}
let wrap = null;
function card(html) {
  const c = wrap.querySelector(".acct-card");
  c.innerHTML = html;
  if (!calm()) glitch(c);
  return c;
}
function warnStep() {
  wrap = document.createElement("div"); wrap.className = "acct-land";
  wrap.setAttribute("role", "dialog"); wrap.setAttribute("aria-modal", "true"); wrap.setAttribute("aria-labelledby", "acct-land-h");
  wrap.innerHTML = '<div class="acct-card"></div>';
  document.body.appendChild(wrap);
  const c = card(`<div class="acct-desk">
        <div class="acct-desk-row"><b id="acct-land-h">THE BROWSER VERSION IS MUCH SLOWER</b></div>
        <p>Metr0niks in a browser runs with greatly reduced performance: lower frame rate, long loads and less responsive controls. For the real game, download the latest Windows, Mac or Linux build from itch. It is free.</p>
        <div class="acct-desk-actions">
          <a class="acct-btn acct-dl" href="${ITCH_URL}" target="_blank" rel="noopener">DOWNLOAD FROM ITCH.IO</a>
        </div>
      </div>
      <div class="acct-opts"><button type="button" class="acct-opt" data-k="ok"><b>I'M OK WITH LESS</b><span>Play in the browser anyway.</span></button></div>`);
  // the sign-in state needs Firebase's SDK from gstatic: wait for it, but never longer than 5 s (then guest only, as when it is blocked)
  c.querySelector('[data-k="ok"]').onclick = () => { Promise.race([HlAccount.ready, new Promise((r) => setTimeout(r, 5000))]).then(loginStep); };
  c.querySelector('[data-k="ok"]').focus();
}
function loginStep() {
  const done = () => { wrap.remove(); wrap = null; openGate(); };
  if (st.mode === "google") {
    const c = card(`<h2 id="acct-land-h">WELCOME BACK</h2>
      <p>Signed in as <b class="acct-name"></b>. Your save is in the cloud.</p>
      <div class="acct-opts">
        <button type="button" class="acct-opt" data-k="go"><b>CONTINUE</b><span>Load the game with your cloud save.</span></button>
        <button type="button" class="acct-opt" data-k="out"><b>SIGN OUT</b><span>Start again as someone else.</span></button>
      </div>`);
    c.querySelector(".acct-name").textContent = st.name;
    c.querySelector('[data-k="go"]').onclick = done;
    c.querySelector('[data-k="out"]').onclick = () => signOut();
    c.querySelector('[data-k="go"]').focus();
    return;
  }
  const c = card(`<h2 id="acct-land-h">HOW DO YOU WANT TO PLAY?</h2>
      <p>The game starts loading once you pick.</p>
      <div class="acct-opts">
        ${fb ? '<button type="button" class="acct-opt" data-k="google"><b>SIGN IN WITH GOOGLE</b><span>Your save is kept in the cloud. Pick it up in any browser.</span></button>' : ""}
        <button type="button" class="acct-opt" data-k="guest"><b>PLAY AS GUEST</b><span>No account. Your save stays in this browser only.</span></button>
      </div>
      ${fb ? "<small>Signing in shares your Google name and email with Metr0niks, only to keep your save.</small>" : ""}`);
  c.querySelector('[data-k="guest"]').onclick = done;
  const g = c.querySelector('[data-k="google"]');
  if (g) g.onclick = async () => { if (await signIn()) done(); };
  (g || c.querySelector('[data-k="guest"]')).focus();
}
function landing() {
  if (!gate) return;
  if (document.body.classList.contains("nogame")) { openGate(); return; }   // the page already says this browser cannot play
  warnStep();
}
// Signing out resets the game (kr0, 2026-11-23): the signed-in player's local copy of the save (Unity's IndexedDB files under
// .../hardlight/) is deleted, so the next player on this browser starts fresh and a different account never inherits it, then
// the page reloads into guest mode. The cloud copy stays with the account.
async function clearLocalSave() {
  await new Promise((resolve) => {
    let req; try { req = indexedDB.open("/idbfs"); } catch (e) { resolve(); return; }
    req.onerror = () => resolve();
    req.onupgradeneeded = () => { try { req.transaction.abort(); } catch (e) {} };
    req.onsuccess = () => {
      const db = req.result;
      if (!db.objectStoreNames.contains("FILE_DATA")) { db.close(); resolve(); return; }
      const tx = db.transaction("FILE_DATA", "readwrite"), store = tx.objectStore("FILE_DATA");
      const cur = store.openCursor();
      cur.onsuccess = () => {
        const c = cur.result; if (!c) return;
        if (/\/hardlight\/player-[0-9][^/]*$/.test(String(c.key))) c.delete();
        c.continue();
      };
      tx.oncomplete = () => { db.close(); resolve(); };
      tx.onerror = tx.onabort = () => { db.close(); resolve(); };
    };
  });
}
let signingOut = false;
async function signOut() {
  if (!fb || signingOut) return;
  if (gameStarted && !confirm("Sign out? The game here resets. Your save stays with your Google account.")) return;
  signingOut = true;
  try { await fb.a.signOut(fb.auth); } catch (e) { console.warn("[account] sign out", e); }
  await clearLocalSave();
  location.reload();
}

// ---- the account chip in the page header
let chip, note, lastSync = "";
function render(sync) {
  if (sync) lastSync = sync;
  if (!chip) {
    const top = document.querySelector("header.top");
    if (!top) return;
    chip = document.createElement("div"); chip.className = "acct"; chip.setAttribute("aria-live", "polite");
    top.insertBefore(chip, top.querySelector(".badge"));
  }
  chip.textContent = "";
  const label = document.createElement("span"); label.className = "acct-who";
  const btn = document.createElement("button"); btn.type = "button"; btn.className = "acct-btn";
  if (!fb) {
    label.textContent = "Guest · saves in this browser";
    chip.append(label); return;
  }
  if (st.mode === "google") {
    label.textContent = st.name + (lastSync === "failed" ? " · cloud save failed" : " · cloud save on");
    btn.textContent = "Sign out"; btn.onclick = () => signOut();
  } else {
    label.textContent = "Guest";
    btn.textContent = "Sign in with Google"; btn.title = "Keep your save in the cloud and play from any browser"; btn.onclick = () => signIn();
  }
  chip.append(label, btn);
}
function notice(text) {
  if (!note) { note = document.createElement("div"); note.className = "acct-note"; note.setAttribute("role", "status"); document.body.appendChild(note); }
  note.textContent = text; note.hidden = false;
  clearTimeout(note._t); note._t = setTimeout(() => { note.hidden = true; }, 8000);
}

// ---- update button: when /version names a newer build than the one this page loaded, an UPDATE button appears in the
// header. Pressing it reloads the page (index.html is no-cache and the Build files are hashed, so the new build loads).
// A signed-in player's save is already in the cloud after every save point; a raid in progress is lost, so it asks first.
const UPDATE_EVERY_MS = 120000;
let myBuild = null, upd = null;
async function checkUpdate() {
  let v = null;
  try { const r = await fetch("/version", { cache: "no-store" }); if (r.ok) v = await r.json(); } catch (e) {}
  if (!v || !v.buildId) return;
  if (myBuild === null) { myBuild = v.buildId; return; }
  if (v.buildId !== myBuild) showUpdate(v.buildId);
}
function showUpdate(id) {
  if (!upd) {
    const top = document.querySelector("header.top"); if (!top) return;
    upd = document.createElement("button"); upd.type = "button"; upd.className = "acct-update";
    upd.onclick = () => {
      if (gameStarted && !confirm("Load the new version now? A raid in progress will be lost.")) return;
      location.reload();
    };
    top.insertBefore(upd, top.querySelector(".acct") || top.querySelector(".badge"));
    notice("A new version of Metr0niks is ready. Press UPDATE when you are done with this raid.");
  }
  upd.textContent = "UPDATE"; upd.title = "New build " + id + ": reload to play it";
}
checkUpdate();
setInterval(checkUpdate, UPDATE_EVERY_MS);
document.addEventListener("visibilitychange", () => { if (document.visibilityState === "visible") checkUpdate(); });

const HlAccount = {
  ready: null, pending: null,
  state, loadSave, writeSave, signIn, signOut,
  onChange(fn) { listeners.push(fn); },
  gameStarted() { gameStarted = true; }
};
window.HlAccount = HlAccount;
HlAccount.ready = boot();
if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", landing); else landing();
if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", () => render());
else render();
