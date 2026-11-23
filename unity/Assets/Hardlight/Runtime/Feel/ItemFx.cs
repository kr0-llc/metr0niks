using System.Collections.Generic;
using Hardlight.InkKit;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Feel
{
    // The fire feel of Pack A (plan A2, item 3), views only: it reads sim events and the raid's lists and never writes a rule.
    //   rail rifle     a thick cyan streak down the slug's line, a hard recoil kick and a camera push
    //   plasma cutter  a short orange kick and spark per shot (the base tracer draws the beam)
    //   siege mortar   a smoke puff at the pod, a glowing shell on an arc to the cursor, a shock ring where it lands
    //   flash-vent     an expanding cyan ring at the mech, steam
    //   mag-winch      the held cable from the arm to the anchor while latched (slack idle, near straight with the clutch in, taut and lit on
    //                  each pulse), the clutch tick, the clank-and-ratchet per pulse, the drum's notch, the pulled enemy's landing thump (the only
    //                  winch shake), a mech pull's push and widen, a voice per release reason; PolishFx animates the cable letting go (GDD-D168)
    //   Nanite core    green sparks on the mech while it repairs
    //   salvage crate  a gold crate and beam where the Elite fell, sparks when a mech takes it
    // Pooled: nothing is created per shot once the pools have grown.
    public sealed class ItemFx : MonoBehaviour
    {
        HlRunner runner; HlFeel feel;
        Material railMat, plasmaMat, cableMat, ringMat, shellMat, crateMat, beamMat;
        Mesh sphere, cube, cyl;
        readonly Stack<LineRenderer> lines = new Stack<LineRenderer>();
        readonly List<Streak> streaks = new List<Streak>();
        readonly List<Arc> arcs = new List<Arc>();
        readonly List<Ring> rings = new List<Ring>();
        readonly List<Transform> crates = new List<Transform>(), beams = new List<Transform>();
        float lastSmoke;
        readonly Material[] openRings = new Material[3];
        readonly Dictionary<int, float> crateBorn = new Dictionary<int, float>();   // when a crate first showed: it falls in over DropTime
        static readonly Color Green = new Color(0.36f, 1f, 0.54f);

        // the mag-winch reel, one slot per mech (GDD-D168, D170)
        sealed class Held
        {
            public LineRenderer Lr; public bool On, Clutch; public float Since, Sag = WinchCues.IdleSag, Flash; public Vector3 A, End;
            public Breaker Rig; public Transform Drum; public float DrumAt, DrumTo;
            public int ArriveId = -1; public float ArriveT = -1f, ArriveTrauma, FootT = -1f, ClackT = -1f, ClackPitch = 1f;
        }
        readonly List<Held> held = new List<Held>();
        const int CablePts = 16;
        readonly Vector3[] cableBuf = new Vector3[CablePts];
        Material cableLit, heldMat, footMat;
        readonly AudioSource[] winchVoices = new AudioSource[4]; int nextWinch;
        readonly AudioClip[] winchClips = new AudioClip[(int)WinchCues.Voice.LockClack + 1];
        Raid seenRaid;

        /// Tests: whether mech i's held cable is drawn, how many are, how many winch voices played and the last one.
        public bool CableShown(int mech) => mech >= 0 && mech < held.Count && held[mech].On && held[mech].Lr != null && held[mech].Lr.gameObject.activeSelf;
        public int CablesShown { get { int n = 0; for (int i = 0; i < held.Count; i++) if (CableShown(i)) n++; return n; } }
        public int WinchPlays { get; private set; }
        public WinchCues.Voice LastWinchVoice { get; private set; }

        public const float DropTime = 0.4f, DropHeight = 9f;

        struct Streak { public LineRenderer Lr; public float T, Life, Width; }
        struct Arc { public Transform Tr; public Vector3 A, B; public float T, Life, Height; }
        struct Ring { public LineRenderer Lr; public float T, Life, Radius; }

        public void Init(HlRunner r, HlFeel f)
        {
            runner = r; feel = f;
            railMat = InkVolumeFactory.Blob(PInk.Cyan * 2.6f, 1f, 0f);
            plasmaMat = InkVolumeFactory.Blob(PInk.Orange * 2.2f, 1f, 0f);
            cableMat = InkVolumeFactory.Blob(PInk.Hex("c9c6d3") * 1.6f, 1f, 0f);
            cableLit = InkVolumeFactory.Blob(PInk.Cyan * 2.4f, 1f, 0f);      // the cable on a pulse: crew cyan, one beat (never a strobe)
            heldMat = InkVolumeFactory.Blob(PInk.Cyan * 0.9f, 1f, 0f);       // GF-7 (build): the held cable is dim cyan, not the thin pink of the aim line
            footMat = InkVolumeFactory.Blob(PInk.Pink * 2f, 1f, 0f);         // GF-5 (build): the pilot's foot ring after a pull into a walker
            ringMat = InkVolumeFactory.Blob(PInk.Cyan * 2.2f, 1f, 0f);
            shellMat = PInk.Glow(PInk.Orange, 3f, PInk.Orange);
            crateMat = PInk.Glow(PInk.Hex("ffd34d"), 2.2f, PInk.Hex("ffd34d"));
            beamMat = InkVolumeFactory.Blob(PInk.Hex("ffd34d") * 2f, 0f, 0f);
            sphere = PrimitiveMeshes.Get(PrimitiveType.Sphere); cube = PrimitiveMeshes.Get(PrimitiveType.Cube); cyl = PrimitiveMeshes.Get(PrimitiveType.Cylinder);
        }

        // Called by HlFeel.OnSim after the sound and the shared bursts. cue is the map's answer for the event.
        public void OnSim(in HlEvent e, in Cue cue)
        {
            var raid = runner.Raid; if (raid == null) return;
            var at = new Vector3(e.X, e.Y, e.Z); var to = new Vector3(e.X2, e.Y2, e.Z2);
            switch (e.Type)
            {
                case HlEv.Shot:
                    if (e.V >= 3f)
                    {
                        AddStreak(at, to, railMat, 0.9f, 0.22f);
                        AddStreak(at, to, railMat, 0.2f, 0.9f);        // a thin hard tracer that lingers after the flash
                        Kick(e.A);
                        if (!Hardlight.Runtime.PilotScope.IsOther(e, runner.LocalIdx)) feel.CameraFx.PushToward(at - runner.Cam.transform.position, 0.5f);   // only my own rail kicks my lens
                        feel.Bursts.Emit(Burst.Muzzle, at, 3, (to - at).normalized, 2.2f, PInk.Cyan);
                    }
                    else if (e.V >= 2f)
                    {
                        feel.Bursts.Emit(Burst.Muzzle, at, 1, (to - at).normalized, 0.9f, PInk.Orange);
                        if (Random.value < 0.25f) Kick(e.A);
                    }
                    break;
                case HlEv.MortarLaunch:
                    feel.Bursts.Emit(Burst.Steam, at + Vector3.up * 1f, 16, Vector3.up, 1.4f);
                    AddArc(at, to, Mathf.Max(0.2f, e.V));
                    Kick(e.A);
                    break;
                case HlEv.MortarImpact:
                    feel.Bursts.Floor(at.y - 2f);
                    feel.Bursts.Emit(Burst.DustRing, at, 40, Vector3.zero, e.V * 0.5f);
                    feel.Bursts.Emit(Burst.Shards, at + Vector3.up, 36, Vector3.up, 1.6f);
                    AddRing(at, e.V, 0.4f, railMat);
                    break;
                case HlEv.VentDump:
                    feel.Bursts.Emit(Burst.Steam, at + Vector3.up * 3f, 40, Vector3.zero, 2.6f, PInk.Cyan);
                    AddRing(at + Vector3.up * 0.4f, e.V, 0.45f, ringMat);
                    break;
                case HlEv.WinchHook:
                    {
                        var from = MuzzleOf(e.A, at);
                        if (e.B != 0) feel.Bursts.Emit(Burst.Sparks, at, 14, (from - at).normalized, 1.2f);
                        if (e.B == 4)
                        {
                            feel.Bursts.Floor(at.y - 4f);
                            feel.Bursts.Emit(Burst.Shards, at, 40, Vector3.zero, 2f);
                            feel.Bursts.Emit(Burst.DustRing, at, 30, Vector3.zero, 2.5f);
                        }
                        Kick(e.A);
                        break;
                    }
                case HlEv.WinchReel: Reel(e); break;
                case HlEv.WinchRelease: Release(e); break;
                case HlEv.NaniteRepair:
                    feel.Bursts.Emit(Burst.Sparks, at + Vector3.up * 4f, e.B == 1 ? 18 : 8, Vector3.up, 0.9f, Green);
                    break;
                case HlEv.CrateDropped:
                    feel.Bursts.Emit(Burst.Sparks, at + Vector3.up, 30, Vector3.up, 1.6f, PInk.Hex("ffd34d"));
                    break;
                case HlEv.CratePicked:
                    feel.Bursts.Emit(Burst.Sparks, at + Vector3.up, 16, Vector3.up, 1.2f, PInk.Hex("ffd34d"));
                    break;
                case HlEv.CrateOpened:
                    {
                        // the reveal: a column of sparks and a shock ring, tinted by what the crate gave (gold part, pink Supply, cyan third slot)
                        var kind = ItemCues.CrateClass(e.B); var tint = kind == ItemCues.CrateKind.Supply ? PInk.Pink : kind == ItemCues.CrateKind.Slot ? PInk.Cyan : PInk.Hex("ffd34d");
                        bool calm = FeelSettings.Reduced; int mi = (int)kind;
                        feel.Bursts.Emit(Burst.Sparks, at + Vector3.up * 2f, calm ? 14 : 36, Vector3.up, 2.2f, tint);
                        if (openRings[mi] == null) openRings[mi] = InkVolumeFactory.Blob(tint * 2.2f, 1f, 0f);
                        AddRing(at + Vector3.up * 0.5f, calm ? 6f : 11f, calm ? 0.25f : 0.5f, openRings[mi]);
                        break;
                    }
                case HlEv.CrateLost:
                    feel.Bursts.Emit(Burst.Dust, at + Vector3.up, 14, Vector3.up, 1.2f, PInk.Hex("a39d93"));   // the crate left behind: a grey puff, no flash
                    break;
            }
        }

        void Kick(int mech)
        {
            var a = runner.Actors; if (a == null || mech < 0 || mech >= a.Mechs.Count || a.Mechs[mech].Breaker == null) return;
            a.Mechs[mech].Breaker.Kick();
        }

        Vector3 MuzzleOf(int mech, Vector3 fallback)
        {
            var raid = runner.Raid; if (mech < 0 || mech >= raid.Mechs.Count) return fallback;
            var m = raid.Mechs[mech]; float x, y, z;
            if (m.Stats.Heavy == Metr0niks.Core.HeavyKind.Winch) Raid.HeavyMuzzle(m, out x, out y, out z, raid.Move); else Raid.Muzzle(m, out x, out y, out z, raid.Move);   // the winch's cable leaves the heavy arm
            return new Vector3(x, y, z);
        }

        // ---- pooled visuals

        LineRenderer Line(Material m, float width)
        {
            var lr = lines.Count > 0 ? lines.Pop() : null;
            if (lr == null)
            {
                lr = new GameObject("itemfx line").AddComponent<LineRenderer>();
                lr.transform.SetParent(transform, false);
                lr.shadowCastingMode = ShadowCastingMode.Off; lr.numCapVertices = 2;
            }
            lr.gameObject.SetActive(true); lr.sharedMaterial = m; lr.widthMultiplier = width; lr.useWorldSpace = true; lr.loop = false;
            return lr;
        }

        void Free(LineRenderer lr) { lr.gameObject.SetActive(false); lines.Push(lr); }

        void AddStreak(Vector3 a, Vector3 b, Material m, float width, float life)
        {
            var lr = Line(m, width); lr.positionCount = 2; lr.SetPosition(0, a); lr.SetPosition(1, b);
            streaks.Add(new Streak { Lr = lr, T = life, Life = life, Width = width });
        }

        void AddRing(Vector3 centre, float radius, float life, Material m)
        {
            var lr = Line(m, 0.7f); lr.useWorldSpace = false; lr.loop = true; lr.positionCount = 48;
            for (int i = 0; i < 48; i++) { float a = i * Mathf.PI * 2f / 48f; lr.SetPosition(i, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a))); }
            lr.transform.position = centre; lr.transform.localScale = Vector3.one * 0.1f;
            rings.Add(new Ring { Lr = lr, T = life, Life = life, Radius = radius });
        }

        void AddArc(Vector3 a, Vector3 b, float life)
        {
            var go = new GameObject("shell"); go.transform.SetParent(transform, false); go.transform.localScale = Vector3.one * 1.8f;
            go.AddComponent<MeshFilter>().sharedMesh = sphere; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = shellMat; mr.shadowCastingMode = ShadowCastingMode.Off;
            go.transform.position = a;
            arcs.Add(new Arc { Tr = go.transform, A = a, B = b, T = life, Life = life, Height = 8f + Vector3.Distance(a, b) * 0.35f });
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = streaks.Count - 1; i >= 0; i--)
            {
                var s = streaks[i]; s.T -= dt;
                if (s.T <= 0) { Free(s.Lr); streaks.RemoveAt(i); continue; }
                s.Lr.widthMultiplier = s.Width * s.T / s.Life; streaks[i] = s;
            }
            for (int i = arcs.Count - 1; i >= 0; i--)
            {
                var a = arcs[i]; a.T -= dt;
                if (a.T <= 0) { Destroy(a.Tr.gameObject); arcs.RemoveAt(i); continue; }
                float u = 1f - a.T / a.Life;
                a.Tr.position = Vector3.Lerp(a.A, a.B, u) + Vector3.up * (a.Height * 4f * u * (1f - u)); arcs[i] = a;
                if (Time.unscaledTime - lastSmoke > 0.04f) { lastSmoke = Time.unscaledTime; feel.Bursts.Emit(Burst.Steam, a.Tr.position, 1, Vector3.zero, 0.4f); }   // the shell's smoke trail
            }
            for (int i = rings.Count - 1; i >= 0; i--)
            {
                var r = rings[i]; r.T -= dt;
                if (r.T <= 0) { r.Lr.useWorldSpace = true; r.Lr.transform.localScale = Vector3.one; Free(r.Lr); rings.RemoveAt(i); continue; }
                float u = 1f - r.T / r.Life;
                r.Lr.transform.localScale = Vector3.one * Mathf.Max(0.1f, r.Radius * (1f - (1f - u) * (1f - u)));
                r.Lr.widthMultiplier = 0.7f * (1f - u); rings[i] = r;
            }
            SyncCrates();
            Winches(dt);
        }

        // ---- the mag-winch reel (GDD-D168, D170): views only, polling Mech.WinchOn/WinchHeld/WinchYankT/WinchAx..Az and the reel events

        Held HeldOf(int mech)
        {
            while (held.Count <= mech) held.Add(new Held());
            return held[mech];
        }

        bool Mine(in HlEvent e) => !Hardlight.Runtime.PilotScope.IsOther(e, runner.LocalIdx);

        void Reel(in HlEvent e)
        {
            var raid = runner.Raid; if (e.A < 0 || e.A >= raid.Mechs.Count) return;
            var h = HeldOf(e.A); var m = raid.Mechs[e.A];
            int n = WinchCues.PulseNo(e.V); bool fin = WinchCues.Final(e.V); bool mine = Mine(e);
            var anchor = new Vector3(e.X, e.Y, e.Z);
            h.Flash = 1f; h.Sag = WinchCues.TautSag;                                      // the snap taut, on the release tick
            h.DrumTo += WinchCues.DrumTurn(fin);
            var from = h.On ? h.A : MuzzleOf(e.A, anchor);
            Voice(WinchCues.ReelVoice(e.V), WinchCues.ReelVolume(n), WinchCues.ReelPitch(n), from, mine);
            feel.Bursts.Emit(Burst.Sparks, anchor, fin ? 14 : 8, (from - anchor).normalized, fin ? 1.3f : 0.9f, PInk.Cyan);   // the hook bites
            Kick(e.A);
            if (WinchCues.MechPull(e.B))
            {   // self-motion: a push along the pull and the cue's widen, never random shake; dust kicks off the feet
                var dir = anchor - new Vector3(m.X, anchor.y, m.Z);
                feel.Bursts.Emit(Burst.Dust, new Vector3(m.X, m.Y + 0.5f, m.Z), fin ? 14 : 8, -dir.normalized, fin ? 1.6f : 1.1f);
                if (mine) feel.CameraFx.PushToward(dir, WinchCues.PullPush(n, fin) * (FeelSettings.Reduced ? 0.5f : 1f));
            }
            else
            {   // the enemy flies in: its landing (Y2 s on) is the thump and the only winch shake
                h.ArriveId = m.WinchId; h.ArriveT = Mathf.Max(0.01f, e.Y2); h.ArriveTrauma = mine ? WinchCues.ArriveTrauma(n, fin) : 0f;
            }
            if (fin) { h.ClackT = WinchCues.ClackAt(e.Y2); h.ClackPitch = WinchCues.ReelPitch(n); }   // R-7: the lock clack lands as the yank ends
            if (mine && WinchCues.FootRing(e.B)) h.FootT = Mathf.Max(0.01f, e.Y2);   // at the yank's end: where am I against the walker
        }

        void Release(in HlEvent e)
        {
            var raid = runner.Raid; if (e.A < 0 || e.A >= raid.Mechs.Count) return;
            var h = HeldOf(e.A); bool mine = Mine(e);
            var end = h.On ? h.End : new Vector3(e.X, e.Y, e.Z);
            var from = h.On ? h.A : MuzzleOf(e.A, end);
            var at = e.B == WinchCues.Gone ? end : e.B == WinchCues.Snap ? Vector3.Lerp(from, end, 0.5f) : from;
            Voice(WinchCues.ReleaseVoice(e.B), WinchCues.ReleaseVolume(e.B), 1f, at, mine);
            if (h.ClackT >= 0f) { if (WinchCues.ClackOnRelease(e.B)) Voice(WinchCues.Voice.LockClack, WinchCues.ReelVolume(3), h.ClackPitch, from, mine); h.ClackT = -1f; }   // R-7: a pull stopped early locks on the release
            if (e.B == WinchCues.Home) { feel.Bursts.Emit(Burst.Sparks, from, 10, Vector3.up, 0.9f, PInk.Cyan); h.DrumTo += WinchCues.Notch; }   // the drum locks
            if (h.On && e.B != WinchCues.Off) feel.Polish.LetGo(e.A, from, end, e.B, h.Sag);
            Stop(h);
        }

        void Stop(Held h)
        {
            if (h.Lr != null) Free(h.Lr);
            h.Lr = null; h.On = false; h.Clutch = false; h.Sag = WinchCues.IdleSag;
        }

        void Winches(float dt)
        {
            var raid = runner != null ? runner.Raid : null;
            if (raid != seenRaid) { seenRaid = raid; for (int i = 0; i < held.Count; i++) { Stop(held[i]); held[i].Rig = null; held[i].ArriveT = -1f; held[i].ClackT = -1f; held[i].FootT = -1f; } }
            if (raid == null) return;
            var actors = runner.Actors;
            for (int i = 0; i < raid.Mechs.Count; i++)
            {
                var m = raid.Mechs[i];
                if (m.Stats.Heavy != Metr0niks.Core.HeavyKind.Winch && (i >= held.Count || !held[i].On)) continue;
                var h = HeldOf(i);
                var rig = actors != null && i < actors.Mechs.Count ? actors.Mechs[i].Breaker : null;
                if (rig != h.Rig) { h.Rig = rig; h.Drum = ItemMounts.WinchDrum(rig); h.DrumAt = h.DrumTo = 0f; }
                if (h.Drum != null) { h.DrumAt = Mathf.Lerp(h.DrumAt, h.DrumTo, 1f - Mathf.Exp(-16f * dt)); h.Drum.localRotation = Quaternion.Euler(h.DrumAt, 0f, 0f); }
                Arrive(h, raid, dt);
                if (h.ClackT >= 0f && (h.ClackT -= dt) <= 0f) { h.ClackT = -1f; Voice(WinchCues.Voice.LockClack, WinchCues.ReelVolume(3), h.ClackPitch, h.On ? h.A : new Vector3(m.X, m.Y + HlTune.ChestY, m.Z), i == runner.LocalIdx); }
                if (h.FootT >= 0f && (h.FootT -= dt) <= 0f) { h.FootT = -1f; AddRing(new Vector3(m.X, m.Y + 0.3f, m.Z), WinchCues.FootRingRadius, WinchCues.FootRingLife, footMat); }
                bool on = m.WinchOn != 0 && !m.Dead;
                if (!on) { if (h.On) Stop(h); continue; }
                var a = rig != null && rig.LanceTip != null ? rig.LanceTip.position : MuzzleOf(i, Vector3.zero);
                var target = new Vector3(m.WinchAx, m.WinchAy, m.WinchAz);
                if (!h.On)
                {
                    h.On = true; h.Since = 0f; h.Sag = WinchCues.IdleSag; h.Flash = 0f; h.End = target; h.Clutch = m.WinchHeld;
                    h.Lr = Line(heldMat, 0.3f); h.Lr.positionCount = CablePts;
                }
                if (m.WinchHeld && !h.Clutch)
                {   // the clutch goes in on the press: a dry tick, the cable creaks nearly straight
                    var ev = new HlEvent { Type = HlEv.WinchReel, A = i };
                    Voice(WinchCues.Voice.Clutch, WinchCues.ClutchVolume, 1f, a, Mine(ev));
                }
                h.Clutch = m.WinchHeld;
                h.Since += dt; h.A = a;
                h.End = Vector3.Lerp(h.End, target, 1f - Mathf.Exp(-30f * dt));
                h.Sag = WinchCues.SagStep(h.Sag, WinchCues.SagTarget(m.WinchHeld, m.WinchYankT > 0f), dt);
                h.Flash = Mathf.MoveTowards(h.Flash, 0f, 7f * dt);
                DrawCable(h, a, Vector3.Lerp(a, h.End, WinchCues.ThrowReach(h.Since)), i);
            }
        }

        void DrawCable(Held h, Vector3 a, Vector3 b, int mech)
        {
            float len = Vector3.Distance(a, b), drop = h.Sag * len;
            var side = Vector3.Cross(b - a, Vector3.up); side = side.sqrMagnitude > 1e-4f ? side.normalized : Vector3.right;
            float sway = Mathf.Sin(Time.time * 2.3f + mech) * 0.3f * drop, buzz = h.Flash * 0.12f;
            for (int k = 0; k < CablePts; k++)
            {
                float t = k / (float)(CablePts - 1), bow = 4f * t * (1f - t);
                var p = Vector3.Lerp(a, b, t) + Vector3.down * drop * bow + side * (sway * bow + buzz * Mathf.Sin(Time.time * 90f + k * 1.7f) * bow);
                cableBuf[k] = p;
            }
            h.Lr.SetPositions(cableBuf);
            h.Lr.sharedMaterial = h.Flash > 0.45f ? cableLit : heldMat;
            var cam = runner.Cam; float w = WinchCues.CableBase;
            if (cam != null) w = WinchCues.CableWidth(Vector3.Distance(cam.transform.position, Vector3.Lerp(a, b, 0.5f)), cam.fieldOfView, cam.pixelHeight);
            h.Lr.widthMultiplier = w * (1f + 0.5f * h.Flash);
        }

        // A pulled enemy lands at the end of its yank: a thump, dust at its feet and, for my own pull, the winch's only shake.
        void Arrive(Held h, Raid raid, float dt)
        {
            if (h.ArriveT < 0f) return;
            h.ArriveT -= dt; if (h.ArriveT > 0f) return;
            h.ArriveT = -1f;
            Enemy en = null; foreach (var x in raid.Enemies) if (x.Id == h.ArriveId) { en = x; break; }
            if (en == null || !WinchCues.ArriveNow(en.Alive, en.FallFrom)) return;   // a sniper carried off its ledge lands with its own cue
            var at = new Vector3(en.X, en.CentreY, en.Z);
            feel.Bursts.Floor(en.Y);
            feel.Bursts.Emit(Burst.DustRing, new Vector3(en.X, en.Y, en.Z), 12, Vector3.zero, 1.2f);
            Voice(WinchCues.Voice.Arrive, WinchCues.ArriveVolume, 1f, at, h.ArriveTrauma > 0f);
            if (h.ArriveTrauma > 0f) feel.CameraFx.Shake.Add(Mathf.Min(WinchCues.ArriveMax, h.ArriveTrauma));
        }

        void Voice(WinchCues.Voice v, float volume, float pitch, Vector3 at, bool mine)
        {
            if (v == WinchCues.Voice.None) return;
            WinchPlays++; LastWinchVoice = v;
            var clip = winchClips[(int)v];
            if (clip == null) winchClips[(int)v] = clip = HlSynth.Winch(v);   // built on first use: a pilot with no winch builds none
            var s = winchVoices[nextWinch];
            if (s == null)
            {
                s = winchVoices[nextWinch] = new GameObject("winch voice " + nextWinch).AddComponent<AudioSource>();
                s.transform.SetParent(transform, false);
                s.playOnAwake = false; s.dopplerLevel = 0; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 15; s.maxDistance = 260;
            }
            nextWinch = (nextWinch + 1) % winchVoices.Length;
            float fall = runner.Chase != null ? FeelCues.Falloff(Vector3.Distance(at, runner.Chase.Pivot)) : 1f;
            float master = feel.Audio != null ? feel.Audio.Master : HlAudio.Mixed(0.8f, HlGame.EffectsVolume);
            s.transform.position = at; s.spatialBlend = mine ? 0.3f : 0.6f;
            s.volume = AudioGate.Muted ? 0f : volume * (mine ? 1f : WinchCues.PartnerVolume) * Mathf.Lerp(0.35f, 1f, fall) * master;   // automated runs: plays silent
            s.pitch = pitch; s.clip = clip; s.Play();
        }

        // Salvage crates lying in the raid: a gold cube that bobs and turns, under a tall gold beam.
        void SyncCrates()
        {
            var raid = runner != null ? runner.Raid : null; int n = raid != null ? raid.Crates.Count : 0;
            while (crates.Count < n)
            {
                crates.Add(Prim("crate", cube, crateMat, 3f)); beams.Add(Prim("crate beam", cyl, beamMat, 1f));
            }
            for (int i = 0; i < crates.Count; i++) { crates[i].gameObject.SetActive(i < n); beams[i].gameObject.SetActive(i < n); }
            if (crateBorn.Count > n + 4) { crateBorn.Clear(); }       // crates are few: a stale id only costs a replayed fall
            for (int i = 0; i < n; i++)
            {
                var c = raid.Crates[i];
                if (!crateBorn.TryGetValue(c.Id, out float born)) crateBorn[c.Id] = born = Time.time;
                float u = Mathf.Clamp01((Time.time - born) / DropTime), fall = DropHeight * (1f - u * u);          // the drop: falls in with the Elite, then bobs
                float bob = Mathf.Sin(Time.time * 2.5f + i) * 0.4f * u;
                crates[i].position = new Vector3(c.X, c.Y + 2f + bob + fall, c.Z);
                crates[i].rotation = Quaternion.Euler(20, Time.time * 70f, 10);
                beams[i].position = new Vector3(c.X, c.Y + 24f, c.Z); beams[i].localScale = new Vector3(0.5f, 24f, 0.5f);
            }
        }

        Transform Prim(string name, Mesh mesh, Material m, float size)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false); go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }
    }
}
