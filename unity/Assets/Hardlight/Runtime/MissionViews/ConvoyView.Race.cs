using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Mission
{
    /// The race's world pieces (Convoy fun round 1, plan Views 1, 2 and 4): the clamp prop
    /// on the clamper's back, its red chevron within 120 m, the bolt ring at the truck, the clamp on the truck's flank with its armour bar; the truck's
    /// ring calling while no pilot holds it; the level dressing (round 1b) and the race radio. Views only: reads the raid, writes nothing back.
    public sealed partial class ConvoyView
    {
        public const float ChevronBob = 0.5f, BarW = 4f;
        public const float ClampW = 6.4f, ClampH = 2.2f, ClampD = 2.6f, CarryScale = 0.4f;   // the clamp yoke across the bed (wider than the 5.4 m truck), and its size on the clamper's back

        LineRenderer clampBeam; Transform useMark; Renderer[] useFrame; bool useNear = true;
        public bool UseMarkShown => useMark != null && useMark.gameObject.activeSelf;
        public Vector3 UseMarkAt => useMark != null ? useMark.position : default;
        public Vector3 ClampPropScale => clampProp != null ? clampProp.localScale : default;

        // A box's twelve edges as thin glowing bars: the pink outline.
        void Outline(Transform parent, Vector3 size, float w, Material m)
        {
            float x = size.x * 0.5f, y = size.y * 0.5f, z = size.z * 0.5f;
            for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2)
            {
                Box(parent, "outline x", new Vector3(0f, a * y, b * z), new Vector3(size.x + w, w, w), m);
                Box(parent, "outline y", new Vector3(a * x, 0f, b * z), new Vector3(w, size.y + w, w), m);
                Box(parent, "outline z", new Vector3(a * x, b * y, 0f), new Vector3(w, w, size.z + w), m);
            }
        }

        // The E keycap over the stop's E spot (web feedback da200013): a dark plate with a glowing frame and a bone E, turned to the camera.
        void BuildUseMark()
        {
            useMark = new GameObject("use mark").transform; useMark.SetParent(guides, false);
            Box(useMark, "key face", Vector3.zero, new Vector3(2.4f, 2.4f, 0.3f), Mat(StatePalette.Ink));
            var fr = new Renderer[4]; var sod = Mat(ConvoyLook.Sodium, true);
            fr[0] = Box(useMark, "key frame t", new Vector3(0f, 1.25f, 0f), new Vector3(2.7f, 0.25f, 0.4f), sod).GetComponent<Renderer>();
            fr[1] = Box(useMark, "key frame b", new Vector3(0f, -1.25f, 0f), new Vector3(2.7f, 0.25f, 0.4f), sod).GetComponent<Renderer>();
            fr[2] = Box(useMark, "key frame l", new Vector3(-1.25f, 0f, 0f), new Vector3(0.25f, 2.7f, 0.4f), sod).GetComponent<Renderer>();
            fr[3] = Box(useMark, "key frame r", new Vector3(1.25f, 0f, 0f), new Vector3(0.25f, 2.7f, 0.4f), sod).GetComponent<Renderer>();
            useFrame = fr;
            var e = Mat(ConvoyLook.Bone, true);   // the E, drawn on the face's camera side (-z: the mark looks along the camera's forward)
            Box(useMark, "key e stem", new Vector3(-0.45f, 0f, -0.2f), new Vector3(0.3f, 1.5f, 0.1f), e);
            Box(useMark, "key e top", new Vector3(0f, 0.6f, -0.2f), new Vector3(1.2f, 0.3f, 0.1f), e);
            Box(useMark, "key e mid", new Vector3(-0.05f, 0f, -0.2f), new Vector3(1.0f, 0.28f, 0.1f), e);
            Box(useMark, "key e low", new Vector3(0f, -0.6f, -0.2f), new Vector3(1.2f, 0.3f, 0.1f), e);
            useMark.gameObject.SetActive(false); useNear = true;
        }

        void TickUseMark(Raid r, Mech lm, float clock, bool reduced)
        {
            bool on = ConvoyRaceText.UseSpot(r, lm, out var at, out bool reach, out _) && r.Truck.Alive;
            if (useMark.gameObject.activeSelf != on) useMark.gameObject.SetActive(on);
            if (!on) return;
            if (r.CurStop >= 0 && r.Level.Mission.Stops[r.CurStop].Kind == StopKind.Depot) at = truck.position + (at - new Vector3(r.Truck.X, r.Truck.Y, r.Truck.Z));   // ride the drawn truck
            useMark.position = at + Vector3.up * (reduced ? 0f : ConvoyRaceText.UseBob * Mathf.Sin(clock * Mathf.PI * 2f * 0.8f));
            var cam = runner != null ? runner.Cam : null; if (cam != null) { var f = cam.transform.forward; f.y = 0f; if (f.sqrMagnitude > 1e-4f) useMark.rotation = Quaternion.LookRotation(f); }
            float s = reach ? 1.25f : 1f; useMark.localScale = new Vector3(s, s, s);
            if (reach != useNear) { useNear = reach; var m = Mat(reach ? ConvoyLook.Cyan : ConvoyLook.Sodium, true); for (int i = 0; i < useFrame.Length; i++) useFrame[i].sharedMaterial = m; }
        }

        // ---- the Field repair pod at a stop (deep playtest 2026-11-23: nobody found the dock's pod): a cyan ground ring that breathes and a label over it

        sealed class PodTell { public Transform Root; public GroundShape Ring; public TextMesh Label; public int Id = -1; }

        void TickPods(Raid r, Mech lm, float clock, bool reduced, Camera cam)
        {
            int n = 0;
            foreach (var o in r.Pods)
            {
                if (n >= podTells.Length) break;
                if (!ConvoyRaceText.PodTellDue(o, lm)) continue;
                var p = podTells[n] ?? (podTells[n] = MakePodTell(n));
                if (!p.Root.gameObject.activeSelf) p.Root.gameObject.SetActive(true);
                p.Id = o.Id;
                var at = new Vector3(o.X, o.Y, o.Z);
                float k = reduced ? 1f : 0.75f + 0.25f * Mathf.Sin(clock * Mathf.PI * 2f * ConvoyRaceText.PodGlowHz);
                p.Ring.SetRing(at + Vector3.up * ConvoyLook.Lift, ConvoyRaceText.PodRingR * (reduced ? 1f : 0.92f + 0.08f * k), ConvoyRaceText.PodRingR * 0.85f);
                var c = ConvoyLook.Cyan; p.Ring.Colour(new Color(c.r, c.g, c.b, k), new Color(c.r, c.g, c.b, 0.18f * k));
                p.Label.transform.position = at + Vector3.up * ConvoyRaceText.PodLabelUp;
                if (cam != null) p.Label.transform.rotation = cam.transform.rotation;
                n++;
            }
            for (int i = n; i < podTells.Length; i++) if (podTells[i] != null && podTells[i].Root.gameObject.activeSelf) { podTells[i].Root.gameObject.SetActive(false); podTells[i].Id = -1; }
        }

        PodTell MakePodTell(int i)
        {
            var p = new PodTell { Root = new GameObject("pod tell " + i).transform };
            p.Root.SetParent(guides, false);
            p.Ring = Ring(p.Root, "pod glow", 0.6f);
            var go = new GameObject("pod label"); go.transform.SetParent(p.Root, false);
            var tm = go.AddComponent<TextMesh>(); var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font; tm.fontStyle = FontStyle.Bold; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.fontSize = 64; tm.characterSize = 1f;
            tm.text = ConvoyRaceText.PodWord; tm.color = ConvoyLook.Cyan;
            var mr = go.GetComponent<MeshRenderer>();
            var sh = Shader.Find("GUI/Text Shader"); Material m = font.material;
            if (sh != null) { m = new Material(sh) { name = "pod label" }; m.mainTexture = font.material.mainTexture; owned.Add(m); }
            mr.sharedMaterial = m; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            float lineH = Mathf.Max(0.0001f, mr.bounds.size.y); go.transform.localScale = Vector3.one * (1.4f * 1.15f / lineH);
            p.Label = tm;
            return p;
        }

        GroundShape boltRing;
        Transform clampProp, chevron, clampBar, clampTrack; Renderer clampLamp;
        float boltTime = -1f;                       // the bolt's seconds from ClampTell B 0 (V), -1 when no bolt runs
        ConvoyLevelDressing dressing;
        RunnerTells runnerTells;                    // round 2 (GDD-D195 (9)): a red chevron and a line to the truck over each truck runner
        ConvoyHazardTells tells;                    // round 2 (GDD-D195): hazard tells and spawn doors, built once the raid has records
        readonly PodTell[] podTells = new PodTell[ConvoyRaceText.PodTells];
        float gateK;                                // the chase lens's gate pull-back (ChaseCamera.GateK), eased
        readonly RaceRadio radio = new RaceRadio();
        readonly RaceCues cues = new RaceCues();

        public bool ClampPropShown => clampProp != null && clampProp.gameObject.activeSelf;
        public bool ClampOnTruck { get; private set; }
        public bool ChevronShown => chevron != null && chevron.gameObject.activeSelf;
        public bool BoltRingShown => boltRing != null && boltRing.Go.activeSelf;
        public float BoltFill { get; private set; }
        public bool RingCalling { get; private set; }
        public ConvoyLevelDressing Dressing => dressing;
        public ConvoyHazardTells Tells => tells;
        public RunnerTells RunnerMarks => runnerTells;
        public float GateK => gateK;
        public int PodTellsShown { get { int n = 0; foreach (var p in podTells) if (p != null && p.Root.gameObject.activeSelf) n++; return n; } }
        public string PodLabel(int i) => podTells[i] != null && podTells[i].Root.gameObject.activeSelf ? podTells[i].Label.text : "";
        public RaceRadio Radio => radio;

        void BuildRace(Raid r)
        {
            boltRing = Ring(guides, "bolt ring", 0.8f); boltRing.Go.SetActive(false);
            // the State clamp: a yoke across the truck's bed, gunmetal with hazard bands, a pink glowing outline and a big red lamp (web feedback 53156027:
            // the flank block was small, hidden from the chase camera and off the sim's hit centre). Built at its on-truck size; the clamper carries it at CarryScale.
            clampProp = new GameObject("clamp prop").transform; clampProp.SetParent(world, false);
            Box(clampProp, "clamp body", Vector3.zero, new Vector3(ClampW, ClampH, ClampD), Mat(StatePalette.Gunmetal));
            for (int i = 0; i < 5; i++) Box(clampProp, "clamp band", new Vector3(-ClampW * 0.4f + i * ClampW * 0.2f, 0f, 0f), new Vector3(0.5f, ClampH + 0.06f, ClampD + 0.06f), Mat(i % 2 == 0 ? StatePalette.HazardLight : StatePalette.Ink));
            Outline(clampProp, new Vector3(ClampW, ClampH, ClampD), 0.22f, Mat(PInk.Pink, true));
            clampLamp = Box(clampProp, "clamp lamp", new Vector3(0f, ClampH * 0.5f + 0.5f, 0f), new Vector3(1.1f, 1f, 1.1f), Mat(ConvoyLook.Red, true)).GetComponent<Renderer>();
            clampBeam = Beam(guides, "clamp beam"); clampBeam.gameObject.SetActive(false);
            BuildUseMark();
            clampProp.gameObject.SetActive(false);
            chevron = new GameObject("clamp chevron").transform; chevron.SetParent(guides, false);
            Box(chevron, "chev l", new Vector3(-0.8f, 0.8f, 0f), new Vector3(0.5f, 2.2f, 0.5f), Mat(ConvoyLook.Red, true), Quaternion.Euler(0f, 0f, 40f));
            Box(chevron, "chev r", new Vector3(0.8f, 0.8f, 0f), new Vector3(0.5f, 2.2f, 0.5f), Mat(ConvoyLook.Red, true), Quaternion.Euler(0f, 0f, -40f));
            chevron.gameObject.SetActive(false);
            clampTrack = Box(world, "clamp bar track", Vector3.zero, new Vector3(BarW, 0.35f, 0.2f), Mat(StatePalette.GunmetalDark)); clampTrack.gameObject.SetActive(false);
            clampBar = Box(world, "clamp bar", Vector3.zero, new Vector3(BarW, 0.3f, 0.25f), Mat(ConvoyLook.Red, true)); clampBar.gameObject.SetActive(false);
            if (r.Level.Foundry != null) dressing = ConvoyLevelDressing.Build(world, r, Mat);
            tells = ConvoyHazardTells.Build(world, r, Mat, feel, runner);
            runnerTells = new RunnerTells(world, Mat);
            radio.Reset(); cues.Reset(); gateK = 0f;
        }

        void ClearRace()
        {
            if (boltRing != null) boltRing.Destroy();
            boltRing = null; clampProp = chevron = clampBar = clampTrack = useMark = null; clampLamp = null; clampBeam = null; useFrame = null; boltTime = -1f;
            dressing?.Release(); dressing = null; BoltFill = 0f; ClampOnTruck = RingCalling = false;
            tells?.Destroy(); tells = null;
            runnerTells?.Destroy(); runnerTells = null;
            for (int i = 0; i < podTells.Length; i++) { if (podTells[i] != null) podTells[i].Ring.Destroy(); podTells[i] = null; }
            gateK = 0f; if (runner != null && runner.Chase != null) runner.Chase.GateK = 0f;
        }

        void OnSimRace(in HlEvent e, Raid r)
        {
            radio.OnSim(e, r);
            cues.OnSim(e);
            dressing?.OnSim(e, r);
            if (tells == null && world != null && (r.Hazards.Count > 0 || r.Doors.Count > 0)) tells = ConvoyHazardTells.Build(world, r, Mat, feel, runner);   // records set after the bind
            tells?.OnSim(e, r);
            switch (e.Type)
            {
                case HlEv.ClampTell: boltTime = e.B == 0 ? Mathf.Max(0.1f, e.V) : -1f; break;
                case HlEv.ClampOn: case HlEv.ClampOff: case HlEv.ClamperDrop: boltTime = -1f; break;
            }
        }

        void TickRace(float dt, Raid r, Mech lm, float clock, bool reduced)
        {
            var t = r.Truck; var T = r.Tune;
            // the clamper and its clamp
            Enemy c = null;
            if (r.ClamperId != 0) foreach (var e in r.Enemies) if (e.Id == r.ClamperId && e.Alive) { c = e; break; }
            ClampOnTruck = r.ClampOn && t.Alive;
            bool prop = c != null || ClampOnTruck;
            if (clampProp.gameObject.activeSelf != prop) clampProp.gameObject.SetActive(prop);
            if (ClampOnTruck)
            {
                clampProp.localScale = Vector3.one;
                clampProp.position = truck.position + Vector3.up * ConvoyTruck.ClampY; clampProp.rotation = truck.rotation;   // across the bed on the sim's hit centre
                float share = r.ClampMax > 0f ? Mathf.Clamp01(r.ClampHp / r.ClampMax) : 0f;
                var top = truck.position + Vector3.up * 7.2f; var face = truck.rotation;
                clampTrack.position = top; clampTrack.rotation = face;
                clampBar.rotation = face; var s = clampBar.localScale; s.x = Mathf.Max(0.05f, BarW * share); clampBar.localScale = s;
                clampBar.position = top - face * Vector3.right * (BarW * (1f - share) * 0.5f);
            }
            else if (c != null)
            {
                clampProp.localScale = Vector3.one * CarryScale;
                clampProp.position = new Vector3(c.X, c.Y + Mathf.Max(2f, c.H * 0.8f), c.Z); clampProp.rotation = Quaternion.Euler(0f, c.Head * Mathf.Rad2Deg, 0f);
            }
            if (clampTrack.gameObject.activeSelf != ClampOnTruck) { clampTrack.gameObject.SetActive(ClampOnTruck); clampBar.gameObject.SetActive(ClampOnTruck); }
            if (prop) clampLamp.enabled = reduced || Mathf.Repeat(clock * 2f, 1f) < 0.6f;   // a 2 Hz blink, steady under reduced effects
            if (clampBeam.gameObject.activeSelf != ClampOnTruck) clampBeam.gameObject.SetActive(ClampOnTruck);
            if (ClampOnTruck) SetBeam(clampBeam, truck.position + Vector3.up * (ConvoyTruck.ClampY + ClampH * 0.5f), PInk.Pink, 0.8f);   // a pink pillar over the clamp
            TickUseMark(r, lm, clock, reduced);

            // the chevron over the clamper within ChevronRange of the local pilot
            bool chev = c != null && lm != null && ConvoyRaceText.ChevronDue(Mathf.Sqrt(Dist2(lm.X, lm.Z, c.X, c.Z)));
            if (chevron.gameObject.activeSelf != chev) chevron.gameObject.SetActive(chev);
            if (chev)
            {
                float bob = reduced ? 0f : ChevronBob * Mathf.Sin(clock * Mathf.PI * 2f);
                chevron.position = new Vector3(c.X, c.Y + Mathf.Max(4f, c.H + 2.5f) + bob, c.Z);
                var cam = runner != null ? runner.Cam : null; if (cam != null) { var f = cam.transform.forward; f.y = 0f; if (f.sqrMagnitude > 1e-4f) chevron.rotation = Quaternion.LookRotation(f); }
            }

            // the bolt ring at the truck: fills over the bolt time from ClampTell, gone when the bolt breaks or lands
            float bt = r.ClampBoltTime > 0f ? r.ClampBoltTime : boltTime;   // the team's bolt seconds (a view bound mid-bolt still knows them)
            bool bolt = bt > 0f && c != null && r.ClampBoltT > 0f;
            if (boltRing.Go.activeSelf != bolt) boltRing.Go.SetActive(bolt);
            if (bolt)
            {
                BoltFill = Mathf.Clamp01(r.ClampBoltT / bt);
                float rr = T.ConvoyNearR * 0.6f;
                boltRing.SetRing(new Vector3(t.X, t.Y + ConvoyLook.Lift + 0.1f, t.Z), rr, rr * BoltFill);
                var red = ConvoyLook.Red; boltRing.Colour(red, new Color(red.r, red.g, red.b, 0.45f));
            }
            else BoltFill = 0f;

            // the truck's ring calls while nobody holds it (co-op M5): the line goes sodium and pulses
            RingCalling = !r.Delivered && t.Alive && ConvoyRaceText.RingEmpty(r) && !ConvoyLook.AwayStop(r.CurStop >= 0, r.CurStop >= 0 ? r.Level.Mission.Stops[r.CurStop].Kind : StopKind.Depot);
            if (RingCalling)
            {
                var sod = ConvoyLook.Sodium; sod.a = reduced ? 1f : 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(clock * Mathf.PI * 1.5f));
                nearRing.Colour(sod, new Color(sod.r, sod.g, sod.b, 0.08f));
            }

            dressing?.Tick(r, clock, reduced);
            if (tells == null && (r.Hazards.Count > 0 || r.Doors.Count > 0)) tells = ConvoyHazardTells.Build(world, r, Mat, feel, runner);
            var cam0 = runner != null ? runner.Cam : null;
            tells?.Tick(dt, r, lm, cam0, reduced);
            runnerTells?.Tick(dt, r, cam0, reduced);
            TickPods(r, lm, clock, reduced, cam0);
            // the chase lens at a gate (deep playtest 2026-11-23: it sat in a Captain's legs or at ground level): eased in while a stop is worked near my mech
            gateK = Mathf.MoveTowards(gateK, ConvoyRaceText.GateCam(r, lm) ? 1f : 0f, dt * 1.5f);
            if (runner != null && runner.Chase != null) runner.Chase.GateK = gateK;
            cues.Tick(r);
            var comms = runner != null && runner.Hud != null ? runner.Hud.Comms : null;
            radio.Tick(dt, r, comms);
        }
    }
}
