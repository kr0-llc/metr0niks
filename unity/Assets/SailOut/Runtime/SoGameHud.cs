using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SailOut
{
    // The game HUD of the Uplink scene (plan 2026-12-02, U-3), after the SailOut Game UI canvas and the GDD's Interface section.
    // It reads the mission, the boss, the frame and the pickups and owns no rule. Where it runs (SoGameHud.On) the lab panel, the old strip,
    // banners, summary, vault and droid prompts stand down. The Lab scene has no mission, so it keeps the lab HUD.
    // IMGUI at a 1080-line height. Part files: World (labels, arrows, hold-E, cursor), Radar, Cards (receipt, destroyed).
    public partial class SoGameHud : MonoBehaviour
    {
        public static bool On;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { On = false; }

        // The Uplink scene is the one with a mission: a persistent watcher puts the HUD on it (the scene builder needs no wiring).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("SoGameHud boot") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go); go.AddComponent<Watcher>();
        }
        sealed class Watcher : MonoBehaviour
        {
            float next;
            void Update()
            {
                if (Time.unscaledTime < next) return; next = Time.unscaledTime + 0.5f;
                if (FindAnyObjectByType<SoGameHud>()) return;
                var m = FindAnyObjectByType<SoUplinkMission>();
                if (m) m.gameObject.AddComponent<SoGameHud>();
            }
        }

        SoUplinkMission mis; SoBellE bell; SoFrames frames;
        readonly SoHudLink boss = new SoHudLink("SoJuggernaut"), brk = new SoHudLink("SoBreakerArms");
        SoHealth hooked;
        float sw, sc;

        struct Toast { public string Text; public Color Col; }
        readonly Queue<Toast> toasts = new Queue<Toast>();
        Toast curToast; float toastT = 99f;
        struct StampE { public string Text; public Color Col; public float T0, Rot; }
        StampE stamp; bool stampOn;
        struct Shot { public Vector3 From; public float T; }
        readonly List<Shot> shooters = new List<Shot>();

        int runId = -1, lastSpliced, lastVaults, lastPods, lastResp, podsTaken;
        string lastPhase = "", lastStage = "RELAY 1 OF 3", lastToastDroid, lastToastVault;
        float lastDroidToastUntil;
        readonly Dictionary<SoMaintDroid, SoMaintDroid.State> droidStates = new Dictionary<SoMaintDroid, SoMaintDroid.State>();
        bool bossWasLanded; float bossBannerT = 99f, bossLineT = 99f;
        string lastGrade = ""; float lastGradeT = 99f;

        void OnEnable() { On = true; }
        void OnDisable() { On = false; if (hooked) hooked.OnDamage -= OnHurt; hooked = null; }

        void OnHurt(float amount, Vector3 from) { if (from != Vector3.zero) shooters.Add(new Shot { From = from, T = Time.time }); }

        bool Phase(string n) => mis && mis.PhaseName == n;

        void Say(string t, Color c) { toasts.Enqueue(new Toast { Text = t, Col = c }); }
        void Stamp(string t, Color c, float rot) { stamp = new StampE { Text = t, Col = c, T0 = Time.unscaledTime, Rot = rot }; stampOn = true; }

        void Update()
        {
            if (!mis) mis = GetComponent<SoUplinkMission>();
            if (!mis) return;
            if (!bell) bell = FindAnyObjectByType<SoBellE>();
            if (!frames) frames = SoFrames.Instance;
            if (bell) bell.ShowPanel = false;
            var hp = SoHealth.Player;
            if (hp != hooked) { if (hooked) hooked.OnDamage -= OnHurt; hooked = hp; if (hp) hp.OnDamage += OnHurt; }
            shooters.RemoveAll(s => Time.time - s.T > 3f);

            if (mis.RunId != runId) NewRun();
            string ph = mis.PhaseName;
            if (ph == "Relays" || ph == "Ready" || ph == "Charging") lastStage = Stage();

            // moments: stamps and toasts come from state changes, never from rules
            int sp = mis.Spliced;
            if (sp > lastSpliced) { Stamp("SPLICED", SoHudDraw.Cyan, -5f); Say($"RELAY {sp} OF {mis.RelayCount}", SoHudDraw.Cyan); }
            lastSpliced = sp;
            if (ph == "Charging" && lastPhase == "Ready") Stamp("HACKED", SoHudDraw.Pink, 3f);
            var vault = SoVault.Instance;
            if (vault)
            {
                int op = vault.Opened;
                if (op > lastVaults) { Stamp("CRACKED", SoHudDraw.Heat, -3f); Say("VAULT SQUAD INBOUND", SoHudDraw.Heat); }
                lastVaults = op;
                int pods = vault.PodsAlive;
                if (pods > lastPods) Say("POD INBOUND", SoHudDraw.GreenLight);
                else if (pods < lastPods) podsTaken += lastPods - pods;
                lastPods = pods;
                string vt = vault.ToastNow;
                if (!string.IsNullOrEmpty(vt) && vt != lastToastVault) Say(Upper(vt), SoHudDraw.GreenLight);
                lastToastVault = vt;
            }
            var dr = SoDrones.Instance;
            if (dr) { int rc = dr.ResponseCount; if (rc > lastResp) Say("RESPONSE INBOUND", SoHudDraw.State); lastResp = rc; }
            foreach (var d in SoMaintDroid.All)
            {
                if (!d) continue;
                droidStates.TryGetValue(d, out var was);
                if (d.Mode != was) { if ((was == SoMaintDroid.State.Fixing || was == SoMaintDroid.State.Broken) && d.Mode == SoMaintDroid.State.Rising) Stamp("FIXED", SoHudDraw.Green, 4f); droidStates[d] = d.Mode; }
            }
            if (SoMaintDroid.ToastUntil != lastDroidToastUntil) { lastDroidToastUntil = SoMaintDroid.ToastUntil; if (!string.IsNullOrEmpty(SoMaintDroid.ToastText)) Say(Upper(SoMaintDroid.ToastText), SoHudDraw.Cyan); }

            BossMoments();
            BreakerMoments();
            if (ph == "Taken" && lastPhase != "Taken") CaptureReceipt();
            if (ph == "Failed" && lastPhase != "Failed") failT0 = Time.unscaledTime;
            lastPhase = ph;

            // toasts: one at a time, 2 s each
            toastT += Time.unscaledDeltaTime;
            if (toastT > 2f) { if (toasts.Count > 0) { curToast = toasts.Dequeue(); toastT = 0f; } }

            HoldUpdate();
            RadarUpdate();
        }

        static string Upper(string s) { s = s.ToUpperInvariant(); int i = s.IndexOf(':'); return s.Length > 46 ? s.Substring(0, 46) : s; }

        void NewRun()
        {
            runId = mis.RunId; lastSpliced = 0; lastVaults = 0; lastPods = SoVault.Instance ? SoVault.Instance.PodsAlive : 0; podsTaken = 0;
            lastResp = SoDrones.Instance ? SoDrones.Instance.ResponseCount : 0; lastPhase = ""; lastStage = "RELAY 1 OF " + mis.RelayCount;
            toasts.Clear(); toastT = 99f; stampOn = false; shooters.Clear(); rec = null; failT0 = -1f; bossBannerT = bossLineT = 99f; bossWasLanded = false;
            droidStates.Clear();
        }

        // The stage a run reached: RELAY n OF 3, THE HACK, or the boss by name.
        string Stage()
        {
            string ph = mis.PhaseName;
            if (ph == "Relays") return $"RELAY {Mathf.Min(mis.RelayCount, mis.Spliced + 1)} OF {mis.RelayCount}";
            if (BossAlive) return "THE JUGGERNAUT";
            return "THE HACK";
        }

        // ---------------------------------------------------------------- boss and Breaker reads

        bool BossLanded => boss.Has && (!boss.Exists("Landed") || boss.Flag("Landed"));
        bool BossAlive => BossLanded && boss.Num("Hp", 1f) > 0f;
        float BossFrac => Mathf.Clamp01(boss.Num("Hp", 1f) / Mathf.Max(1f, boss.Num("MaxHp", 1f)));

        void BossMoments()
        {
            bool landed = BossLanded;
            if (landed && !bossWasLanded) { bossBannerT = 0f; bossLineT = 0f; }
            bossWasLanded = landed;
            bossBannerT += Time.unscaledDeltaTime; bossLineT += Time.unscaledDeltaTime;
        }

        bool Breaker => frames && frames.Current == SoFrame.Breaker;
        bool BellFrame => !frames || frames.Current == SoFrame.BellE;

        void BreakerMoments()
        {
            if (!Breaker || !brk.Has) return;
            string g = brk.Text("LastGrade") ?? "", pastRing = "";
            float gt = brk.Num("GradeT", 99f);
            if (gt < lastGradeT && g != "None" && g != "") { Stamp(g.ToUpperInvariant(), g == "Perfect" ? SoHudDraw.Cyan : g == "Good" ? SoHudDraw.Heat : new Color(0.7f, 0.74f, 0.82f), g == "Perfect" ? -3f : 2f); }
            lastGradeT = gt; lastGrade = g + pastRing;
        }

        // ---------------------------------------------------------------- draw

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!mis || SoInput.HideUi || mis.PhaseName == "Waiting" || mis.Hold || SoInput.Intro) return;
            if (SoHudDraw.Bangers == null) return;
            GUI.depth = 5;
            var keepM = GUI.matrix; var keepC = GUI.color;
            sw = SoHudDraw.Begin(out sc);
            bool over = mis.Over;
            bool taken = Phase("Taken"), failed = Phase("Failed");

            if (!taken && !failed)
            {
                Bars();
                float yb = Strip(); stripBottom = yb;
                Scrap();
                World();
                Cursor();
                Radar();
                DrawToast(yb);
                DrawStamp();
                BossBanner();
                if (Phase("Extract")) Extract();
            }
            else
            {
                Scrap();
                Radar();
                if (taken) Receipt(); else Destroyed();
            }
            GUI.matrix = keepM; GUI.color = keepC;
            _ = over;
        }

        // ---------------------------------------------------------------- bars and chips, top left

        void Bars()
        {
            var hp = SoHealth.Player;
            float x = 36f, y = 28f;
            if (hp) Row(x, y, "ARMOUR", hp.Hp / Mathf.Max(1f, hp.Max), hp.Hp / Mathf.Max(1f, hp.Max) > 0.3f ? SoHudDraw.Pink : SoHudDraw.State, Mathf.CeilToInt(hp.Hp).ToString());
            if (hp && SoHealth.God)   // U-4: the console's god mode, a small tag after the armour number
            {
                var r = new Rect(x + 486f + SoHudDraw.Width(Mathf.CeilToInt(hp.Hp).ToString(), 33) + 14f, y + 6f, SoHudDraw.Width("GOD", 22) + 22f, 30f);
                SoHudDraw.Paper_(r);
                SoHudDraw.InkText(new Rect(r.x + 11f, r.y, r.width, r.height), "GOD", 22, SoHudDraw.Pink, TextAnchor.MiddleLeft);
            }
            y += 54f;
            if (Breaker && brk.Has)
            {
                bool hot = brk.Flag("Overheated");
                float h = brk.Num("Heat");
                string num = hot ? "LOCKED " + brk.Num("LockoutLeft").ToString("0.0") + " S" : Mathf.RoundToInt(h * 100f).ToString();
                Row(x, y, "HEAT", h, hot ? SoHudDraw.State : SoHudDraw.Heat, num, hot);
                y += 54f;
            }
            else if (BellFrame && bell)
            {
                bool arty = bell.UsingArty; float total = arty ? bell.ArtyCooldown : bell.RocketCooldown, left = arty ? bell.ArtyLeft : bell.RocketLeft;
                Row(x, y, arty ? "ARTILLERY" : "ROCKETS", 1f - Mathf.Clamp01(left / Mathf.Max(0.01f, total)), left > 0f ? SoHudDraw.Heat : SoHudDraw.Cyan, left > 0f ? left.ToString("0.0") : "RDY");
                y += 54f;
            }
            barsBottom = y + (SoOverdrive.On ? 54f : 0f);   // Q4: the edge markers keep out of the bars
            if (SoOverdrive.On)
            {
                string t = Mathf.CeilToInt(SoOverdrive.Left) + " S";
                float w = SoHudDraw.Width("OVERCLOCK", 27) + SoHudDraw.Width(t, 27) + 50f;
                var r = new Rect(x, y + 4f, w, 44f);
                SoHudDraw.Paper_(r);
                SoHudDraw.InkText(new Rect(r.x + 14f, r.y, r.width, r.height), "OVERCLOCK", 27, SoHudDraw.Hex("ff9e33"), TextAnchor.MiddleLeft);
                SoHudDraw.InkText(new Rect(r.xMax - 14f - SoHudDraw.Width(t, 27), r.y, 200f, r.height), t, 27, SoHudDraw.Ink, TextAnchor.MiddleLeft);
            }
        }

        void Row(float x, float y, string label, float f, Color fill, string num, bool wideNum = false)
        {
            SoHudDraw.Shout(new Rect(x, y, 190f, 40f), label, label.Length > 7 ? 30 : 36, null, TextAnchor.MiddleLeft);
            SoHudDraw.Bar(new Rect(x + 198f, y + 6f, 270f, 27f), f, fill);
            SoHudDraw.Shout(new Rect(x + 486f, y, 160f, 40f), num, wideNum ? 27 : 33, null, TextAnchor.MiddleLeft);
        }

        // ---------------------------------------------------------------- the objective strip, top centre

        // Returns the y under the strip, where the toast goes.
        float Strip()
        {
            float cx = sw * 0.5f, y = 22f;
            string ph = mis.PhaseName;
            bool bossBar = BossAlive;
            if (bossBar)
            {
                SoHudDraw.Shout(new Rect(cx - 400f, y - 4f, 800f, 56f), "JUGGERNAUT", 54);
                SoHudDraw.Bar(new Rect(cx - 420f, y + 54f, 840f, 28f), BossFrac, SoHudDraw.State);
                int lit = Mathf.Clamp(Mathf.CeilToInt(BossFrac * 3f - 0.001f), 0, 3);
                for (int i = 0; i < 3; i++) SoHudDraw.Diamond(new Vector2(cx + (i - 1) * 34f, y + 106f), 18f, SoHudDraw.State, i < lit);
                y += 130f;
                if (bossLineT < 3f) SoHudDraw.Shout(new Rect(cx - 500f, y - 10f, 1000f, 30f), "ITS DRONES AND TICK SWARMS DIE WITH IT", 24, SoHudDraw.Hex("ffb3b8"));
                y += 22f;
            }

            string line; Color lc = Color.white; float zoneBar = -1f;
            switch (ph)
            {
                case "Relays": line = "SPLICE THE RELAYS"; break;
                case "Ready": line = "HACK THE UPLINK"; break;
                case "Charging":
                    int pc = Mathf.RoundToInt(mis.Charge * 100f);
                    line = bossBar ? $"KILL THE JUGGERNAUT · UPLINK {pc}%" : mis.InZone || mis.ZoneGrown < 1f ? $"HOLD THE ZONE · UPLINK {pc}%" : "GET IN THE ZONE";
                    if (!bossBar && !mis.InZone && mis.ZoneGrown >= 1f) lc = SoHudDraw.Pink;
                    zoneBar = mis.Charge; break;
                case "Extract": line = null; break;
                default: line = ""; break;
            }
            if (line == null) return y + 8f;
            int fs = bossBar ? 34 : 56;
            SoHudDraw.Shout(new Rect(cx - 520f, y - 4f, 1040f, fs + 16f), line, fs, lc);
            float yb = y + fs + 14f;
            if (ph == "Relays" || ph == "Ready")
            {
                int n = mis.RelayCount;
                for (int i = 0; i < n; i++) SoHudDraw.Diamond(new Vector2(cx + (i - (n - 1) * 0.5f) * 46f, yb + 22f), 26f, SoHudDraw.Cyan, ph == "Ready" || mis.RelayDone(i));
                yb += 52f;
            }
            if (zoneBar >= 0f)
            {
                SoHudDraw.Bar(new Rect(cx - 280f, yb + 2f, 560f, 20f), zoneBar, SoHudDraw.Pink);
                yb += 30f;
            }
            return yb;
        }

        // ---------------------------------------------------------------- scrap, top right

        void Scrap()
        {
            int n = SoVault.Instance ? SoVault.Instance.Scrap : 0;
            string t = n.ToString();
            float w = SoHudDraw.Width(t, 57);
            float x = sw - 40f;
            SoHudDraw.Shout(new Rect(x - w - 6f, 22f, w + 12f, 64f), t, 57, null, TextAnchor.MiddleRight);
            SoHudDraw.Gear(new Rect(x - w - 62f, 28f, 51f, 51f));
        }

        // ---------------------------------------------------------------- toasts, stamps, banners

        void DrawToast(float y)
        {
            if (toastT > 2f || string.IsNullOrEmpty(curToast.Text)) return;
            float a = Mathf.Clamp01(Mathf.Min(toastT / 0.12f, (2f - toastT) / 0.25f));
            float w = SoHudDraw.Width(curToast.Text, 39) + 60f;
            var r = new Rect(sw * 0.5f - w * 0.5f, y + 8f + (1f - a) * -10f, w, 58f);
            GUI.color = new Color(1f, 1f, 1f, a);
            SoHudDraw.Fill(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), SoHudDraw.Ink);
            SoHudDraw.Fill(r, new Color(0.082f, 0.071f, 0.118f, 0.88f));
            SoHudDraw.InkText(r, curToast.Text, 39, curToast.Col);
            GUI.color = Color.white;
        }

        void DrawStamp()
        {
            if (!stampOn) return;
            float t = Time.unscaledTime - stamp.T0;
            if (t > 1.6f) { stampOn = false; return; }
            float pop = t < 0.18f ? Mathf.Lerp(1.7f, 1f, t / 0.18f) : 1f;
            float a = Mathf.Clamp01((1.6f - t) / 0.35f);
            SoHudDraw.Stamp(new Vector2(sw * 0.5f, 540f - 170f - Mathf.Max(0f, t - 0.4f) * 18f), stamp.Text, 66, stamp.Col, stamp.Rot, pop, a);
        }

        void BossBanner()
        {
            if (bossBannerT > 2.4f) return;
            float t = bossBannerT, a = Mathf.Clamp01(Mathf.Min(t / 0.15f, (2.4f - t) / 0.4f));
            float pop = t < 0.2f ? Mathf.Lerp(1.5f, 1f, t / 0.2f) : 1f;
            var m = GUI.matrix; SoHudDraw.ScaleAround(new Vector2(pop, pop), new Vector2(sw * 0.5f, 400f));
            SoHudDraw.Fill(new Rect(0f, 330f, sw, 140f), new Color(0.082f, 0.071f, 0.118f, 0.72f * a));
            GUI.color = new Color(1f, 1f, 1f, a);
            SoHudDraw.Shout(new Rect(0f, 330f, sw, 140f), "JUGGERNAUT", 150, SoHudDraw.State, TextAnchor.MiddleCenter, 4f);
            GUI.color = Color.white; GUI.matrix = m;
        }

        // The extract stamp with the 6 s run-out ring.
        void Extract()
        {
            float cx = sw * 0.5f, y = 40f;
            var m = GUI.matrix;
            string t = "EXTRACT ▸ ENTER";
            float w = SoHudDraw.Width(t, 60) + 56f;
            var r = new Rect(cx - w * 0.5f, y, w, 84f);
            float pulse = mis.ExtractLeft < 2f ? 0.5f + 0.5f * Mathf.Sin(Time.time * 14f) : 0f;
            SoHudDraw.Fill(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), SoHudDraw.Ink);
            SoHudDraw.Fill(r, new Color(0.082f, 0.071f, 0.118f, 0.78f));
            SoHudDraw.Outline(r, Color.Lerp(SoHudDraw.Pink, Color.white, pulse), 7f);
            SoHudDraw.InkText(r, t, 60, SoHudDraw.Pink);
            var c = new Vector2(cx, y + 84f + 86f);
            float left = Mathf.Clamp01(mis.ExtractLeft / Mathf.Max(0.1f, mis.ExtractSeconds));
            SoHudDraw.Circle(c, 66f, new Color(0.082f, 0.071f, 0.118f, 0.78f));
            SoHudDraw.Ring(c, 70f, 6f, SoHudDraw.Ink);
            SoHudDraw.Arc(c, 62f, -90f, -90f + 360f * left, 12f, Color.Lerp(SoHudDraw.Pink, Color.white, pulse));
            SoHudDraw.Shout(new Rect(c.x - 40f, c.y - 36f, 80f, 70f), Mathf.CeilToInt(mis.ExtractLeft).ToString(), 66);
            GUI.matrix = m;
        }
    }
}
