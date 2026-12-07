using System;
using System.Collections.Generic;
using Hardlight.Runtime.Mission;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // Convoy fun round 2, step 5 (GDD-D195, plan design/plans/2026-11-23-convoy-fun-rounds.md, Round 2): the hazard tells and the spawn doors, views only.
    // It reads Raid.Hazards (state, T, TellTicks) and Raid.Doors (Shut, the band ahead) each frame and plays the one-shots on HazardTripped, HazardFire,
    // HazardEnd, DoorOpen and DoorShut. It never writes a rule (TDD-D16); the sim never waits for it (the drop's hit-stop is HlFeel.HoldFrame, client only).
    //   armed    an amber outline round the trigger box and a pulsing amber diamond over it (within MarkerR of my mech); an amber footprint on each rect
    //            (within FootR, GDD-D195's 60 m)
    //   tell     the diamond and outline go red and blink at TellHz, red lamps on the rect's corners, a red square closing on the rect's centre over the
    //            tell (the countdown), a siren sting and the tell tone
    //   pour     a molten sheet from the trigger into the rect, heat haze over it while the pool burns (HazardFx draws the orange pool, its hiss and its
    //            cooling crust from PoolStart and PoolEnd), a light shake by distance
    //   drop     a slab slams into the rect: boom and crumble, dust round the rect, shards, a shake by distance; kills between its fire and its end
    //            (the same tick) hold the frame and pop "CRUSHED xN" over the rect
    //   end      the footprint cools to a dark crust and fades; the trigger's lamp goes dark for good
    //   doors    a red lamp over each door in the band the next spawn comes from (DoorAheadLo..Hi ahead of the truck); a ground mouth's shutter rolls up,
    //            a drone hatch flips with sparks; a sealed door's shutter slams, dust, and "DOOR SEALED" over it
    // Pooled: views built once a raid; tags from a fixed pool; no allocation per frame. Never strobes (TellHz under 3 Hz); reduced effects: no pulse, no blink,
    // no wobble, halved bursts, the shake and hold through FeelSettings.

    /// Pure numbers and maps behind the hazard and door views; the EditMode tests read them.
    public static class ConvoyHazardFeel
    {
        public const float MarkerR = 140f, FootR = 60f;              // the diamond shows within MarkerR of my mech; the footprint within FootR (GDD-D195)
        public const float ArmedHz = 1.2f, TellHz = 2.5f, PulseScale = 0.18f;
        public const float FootLift = 0.14f, FootAlpha = 0.16f, TellFill = 0.42f, LineAlpha = 0.85f;
        public const float SheetLife = 0.9f, SheetW = 2.6f, DropFall = 0.18f, SlabHold = 1.2f, SlabSink = 0.6f, CoolLife = 2.4f;
        public const float DoorOpenTime = 0.7f, DoorHold = 2.6f, HatchFlip = 0.28f, HatchHold = 1.6f, SlamTime = 0.12f, DoorH = 7f, LampUp = 8.6f;
        public const float TagLife = 2.4f, TagRise = 3f, TagH = 1.6f;
        public const int Tags = 4;
        public const string Sealed = "DOOR SEALED";

        /// The drop's shake at `metres` from the lens: loud near, gone far (FeelCues.Falloff); the budget caps it.
        public static float DropShake(float metres) => 0.6f * FeelCues.Falloff(metres);
        public static float PourShake(float metres) => 0.12f * FeelCues.Falloff(metres);
        public static float SlamShake(float metres) => 0.25f * FeelCues.Falloff(metres);

        /// The held frame for a drop's kills: none without one, a short beat that grows a little with the count and is capped (FeelSettings drops it when reduced).
        public static float Hold(int kills) => kills <= 0 ? 0f : Mathf.Min(0.06f + 0.02f * kills, 0.12f);

        /// "CRUSHED x3" (the pool chip's words, HazardFeel.CrushText).
        public static string Crushed(int kills) => HazardFeel.CrushText + kills;

        /// The tell's share left, 1 at the trip to 0 at the fire.
        public static float TellLeft(int t, int ticks) => ticks <= 0 ? 0f : Mathf.Clamp01(1f - t / (float)ticks);

        /// The diamond's scale: a slow pulse armed, a blink-step in the tell; steady with reduced effects.
        public static float MarkerScale(HazardState s, float time, bool reduced)
        {
            if (reduced) return 1f;
            if (s == HazardState.Armed) return 1f + PulseScale * (0.5f + 0.5f * Mathf.Sin(time * ArmedHz * 2f * Mathf.PI));
            if (s == HazardState.Tell) return 1.25f;
            return 1f;
        }

        /// The tell's blink: on for 60% of each 1/TellHz (2.5 Hz, under the 3 Hz strobe line); always on with reduced effects.
        public static bool BlinkOn(float time, bool reduced) => reduced || Mathf.Repeat(time * TellHz, 1f) < 0.6f;

        /// The colour of a hazard's lamp by state: amber armed, red in the tell, grey once it has fired.
        public static Color Lamp(HazardState s) => s == HazardState.Armed ? ConvoyLook.Sodium : s == HazardState.Tell ? ConvoyLook.Red : ConvoyLook.Grey;

        /// The footprint shows only through the tell (kr0 2026-12-01, 09508d2a: "they don't need a big zone drawn on the floor"); a live pour's pool is HazardFx's.
        /// FootR stays the distance the Krew's first hazard line keys on (RaceRadio).
        public static bool FootDue(HazardState s, float metres) => s == HazardState.Tell;

        /// kr0 2026-12-07 (09508d2a): the hazard's area on the floor shows only through the short tell, while a live floor burns, and while a pour's
        /// or a live floor's crust cools (`cooling`); never while armed, and a drop or a burst leaves no zone behind (its blast is the read).
        public static bool ZoneShown(HazardState s, HazardKind kind, bool cooling)
            => s == HazardState.Tell || (s == HazardState.Live && kind == HazardKind.Live) || (cooling && (kind == HazardKind.Pour || kind == HazardKind.Live));

        /// The trip's progress, 0 to 1: the weighted hits now on the trigger over MissionTune.HazTripHits (the sim's own numbers); 0 when not armed.
        public static float Progress(ConvoyHazard hz, Raid r)
            => hz == null || r == null || hz.State != HazardState.Armed || r.Tune.HazTripHits <= 0f ? 0f : Mathf.Clamp01(hz.Hit / r.Tune.HazTripHits);

        /// kr0 2026-12-01 (09508d2a, bb87ab33): an armed prop answers every hit: the diamond pops (HitPop of its size, gone in HitPopTime) and grows
        /// with the trip's progress (up to TripGrow at the last hit before it trips), so the pilot sees it is breaking and a few more shots finish it.
        public const float HitPop = 0.45f, HitPopTime = 0.22f, TripGrow = 0.5f, FireHold = 0.05f;
        public static float HitScale(float sinceHit, float progress, bool reduced)
        {
            float grow = 1f + TripGrow * Mathf.Clamp01(progress);
            if (reduced || sinceHit < 0f || sinceHit >= HitPopTime) return grow;
            return grow * (1f + HitPop * (1f - sinceHit / HitPopTime));
        }

        /// A door's lamp is lit while it is in the band the next spawn comes from (and not sealed).
        public static bool DoorLit(Raid r, ConvoyDoor d)
        {
            if (r == null || r.Truck == null || d == null || d.Shut || r.Delivered) return false;
            float arc = r.Truck.Arc;
            return d.Rec.RouteM >= arc + r.Tune.DoorAheadLo && d.Rec.RouteM <= arc + r.Tune.DoorAheadHi;
        }

        /// The sounds of a hazard or door event, played at its point (Sfx.None: none). Proportional: a hatch is a clank, a drop is the loud one.
        public static Cue For(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.HazardTripped: return new Cue { Sound = Sfx.FarSiren, Volume = 0.75f, Pitch = 1.45f };   // the siren sting
                case HlEv.HazardFire:
                    if (e.B == (int)HazardKind.Burst) return new Cue { Sound = Sfx.Boom, Volume = 1f, Pitch = 0.6f };            // GDD-D206: the bottle goes up
                    if (e.B == (int)HazardKind.Live) return new Cue { Sound = Sfx.BlackoutZap, Volume = 0.9f, Pitch = 0.8f };    // the floor goes live
                    return e.B == (int)HazardKind.Drop ? new Cue { Sound = Sfx.Boom, Volume = 1f, Pitch = 0.5f } : new Cue { Sound = Sfx.Whoosh, Volume = 0.85f, Pitch = 0.45f };
                case HlEv.DoorOpen: return e.B == 0 ? new Cue { Sound = Sfx.Creak, Volume = 0.55f, Pitch = 1.4f } : new Cue { Sound = Sfx.Clang, Volume = 0.45f, Pitch = 1.6f };
                case HlEv.DoorShut: return new Cue { Sound = Sfx.Clang, Volume = 1f, Pitch = 0.45f };
                default: return default;
            }
        }

        /// The second layer: the tell's tone under the siren, the drop's crumble, the pour's hiss, the slam's boom.
        public static Cue Second(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.HazardTripped: return new Cue { Sound = Sfx.Tell, Volume = 0.6f, Pitch = 0.8f };
                case HlEv.HazardFire:
                    if (e.B == (int)HazardKind.Burst) return new Cue { Sound = Sfx.MortarBoom, Volume = 0.8f, Pitch = 0.7f };
                    if (e.B == (int)HazardKind.Live) return new Cue { Sound = Sfx.PowerBuzz, Volume = 0.7f, Pitch = 0.6f };
                    return e.B == (int)HazardKind.Drop ? new Cue { Sound = Sfx.Crumble, Volume = 0.9f, Pitch = 0.8f } : new Cue { Sound = Sfx.Overheat, Volume = 0.7f, Pitch = 0.6f };
                case HlEv.DoorShut: return new Cue { Sound = Sfx.Boom, Volume = 0.6f, Pitch = 0.8f };
                default: return default;
            }
        }
    }

    /// The Convoy's hazard and door views (see the header). Built by ConvoyView once a raid has records; `feel` and `runner` may be null (tests).
    public sealed partial class ConvoyHazardTells
    {
        sealed class HazView
        {
            public ConvoyHazard Hz; public Transform Root, Marker, Diamond; public Renderer[] MarkR; public HazardState Shown = (HazardState)255;
            public float HitSeen, SinceHit = -1f;   // kr0 2026-12-01: the trip progress last drawn, and the seconds since its last hit (-1 none)
            public GroundShape[] Foot; public GroundShape[] Close; public Transform[] Lamps; public Renderer[] LampR;
            public Transform Sheet, Slab; public Transform[] Haze; public float SheetT = -1f, SlabT = -1f, CoolT = -1f, SlabY0, SlabY1;
            public Vector3 Centre, AreaC; public float AreaY;  public ConvoyHazardProp Prop;   // kr0 2026-12-01: the 3D prop at the trigger (ConvoyHazardProps.cs)
            // GDD-D206 (ConvoyHazardTells.Crew.cs): a burst's disc and its countdown ring, the fireball and shock rings, a live floor's arcs, the warning latch
            public GroundShape Disc, DiscClose, Fireball, Shock; public LineRenderer[] Arc; public float DiscR, BurstT = -1f, LiveT = -1f; public int ArcShown = -1; public bool Warned;
        }

        sealed class DoorView
        {
            public ConvoyDoor Door; public Transform Root, Shutter, Hatch, HatchPivot, Lamp; public Renderer LampR; public bool Lit = true;
            public float OpenT = -1f, HatchT = -1f, SlamT = -1f; public bool Sealed;
        }

        sealed class Tag { public TextMesh Text; public Vector3 At; public float Age = -1f; public Color Colour; }

        readonly Func<Color, bool, Material> mat;
        readonly HlFeel feel; readonly HlRunner runner;
        readonly Transform root;
        readonly List<HazView> hazards = new List<HazView>();
        readonly List<DoorView> doors = new List<DoorView>();
        readonly Tag[] tags = new Tag[ConvoyHazardFeel.Tags];
        readonly Vector3[] four = new Vector3[4];
        Material hazeMat; Font font; Material tagMat;
        int dropOpen = int.MinValue, dropKills;
        float clock;

        // ---- what the tests read
        public int HazardViews => hazards.Count;
        public int DoorViews => doors.Count;
        public bool MarkerShown(int i) => hazards[i].Marker.gameObject.activeSelf;
        public Color MarkerColour(int i) => ConvoyHazardFeel.Lamp(hazards[i].Shown);
        public bool FootShown(int i) => hazards[i].Foot.Length > 0 && hazards[i].Foot[0].Go.activeSelf;
        public bool CountdownShown(int i) => hazards[i].Close.Length > 0 && hazards[i].Close[0].Go.activeSelf;
        public bool SheetShown(int i) => hazards[i].Sheet.gameObject.activeSelf;
        public bool SlabShown(int i) => hazards[i].Slab.gameObject.activeSelf;
        public bool DoorLampLit(int i) => doors[i].Lit;
        public bool ShutterShown(int i) => doors[i].Shutter.gameObject.activeSelf;
        public bool HatchShown(int i) => doors[i].Hatch.gameObject.activeSelf;
        public bool DoorSealedShown(int i) => doors[i].Sealed;
        public int LastCrushed { get; private set; }
        public string TagText(int i) => tags[i] != null && tags[i].Age >= 0f ? tags[i].Text.text : "";
        public bool TagShowing(string text) { foreach (var t in tags) if (t != null && t.Age >= 0f && t.Text.text == text) return true; return false; }
        public Transform Root => root;

        ConvoyHazardTells(Transform parent, Func<Color, bool, Material> m, HlFeel f, HlRunner r)
        {
            mat = m; feel = f; runner = r;
            root = new GameObject("convoy hazards and doors").transform; root.SetParent(parent, false);
        }

        /// Views for the raid's hazard and door records (null when it has none).
        public static ConvoyHazardTells Build(Transform parent, Raid r, Func<Color, bool, Material> m, HlFeel f = null, HlRunner runner = null)
        {
            if (r == null || (r.Hazards.Count == 0 && r.Doors.Count == 0)) return null;
            var t = new ConvoyHazardTells(parent, m, f, runner);
            foreach (var hz in r.Hazards) t.hazards.Add(t.MakeHazard(r, hz));
            foreach (var d in r.Doors) t.doors.Add(t.MakeDoor(d));
            return t;
        }

        public void Destroy()
        {
            foreach (var h in hazards) { h.Prop?.Destroy(); foreach (var g in h.Foot) g.Destroy(); foreach (var g in h.Close) g.Destroy(); DestroyCrew(h); }
            Kill(hazeMat); Kill(tagMat); Kill(arcMat);
            if (root != null) Kill(root.gameObject);
        }

        static void Kill(UnityEngine.Object o) { if (o == null) return; if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o); }

        Transform Part(Transform parent, string name, Vector3 pos, Vector3 size, Material m, Quaternion? rot = null)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = size; if (rot.HasValue) go.transform.localRotation = rot.Value;
            go.GetComponent<MeshFilter>().sharedMesh = PrimitiveMeshes.Get(PrimitiveType.Cube);
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            return go.transform;
        }

        // ---- build

        HazView MakeHazard(Raid r, ConvoyHazard hz)
        {
            var rec = hz.Rec; var v = new HazView { Hz = hz };
            v.Root = new GameObject("hazard " + rec.Id).transform; v.Root.SetParent(root, false);
            v.Centre = new Vector3(rec.CX, rec.CY, rec.CZ);
            // the trigger: an outline round its box and a diamond over it
            v.Marker = new GameObject("trigger marker").transform; v.Marker.SetParent(v.Root, false); v.Marker.position = v.Centre;
            var amber = mat(ConvoyLook.Sodium, true); var parts = new List<Renderer>();
            float x = Mathf.Max(0.5f, rec.TW) * 0.5f, y = Mathf.Max(0.5f, rec.TH) * 0.5f, z = Mathf.Max(0.5f, rec.TD) * 0.5f, w = 0.16f;
            for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2)
            {
                parts.Add(Part(v.Marker, "edge x", new Vector3(0f, a * y, b * z), new Vector3(x * 2f + w, w, w), amber).GetComponent<Renderer>());
                parts.Add(Part(v.Marker, "edge y", new Vector3(a * x, 0f, b * z), new Vector3(w, y * 2f + w, w), amber).GetComponent<Renderer>());
                parts.Add(Part(v.Marker, "edge z", new Vector3(a * x, b * y, 0f), new Vector3(w, w, z * 2f + w), amber).GetComponent<Renderer>());
            }
            v.Diamond = Part(v.Marker, "diamond", new Vector3(0f, y + 1.6f, 0f), new Vector3(1.1f, 1.1f, 0.3f), amber, Quaternion.Euler(0f, 0f, 45f));
            parts.Add(v.Diamond.GetComponent<Renderer>());
            v.MarkR = parts.ToArray();
            // the area: a footprint and the countdown square per rect, corner lamps
            int n = rec.Rects.Length;
            v.Foot = new GroundShape[n]; v.Close = new GroundShape[n];
            var lamps = new List<Transform>(); var red = mat(ConvoyLook.Red, true);
            float ax = 0f, az = 0f, ay = 0f;
            for (int i = 0; i < n; i++)
            {
                var a = rec.Rects[i];
                v.Foot[i] = GroundShape.Make(v.Root, "footprint " + i); v.Foot[i].Line.widthMultiplier = 0.45f;
                Corners(a, ConvoyHazardFeel.FootLift); v.Foot[i].SetQuad(four);
                v.Close[i] = GroundShape.Make(v.Root, "countdown " + i); v.Close[i].Line.widthMultiplier = 0.35f; v.Close[i].Go.SetActive(false);
                foreach (var c in new[] { new Vector3(a.X0, a.Y, a.Z0), new Vector3(a.X1, a.Y, a.Z0), new Vector3(a.X1, a.Y, a.Z1), new Vector3(a.X0, a.Y, a.Z1) })
                    lamps.Add(Part(v.Root, "warning lamp", c + Vector3.up * 0.6f, new Vector3(0.7f, 1.2f, 0.7f), red));
                ax += (a.X0 + a.X1) * 0.5f; az += (a.Z0 + a.Z1) * 0.5f; ay += a.Y;
            }
            v.AreaC = n > 0 ? new Vector3(ax / n, ay / n, az / n) : new Vector3(rec.CX, rec.TY, rec.CZ); v.AreaY = v.AreaC.y;
            if (CrewHazardFeel.IsDisc(rec)) MakeDisc(r, v, lamps, red);   // a burst's area is its disc (GDD-D206)
            MakeCrew(r, v);
            v.Prop = ConvoyHazardProp.Build(v.Root, rec, mat);   // seen from any range; the amber marker stays the in-range tell
            // kr0 2026-12-02 (95f5fe01): a hazard with its own prop is not boxed in a wireframe; only the diamond stays over it
            if (v.Prop != null) foreach (var mr in v.MarkR) if (mr != v.Diamond.GetComponent<Renderer>()) mr.enabled = false;
            v.Lamps = lamps.ToArray(); v.LampR = new Renderer[v.Lamps.Length];
            for (int i = 0; i < v.Lamps.Length; i++) { v.LampR[i] = v.Lamps[i].GetComponent<Renderer>(); v.Lamps[i].gameObject.SetActive(false); }
            // the pour's sheet and haze, the drop's slab: hidden until it fires
            v.Sheet = Part(v.Root, "slag sheet", Vector3.zero, Vector3.one, mat(HazardFeel.Slag, true)); v.Sheet.gameObject.SetActive(false);
            v.Haze = new Transform[3];
            if (hazeMat == null) { hazeMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "heat haze" }; hazeMat.color = new Color(1f, 0.62f, 0.3f, 0.07f); }
            for (int i = 0; i < v.Haze.Length; i++)
            {
                var g = new GameObject("heat haze " + i, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(v.Root, false);
                g.GetComponent<MeshFilter>().sharedMesh = PrimitiveMeshes.Get(PrimitiveType.Quad);
                var mr = g.GetComponent<MeshRenderer>(); mr.sharedMaterial = hazeMat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
                v.Haze[i] = g.transform; g.SetActive(false);
            }
            Vector3 size = Vector3.one * 4f;
            if (n > 0) { var a0 = rec.Rects[0]; size = new Vector3((a0.X1 - a0.X0) * 0.9f, 1.6f, (a0.Z1 - a0.Z0) * 0.9f); }
            v.Slab = Part(v.Root, "falling slab", v.AreaC, size, mat(StatePalette.Gunmetal, false)); v.Slab.gameObject.SetActive(false);
            Part(v.Slab, "slab band", new Vector3(0f, 0.52f, 0f), new Vector3(1.02f, 0.12f, 0.3f), mat(StatePalette.HazardLight, false));
            v.SlabY0 = Mathf.Max(rec.TY, v.AreaY + 6f); v.SlabY1 = v.AreaY + size.y * 0.5f;
            return v;
        }

        void Corners(HazardRect a, float lift, float k = 1f)
        {
            float cx = (a.X0 + a.X1) * 0.5f, cz = (a.Z0 + a.Z1) * 0.5f, hx = (a.X1 - a.X0) * 0.5f * k, hz = (a.Z1 - a.Z0) * 0.5f * k, y = a.Y + lift;
            four[0] = new Vector3(cx - hx, y, cz - hz); four[1] = new Vector3(cx + hx, y, cz - hz); four[2] = new Vector3(cx + hx, y, cz + hz); four[3] = new Vector3(cx - hx, y, cz + hz);
        }

        DoorView MakeDoor(ConvoyDoor d)
        {
            var rec = d.Rec; var v = new DoorView { Door = d };
            v.Root = new GameObject("door " + rec.Id).transform; v.Root.SetParent(root, false);
            v.Root.position = new Vector3(rec.X, rec.Y, rec.Z); v.Root.rotation = Quaternion.Euler(0f, rec.Facing * 90f, 0f);
            float wide = rec.Facing == 0 || rec.Facing == 2 ? rec.MX1 - rec.MX0 : rec.MZ1 - rec.MZ0; wide = Mathf.Max(6f, wide);
            // the shutter: hidden while the kit's door prop stands; drawn only while it rolls, and for good once sealed
            v.Shutter = new GameObject("shutter").transform; v.Shutter.SetParent(v.Root, false);
            Part(v.Shutter, "shutter slats", new Vector3(0f, -0.5f, 0f), new Vector3(wide, 1f, 0.35f), mat(StatePalette.Gunmetal, false));
            for (int i = 0; i < 5; i++) Part(v.Shutter, "shutter band", new Vector3(-wide * 0.4f + i * wide * 0.2f, -0.5f, 0.2f), new Vector3(wide * 0.1f, 1f, 0.05f), mat(i % 2 == 0 ? StatePalette.HazardLight : StatePalette.Ink, false));
            v.Shutter.localPosition = new Vector3(0f, ConvoyHazardFeel.DoorH, 0f); v.Shutter.gameObject.SetActive(false);
            // the hatch over it: a plate on a pivot at its back edge
            v.HatchPivot = new GameObject("hatch pivot").transform; v.HatchPivot.SetParent(v.Root, false);
            v.HatchPivot.position = new Vector3(rec.X, Mathf.Max(rec.HatchY, rec.Y + ConvoyHazardFeel.DoorH) + 0.1f, rec.Z); v.HatchPivot.localPosition += v.HatchPivot.localRotation * new Vector3(0f, 0f, -2.5f);
            v.Hatch = Part(v.HatchPivot, "hatch", new Vector3(0f, 0f, 2.5f), new Vector3(5f, 0.35f, 5f), mat(StatePalette.GunmetalDark, false));
            Part(v.Hatch, "hatch band", new Vector3(0f, 0.6f, 0f), new Vector3(0.9f, 0.4f, 0.12f), mat(StatePalette.HazardLight, false));
            v.Hatch.gameObject.SetActive(false);
            // the lamp over the mouth
            v.Lamp = Part(v.Root, "door lamp", new Vector3(0f, ConvoyHazardFeel.LampUp, 0.6f), new Vector3(1.3f, 0.9f, 0.9f), mat(ConvoyLook.Grey, false));
            v.LampR = v.Lamp.GetComponent<Renderer>(); SetLamp(v, false);
            return v;
        }

        void SetLamp(DoorView v, bool on)
        {
            if (v.Lit == on) return;
            v.Lit = on; v.LampR.sharedMaterial = mat(on ? ConvoyLook.Red : ConvoyLook.Grey, on);
        }

        // ---- events

        HazView Find(int id) { foreach (var h in hazards) if (h.Hz.Rec.Id == id) return h; return null; }
        DoorView FindDoor(int id) { foreach (var d in doors) if (d.Door.Rec.Id == id) return d; return null; }

        public void OnSim(in HlEvent e, Raid r)
        {
            bool reduced = FeelSettings.Reduced;
            var at = new Vector3(e.X, e.Y, e.Z);
            switch (e.Type)
            {
                case HlEv.HazardTripped:
                    Play(e, at);
                    TrippedCrew(e, r);   // EX-6: TRIPS SITE n ALARM over a quiet Sabotage site's hazard
                    break;
                case HlEv.HazardSweep:   // the sim's arm angle each tick (H8)
                    Sweep(e.A, at, e.X2, e.V, e.Y2, e.Z2);
                    break;
                case HlEv.HazardFire:
                    {
                        Play(e, at);
                        if (feel != null && e.B != (int)HazardKind.Sweep && Metres(at) < 60f) feel.HoldFrame(ConvoyHazardFeel.FireHold);   // kr0 2026-12-01 (bb87ab33): every blast near me lands with a beat
                        var v = Find(e.A); if (v == null || e.B == (int)HazardKind.Sweep) break;   // a sweep draws through HazardSweep
                        FireProp(v, reduced);   // kr0 2026-12-07 (bb87ab33): the prop's charge goes up (ConvoyHazardTells.Crew.cs)
                        if (e.B == (int)HazardKind.Burst) { FireBurst(v, reduced); break; }      // GDD-D206 (ConvoyHazardTells.Crew.cs)
                        if (e.B == (int)HazardKind.Live) { FireLive(v); break; }
                        if (e.B == (int)HazardKind.Drop)
                        {
                            dropOpen = e.A; dropKills = 0;
                            v.SlabT = 0f; v.Slab.gameObject.SetActive(true); v.Slab.position = new Vector3(v.AreaC.x, v.SlabY0, v.AreaC.z);
                            if (feel != null)
                            {
                                feel.Bursts.Floor(v.AreaY - 1f);
                                foreach (var a in v.Hz.Rec.Rects)
                                    for (float x = a.X0 + 2f; x < a.X1; x += 6f) { feel.Bursts.Emit(Burst.DustRing, new Vector3(x, a.Y, a.Z0), HazardFeel.Count(6, reduced), Vector3.zero, 3f); feel.Bursts.Emit(Burst.DustRing, new Vector3(x, a.Y, a.Z1), HazardFeel.Count(6, reduced), Vector3.zero, 3f); }
                                feel.Bursts.Emit(Burst.Shards, v.AreaC + Vector3.up * 2f, HazardFeel.Count(30, reduced), Vector3.zero, 3.5f);
                                feel.CameraFx.Shake.Add(ConvoyHazardFeel.DropShake(Metres(v.AreaC)));
                            }
                        }
                        else
                        {
                            v.SheetT = 0f; v.Sheet.gameObject.SetActive(true); PlaceSheet(v, 1f);
                            if (feel != null)
                            {
                                feel.Bursts.Emit(Burst.Sparks, v.Centre, HazardFeel.Count(20, reduced), Vector3.down, 1.5f, HazardFeel.Slag);
                                feel.CameraFx.Shake.Add(ConvoyHazardFeel.PourShake(Metres(v.AreaC)));
                            }
                        }
                        break;
                    }
                case HlEv.EnemyKilled:
                    if (dropOpen != int.MinValue) dropKills++;   // a drop's kills land between its fire and its end, in the same tick
                    break;
                case HlEv.EnemyHit:
                    if (e.B == Raid.LiveHitB) LiveFeet(e, r, reduced);   // a live floor's pulse: cyan at the feet (the cue table is silent for it)
                    break;
                case HlEv.MechHit:
                    if (e.B == Raid.LiveMechB) LiveMine(e);
                    break;
                case HlEv.HazardEnd:
                    {
                        var v = Find(e.A);
                        // GDD-D206 GF-7: HazardEnd carries the kills (V) for every kind; a drop's own count stands in for a sim without it
                        int kills = Mathf.Max(Mathf.RoundToInt(e.V), e.A == dropOpen ? dropKills : 0);
                        var kind = (HazardKind)e.B;
                        if (e.A == dropOpen) { LastCrushed = kills; dropOpen = int.MinValue; dropKills = 0; if (kills > 0 && feel != null) feel.HoldFrame(ConvoyHazardFeel.Hold(kills)); }
                        else if (kind == HazardKind.Burst && feel != null) { float hold = CrewHazardFeel.BurstHold(kills); if (hold > 0f) feel.HoldFrame(hold); }
                        var tag = CrewHazardFeel.KillText(kind, kills);
                        if (tag != null) { LastKillTag = tag; ShowTag(tag, (v != null ? v.AreaC : at) + Vector3.up * 5f, CrewHazardFeel.Tripper(v != null ? v.Hz.By : -1)); }
                        if (kind == HazardKind.Live && v != null) EndLive(v);
                        if (v != null) v.CoolT = 0f;
                        break;
                    }
                case HlEv.DoorOpen:
                    {
                        Play(e, at);
                        var v = FindDoor(e.A); if (v == null || v.Sealed) break;
                        if (e.B == 0) { v.OpenT = 0f; v.Shutter.gameObject.SetActive(true); }
                        else
                        {
                            v.HatchT = 0f; v.Hatch.gameObject.SetActive(true);
                            if (feel != null) feel.Bursts.Emit(Burst.Sparks, v.HatchPivot.position + Vector3.up * 0.4f, HazardFeel.Count(16, reduced), Vector3.up, 1.2f);
                        }
                        break;
                    }
                case HlEv.DoorShut:
                    {
                        Play(e, at);
                        var v = FindDoor(e.A); if (v == null) break;
                        v.Sealed = true; v.SlamT = 0f; v.OpenT = -1f; v.Shutter.gameObject.SetActive(true); SetLamp(v, false);
                        var mouth = new Vector3(v.Door.Rec.MouthX, v.Door.Rec.Y, v.Door.Rec.MouthZ);
                        if (feel != null)
                        {
                            feel.Bursts.Emit(Burst.Dust, mouth + Vector3.up, HazardFeel.Count(16, reduced), Vector3.up * 0.4f, 3f);
                            feel.CameraFx.Shake.Add(ConvoyHazardFeel.SlamShake(Metres(mouth)));
                        }
                        ShowTag(ConvoyHazardFeel.Sealed, v.Root.position + Vector3.up * (ConvoyHazardFeel.LampUp + 2.5f), ConvoyLook.Cyan);
                        break;
                    }
            }
        }

        Vector3 Focus(Vector3 fallback) => runner != null && runner.Chase != null ? runner.Chase.Pivot : runner != null && runner.Cam != null ? runner.Cam.transform.position : fallback;
        float Metres(Vector3 at) => Vector3.Distance(at, Focus(at));

        void Play(in HlEvent e, Vector3 at)
        {
            if (feel == null) return;
            float k = Mathf.Lerp(0.35f, 1f, FeelCues.Falloff(Metres(at)));
            var a = ConvoyHazardFeel.For(e); if (a.Sound != Sfx.None) feel.Audio.Play(a.Sound, a.Volume * k, a.Pitch, at);
            var b = ConvoyHazardFeel.Second(e); if (b.Sound != Sfx.None) feel.Audio.Play(b.Sound, b.Volume * k, b.Pitch, at);
        }

        void PlaceSheet(HazView v, float thick)
        {
            var top = v.Centre; var foot = new Vector3(v.AreaC.x, v.AreaY, v.AreaC.z);
            var d = foot - top; float len = Mathf.Max(0.5f, d.magnitude);
            v.Sheet.position = (top + foot) * 0.5f;
            v.Sheet.rotation = Quaternion.FromToRotation(Vector3.up, d / len);
            v.Sheet.localScale = new Vector3(ConvoyHazardFeel.SheetW * thick, len, ConvoyHazardFeel.SheetW * 0.4f * thick);
        }

        // ---- the sweep hook (Foundry M4b's H8 crane sweep: pivot (270, 0, 91), a 10 m arm over 0 to 180 degrees, 6 m up). The sim's HazardKind.Sweep and
        // the event that carries the arm angle are not on main yet (2026-11-23): when they land, call Sweep from OnSim with the hazard id, the pivot, the
        // arm length, the angle in degrees (0 along +x, counter-clockwise seen from above) and the height. It draws a hazard-banded arm and plays a
        // whoosh each time the arm has swung SweepWhooshDeg since the last one. OnSim calls it from HlEv.HazardSweep.

        // H8 round 2: the arm, a red ground band under it the width of its load (the reach), and a trail of the band's last 1 s of swing that narrows away.
        sealed class SweepView
        {
            public Transform Arm, Band; public Transform[] Trail = new Transform[TrailN]; public float[] Age = new float[TrailN], Len = new float[TrailN];
            public int Next; public float LastDeg, LastTrailDeg, Called = -99f, Width = 3f;
        }
        public const int TrailN = 14; public const float TrailLife = 1f, TrailStepDeg = 5f, BandIdle = 0.3f, SweepBandW = 3f;
        readonly Dictionary<int, SweepView> sweepArms = new Dictionary<int, SweepView>();
        public const float SweepWhooshDeg = 45f;
        public int SweepArms => sweepArms.Count;
        public bool SweepBandShown(int id) => sweepArms.TryGetValue(id, out var v) && v.Band.gameObject.activeSelf;
        public int SweepTrailShown(int id) { int n = 0; if (sweepArms.TryGetValue(id, out var v)) foreach (var t in v.Trail) if (t != null && t.gameObject.activeSelf) n++; return n; }

        /// The arm's tip for a pivot, a length and an angle (degrees, 0 along +x, turning toward +z).
        public static Vector3 SweepTip(Vector3 pivot, float len, float deg) => pivot + new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), 0f, Mathf.Sin(deg * Mathf.Deg2Rad)) * len;

        void LayBand(Transform t, Vector3 pivot, float len, float deg, float width)
        {
            var dir = SweepTip(Vector3.zero, 1f, deg);
            t.position = new Vector3(pivot.x, pivot.y + 0.12f, pivot.z) + dir * (len * 0.5f); t.rotation = Quaternion.LookRotation(dir); t.localScale = new Vector3(width, 0.08f, len);
        }

        public void Sweep(int id, Vector3 pivot, float len, float deg, float height, float width = SweepBandW)
        {
            if (width <= 0.1f) width = SweepBandW;
            if (!sweepArms.TryGetValue(id, out var sv))
            {
                sv = new SweepView { LastDeg = deg, LastTrailDeg = deg };
                sv.Arm = new GameObject("sweep arm " + id).transform; sv.Arm.SetParent(root, false);
                Part(sv.Arm, "arm", new Vector3(0f, 0f, 0.5f), new Vector3(1.2f, 1.2f, 1f), mat(StatePalette.Gunmetal, false));
                Part(sv.Arm, "arm band", new Vector3(0f, 0.62f, 0.5f), new Vector3(1.25f, 0.1f, 1f), mat(StatePalette.HazardLight, false));
                Part(sv.Arm, "arm lamp", new Vector3(0f, 0.9f, 0.97f), new Vector3(0.5f, 0.5f, 0.05f), mat(ConvoyLook.Red, true));
                sv.Band = Part(root, "sweep band " + id, Vector3.zero, Vector3.one, mat(ConvoyLook.Red, true));
                for (int i = 0; i < TrailN; i++) { sv.Trail[i] = Part(root, "sweep trail " + id + "." + i, Vector3.zero, Vector3.one, mat(ConvoyLook.Red, true)); sv.Trail[i].gameObject.SetActive(false); sv.Age[i] = -1f; }
                sweepArms[id] = sv;
            }
            sv.Called = clock; sv.Width = width;
            var foot = new Vector3(pivot.x, pivot.y + height, pivot.z);
            var dir = SweepTip(Vector3.zero, 1f, deg);
            sv.Arm.position = foot; sv.Arm.rotation = Quaternion.LookRotation(dir); sv.Arm.localScale = new Vector3(1f, 1f, Mathf.Max(0.5f, len));
            if (!sv.Band.gameObject.activeSelf) sv.Band.gameObject.SetActive(true);
            LayBand(sv.Band, pivot, len, deg, width);
            if (Mathf.Abs(deg - sv.LastTrailDeg) >= TrailStepDeg)   // the last band stays behind and narrows away
            {
                int k = sv.Next; sv.Next = (k + 1) % TrailN; sv.LastTrailDeg = deg;
                LayBand(sv.Trail[k], pivot, len, deg, width * 0.7f); sv.Len[k] = len; sv.Age[k] = 0f; sv.Trail[k].gameObject.SetActive(true);
            }
            if (Mathf.Abs(deg - sv.LastDeg) >= SweepWhooshDeg)
            {
                sv.LastDeg = deg;
                if (feel != null) { var tip = SweepTip(foot, len, deg); feel.Audio.Play(Sfx.Whoosh, 0.8f * Mathf.Lerp(0.35f, 1f, FeelCues.Falloff(Metres(tip))), 0.7f, tip); }
            }
        }

        void TickSweeps(float dt)
        {
            foreach (var kv in sweepArms)
            {
                var sv = kv.Value;
                if (sv.Band.gameObject.activeSelf && clock - sv.Called > BandIdle) sv.Band.gameObject.SetActive(false);   // the swing is over: no standing band
                for (int i = 0; i < TrailN; i++)
                {
                    if (sv.Age[i] < 0f) continue;
                    sv.Age[i] += dt;
                    if (sv.Age[i] >= TrailLife) { sv.Age[i] = -1f; sv.Trail[i].gameObject.SetActive(false); continue; }
                    var sc = sv.Trail[i].localScale; sc.x = sv.Width * 0.7f * (1f - sv.Age[i] / TrailLife); sv.Trail[i].localScale = sc;
                }
            }
        }

        // ---- tags: "CRUSHED x3", "DOOR SEALED"

        void ShowTag(string text, Vector3 at, Color c)
        {
            int slot = 0; float oldest = -1f;
            for (int i = 0; i < tags.Length; i++)
            {
                if (tags[i] == null) tags[i] = new Tag { Text = MakeText("tag " + i) };
                if (tags[i].Age < 0f) { slot = i; oldest = float.MaxValue; break; }
                if (tags[i].Age > oldest) { oldest = tags[i].Age; slot = i; }
            }
            var t = tags[slot]; t.Text.text = text; t.At = at; t.Age = 0f; t.Colour = c; t.Text.color = c; t.Text.gameObject.SetActive(true); t.Text.transform.position = at;
        }

        TextMesh MakeText(string name)
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject(name); go.transform.SetParent(root, false);
            var tm = go.AddComponent<TextMesh>();
            tm.font = font; tm.fontStyle = FontStyle.Bold; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.fontSize = 64; tm.characterSize = 1f; tm.text = "Ag";
            var mr = go.GetComponent<MeshRenderer>();
            if (tagMat == null) { var sh = Shader.Find("GUI/Text Shader"); tagMat = sh != null ? new Material(sh) { name = "convoy tag" } : null; if (tagMat != null) tagMat.mainTexture = font.material.mainTexture; }
            mr.sharedMaterial = tagMat != null ? tagMat : font.material; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            float lineH = Mathf.Max(0.0001f, mr.bounds.size.y);
            go.transform.localScale = Vector3.one * (ConvoyHazardFeel.TagH * 1.15f / lineH);
            go.SetActive(false);
            return tm;
        }

        // ---- per frame

        public void Tick(float dt, Raid r, Mech lm, Camera cam, bool reduced)
        {
            if (r == null) return;
            clock += dt;
            TickSweeps(dt);
            var camRot = cam != null ? cam.transform.rotation : Quaternion.identity;
            var face = cam != null ? cam.transform.forward : Vector3.forward; face.y = 0f; var faceRot = face.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(face) : Quaternion.identity;
            foreach (var v in hazards) TickHazard(v, dt, r, lm, faceRot, reduced);
            TickWarn(r, lm);   // GF-8: my mech in a tripped area
            foreach (var d in doors) TickDoor(d, dt, r, reduced);
            foreach (var t in tags)
            {
                if (t == null || t.Age < 0f) continue;
                t.Age += dt;
                if (t.Age >= ConvoyHazardFeel.TagLife) { t.Age = -1f; t.Text.gameObject.SetActive(false); continue; }
                float k = t.Age / ConvoyHazardFeel.TagLife;
                t.Text.transform.position = t.At + Vector3.up * (reduced ? 0f : ConvoyHazardFeel.TagRise * k);
                t.Text.transform.rotation = camRot;
                var c = t.Colour; c.a = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f; t.Text.color = c;
            }
        }

        void TickHazard(HazView v, float dt, Raid r, Mech lm, Quaternion faceRot, bool reduced)
        {
            var hz = v.Hz; var s = hz.State;
            // kr0 2026-12-01: a hit on an armed trigger (its trip progress went up): a pop, a spark and a clank at the prop
            if (s == HazardState.Armed && hz.Hit > v.HitSeen + 1e-4f)
            {
                v.SinceHit = 0f;
                if (feel != null)
                {
                    feel.Bursts.Emit(Burst.Sparks, v.Centre, HazardFeel.Count(6, reduced), Vector3.up, 1.2f, ConvoyLook.Sodium);
                    feel.Audio.Play(Sfx.Clang, 0.45f, 1.1f + 0.25f * ConvoyHazardFeel.Progress(hz, r), v.Centre);
                }
            }
            v.HitSeen = s == HazardState.Armed ? hz.Hit : 0f;
            if (v.SinceHit >= 0f) { v.SinceHit += dt; if (v.SinceHit >= ConvoyHazardFeel.HitPopTime) v.SinceHit = -1f; }
            float metres = lm != null ? Mathf.Sqrt((lm.X - v.Centre.x) * (lm.X - v.Centre.x) + (lm.Z - v.Centre.z) * (lm.Z - v.Centre.z)) : 0f;
            float progress = ConvoyHazardFeel.Progress(hz, r);
            // the trigger: amber armed, red blinking in the tell, dark once fired (and kept dark: the prop is wrecked); kr0 2026-12-07 (bb87ab33):
            // the prop's glow steps hotter with the trip's progress, flashes and jolts on each hit
            v.Prop?.Tick(s, clock, reduced, progress, v.SinceHit);
            bool markOn = s != HazardState.Armed || metres <= ConvoyHazardFeel.MarkerR;
            if (s == HazardState.Live || s == HazardState.Spent) markOn = metres <= ConvoyHazardFeel.MarkerR * 0.5f;
            if (v.Marker.gameObject.activeSelf != markOn) v.Marker.gameObject.SetActive(markOn);
            if (v.Shown != s) { v.Shown = s; var m = mat(ConvoyHazardFeel.Lamp(s), s == HazardState.Armed || s == HazardState.Tell); foreach (var rr in v.MarkR) rr.sharedMaterial = m; }
            if (markOn)
            {
                bool vis = s != HazardState.Tell || ConvoyHazardFeel.BlinkOn(clock, reduced);
                v.Diamond.gameObject.SetActive(vis && s != HazardState.Spent && s != HazardState.Live);
                float sc = ConvoyHazardFeel.MarkerScale(s, clock, reduced);
                sc *= CrewHazardFeel.Reach(metres);   // GF-6: still a readable lamp at MarkerR (140 m)
                if (s == HazardState.Armed) sc *= ConvoyHazardFeel.HitScale(v.SinceHit, progress, reduced);
                v.Diamond.rotation = faceRot * Quaternion.Euler(0f, 0f, 45f); v.Diamond.localScale = new Vector3(1.1f * sc, 1.1f * sc, 0.3f);
            }
            // the footprint and the countdown
            bool liveFloor = s == HazardState.Live && hz.Rec.Kind == HazardKind.Live;
            bool foot = ConvoyHazardFeel.ZoneShown(s, hz.Rec.Kind, v.CoolT >= 0f && v.CoolT < ConvoyHazardFeel.CoolLife);
            float tellLeft = s == HazardState.Tell ? ConvoyHazardFeel.TellLeft(hz.T, hz.TellTicks) : 0f;
            for (int i = 0; i < v.Foot.Length; i++)
            {
                var f = v.Foot[i];
                if (f.Go.activeSelf != foot) f.Go.SetActive(foot);
                if (foot)
                {
                    Color line, fill;
                    if (s == HazardState.Armed) { line = ConvoyLook.Sodium; line.a = ConvoyHazardFeel.LineAlpha * (reduced ? 1f : 0.75f + 0.25f * Mathf.Sin(clock * ConvoyHazardFeel.ArmedHz * 2f * Mathf.PI)); fill = ConvoyLook.Sodium; fill.a = ConvoyHazardFeel.FootAlpha; }
                    else if (s == HazardState.Tell) { line = ConvoyLook.Red; line.a = 1f; fill = ConvoyLook.Red; fill.a = Mathf.Lerp(ConvoyHazardFeel.TellFill, ConvoyHazardFeel.FootAlpha, tellLeft); }
                    else if (liveFloor) { line = CrewHazardFeel.LiveWhite; fill = CrewHazardFeel.LiveCyan; fill.a = CrewHazardFeel.LiveFill * (reduced ? 1f : 0.8f + 0.2f * Mathf.Sin(clock * CrewHazardFeel.ArcHz * 2f * Mathf.PI)); }
                    else { float k = 1f - Mathf.Clamp01(v.CoolT / ConvoyHazardFeel.CoolLife); line = HazardFeel.SlagCool; line.a = 0.8f * k; fill = HazardFeel.InkDark; fill.a = 0.35f * k; }
                    f.Colour(line, fill);
                }
                var c = v.Close[i]; bool closing = s == HazardState.Tell;
                if (c.Go.activeSelf != closing) c.Go.SetActive(closing);
                if (closing) { Corners(hz.Rec.Rects[i], ConvoyHazardFeel.FootLift + 0.04f, Mathf.Max(0.04f, tellLeft)); c.SetQuad(four); var rc = ConvoyLook.Red; c.Colour(rc, new Color(rc.r, rc.g, rc.b, 0f)); }
            }
            TickDisc(v, dt, r, metres, s, tellLeft, liveFloor, reduced);   // a burst's disc, the fireball, the shock, a live floor's arcs
            bool lamps = s == HazardState.Tell && ConvoyHazardFeel.BlinkOn(clock, reduced);
            for (int i = 0; i < v.Lamps.Length; i++) if (v.Lamps[i].gameObject.activeSelf != lamps) v.Lamps[i].gameObject.SetActive(lamps);
            if (v.CoolT >= 0f) { v.CoolT += dt; if (v.CoolT >= ConvoyHazardFeel.CoolLife) v.CoolT = ConvoyHazardFeel.CoolLife; }
            // the pour's sheet, then the haze while the pool burns
            if (v.SheetT >= 0f)
            {
                v.SheetT += dt;
                if (v.SheetT >= ConvoyHazardFeel.SheetLife) { v.SheetT = -1f; v.Sheet.gameObject.SetActive(false); }
                else PlaceSheet(v, Mathf.Clamp01((ConvoyHazardFeel.SheetLife - v.SheetT) / 0.3f));
            }
            bool haze = s == HazardState.Live && hz.Rec.Kind != HazardKind.Live;   // the pour's heat; a live floor has its arcs
            for (int i = 0; i < v.Haze.Length; i++)
            {
                var h = v.Haze[i];
                if (h.gameObject.activeSelf != haze) h.gameObject.SetActive(haze);
                if (!haze) continue;
                float wob = reduced ? 0f : Mathf.Sin(clock * 3.1f + i * 2.1f);
                h.position = v.AreaC + Vector3.up * (3.2f + i * 0.9f + wob * 0.25f);
                h.rotation = faceRot;
                h.localScale = new Vector3(6f + i * 1.5f + wob * 0.4f, 5.5f, 1f);
            }
            // the drop's slab: falls, holds, sinks
            if (v.SlabT >= 0f)
            {
                v.SlabT += dt; float t = v.SlabT;
                float y = t < ConvoyHazardFeel.DropFall ? Mathf.Lerp(v.SlabY0, v.SlabY1, (t / ConvoyHazardFeel.DropFall) * (t / ConvoyHazardFeel.DropFall))
                        : t < ConvoyHazardFeel.DropFall + ConvoyHazardFeel.SlabHold ? v.SlabY1
                        : v.SlabY1 - 2f * Mathf.Clamp01((t - ConvoyHazardFeel.DropFall - ConvoyHazardFeel.SlabHold) / ConvoyHazardFeel.SlabSink);
                v.Slab.position = new Vector3(v.AreaC.x, y, v.AreaC.z);
                if (t >= ConvoyHazardFeel.DropFall + ConvoyHazardFeel.SlabHold + ConvoyHazardFeel.SlabSink) { v.SlabT = -1f; v.Slab.gameObject.SetActive(false); }
            }
        }

        void TickDoor(DoorView v, float dt, Raid r, bool reduced)
        {
            if (!v.Sealed)
            {
                bool lit = ConvoyHazardFeel.DoorLit(r, v.Door);
                if (v.OpenT >= 0f || v.HatchT >= 0f) lit = ConvoyHazardFeel.BlinkOn(clock * 0.8f, reduced);   // a slower blink while it lets them out
                SetLamp(v, lit);
            }
            float H = ConvoyHazardFeel.DoorH;
            if (v.SlamT >= 0f)
            {
                v.SlamT += dt; float k = Mathf.Clamp01(v.SlamT / ConvoyHazardFeel.SlamTime);
                SetShutter(v, k, H);
                if (k >= 1f) v.SlamT = -1f;
            }
            else if (v.OpenT >= 0f)
            {
                v.OpenT += dt; float t = v.OpenT, o = ConvoyHazardFeel.DoorOpenTime, hold = ConvoyHazardFeel.DoorHold;
                float shut = t < o ? 1f - t / o : t < o + hold ? 0f : Mathf.Clamp01((t - o - hold) / o);   // rolls up, holds open, rolls down
                SetShutter(v, shut, H);
                if (t >= o * 2f + hold) { v.OpenT = -1f; v.Shutter.gameObject.SetActive(false); }
            }
            if (v.HatchT >= 0f)
            {
                v.HatchT += dt; float t = v.HatchT, f = ConvoyHazardFeel.HatchFlip, hold = ConvoyHazardFeel.HatchHold;
                float open = t < f ? t / f : t < f + hold ? 1f : 1f - Mathf.Clamp01((t - f - hold) / f);
                v.HatchPivot.localRotation = Quaternion.Euler(-110f * open, 0f, 0f);
                if (t >= f * 2f + hold) { v.HatchT = -1f; v.Hatch.gameObject.SetActive(false); }
            }
        }

        // The shutter down by `shut` (1 closed to the floor, 0 rolled up into the lintel).
        static void SetShutter(DoorView v, float shut, float H)
        {
            float h = Mathf.Max(0.3f, H * shut);
            v.Shutter.localPosition = new Vector3(0f, H, 0f);
            v.Shutter.localScale = new Vector3(1f, h, 1f);
        }
    }
}
