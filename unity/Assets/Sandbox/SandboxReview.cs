using System.Collections.Generic;
using System.Globalization;
using Hardlight.Lab;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using Metr0niks.Feedback;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Metr0niks.Sandbox
{
    // The Review tab (plan 2026-12-09-sandbox-redesign, slice 3, goal G3): review every mob and its animations under the look the raid really draws.
    // A specimen is the game's own view class (Breaker + TripoRig, EnemyView and its roster views, the Warden rig) on a pedestal in the running raid,
    // posed by LabAnim (clips are named sim states, or the Juggernaut's skinned clips picked from them). Live drops one real unit with the game's own
    // entry point (LabSpawner, Raid.SpawnAt) with combat on, and Possess drives it. The Sandbox holds no rule: this only reads and calls those.
    public sealed class SandboxReview
    {
        public sealed class Entry
        {
            public string Name; public LabAnim.RigKind Rig; public bool Elite; public LabUnit? Unit;   // Unit: the Lab spawn kind (null: the Breaker, which is the player's mech)
            public bool Procedural => Rig != LabAnim.RigKind.Juggernaut;
        }

        public const float AheadM = 25f, CompareGapM = 8f;
        public static readonly float[] Speeds = { 0.25f, 0.5f, 1f, 1.5f, 2f };

        // Every LabUnit, in the spawn list's order, then the Breaker.
        public static List<Entry> Entries()
        {
            var l = new List<Entry>();
            foreach (var u in LabSpawner.Units) l.Add(new Entry { Name = LabSpawner.Name(u), Unit = u, Rig = RigOf(u), Elite = u == LabUnit.EliteWalker });
            l.Add(new Entry { Name = "Breaker (the mech)", Rig = LabAnim.RigKind.Mech });
            return l;
        }

        public static LabAnim.RigKind RigOf(LabUnit u)
        {
            switch (u)
            {
                case LabUnit.Drone: return LabAnim.RigKind.Drone;
                case LabUnit.Sniper: return LabAnim.RigKind.Sniper;
                case LabUnit.Tick: return LabAnim.RigKind.Tick;
                case LabUnit.Bulwark: return LabAnim.RigKind.Bulwark;
                case LabUnit.Juggernaut: return LabAnim.RigKind.Juggernaut;
                case LabUnit.Warden: return LabAnim.RigKind.Warden;
                default: return LabAnim.RigKind.Walker;
            }
        }

        /// Where B stands beside A: CompareGapM to the right of the way the mech faces (yaw in radians, the sim's Aim), so the pair reads side by side from the mech.
        public static Vector3 CompareOffset(float yawRad, float gap = CompareGapM) => new Vector3(Mathf.Cos(yawRad), 0f, -Mathf.Sin(yawRad)) * gap;

        public static string TimeText(float t, float len) => t.ToString("0.00", CultureInfo.InvariantCulture) + " / " + len.ToString("0.00", CultureInfo.InvariantCulture) + " s";

        /// The F2 report's review block: what is on show (a plain string the feedback JSON carries; see SandboxFeedback).
        public static void WriteContext(FeedbackJson j, string unit, bool elite, string clip, float time, float speed, float turn, string look, bool live, string compareUnit)
        {
            j.Key("review").Obj().Prop("unit", unit).Prop("elite", elite).Prop("clip", clip ?? "").Prop("time", time, 2).Prop("speed", speed, 2).Prop("turn", turn, 0)
             .Prop("look", look ?? "").Prop("live", live).Prop("compare", compareUnit ?? "").EndObj();
        }

        // ---- state
        readonly HlRunner runner; readonly LabPossess possess; readonly System.Action<bool> setCombat; readonly System.Action<string> say;
        readonly LabSpawner spawner = new LabSpawner { Count = 1, Distance = AheadM, Place = LabSpawner.Where.Ahead };
        readonly List<Entry> entries = Entries();
        readonly LabAnim a = new LabAnim(), b = new LabAnim();
        int pick = -1, pickB = -1; bool live, wasActive, hasB, needPlace; ShowroomCamera orbit; Raid raid; 
        Material pedestalMat;

        public SandboxReview(HlRunner runner, LabPossess possess, System.Action<bool> setCombat, System.Action<string> say)
        { this.runner = runner; this.possess = possess; this.setCombat = setCombat; this.say = say; }

        public bool Live => live;
        /// The orbit camera has the runner's camera (the Sandbox leaves the free-cam hand-off alone while it does).
        public bool Orbiting => wasActive && !live && a.Spawned && !(possess != null && possess.Active);
        public bool HasSpecimen => pick >= 0 && a.Spawned;

        /// The F2 report's block (null when Review is not showing anything).
        public bool Describe(out string unit, out bool elite, out string clip, out float time, out float speed, out float turn, out string compare)
        {
            unit = clip = compare = ""; elite = false; time = speed = turn = 0f;
            if (pick < 0 || !wasActive) return false;
            var e = entries[pick]; unit = e.Name; elite = e.Elite;
            if (live) { clip = "live"; return true; }
            if (a.Spawned) { clip = a.CurrentClip.Name; time = a.ClipTime; speed = a.Speed; turn = a.Turn; }
            if (hasB && pickB >= 0) compare = entries[pickB].Name;
            return true;
        }

        // ---- frame (called from SandboxApp.Update with the tab state)
        public void Frame(bool active, Raid current, bool textFocused, float panelRight = 396f, float topBottom = 74f, float stripH = 30f)
        {
            frameActive = active; uiPanelRight = panelRight; uiTop = topBottom; uiStrip = stripH;
            if (current != raid) { raid = current; Despawn(); live = false; needPlace = true; }   // a restart built a new raid: the old pedestals are gone with it
            if (!active && a.Spawned) Despawn();   // never leave a specimen standing while the tab is not driving (free camera, Esc card, Watch)
            if (active && (!wasActive || needPlace) && pick >= 0 && !live && raid != null) { Place(); needPlace = false; }
            if (!active && wasActive) { Despawn(); ReleaseCamera(); }   // a live unit stays: close the panel (F6) to fight it
            wasActive = active;
            if (!active || raid == null) return;
            bool orbiting = Orbiting;
            if (orbiting) TakeCamera(textFocused); else if (orbit != null && orbit.enabled) ReleaseCamera();
            if (a.Spawned)
            {
                float dt = Time.unscaledDeltaTime;
                if (hasB && b.Spawned)
                {
                    b.Speed = a.Speed; b.Loop = a.Loop; b.Turn = a.Turn;
                    if (a.Playing) { if (!b.Playing) b.Play(); }
                    else b.Hold(Mathf.Min(a.ClipTime, Mathf.Max(0f, b.CurrentClip.Length - 0.002f)));
                    b.Tick(dt);
                }
                a.Tick(dt);
            }
        }

        float uiPanelRight = 396f, uiTop = 74f, uiStrip = 30f;   // IMGUI units (the panel, top bar and key strip are drawn under LabUi's scale)

        /// <summary>True when the pointer (GUI pixels, y down) is over the panel, the top bar or the key strip. The bounds are in IMGUI units; k is LabUi.Scale(screenHeight).</summary>
        public static bool OverUi(float gx, float gy, float screenH, float k, float panelRight, float topBottom, float stripH)
            => gx < panelRight * k || gy < topBottom * k || gy > screenH - stripH * k;

        void TakeCamera(bool textFocused)
        {
            var cam = runner.Cam != null ? runner.Cam : Camera.main; if (cam == null) return;
            if (orbit == null) orbit = cam.gameObject.GetComponent<ShowroomCamera>() ?? cam.gameObject.AddComponent<ShowroomCamera>();
            if (!orbit.enabled || !runner.CameraFree) { runner.CameraFree = true; orbit.enabled = true; Focus(); }
            var mo = Mouse.current; var p = mo != null ? mo.position.ReadValue() : Vector2.zero;
            float gx = p.x, gy = Screen.height - p.y;
            orbit.PointerOverUi = OverUi(gx, gy, Screen.height, LabUi.Scale(Screen.height), uiPanelRight, uiTop, uiStrip);   // the panel, the top bar and the key strip
            orbit.KeysBlocked = textFocused;
        }

        void ReleaseCamera()
        {
            if (orbit != null && orbit.enabled) orbit.enabled = false;
            if (runner != null && runner.CameraFree && !(possess != null && possess.Active))
            {
                runner.CameraFree = false;
                if (runner.Raid != null) { var m = runner.Raid.Mechs[0]; runner.Chase.Yaw = m.Aim * Mathf.Rad2Deg; runner.Chase.Pitch = ChaseCamera.RestPitch; }
            }
        }

        void Focus()
        {
            if (orbit == null || !a.Spawned) return;
            var p = a.Root.transform.position; float h = FocusHeight(entries[pick]);
            var c = hasB && b.Spawned ? (p + b.Root.transform.position) * 0.5f : p;
            orbit.SetFocus(c + Vector3.up * h * 0.5f, Mathf.Max(14f, h * 3.2f) + (hasB ? CompareGapM : 0f));
            orbit.MaxDistance = 220f;
        }

        static float FocusHeight(Entry e)
        {
            switch (e.Rig)
            {
                case LabAnim.RigKind.Juggernaut: return HlRoster.BossHeight;
                case LabAnim.RigKind.Warden: return 18f;
                case LabAnim.RigKind.Mech: return 12f;
                case LabAnim.RigKind.Bulwark: return HlRoster.BulwarkHeight;
                case LabAnim.RigKind.Sniper: return HlRoster.SniperHeight;
                case LabAnim.RigKind.Tick: return HlRoster.TickHeight * 2f;
                case LabAnim.RigKind.Drone: return 4f;
                default: return HlTune.WalkerHeight * (e.Elite ? HlTune.EliteSize : 1f);
            }
        }

        // ---- specimens
        void Despawn() { a.Despawn(); b.Despawn(); }

        bool frameActive;   // the last Frame said the tab drives the world (not the free camera, Esc card or Watch)

        void Place()
        {
            Despawn();
            if (raid == null || pick < 0) return;
            if (!frameActive) { say("Close the free camera first: the Review tab needs the mech camera"); return; }
            var cam = runner.Cam != null ? runner.Cam : Camera.main; if (cam == null) return;
            var m = raid.Mechs[0];
            var at = new Vector3(m.X + Mathf.Sin(m.Aim) * AheadM, 0f, m.Z + Mathf.Cos(m.Aim) * AheadM);
            Setup(a, entries[pick]); a.Spawn(raid, at, cam);
            if (hasB && pickB >= 0)
            {
                Setup(b, entries[pickB]);
                b.ClipIndex = Mathf.Min(a.ClipIndex, b.Clips.Length - 1);
                b.Spawn(raid, at + CompareOffset(m.Aim), cam);
            }
            if (orbit != null && orbit.enabled) Focus();
        }

        void Setup(LabAnim r, Entry e)
        {
            r.Kind = e.Rig; r.Elite = e.Elite;
            if (pedestalMat == null) { var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"); if (sh != null) { pedestalMat = new Material(sh) { color = new Color(0.16f, 0.17f, 0.2f) }; } }
            r.PedestalMat = pedestalMat;
        }

        void Choose(int i)
        {
            pick = i; live = false;
            a.ClipIndex = 0; a.Speed = a.Speed > 0f ? a.Speed : 1f;
            setCombat(false);
            Place();
            say("Review: " + entries[i].Name + " on a pedestal " + AheadM.ToString("0") + " m ahead, combat frozen. Drag to orbit, wheel to zoom, F refocuses.");
        }

        void GoLive()
        {
            if (pick < 0 || entries[pick].Unit == null || raid == null) return;
            Despawn(); ReleaseCamera();
            live = true;
            spawner.Clear(raid);
            int n = spawner.Spawn(raid, entries[pick].Unit.Value, LabSpawner.Where.Ahead);
            if (n > 0 && entries[pick].Unit.Value == LabUnit.Warden) runner.RefreshMechViews();
            setCombat(true);
            say(n == 0 ? "Nothing spawned (no standable point ahead)" : "LIVE: one " + entries[pick].Name + " in front of the mech, combat running. P possesses it.");
        }

        void BackToSpecimen() { if (raid != null) spawner.Clear(raid); live = false; setCombat(false); Place(); say("Back to the specimen, combat frozen"); }

        // ---- IMGUI (inside the Sandbox's left panel)
        public void Draw()
        {
            DrawBody();
            GUILayout.Space(8f);
            // the raw look state is a reference, not the first thing to read: a fold at the bottom
            if (LabUi.Btn((detailsOpen ? "- " : "+ ") + "Details (the look this review runs under)", LabUi.Heading)) detailsOpen = !detailsOpen;
            if (detailsOpen) GUILayout.Label("The game's own views under the raid's real look:\n" + SafeLook(), LabUi.Small, LabUi.Fit);
        }

        bool detailsOpen;

        void DrawBody()
        {
            GUILayout.Label("REVIEW: MOBS AND ANIMATIONS", LabUi.Heading);
            GUILayout.Label("Pick a unit: it stands on a pedestal " + AheadM.ToString("0") + " m ahead, combat frozen. Drag to orbit, wheel to zoom.", LabUi.Small, LabUi.Fit);
            for (int i = 0; i < entries.Count; i += 2)
            {
                GUILayout.BeginHorizontal();
                for (int j = i; j < i + 2 && j < entries.Count; j++)
                    if (LabUi.Select(pick == j, entries[j].Name)) Choose(j);
                GUILayout.EndHorizontal();
            }
            if (pick < 0) { GUILayout.Label("Nothing picked yet.", LabUi.Small, LabUi.Fit); return; }
            var e = entries[pick];
            if (live) { DrawLive(e); return; }
            if (!a.Spawned) { GUILayout.Label(frameActive ? "No raid to stand on (restart the mission)." : "Close the free camera first (F4 or the Play tab box): the specimen stands up when the mech camera is back.", LabUi.Small, LabUi.Fit); return; }

            GUILayout.Label((e.Procedural ? "<color=#ffb36a>PROCEDURAL</color>: " : "<color=#8af28c>CLIPS</color>: ") + LabAnim.SourceOf(e.Rig), LabUi.Small, LabUi.Fit);
            GUILayout.Label("CLIPS", LabUi.Heading);
            var clips = a.Clips;
            for (int i = 0; i < clips.Length; i++)
                if (LabUi.Select(a.ClipIndex == i, clips[i].Name + (clips[i].Exact ? "" : "  ~"))) { a.ClipIndex = i; a.ClipTime = 0; a.Play(); }
            GUILayout.Label("~ = part of the motion (a gait, a smoothed tell) runs on the view's own clock, so a held frame is close, not exact.", LabUi.Small, LabUi.Fit);

            DrawTransport();
            DrawCompare();
            if (e.Unit != null)
            {
                GUILayout.Label("LIVE", LabUi.Heading);
                if (LabUi.Btn("Live: one real " + e.Name + ", combat on", GUILayout.Height(30))) GoLive();
            }
            else GUILayout.Label("The Breaker is your own mech: Live is not offered (it is the pilot).", LabUi.Small, LabUi.Fit);
            if (LabUi.Btn("Refocus the camera (F)")) { if (orbit != null) { orbit.Refocus(); Focus(); } }
            if (orbit != null && orbit.enabled) orbit.AutoRotate = LabUi.Check(orbit.AutoRotate, "Auto-rotate");
        }

        void DrawTransport()
        {
            GUILayout.Label("TRANSPORT  " + TimeText(a.ClipTime, a.CurrentClip.Length), LabUi.Heading);
            GUILayout.BeginHorizontal();
            if (LabUi.Btn(a.Playing ? "Pause" : "Play", GUILayout.Height(28))) { if (a.Playing) a.Hold(a.ClipTime); else a.Play(); }
            if (LabUi.Btn("< Step", GUILayout.Height(28))) a.Step(-1);
            if (LabUi.Btn("Step >", GUILayout.Height(28))) a.Step(1);
            if (LabUi.Btn("Restart", GUILayout.Height(28))) { a.Hold(0f); a.Play(); }
            GUILayout.EndHorizontal();
            float len = a.CurrentClip.Length;
            float t = GUILayout.HorizontalSlider(a.ClipTime, 0f, len);
            if (!Mathf.Approximately(t, a.ClipTime)) a.Hold(t);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Speed", GUILayout.Width(46));
            foreach (var sp in Speeds) if (LabUi.Select(Mathf.Approximately(a.Speed, sp), sp.ToString("0.##", CultureInfo.InvariantCulture) + "x")) a.Speed = sp;
            GUILayout.EndHorizontal();
            a.Loop = LabUi.Check(a.Loop, "Loop");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Turn " + a.Turn.ToString("0") + " deg", GUILayout.Width(92));
            a.Turn = GUILayout.HorizontalSlider(a.Turn, -180f, 360f);
            GUILayout.EndHorizontal();
        }

        void DrawCompare()
        {
            GUILayout.Label("COMPARE (B stands " + CompareGapM.ToString("0") + " m to the right)", LabUi.Heading);
            bool on = LabUi.Check(hasB, "Show a second specimen B");
            if (on != hasB) { hasB = on; if (hasB && pickB < 0) pickB = pick; Place(); }
            if (!hasB) return;
            for (int i = 0; i < entries.Count; i += 2)
            {
                GUILayout.BeginHorizontal();
                for (int j = i; j < i + 2 && j < entries.Count; j++)
                    if (LabUi.Select(pickB == j, "B: " + entries[j].Name)) { pickB = j; Place(); }
                GUILayout.EndHorizontal();
            }
            GUILayout.Label("B follows A's transport (play, hold, speed, turn) and plays the clip of the same number.", LabUi.Small, LabUi.Fit);
        }

        void DrawLive(Entry e)
        {
            GUILayout.Label("LIVE: a real " + e.Name + ", combat running", LabUi.Heading);
            GUILayout.Label("One unit spawned with the game's own spawn, " + AheadM.ToString("0") + " m ahead. Your mech is held still while the panel is open; close it (F6) to fight, or possess the unit and drive its real attacks.", LabUi.Small, LabUi.Fit);
            var pb = possess != null ? possess.Body : null;
            if (pb != null)
            {
                GUILayout.Label("Driving the " + LabPossess.KindName(pb).ToLowerInvariant() + $" · armour {pb.Hp:0} / {pb.MaxHp:0}", LabUi.Small, LabUi.Fit);
                if (LabUi.Btn("Back to the mech (P)", GUILayout.Height(30))) possess.End("Back in your mech");
            }
            else if (LabUi.Btn("Possess it (P)", GUILayout.Height(30))) possess.TryPossess();
            if (LabUi.Btn("Respawn it", GUILayout.Height(28))) GoLive();
            if (LabUi.Btn("Back to the specimen (frozen)", GUILayout.Height(28))) BackToSpecimen();
        }

        static string SafeLook() { try { return LookProfile.Describe(); } catch (System.Exception) { return "look unknown"; } }
        public static string LookText() => SafeLook();

        public void Dispose() { Despawn(); ReleaseCamera(); if (pedestalMat != null) Object.Destroy(pedestalMat); }
    }
}
