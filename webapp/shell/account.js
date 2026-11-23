// Metr0niks web app account layer (TDD-D53). Loaded by the staged index.html before the game loader runs.
//
// Two modes:
//   guest  - no sign-in, no Firebase call at all; the game saves in the browser (IndexedDB) as it does today.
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

async function boot() {
  if (!configured()) { render(); return; }
  try {
    const [app, a, f] = await Promise.all([
      import(SDK + "firebase-app.js"), import(SDK + "firebase-auth.js"), import(SDK + "firebase-firestore.js")
    ]);
    const fbApp = app.initializeApp(firebaseConfig);
    const auth = a.getAuth(fbApp);
    await a.setPersistence(auth, a.browserLocalPersistence);
    fb = { auth, db: f.getFirestore(fbApp), a, f };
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
        if (!boot && gameStarted && st.uid !== was) notice(st.uid ? "Signed in. Reload to play from your cloud save." : "Signed out. The game now saves in this browser only.");
      });
    });
  } catch (e) {
    console.warn("[account] Firebase did not start; guest only", e);
    fb = null; st = { mode: "guest", uid: "", name: "" }; render();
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

// ---- the landing modal: Guest or Sign in with Google. Shown once per visit to a signed-out visitor while the game
// loads behind it; a signed-in player never sees it. The choice is kept for the browser tab (sessionStorage).
const CHOICE_KEY = "hl_acct_choice";
function landing() {
  if (!fb || st.mode === "google") return;
  try { if (sessionStorage.getItem(CHOICE_KEY)) return; } catch (e) {}
  const wrap = document.createElement("div"); wrap.className = "acct-land";
  wrap.setAttribute("role", "dialog"); wrap.setAttribute("aria-modal", "true"); wrap.setAttribute("aria-labelledby", "acct-land-h");
  wrap.innerHTML = `<div class="acct-card">
      <h2 id="acct-land-h">HOW DO YOU WANT TO PLAY?</h2>
      <p>The game is loading behind this.</p>
      <div class="acct-opts">
        <button type="button" class="acct-opt" data-k="google"><b>SIGN IN WITH GOOGLE</b><span>Your save is kept in the cloud. Pick it up in any browser.</span></button>
        <button type="button" class="acct-opt" data-k="guest"><b>PLAY AS GUEST</b><span>No account. Your save stays in this browser only.</span></button>
      </div>
      <small>Signing in shares your Google name and email with Metr0niks, only to keep your save.</small>
    </div>`;
  const close = (k) => { try { sessionStorage.setItem(CHOICE_KEY, k); } catch (e) {} wrap.remove(); document.removeEventListener("keydown", esc); };
  const esc = (e) => { if (e.key === "Escape") close("guest"); };
  wrap.querySelector('[data-k="guest"]').onclick = () => close("guest");
  wrap.querySelector('[data-k="google"]').onclick = async () => { if (await signIn()) close("google"); };
  document.addEventListener("keydown", esc);
  document.body.appendChild(wrap);
  wrap.querySelector('[data-k="google"]').focus();
}
async function signOut() { if (fb) await fb.a.signOut(fb.auth); }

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

const HlAccount = {
  ready: null, pending: null,
  state, loadSave, writeSave, signIn, signOut,
  onChange(fn) { listeners.push(fn); },
  gameStarted() { gameStarted = true; }
};
window.HlAccount = HlAccount;
HlAccount.ready = boot().then(() => {
  if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", landing); else landing();
});
if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", () => render());
else render();
