using System.Collections.Generic;
using Hardlight.InkKit;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // The stun (GDD-D159; GDD "Combo, stagger and Tandem"): a Perfect staggers the enemy it hits, and a pile-bunker Perfect stuns it 1.5 s.
    // HlEv.Stagger (A the enemy, B the pilot, V the stun length just set) is the onset; the enemy's live Stag is how long is left. Pure, so
    // the EditMode tests read it. The numbers are view-only: the sim never waits for any of this (TDD-D16).
    public static class StunCues
    {
        /// A stun this long or longer is a pile Perfect (1.5 s) or a Tandem (2.5 s): the big halo, the loud crackle, the lens beat.
        public const float BigAt = HlTune.PileStun - 0.001f;
        /// The held beat of a big stun that connects: the five-frame Feel cap (TandemCues.HitStop). The Perfect's own 0.08 s hold is
        /// already running in that tick, so HlFeel's max() makes this one hold on the stunned enemy, not a second hold.
        public const float Hold = 5f / 60f;
        /// Extra FOV degrees in, on top of the Perfect's -6: -7.5 in all, still under the Tandem's -8 (the loudest beat stays the Tandem's).
        public const float Punch = -1.5f;
        public const int SparksBig = 5, SparksSmall = 3, SparksReduced = 2;
        public const float SpinBig = 6.5f, SpinSmall = 5f, SpinReduced = 2f;     // radians per second round the head
        public const float FadeIn = 0.05f, FadeOut = 0.2f, Pop = 0.12f;          // the halo is full size 0.12 s after the hit, shrinks away over the last 0.2 s
        public const float Reroll = 0.07f;                                        // the bolts change shape this often (shape, never brightness: no strobe)
        public const int MaxSlots = 12;                                           // halos at once; a 13th stun takes the oldest slot
        public const float CrackleGap = 0.06f;                                    // a pile Perfect stunning three cops is one crackle
        public const int BurstBig = 16, BurstSmall = 8;

        /// A big stun: V at least the pile's stun, or any Perfect stun from a pile-bunker pilot (the Juggernaut keeps 1 s: still a pile Perfect).
        /// V 0 is the Warden's leg-break stagger: never big from here (its own collapse feel is WardenFx's).
        public static bool Big(float v, bool pileHeavy) => v >= BigAt || (pileHeavy && v > 0f);

        /// Whether the pilot who staggered is on a pile bunker (null raid or no pilot: false).
        public static bool PileOf(Raid raid, int pilot) =>
            raid != null && pilot >= 0 && pilot < raid.Mechs.Count && raid.Mechs[pilot].Stats.Heavy == HeavyKind.Pile;

        /// The table's cue for one stagger: a spark pop at the head, plus the held beat and a little punch when it is big. Sound is StunFx's own
        /// crackle (not an Sfx: the cue table holds 127 of the RateGate's 128 slots), so Sound is None here.
        public static Cue For(in HlEvent e, bool pileHeavy)
        {
            bool big = Big(e.V, pileHeavy);
            return new Cue { Sound = Sfx.None, Burst = Burst.Sparks, Count = big ? BurstBig : BurstSmall, HitStop = big ? Hold : 0f, Punch = big ? Punch : 0f, World = true };
        }

        /// The crackle's level and pitch: a big stun is louder and lower.
        public static float Volume(bool big) => big ? 0.85f : 0.5f;
        public static float Pitch(bool big) => big ? 0.92f : 1.12f;

        /// In one tick, only the first stagger by that pilot keeps the lens beat (a pile through three cops holds and punches once), and a
        /// stagger that chained a Tandem keeps none (the Tandem is the beat). The halo and the crackle are not touched.
        public static Cue Gate(Cue c, IReadOnlyList<HlEvent> tick, in HlEvent e)
        {
            if (tick == null || e.Type != HlEv.Stagger) return c;
            bool first = true, seen = false;
            for (int i = 0; i < tick.Count; i++)
            {
                var t = tick[i];
                if (t.Type == HlEv.Tandem && t.A == e.A) { c.HitStop = 0f; c.Punch = 0f; return c; }
                if (!seen && t.Type == HlEv.Stagger && t.B == e.B) { seen = true; first = t.A == e.A; }
            }
            if (!first) { c.HitStop = 0f; c.Punch = 0f; }
            return c;
        }

        /// How many bolts circle the head.
        public static int Sparks(bool big, bool reduced) => reduced ? SparksReduced : big ? SparksBig : SparksSmall;
        public static float Spin(bool big, bool reduced) => reduced ? SpinReduced : big ? SpinBig : SpinSmall;

        /// The halo's radius (m) from the enemy's body radius: a tick still gets a readable ring, the Juggernaut a capped one.
        public static float Radius(float bodyR, bool big) => Mathf.Clamp(bodyR * 0.65f, 1.1f, 4.5f) * (big ? 1.3f : 1f);

        /// The halo's height above the enemy's Y (its feet; a drone's Y is its centre): 1.1 m over the top of the body (captures: lower than
        /// that and the walker's shoulders hide the ring from the chase camera).
        public static float Above(Enemy e) => (e.CentreY - e.Y) + e.H * 0.5f + 1.1f;

        /// On while the enemy lives and its stun runs; gone the tick either ends.
        public static bool Visible(bool alive, float stag) => alive && stag > 0f;

        /// The halo's size (0..1.5) at t seconds after the hit with stag seconds of stun left: a quick pop in (big only, none with reduced
        /// effects), full while it runs, shrinking away over the last FadeOut. 0 once the stun is over.
        public static float Size(float t, float stag, bool big, bool reduced)
        {
            if (stag <= 0f) return 0f;
            float inn = Mathf.Clamp01(t / FadeIn), outt = Mathf.Clamp01(stag / FadeOut);
            float k = Mathf.Min(inn, outt);
            if (big && !reduced && t < Pop) { float u = 1f - t / Pop; k *= 1f + 0.5f * u * u; }
            return k;
        }

        /// The tint's HDR gain: bright enough to bloom over a red shell; dimmer with reduced effects.
        public static float Glow(bool big, bool reduced) => reduced ? 1f : big ? 1.6f : 1.25f;   // above ~2 the yellow blooms to cream (first capture)
    }

    // Draws the stun: a hazard-yellow ink halo and bolts circling over a staggered enemy's head for exactly as long as its Stag runs
    // (read live; gone when the stun ends, the enemy dies or the raid changes), and the crackle at the onset. Pooled: MaxSlots slots of
    // LineRenderers made once and reused; nothing allocated per frame. Works for every enemy that can be staggered (walker, Elite, sniper,
    // drone, tick, Bulwark, Juggernaut, Warden). The held beat and punch go through HlFeel (StunCues.For / Gate). View only.
    public sealed class StunFx : MonoBehaviour
    {
        // the State's warning colour (art/style/hardlight-ink.md: hazard yellow on government units), never the crew's pink or cyan
        public static readonly Color Hazard = new Color(1f, 0.76f, 0.06f);
        public static readonly Color HazardHot = new Color(1f, 0.88f, 0.32f);   // capture: paler than this reads cream on the paper wash
        const int RingPts = 24, BoltPts = 4;

        sealed class Slot
        {
            public int Id = -1; public bool Big; public float T; public int Bolts; public float Phase;
            public Transform View; public LineRenderer Ring; public LineRenderer[] Bolt;
            public bool Live => Id >= 0;
        }

        HlRunner runner; HlFeel feel; Raid seenRaid;
        readonly Slot[] slots = new Slot[StunCues.MaxSlots];
        readonly Vector3[] ringBuf = new Vector3[RingPts], boltBuf = new Vector3[BoltPts];
        Material ringBig, ringSmall, boltBig, boltSmall; bool matReduced;
        readonly AudioSource[] voices = new AudioSource[3]; int nextVoice; AudioClip crackle;
        readonly RateGate gate = new RateGate();
        public int Plays { get; private set; }

        /// Halos on screen now (tests and the dev console).
        public int Active { get { int n = 0; for (int i = 0; i < slots.Length; i++) if (slots[i] != null && slots[i].Live) n++; return n; } }

        public void Init(HlRunner r, HlFeel f)
        {
            runner = r; feel = f;
            crackle = HlSynth.StunCrackle();
            for (int i = 0; i < voices.Length; i++)
            {
                var s = new GameObject("stun crackle " + i).AddComponent<AudioSource>();
                s.transform.SetParent(transform, false);
                s.playOnAwake = false; s.dopplerLevel = 0; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 15; s.maxDistance = 260; s.spatialBlend = 0.55f;
                s.clip = crackle; voices[i] = s;
            }
        }

        public void Clear()
        {
            for (int i = 0; i < slots.Length; i++) if (slots[i] != null) Park(slots[i]);
        }

        /// The onset (HlFeel calls it for every HlEv.Stagger): a halo over the enemy for its stun, a spark pop at its head, the crackle.
        public void OnStagger(in HlEvent e)
        {
            var raid = runner != null ? runner.Raid : null;
            if (raid == null) return;
            Enemy en = Find(raid, e.A);
            if (en == null || !StunCues.Visible(en.Alive, en.Stag)) return;
            bool big = StunCues.Big(e.V, StunCues.PileOf(raid, e.B));
            var s = Take(e.A, big);
            s.Id = e.A; s.T = 0f; s.Phase = (e.A * 0.618f) % 1f * Mathf.PI * 2f;
            s.Bolts = StunCues.Sparks(big, FeelSettings.Reduced);
            s.View = ViewOf(e.A);
            Plays++;
            Vector3 head = Head(s, en);
            if (feel != null && feel.Bursts != null) feel.Bursts.Emit(Burst.Sparks, head, big ? StunCues.BurstBig : StunCues.BurstSmall, Vector3.zero, big ? 1.4f : 1f);
            Crackle(big, head);
            Draw(s, en);
        }

        void Crackle(bool big, Vector3 at)
        {
            if (!gate.Pass(0, Time.unscaledTime, StunCues.CrackleGap)) return;
            var v = voices[nextVoice]; nextVoice = (nextVoice + 1) % voices.Length;
            float fall = 1f;
            if (runner != null && runner.Chase != null) fall = FeelCues.Falloff(Vector3.Distance(at, runner.Chase.Pivot));
            float master = feel != null && feel.Audio != null ? feel.Audio.Master : HlAudio.Mixed(0.8f, HlGame.EffectsVolume);
            float breath = feel != null && feel.Audio != null ? PowerFx.BreathPitch(feel.Audio.Breath) : 1f;
            v.transform.position = at;
            v.volume = AudioGate.Muted ? 0f : StunCues.Volume(big) * Mathf.Lerp(0.35f, 1f, fall) * master;   // automated runs: plays silent
            v.pitch = StunCues.Pitch(big) * breath;
            v.Play();
        }

        void Update()
        {
            var raid = runner != null ? runner.Raid : null;
            if (raid != seenRaid) { seenRaid = raid; Clear(); }
            if (raid == null) return;
            if (ringBig != null && matReduced != FeelSettings.Reduced) Tint();
            float dt = Time.deltaTime;   // the sim's clock: a paused game freezes the halo with the enemy
            for (int i = 0; i < slots.Length; i++)
            {
                var s = slots[i];
                if (s == null || !s.Live) continue;
                var en = Find(raid, s.Id);
                if (en == null || !StunCues.Visible(en.Alive, en.Stag)) { Park(s); continue; }
                s.T += dt;
                Draw(s, en);
            }
        }

        void Draw(Slot s, Enemy en)
        {
            bool reduced = FeelSettings.Reduced;
            float size = StunCues.Size(s.T, en.Stag, s.Big, reduced);
            float rad = StunCues.Radius(en.R, s.Big) * Mathf.Max(0.35f, size);
            Vector3 c = Head(s, en);
            // the ring lies in a plane tipped about 36 degrees toward the lens, so it reads as an open ellipse over the head from any camera
            // height (captures: a level ring seen from the street camera was edge-on and hidden by the shoulders)
            Basis(out var across, out var deep);
            for (int k = 0; k < RingPts; k++)
            {
                float a = k * Mathf.PI * 2f / RingPts;
                ringBuf[k] = c + across * (Mathf.Cos(a) * rad) + deep * (Mathf.Sin(a) * rad);
            }
            s.Ring.SetPositions(ringBuf);
            s.Ring.widthMultiplier = (s.Big ? 0.34f : 0.22f) * size;
            float spin = StunCues.Spin(s.Big, reduced);
            int step = reduced ? 0 : (int)(s.T / StunCues.Reroll);
            float len = Mathf.Clamp(rad * 0.6f, 0.6f, 2f) * size;
            for (int b = 0; b < s.Bolt.Length; b++)
            {
                var lr = s.Bolt[b];
                bool on = b < s.Bolts && size > 0f;
                if (lr.gameObject.activeSelf != on) lr.gameObject.SetActive(on);
                if (!on) continue;
                float a = s.Phase + s.T * spin + b * Mathf.PI * 2f / s.Bolts;
                var p = c + across * (Mathf.Cos(a) * rad) + deep * (Mathf.Sin(a) * rad) + Vector3.up * (0.15f * Mathf.Sin(s.T * 9f + b));
                // a little upright zigzag bolt: four points, the side kinks re-rolled every Reroll seconds
                var side = across;
                for (int k = 0; k < BoltPts; k++)
                {
                    float u = k / (float)(BoltPts - 1) - 0.5f;
                    float kink = k == 0 || k == BoltPts - 1 ? 0f : (Hash(s.Id, b, k, step) - 0.5f) * len * 0.9f;
                    boltBuf[k] = p + Vector3.up * (u * len) + side * kink;
                }
                lr.SetPositions(boltBuf);
                lr.widthMultiplier = (s.Big ? 0.26f : 0.18f) * size;
            }
        }

        // across: the lens's right on the floor plan; deep: away from the lens on the floor plan, tipped up 36 degrees
        void Basis(out Vector3 across, out Vector3 deep)
        {
            var cam = runner != null ? runner.Cam : null;
            Vector3 f = cam != null ? cam.transform.forward : Vector3.forward;
            f.y = 0f; if (f.sqrMagnitude < 1e-4f) f = Vector3.forward; f.Normalize();
            across = new Vector3(f.z, 0f, -f.x);
            deep = f * 0.81f + Vector3.up * 0.59f;
        }

        Vector3 Head(Slot s, Enemy en)
        {
            Vector3 foot = s.View != null && s.View.gameObject.activeInHierarchy ? s.View.position : new Vector3(en.X, en.Y, en.Z);
            return foot + Vector3.up * (StunCues.Above(en) + StunCues.Radius(en.R, s.Big) * 0.6f);   // the ring's near side tips down by 0.59 x radius: lift it clear of the head
        }

        static float Hash(int id, int b, int k, int step)
        {
            uint h = (uint)(id * 73856093) ^ (uint)(b * 19349663) ^ (uint)(k * 83492791) ^ (uint)(step * 2654435761u);
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            return (h & 1023) / 1023f;
        }

        static Enemy Find(Raid raid, int id)
        {
            var list = raid.Enemies;
            for (int i = 0; i < list.Count; i++) if (list[i].Id == id) return list[i];
            return null;
        }

        // Once per stun onset (not per frame): the enemy's view, so the halo rides the interpolated body (and a knocked body in flight).
        Transform ViewOf(int id)
        {
            if (runner == null || runner.Actors == null) return null;
            foreach (var v in runner.Actors.EnemyViews) if (v != null && v.Id == id) return v.transform;
            return null;
        }

        // The slot already on this enemy (a re-stun refreshes it), else a free one, else the oldest.
        Slot Take(int id, bool big)
        {
            Slot free = null, oldest = null;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) slots[i] = Make(i);
                var s = slots[i];
                if (s.Live && s.Id == id) return Show(s, big);
                if (!s.Live) { if (free == null) free = s; }
                else if (oldest == null || s.T > oldest.T) oldest = s;
            }
            return Show(free ?? oldest, big);
        }

        Slot Show(Slot s, bool big)
        {
            if (ringBig == null) Mats();
            s.Big = big;
            s.Ring.sharedMaterial = big ? ringBig : ringSmall;
            for (int b = 0; b < s.Bolt.Length; b++) s.Bolt[b].sharedMaterial = big ? boltBig : boltSmall;
            s.Ring.gameObject.SetActive(true);
            return s;
        }

        Slot Make(int i)
        {
            var s = new Slot { Bolt = new LineRenderer[StunCues.SparksBig] };
            s.Ring = Line("stun halo " + i, RingPts, true);
            for (int b = 0; b < s.Bolt.Length; b++) s.Bolt[b] = Line("stun bolt " + i + "." + b, BoltPts, false);
            return s;
        }

        LineRenderer Line(string name, int n, bool loop)
        {
            var lr = new GameObject(name).AddComponent<LineRenderer>();
            lr.transform.SetParent(transform, false);
            lr.useWorldSpace = true; lr.loop = loop; lr.positionCount = n; lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false;
            lr.numCornerVertices = 0; lr.numCapVertices = 1;
            lr.gameObject.SetActive(false);
            return lr;
        }

        void Park(Slot s)
        {
            s.Id = -1; s.View = null;
            s.Ring.gameObject.SetActive(false);
            for (int b = 0; b < s.Bolt.Length; b++) s.Bolt[b].gameObject.SetActive(false);
        }

        // four shared materials (ring and bolts, big and small): the ink stroke blob, hazard yellow with an HDR gain so it blooms
        void Mats()
        {
            ringBig = InkVolumeFactory.Blob(Color.white, 1f, 0.3f); ringSmall = InkVolumeFactory.Blob(Color.white, 1f, 0.3f);
            boltBig = InkVolumeFactory.Blob(Color.white, 1f, 0.2f); boltSmall = InkVolumeFactory.Blob(Color.white, 1f, 0.2f);
            Tint();
        }

        void Tint()
        {
            bool r = FeelSettings.Reduced; matReduced = r;
            ringBig.SetColor("_Tint", Gain(Hazard, StunCues.Glow(true, r))); ringSmall.SetColor("_Tint", Gain(Hazard, StunCues.Glow(false, r)));
            boltBig.SetColor("_Tint", Gain(HazardHot, StunCues.Glow(true, r))); boltSmall.SetColor("_Tint", Gain(HazardHot, StunCues.Glow(false, r)));
        }

        static Color Gain(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1f);
    }
}
