using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Mission
{
    /// The race's world pieces (Convoy fun round 1, plan Views 1, 2 and 4): the Krew pickup's pink ring, tall beam and hold fill; the clamp prop
    /// on the clamper's back, its red chevron within 120 m, the bolt ring at the truck, the clamp on the truck's flank with its armour bar; the truck's
    /// ring calling while no pilot holds it; the level dressing (round 1b) and the race radio. Views only: reads the raid, writes nothing back.
    public sealed partial class ConvoyView
    {
        public const float BailBeamH = 90f, ChevronBob = 0.5f, BarW = 4f;

        GroundShape bailRing, boltRing; LineRenderer bailBeam;
        Transform clampProp, chevron, clampBar, clampTrack; Renderer clampLamp;
        float boltTime = -1f;                       // the bolt's seconds from ClampTell B 0 (V), -1 when no bolt runs
        ConvoyLevelDressing dressing;
        readonly RaceRadio radio = new RaceRadio();
        readonly RaceCues cues = new RaceCues();

        public bool BailRingShown => bailRing != null && bailRing.Go.activeSelf;
        public float BailFill { get; private set; }
        public bool ClampPropShown => clampProp != null && clampProp.gameObject.activeSelf;
        public bool ClampOnTruck { get; private set; }
        public bool ChevronShown => chevron != null && chevron.gameObject.activeSelf;
        public bool BoltRingShown => boltRing != null && boltRing.Go.activeSelf;
        public float BoltFill { get; private set; }
        public bool RingCalling { get; private set; }
        public ConvoyLevelDressing Dressing => dressing;
        public RaceRadio Radio => radio;

        void BuildRace(Raid r)
        {
            bailRing = Ring(guides, "bail ring", 0.7f); bailRing.Radius = r.Tune.BailR; bailRing.Go.SetActive(false);
            bailBeam = Beam(guides, "bail beam"); bailBeam.widthMultiplier = 2.2f; bailBeam.gameObject.SetActive(false);
            boltRing = Ring(guides, "bolt ring", 0.8f); boltRing.Go.SetActive(false);
            // the State clamp: a symmetric gunmetal block with hazard bands and one red lamp (plan art suggestion; stand-in until an art spec)
            clampProp = new GameObject("clamp prop").transform; clampProp.SetParent(world, false);
            Box(clampProp, "clamp body", Vector3.zero, new Vector3(2.2f, 1.4f, 1.6f), Mat(StatePalette.Gunmetal));
            for (int i = 0; i < 3; i++) Box(clampProp, "clamp band", new Vector3(-0.75f + i * 0.75f, 0f, 0f), new Vector3(0.3f, 1.46f, 1.66f), Mat(i % 2 == 0 ? StatePalette.HazardLight : StatePalette.Ink));
            clampLamp = Box(clampProp, "clamp lamp", new Vector3(0f, 0.95f, 0f), new Vector3(0.5f, 0.5f, 0.5f), Mat(ConvoyLook.Red, true)).GetComponent<Renderer>();
            clampProp.gameObject.SetActive(false);
            chevron = new GameObject("clamp chevron").transform; chevron.SetParent(guides, false);
            Box(chevron, "chev l", new Vector3(-0.8f, 0.8f, 0f), new Vector3(0.5f, 2.2f, 0.5f), Mat(ConvoyLook.Red, true), Quaternion.Euler(0f, 0f, 40f));
            Box(chevron, "chev r", new Vector3(0.8f, 0.8f, 0f), new Vector3(0.5f, 2.2f, 0.5f), Mat(ConvoyLook.Red, true), Quaternion.Euler(0f, 0f, -40f));
            chevron.gameObject.SetActive(false);
            clampTrack = Box(world, "clamp bar track", Vector3.zero, new Vector3(BarW, 0.35f, 0.2f), Mat(StatePalette.GunmetalDark)); clampTrack.gameObject.SetActive(false);
            clampBar = Box(world, "clamp bar", Vector3.zero, new Vector3(BarW, 0.3f, 0.25f), Mat(ConvoyLook.Red, true)); clampBar.gameObject.SetActive(false);
            if (r.Level.Foundry != null) dressing = ConvoyLevelDressing.Build(world, r, Mat);
            radio.Reset(); cues.Reset();
        }

        void ClearRace()
        {
            if (bailRing != null) bailRing.Destroy(); if (boltRing != null) boltRing.Destroy();
            bailRing = boltRing = null; bailBeam = null; clampProp = chevron = clampBar = clampTrack = null; clampLamp = null; boltTime = -1f;
            dressing = null; BailFill = BoltFill = 0f; ClampOnTruck = RingCalling = false;
        }

        void OnSimRace(in HlEvent e, Raid r)
        {
            radio.OnSim(e, r);
            cues.OnSim(e);
            dressing?.OnSim(e, r);
            switch (e.Type)
            {
                case HlEv.ClampTell: boltTime = e.B == 0 ? Mathf.Max(0.1f, e.V) : -1f; break;
                case HlEv.ClampOn: case HlEv.ClampOff: case HlEv.ClamperDrop: boltTime = -1f; break;
            }
        }

        void TickRace(float dt, Raid r, Mech lm, float clock, bool reduced)
        {
            var t = r.Truck; var T = r.Tune;
            // the Krew pickup: ring, beam and the hold filling over BailHold
            bool bail = r.BailLit;
            if (bailRing.Go.activeSelf != bail) { bailRing.Go.SetActive(bail); bailBeam.gameObject.SetActive(bail); }
            if (bail)
            {
                var at = new Vector3(r.BailX, r.BailY + ConvoyLook.Lift + 0.05f, r.BailZ);
                BailFill = T.BailHold > 0f ? Mathf.Clamp01(r.BailHoldT / T.BailHold) : 0f;
                bailRing.SetRing(at, T.BailR, T.BailR * BailFill);
                float a = reduced ? 1f : 0.75f + 0.25f * Mathf.Sin(clock * Mathf.PI * 2f * 1.2f);
                var pink = Brand.Pink; bailRing.Colour(new Color(pink.r, pink.g, pink.b, a), new Color(pink.r, pink.g, pink.b, 0.35f));
                bailBeam.SetPosition(0, new Vector3(r.BailX, r.BailY, r.BailZ)); bailBeam.SetPosition(1, new Vector3(r.BailX, r.BailY + BailBeamH, r.BailZ));
                bailBeam.startColor = new Color(pink.r, pink.g, pink.b, 0.8f); bailBeam.endColor = new Color(pink.r, pink.g, pink.b, 0f);
            }
            else BailFill = 0f;

            // the clamper and its clamp
            Enemy c = null;
            if (r.ClamperId != 0) foreach (var e in r.Enemies) if (e.Id == r.ClamperId && e.Alive) { c = e; break; }
            ClampOnTruck = r.ClampOn && t.Alive;
            bool prop = c != null || ClampOnTruck;
            if (clampProp.gameObject.activeSelf != prop) clampProp.gameObject.SetActive(prop);
            if (ClampOnTruck)
            {
                clampProp.position = truck.TransformPoint(new Vector3(2.5f, 1.6f, -1.2f)); clampProp.rotation = truck.rotation;
                float share = r.ClampMax > 0f ? Mathf.Clamp01(r.ClampHp / r.ClampMax) : 0f;
                var top = truck.position + Vector3.up * 7.2f; var face = truck.rotation;
                clampTrack.position = top; clampTrack.rotation = face;
                clampBar.rotation = face; var s = clampBar.localScale; s.x = Mathf.Max(0.05f, BarW * share); clampBar.localScale = s;
                clampBar.position = top - face * Vector3.right * (BarW * (1f - share) * 0.5f);
            }
            else if (c != null)
            {
                clampProp.position = new Vector3(c.X, c.Y + Mathf.Max(2f, c.H * 0.8f), c.Z); clampProp.rotation = Quaternion.Euler(0f, c.Head * Mathf.Rad2Deg, 0f);
            }
            if (clampTrack.gameObject.activeSelf != ClampOnTruck) { clampTrack.gameObject.SetActive(ClampOnTruck); clampBar.gameObject.SetActive(ClampOnTruck); }
            if (prop) clampLamp.enabled = reduced || Mathf.Repeat(clock * 2f, 1f) < 0.6f;   // a 2 Hz blink, steady under reduced effects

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
            RingCalling = !r.Delivered && t.Alive && ConvoyRaceText.RingEmpty(r);
            if (RingCalling)
            {
                var sod = ConvoyLook.Sodium; sod.a = reduced ? 1f : 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(clock * Mathf.PI * 1.5f));
                nearRing.Colour(sod, new Color(sod.r, sod.g, sod.b, 0.08f));
            }

            dressing?.Tick(r, clock, reduced);
            cues.Tick(r);
            var comms = runner != null && runner.Hud != null ? runner.Hud.Comms : null;
            radio.Tick(dt, r, comms);
        }
    }
}
