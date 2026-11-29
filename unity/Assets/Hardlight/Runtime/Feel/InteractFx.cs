using PInk = Hardlight.InkKit.Ink;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.Feel
{
    // GDD-D207 (4, 5) slice S5: the shared beats of every E-hold (relay splice, vault breach, Uplink hack). Views only (TDD-D16): it polls
    // Raid.Relays, Raid.Vaults, Raid.TerminalHoldBy / TerminalHold and the splice and breach counters, and listens to HlEv.Activated; the sim
    // never waits on it. RelayFx and VaultFx keep their own prompts, rings, bursts and shake (inside the caps below); this adds what all three
    // share: a click each quarter of the local pilot's fill, and on completion a 0.08 s flash, the stamp (SPLICED, CRACKED, HACKED) and the
    // lock-in clunk, plus the 1.5 degree lens punch on a splice (the breach's comes from VaultFx at the same number; the hack's from FeelCues).
    // Reduced effects: no flash, the punch halved (FeelSettings.Punch), the stamp still shows. Automated runs are muted by HlAudio's gate.

    /// Pure numbers and words behind the interact beats; the EditMode tests read them.
    public static class InteractFeel
    {
        public const float KeycapPop = 0.12f, PopScale = 1.18f;      // the keycap pops when the prompt first names an object
        public const float Flash = 0.08f, FlashAlpha = 0.22f;         // the completion flash: short, faint, never a strobe
        public const float LensPunch = 1.5f;                          // degrees (FeelSettings.Punch halves it in reduced effects)
        public const float DoneShake = 0.3f;                          // the completion's shake cap (trauma); a far splice falls off below it
        public const float StampLife = 0.9f, StampIn = 0.06f, StampOut = 0.3f, StampScale = 1.35f;
        public const float FacingDeg = 70f, SideAlpha = 0.6f, DimRingMul = 2f, DimAlpha = 0.25f;   // prompt brightness and the dim ring (juicer)
        public const string Spliced = "SPLICED", Cracked = "CRACKED", Hacked = "HACKED";

        /// The stamp for a completed hold of a kind (Raid.HoldRelay, HoldVault, HoldTerminal); null for none.
        public static string Stamp(int kind) => kind == Raid.HoldRelay ? Spliced : kind == Raid.HoldVault ? Cracked : kind == Raid.HoldTerminal ? Hacked : null;

        /// The keycap's scale at age seconds after the prompt first named an object: one 0.12 s pop, none in reduced effects.
        public static float PopScaleAt(float age, bool reduced)
            => reduced || age < 0f || age >= KeycapPop ? 1f : 1f + (PopScale - 1f) * Mathf.Sin(Mathf.PI * age / KeycapPop);

        /// How many quarter marks (25, 50, 75%) a fill crossed going up from prev to now; 100% is the completion's beat, not a click.
        public static int QuartersCrossed(float prev, float now)
        {
            int a = Mathf.Clamp(Mathf.FloorToInt(prev * 4f + 1e-4f), 0, 3), b = Mathf.Clamp(Mathf.FloorToInt(now * 4f + 1e-4f), 0, 3);
            return b > a ? b - a : 0;
        }

        /// The quarter click's pitch rises with the fill (the rising tone's steps).
        public static float ClickPitch(float fill) => 1f + 0.5f * Mathf.Clamp01(fill);

        /// The completion's shake, never over DoneShake.
        public static float Shake(float trauma) => Mathf.Min(DoneShake, Mathf.Max(0f, trauma));

        /// The flash's alpha at age (0 after Flash; none in reduced effects).
        public static float FlashAt(float age, bool reduced) => reduced || age < 0f || age >= Flash ? 0f : FlashAlpha * (1f - age / Flash);

        /// The stamp's alpha at age: in over StampIn, held, out over StampOut.
        public static float StampAlpha(float age)
        {
            if (age < 0f || age >= StampLife) return 0f;
            if (age < StampIn) return age / StampIn;
            float outAt = StampLife - StampOut;
            return age > outAt ? 1f - (age - outAt) / StampOut : 1f;
        }

        /// The stamp's scale: it slams in from StampScale to 1 over StampIn.
        public static float StampScaleAt(float age) => age < 0f || age >= StampIn ? 1f : Mathf.Lerp(StampScale, 1f, age / StampIn);

        /// The prompt's brightness by the object's angle off the camera's forward (GDD-D207 (4): brighter in front of the camera).
        public static float PromptAlpha(float angleDeg) => angleDeg <= FacingDeg ? 1f : SideAlpha;

        /// The dim ring shows on an object outside its reach but within DimRingMul x its reach in plan.
        public static bool DimRing(float planDist, float reach, bool inReach) => !inReach && planDist <= reach * DimRingMul;

        /// The prompt's brightness for an object at `at` seen from a camera (no camera: full).
        public static float PromptAlphaAt(Camera cam, Vector3 at)
            => cam == null ? 1f : PromptAlpha(Vector3.Angle(cam.transform.forward, at - cam.transform.position));

        /// The relay whose dim ring shows for a mech: the nearest unspliced one outside its reach but within DimRingMul x its reach in plan (and its
        /// height band), before the activation; -1 none. The prompt (in reach) wins over it.
        public static int DimRelay(Raid raid, Mech m)
        {
            if (raid == null || m == null || m.Dead || m.InMap || raid.State != RaidState.Playing || raid.Phase >= ExtractPhase.Boss) return -1;
            int best = -1; float bd = float.MaxValue; var rs = raid.Relays;
            for (int i = 0; i < rs.Count; i++)
            {
                var g = rs[i]; if (g.Spliced || Mathf.Abs(m.Y - g.Floor) > RelayTune.ReachDy) continue;
                float d = Plan(m.X, m.Z, g.X, g.Z);
                if (d < bd && DimRing(d, RelayTune.Reach, raid.InRelayReach(m, g))) { bd = d; best = i; }
            }
            return best;
        }

        /// The vault whose dim ring shows for a mech: the nearest shut door outside its reach but within DimRingMul x its reach, doors unsealed; -1 none.
        public static int DimVault(Raid raid, Mech m)
        {
            if (raid == null || m == null || m.Dead || m.InMap || raid.State != RaidState.Playing || raid.VaultsSealed) return -1;
            int best = -1; float bd = float.MaxValue; var vs = raid.Vaults;
            for (int i = 0; i < vs.Count; i++)
            {
                var v = vs[i]; if (v.Cracked || Mathf.Abs(m.Y - v.Floor) > VaultTune.ReachDy) continue;
                float d = Plan(m.X, m.Z, v.X, v.Z);
                if (d < bd && DimRing(d, VaultTune.Reach, raid.InVaultReach(m, v))) { bd = d; best = i; }
            }
            return best;
        }

        /// The terminal's dim ring: the approach, unlocked, the mech outside its reach but within DimRingMul x it in plan.
        public static bool DimTerminal(Raid raid, Mech m)
            => raid != null && m != null && !m.Dead && raid.Phase == ExtractPhase.Approach && !raid.RelaysLocked
               && DimRing(Plan(m.X, m.Z, raid.ExtractX, raid.ExtractZ), HlTune.TerminalReach, raid.InReach(m));

        /// The one dim ring on screen (they all sit round the crosshair): none while the hold would take something (the prompt shows);
        /// else the nearest in plan of the dim relay, vault and terminal. HoldNone when none.
        public static int DimKind(Raid raid, Mech m, out int idx)
        {
            idx = -1;
            if (raid == null || m == null || m.Dead || raid.HoldPick(m.Idx, out _) != Raid.HoldNone) return Raid.HoldNone;
            int kind = Raid.HoldNone; float bd = float.MaxValue;
            int ri = DimRelay(raid, m); if (ri >= 0) { var g = raid.Relays[ri]; float d = Plan(m.X, m.Z, g.X, g.Z); if (d < bd) { bd = d; kind = Raid.HoldRelay; idx = ri; } }
            int vi = DimVault(raid, m); if (vi >= 0) { var v = raid.Vaults[vi]; float d = Plan(m.X, m.Z, v.X, v.Z); if (d < bd) { bd = d; kind = Raid.HoldVault; idx = vi; } }
            if (DimTerminal(raid, m)) { float d = Plan(m.X, m.Z, raid.ExtractX, raid.ExtractZ); if (d < bd) { kind = Raid.HoldTerminal; idx = 0; } }
            return kind;
        }

        static float Plan(float ax, float az, float bx, float bz) => Mathf.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

        /// The local pilot's live fill (0..1) of what it holds now, and the kind; HoldNone when it holds nothing.
        public static int LocalFill(Raid raid, int local, out float fill)
        {
            fill = 0f;
            if (raid == null || local < 0) return Raid.HoldNone;
            if (raid.TerminalHoldBy == local) { fill = raid.TerminalHold; return Raid.HoldTerminal; }
            var rs = raid.Relays; for (int i = 0; i < rs.Count; i++) if (!rs[i].Spliced && rs[i].HoldBy == local) { fill = rs[i].Hold; return Raid.HoldRelay; }
            var vs = raid.Vaults; for (int i = 0; i < vs.Count; i++) if (!vs[i].Cracked && vs[i].HoldBy == local) { fill = vs[i].Hold; return Raid.HoldVault; }
            return Raid.HoldNone;
        }
    }

    /// The shared interact beats (GDD-D207 (5)). Added by VaultFx.Init next to it on the runner.
    public sealed class InteractFx : MonoBehaviour
    {
        static readonly Color Amber = HlPalette.Hex("ffb02e");
        HlRunner runner; HlFeel feel; Raid seen;
        Canvas canvas; Text stamp; Image flash;
        int lastSplice = -1, lastBreach = -1, lastTick = -1, holdKind; float holdFill;
        float stampAge = -1f, flashAge = -1f;

        /// The stamps shown so far (tests and the verifier read it) and the last one's words.
        public int Stamps { get; private set; }
        public string LastStamp { get; private set; }
        public int Clicks { get; private set; }

        public void Init(HlRunner r)
        {
            runner = r; feel = r != null ? r.FeelLayer : null;
            if (runner != null) { runner.SimEvent -= OnSim; runner.SimEvent += OnSim; }
        }

        void OnEnable() { if (runner != null) { runner.SimEvent -= OnSim; runner.SimEvent += OnSim; } }
        void OnDisable() { if (runner != null) runner.SimEvent -= OnSim; }

        void OnSim(HlEvent e)
        {
            if (e.Type == HlEv.Activated && runner != null && e.A == runner.LocalIdx) Done(Raid.HoldTerminal, null, false);   // FeelCues' Activated cue already punches and flashes
        }

        void Take(Raid raid) { seen = raid; lastSplice = raid != null ? raid.LastSpliceTick : -1; lastBreach = raid != null ? raid.LastBreachTick : -1; holdKind = Raid.HoldNone; holdFill = 0f; }

        void Update()
        {
            var raid = runner != null ? runner.Raid : null;
            if (!ReferenceEquals(raid, seen)) Take(raid);
            float dt = Time.unscaledDeltaTime;
            TickHud(dt);
            if (raid == null) return;
            if (feel == null) feel = runner.FeelLayer;
            if (raid.Tick - lastTick > VaultFeel.JumpTicks) Take(raid);   // a rejoin's fast-forward: no late beats
            lastTick = raid.Tick;
            int local = runner.LocalIdx;
            // the quarter clicks on the local pilot's own fill
            int kind = InteractFeel.LocalFill(raid, local, out float fill);
            if (kind != Raid.HoldNone && kind == holdKind)
            {
                int n = InteractFeel.QuartersCrossed(holdFill, fill);
                if (n > 0) { Clicks += n; if (feel != null) feel.Audio.Play(Sfx.UiClick, 0.5f, InteractFeel.ClickPitch(fill), null); }
            }
            holdKind = kind; holdFill = fill;
            // completions by the local pilot
            if (raid.LastSpliceTick != lastSplice)
            {
                lastSplice = raid.LastSpliceTick;
                int ri = raid.LastSpliceRelay;
                if (ri >= 0 && ri < raid.Relays.Count && raid.Relays[ri].SplicedBy == local && !raid.Relays[ri].Cut)
                {
                    var g = raid.Relays[ri];
                    Done(Raid.HoldRelay, new Vector3(g.X, g.BoxY, g.Z), true);
                }
            }
            if (raid.LastBreachTick != lastBreach)
            {
                lastBreach = raid.LastBreachTick;
                int vi = raid.LastBreachVault;
                if (vi >= 0 && vi < raid.Vaults.Count && raid.LastBreachBy == local) { var v = raid.Vaults[vi]; Done(Raid.HoldVault, new Vector3(v.X, v.DoorY, v.Z), false); }   // VaultFx punches and shakes
            }
        }

        // The completion: the stamp, the flash, the clunk; punch only where no other layer does.
        void Done(int kind, Vector3? at, bool punch)
        {
            string words = InteractFeel.Stamp(kind);
            if (words == null) return;
            Stamps++; LastStamp = words;
            Build();
            stamp.text = words; stamp.color = kind == Raid.HoldRelay ? PInk.Cyan : kind == Raid.HoldVault ? Amber : PInk.Pink;
            stampAge = 0f; flashAge = 0f;
            if (feel != null)
            {
                feel.Audio.Play(Sfx.Clang, 0.55f, 0.62f, at);   // the lock-in clunk: a low, heavy latch
                if (punch) feel.CameraFx.Punch(FeelSettings.Punch(InteractFeel.LensPunch));
            }
        }

        void Build()
        {
            if (canvas != null) return;
            canvas = HlUi.Canvas("HlInteract", 26); canvas.transform.SetParent(transform, false);
            var gr = canvas.GetComponent<GraphicRaycaster>(); if (gr != null) gr.enabled = false;
            flash = HlUi.Img(canvas.transform, "Flash", null, new Color(1f, 1f, 1f, 0f), Vector2.zero, new Vector2(4000, 4000), new Vector2(0.5f, 0.5f));
            flash.raycastTarget = false;
            stamp = HlUi.Label(canvas.transform, "", 72, PInk.Cyan, new Vector2(0, -150), new Vector2(900, 96), TextAnchor.MiddleCenter, true, 4f);
            stamp.horizontalOverflow = HorizontalWrapMode.Overflow;
            stamp.gameObject.SetActive(false);
        }

        void TickHud(float dt)
        {
            if (canvas == null) return;
            bool reduced = FeelSettings.Reduced;
            if (flashAge >= 0f) { flashAge += dt; var c = flash.color; c.a = InteractFeel.FlashAt(flashAge, reduced); flash.color = c; if (flashAge >= InteractFeel.Flash) flashAge = -1f; }
            if (stampAge >= 0f)
            {
                stampAge += dt;
                float a = InteractFeel.StampAlpha(stampAge);
                stamp.gameObject.SetActive(a > 0f);
                var c = stamp.color; c.a = a; stamp.color = c;
                stamp.rectTransform.localScale = Vector3.one * (reduced ? 1f : InteractFeel.StampScaleAt(stampAge));
                if (stampAge >= InteractFeel.StampLife) stampAge = -1f;
            }
        }
    }
}
