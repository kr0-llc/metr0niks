using System.Collections.Generic;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // GDD-D221 (Accepted, kr0 2026-11-30): the boss fight says what dies with the boss. Pure rules of the look, so the EditMode tests read
    // them: which units get a tether (alive, called by a living boss, never a Warden part), how long each burst waits (0.05 s per 10 m from
    // the boss, nearest first), and the toast. Who dies is the sim's (HlEv.BossWipe): only the units the boss called
    // (kr0 2026-11-30); the view never decides it.
    public static class BossWipeLook
    {
        public const float StaggerPer10m = 0.05f, MaxStagger = 0.6f;     // a 120 m ripple still ends inside the 1 s read
        /// Juice: the ripple waits out the boss's collapse (hit-stop 0.08 s, the 0.16 s red glow) so the pops read as their own beat.
        public const float Lead = 0.25f;
        /// Juice: each pop's core is cyan, never the boss's red, and a white flash; a short rising spark shard sells "popped".
        public static readonly Color PopCore = Hardlight.InkKit.Ink.Cyan;
        public const int PopSparks = 10, PopSparksReduced = 4;
        public const float PopSize = 1.3f;   // the cyan shards a third bigger than a plain kill so they read past the boss's debris
        /// Juice: a high tick per pop, climbing the ripple; at most PopVoices per fall so a 24-drone wipe stays a run of ticks, not a wall.
        public const float PopVolume = 0.3f, PopPitch0 = 0.9f, PopPitchStep = 0.08f, PopPitchMax = 1.6f;
        public const int PopVoices = 8;

        /// The pitch of the i-th pop (0 first) in one fall: rising, capped.
        public static float PopPitch(int i) => Mathf.Min(PopPitchMax, PopPitch0 + PopPitchStep * Mathf.Max(0, i));
        public const float TetherWidth = 0.12f, TetherAlpha = 0.55f, TetherAlphaReduced = 0.4f;
        public const int MaxTethers = 24, BurstCount = 14, BurstReduced = 6;
        public static readonly Color Tether = HlPalette.GovGlow;

        /// The tether's top end on the boss: two thirds of its height (the chest), never its feet.
        public const float BossAnchor = 0.66f;

        /// Whether `e` gets a tether: alive, landed, not a Warden part, and its Owner is a living boss in `raid`.
        public static bool Tethered(Raid raid, Enemy e, out Enemy boss)
        {
            boss = null;
            if (raid == null || e == null || !e.Alive || e.Dropping || e.Owner <= 0 || e.Kind == EnemyKind.Part || e.Kind == EnemyKind.Boss) return false;
            foreach (var b in raid.Enemies) if (b.Id == e.Owner) { boss = b; break; }
            return boss != null && boss.Alive && boss.Kind == EnemyKind.Boss;
        }

        /// Every tether now as (unit id, boss id), into `into` (cleared first), at most MaxTethers.
        public static void Tethers(Raid raid, List<(int unit, int boss)> into)
        {
            into.Clear();
            if (raid == null) return;
            foreach (var e in raid.Enemies)
            {
                if (into.Count >= MaxTethers) break;
                if (Tethered(raid, e, out var b)) into.Add((e.Id, b.Id));
            }
        }

        /// Seconds after the boss falls before this unit bursts: nearest first.
        public static float Delay(in HlEvent wipe)
        {
            float dx = wipe.X - wipe.X2, dz = wipe.Z - wipe.Z2;
            return Lead + Mathf.Min(MaxStagger, Mathf.Sqrt(dx * dx + dz * dz) / 10f * StaggerPer10m);
        }

        /// The toast after a boss's fall with n units wiped; null for none.
        /// It names the units (review must-fix 1): the Warden's are its ticks; the Juggernaut's are its drones, its swarms (ticks), or both.
        /// A unit of unknown kind counts as a drone.
        public static string Toast(int n, int ticks, bool warden)
        {
            if (n <= 0) return null;
            if (warden) return n + " OF ITS TICKS DOWN WITH IT";
            if (ticks <= 0) return n + " OF ITS DRONES DOWN WITH IT";
            if (ticks >= n) return n + " OF ITS SWARMS DOWN WITH IT";
            return n + " OF ITS DRONES AND SWARMS DOWN WITH IT";
        }
    }

    // The view: thin red tethers from each called unit to its boss while both live; at BossWipe the tether snaps and the unit bursts in
    // turn; at BossDown one toast. Mounts BossWipeCallout (the banner line). Views only (TDD-D16): reads the Raid and its events, writes nothing.
    public sealed class BossWipeFx : MonoBehaviour
    {
        struct Pending { public float At; public Vector3 Where; }

        HlRunner runner; HlFeel feel;
        Raid bound;
        readonly List<(int unit, int boss)> tethers = new List<(int, int)>(BossWipeLook.MaxTethers);
        readonly List<LineRenderer> lines = new List<LineRenderer>(BossWipeLook.MaxTethers);
        readonly List<Pending> pending = new List<Pending>(BossWipeLook.MaxTethers);
        readonly Dictionary<int, Enemy> byId = new Dictionary<int, Enemy>(64);
        readonly Vector3[] seg = new Vector3[2];
        Material mat;
        int wipedThisFall, popsThisFall, ticksThisFall, lastWiped;
        float clock;

        /// Tests: bursts fired, toasts shown, tethers drawn now.
        public int Bursts { get; private set; }
        /// Tests: pop ticks played this fall (capped at PopVoices) and the last pitch.
        public int PopSounds { get; private set; }
        public float LastPopPitch { get; private set; }
        public int Toasts { get; private set; }
        public int TethersShown { get; private set; }
        public string LastToast { get; private set; }
        public BossWipeCallout Callout { get; private set; }

        public void Init(HlRunner r, HlFeel f)
        {
            runner = r; feel = f;
            if (runner != null) runner.SimEvent += OnRunnerEvent;
            Callout = gameObject.AddComponent<BossWipeCallout>(); Callout.Init(r);
        }

        void OnDestroy()
        {
            if (runner != null) runner.SimEvent -= OnRunnerEvent;
            if (mat != null) { if (Application.isPlaying) Destroy(mat); else DestroyImmediate(mat); }
        }

        void OnRunnerEvent(HlEvent e) => OnSim(e, runner != null ? runner.Raid : null);

        void Rebind(Raid raid) { bound = raid; pending.Clear(); wipedThisFall = 0; popsThisFall = 0; ticksThisFall = 0; lastWiped = 0; }

        public void OnSim(in HlEvent e, Raid raid)
        {
            if (!ReferenceEquals(raid, bound)) Rebind(raid);
            if (e.Type == HlEv.BossWipe)
            {
                if (wipedThisFall == 0 && pending.Count == 0) popsThisFall = 0;   // a new fall: the pitch climb restarts
                wipedThisFall++; lastWiped = e.A;
                pending.Add(new Pending { At = clock + BossWipeLook.Delay(e), Where = new Vector3(e.X, e.Y, e.Z) });
            }
            else if (e.Type == HlEv.EnemyKilled && e.A == lastWiped && lastWiped != 0)
            {
                if ((EnemyKind)e.B == EnemyKind.Tick) ticksThisFall++;   // the wiped unit's own kill follows its BossWipe (B its kind)
                lastWiped = 0;
            }
            else if (e.Type == HlEv.BossDown)
            {
                var s = BossWipeLook.Toast(wipedThisFall, ticksThisFall, WardenOf(raid, e.A));
                if (s != null) { LastToast = s; Toasts++; if (feel != null && feel.Hud != null) feel.Hud.Toast(s); }
                wipedThisFall = 0; ticksThisFall = 0; lastWiped = 0;
            }
        }

        static bool WardenOf(Raid raid, int boss)
        {
            if (raid != null) foreach (var b in raid.Enemies) if (b.Id == boss) return b.W != null;
            return false;
        }

        void LateUpdate()
        {
            if (runner == null) return;
            Tick(Time.deltaTime, runner.Raid, runner.Alpha);
        }

        /// One frame: fire the bursts that are due, then redraw the tethers.
        public void Tick(float dt, Raid raid, float alpha)
        {
            if (!ReferenceEquals(raid, bound)) Rebind(raid);
            clock += dt;
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                if (pending[i].At > clock) continue;
                Pop(pending[i].Where);
                pending.RemoveAt(i);
            }
            DrawTethers(raid, alpha);
        }

        void Pop(Vector3 at)
        {
            Bursts++;
            int i = popsThisFall++;
            if (i < BossWipeLook.PopVoices)
            {
                PopSounds++; LastPopPitch = BossWipeLook.PopPitch(i);
                if (feel != null && feel.Audio != null) feel.Audio.Play(Sfx.Ping, BossWipeLook.PopVolume, LastPopPitch, at);
            }
            if (feel == null || feel.Bursts == null) return;
            bool reduced = FeelSettings.Reduced;
            int n = reduced ? BossWipeLook.BurstReduced : BossWipeLook.BurstCount;
            feel.Bursts.Emit(Burst.Muzzle, at, 1, Vector3.up);                                                          // the white core
            feel.Bursts.Emit(Burst.Kill, at, n, Vector3.up, BossWipeLook.PopSize, BossWipeLook.PopCore);                                 // cyan shards, not the boss's red
            feel.Bursts.Emit(Burst.Sparks, at, reduced ? BossWipeLook.PopSparksReduced : BossWipeLook.PopSparks, Vector3.down);   // dir down: the sparks rise
        }

        void DrawTethers(Raid raid, float alpha)
        {
            BossWipeLook.Tethers(raid, tethers);
            TethersShown = tethers.Count;
            byId.Clear();
            if (tethers.Count > 0) foreach (var e in raid.Enemies) byId[e.Id] = e;
            float a = FeelSettings.Reduced ? BossWipeLook.TetherAlphaReduced : BossWipeLook.TetherAlpha;
            var col = new Color(BossWipeLook.Tether.r, BossWipeLook.Tether.g, BossWipeLook.Tether.b, a);
            for (int i = 0; i < tethers.Count; i++)
            {
                var l = Line(i);
                var u = byId[tethers[i].unit]; var b = byId[tethers[i].boss];
                float k = FixedClock.Dt * alpha;
                seg[0] = new Vector3(u.X + u.Vx * k, u.CentreY + u.Vy * k, u.Z + u.Vz * k);
                seg[1] = new Vector3(b.X + b.Vx * k, b.Y + b.H * BossWipeLook.BossAnchor, b.Z + b.Vz * k);
                l.SetPositions(seg);
                l.startColor = l.endColor = col;
                l.enabled = true;
            }
            for (int i = tethers.Count; i < lines.Count; i++) lines[i].enabled = false;
        }

        LineRenderer Line(int i)
        {
            while (lines.Count <= i)
            {
                if (mat == null) mat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "boss tether" };
                var l = new GameObject("boss tether").AddComponent<LineRenderer>(); l.transform.SetParent(transform, false);
                l.sharedMaterial = mat; l.useWorldSpace = true; l.positionCount = 2; l.widthMultiplier = BossWipeLook.TetherWidth;
                l.shadowCastingMode = ShadowCastingMode.Off; l.receiveShadows = false; l.enabled = false;
                lines.Add(l);
            }
            return lines[i];
        }
    }
}
