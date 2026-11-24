using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Mission;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Dressing
{
    // The Convoy level's dressing (GDD-D183, plan round 1b, Views 2 to 4 and 7): the voxels ConvoyLevel builds (the furnace bay, the dock's walls,
    // gates and crane deck, the route and plaza cover) get ink-look trims in the State and Krew palettes (art/bible.md): hazard bands and a sodium
    // lamp under the bay's roof, a red beacon on the furnace console, gate frames with red rotating beacons that light with the last load, the crane
    // deck as a gantry with its ladder side lit Krew pink, containers, slag carts and barriers on the cover blocks (State stencils, one Krew tag in
    // four), and red alarm beacons on checkpoint 2's plaza that spin while its ring is held. Placeholder geometry until the art-director's specs land.
    // Reads FoundryLevel and the raid; never writes either (TDD-D16).
    public sealed class ConvoyLevelDressing
    {
        public enum PropKind : byte { None, BayRoof, BayWall, BayPost, DockWall, DeckSlab, DeckLeg, Container, SlagCart, Barrier }

        public const float BeaconHz = 0.75f;         // turns a second (a rotating beacon, never a strobe)
        public const float GateFrameH = 12.5f;       // the gate frame's lintel: over a walking mech (NavClear 11)

        /// What dresses a ConvoyLevel box: by its part bit and its shape (bay: roof, wall or post; dock: deck, leg or wall), and for cover the
        /// k-th cover entry (plaza blocks are barriers; route blocks cycle container, slag cart, barrier).
        public static PropKind KindOf(int[] b, int coverIndex, bool plaza, DistrictProfile p)
        {
            if (b == null || b.Length < 7) return PropKind.None;
            int y = b[1], w = b[3], h = b[4], d = b[5], part = b[6];
            switch (part)
            {
                case ConvoyLevel.Bay: return y > 0 && h <= p.BayRoofT ? PropKind.BayRoof : (h == p.BayWallH && Math.Max(w, d) > p.BayPost) ? PropKind.BayWall : PropKind.BayPost;
                case ConvoyLevel.DockParts: return y > 0 && h <= p.GantryDeckT ? PropKind.DeckSlab : (w <= p.GantryLeg && d <= p.GantryLeg) ? PropKind.DeckLeg : PropKind.DockWall;
                case ConvoyLevel.CoverParts: return plaza ? PropKind.Barrier : (coverIndex % 3 == 0 ? PropKind.Container : coverIndex % 3 == 1 ? PropKind.SlagCart : PropKind.Barrier);
                default: return PropKind.None;
            }
        }

        /// F3 molten glow (`look smog`, HlMoltenGlow): the slag carts' crusts as hot faces, from the same boxes Dress reads (the crust lies on the cart's top, 0.8 of
        /// its length). Appends to into; view only, nothing is dressed or built here.
        public static void SlagCrustFaces(FoundryLevel f, float baseY, List<Feel.HotFace> into)
        {
            if (f == null || f.ConvoyBoxes == null) return;
            var p = DistrictProfile.Foundry; int cover = 0;
            foreach (var b in f.ConvoyBoxes)
            {
                bool plaza = false; int ci = -1;
                if (b[6] == ConvoyLevel.CoverParts) { ci = cover++; plaza = ci < f.Cover.Count && f.Cover[ci].Plaza; }
                if (KindOf(b, ci, plaza, p) != PropKind.SlagCart) continue;
                float w = b[3], d = b[5], h = b[4]; bool alongX = w >= d;
                into.Add(new Feel.HotFace { Centre = new Vector3(b[0] + w * 0.5f, baseY + b[1] + h + 0.35f, b[2] + d * 0.5f), Normal = Vector3.up, Half = alongX ? new Vector2(w * 0.4f, d * 0.5f) : new Vector2(d * 0.5f, d * 0.4f), Exponent = 4f });
            }
        }

        /// One cover block in four wears a Krew tag (the rest State stencils).
        public static bool KrewTag(int coverIndex) => coverIndex % 4 == 3;

        /// The gate beacons turn from the last load to the delivery.
        public static bool GatesLit(Raid r) => r != null && r.Truck != null && r.LastLoadOn && !r.Delivered;

        /// Checkpoint 2's alarm beacons spin while its ring is held (a living pilot in it while it is worked); dark once it is cleared.
        public static bool CheckpointHeld(Raid r, int stop)
        {
            if (r == null || r.Truck == null || stop < 0 || r.CurStop != stop) return false;
            var st = r.Level.Mission.Stops[stop]; if (st.Controls == null || st.Controls.Length == 0) return false;
            var c = st.Controls[0]; float rr = st.ControlR != null && st.ControlR.Length > 0 && st.ControlR[0] > 0 ? st.ControlR[0] : r.Tune.ControlR;
            foreach (var m in r.Mechs) { if (m.Dead || r.IsAway(m.Idx)) continue; float dx = m.X - c[0], dz = m.Z - c[2]; if (dx * dx + dz * dz <= rr * rr) return true; }
            return false;
        }

        // ---- the furnace bay roof fade (deep playtest 2026-11-23: "the furnace bay roof hides the truck"): the roof's box stipples out (HlInk.hlsl
        // HlRoof, the see-through's halftone) while the truck or a living pilot stands under it; eased, never a pop. Off (share 0) outside a Convoy.

        public const float RoofPad = 2f, RoofFadeIn = 3f, RoofFadeOut = 1.5f, RoofShare = 0.85f, RoofBelow = 2.4f;
        static readonly int RoofCutId = Shader.PropertyToID("_HlRoofCut"), RoofCutYId = Shader.PropertyToID("_HlRoofCutY");
        bool hasRoof; Rect2 roofRect; float roofY0, roofY1, roofK;
        public bool HasRoof => hasRoof;
        public float RoofFade => roofK;

        /// Under the roof: inside its rect (padded RoofPad) and below its bottom.
        public static bool UnderRoof(Rect2 roof, float roofBottom, float x, float y, float z)
            => x >= roof.X0 - RoofPad && x < roof.X1 + RoofPad && z >= roof.Z0 - RoofPad && z < roof.Z1 + RoofPad && y < roofBottom;

        /// The roof fades while the truck or any living pilot is under it.
        public static bool RoofDue(Raid r, Rect2 roof, float roofBottom)
        {
            if (r == null) return false;
            if (r.Truck != null && r.Truck.Alive && UnderRoof(roof, roofBottom, r.Truck.X, r.Truck.Y, r.Truck.Z)) return true;
            foreach (var m in r.Mechs) if (!m.Dead && UnderRoof(roof, roofBottom, m.X, m.Y, m.Z)) return true;
            return false;
        }

        void TickRoof(Raid r, float dt)
        {
            if (!hasRoof) return;
            bool due = RoofDue(r, roofRect, roofY0);
            roofK = Mathf.MoveTowards(roofK, due ? 1f : 0f, dt * (due ? RoofFadeIn : RoofFadeOut));
            Shader.SetGlobalVector(RoofCutId, new Vector4(roofRect.X0 - 0.5f, roofRect.Z0 - 0.5f, roofRect.X1 + 0.5f, roofRect.Z1 + 0.5f));
            Shader.SetGlobalVector(RoofCutYId, new Vector4(roofY0 - RoofBelow, roofY1 + 0.6f, roofK * RoofShare, 0f));
        }

        /// The view goes: the roof fade is switched off (the globals outlive the view).
        public void Release() { roofK = 0f; Shader.SetGlobalVector(RoofCutYId, Vector4.zero); }

        sealed class Beacon { public Transform Root, Flare; public Renderer Lamp; public bool Lit; }

        readonly Func<Color, bool, Material> mat;
        readonly Transform root;
        readonly List<PropKind> props = new List<PropKind>();
        readonly List<Beacon> gateBeacons = new List<Beacon>(), cpBeacons = new List<Beacon>();
        Beacon console; int consoleStop = -1, cpStop = -1; bool consoleDone, cpDone;
        float baseY, lastClock;

        public Transform Root => root;
        public int PropCount => props.Count;
        public PropKind Prop(int i) => props[i];
        public int GateBeacons => gateBeacons.Count;
        public bool GateBeaconsLit => gateBeacons.Count > 0 && gateBeacons[0].Lit;
        public int CheckpointBeacons => cpBeacons.Count;
        public bool CheckpointBeaconsLit => cpBeacons.Count > 0 && cpBeacons[0].Lit;
        public bool ConsoleBeaconLit => console != null && console.Lit;

        ConvoyLevelDressing(Transform parent, Func<Color, bool, Material> m)
        {
            mat = m; root = new GameObject("convoy level dressing").transform; root.SetParent(parent, false);
        }

        /// Dresses every ConvoyLevel box of the raid's Foundry level (none when the level has no Convoy parts).
        public static ConvoyLevelDressing Build(Transform parent, Raid r, Func<Color, bool, Material> m)
        {
            var f = r.Level.Foundry; var p = DistrictProfile.Foundry;
            var dz = new ConvoyLevelDressing(parent, m) { baseY = r.Truck != null ? r.Truck.Y : 1f };
            int cover = 0;
            foreach (var b in f.ConvoyBoxes)
            {
                bool plaza = false; int ci = -1;
                if (b[6] == ConvoyLevel.CoverParts) { ci = cover++; plaza = ci < f.Cover.Count && f.Cover[ci].Plaza; }
                var k = KindOf(b, ci, plaza, p);
                dz.props.Add(k);
                if (k == PropKind.BayRoof)
                {
                    var rr = new Rect2(b[0], b[2], b[0] + b[3], b[2] + b[5]); float y0 = dz.baseY + b[1], y1 = y0 + b[4];
                    if (!dz.hasRoof) { dz.hasRoof = true; dz.roofRect = rr; dz.roofY0 = y0; dz.roofY1 = y1; }
                    else { dz.roofRect = new Rect2(Math.Min(dz.roofRect.X0, rr.X0), Math.Min(dz.roofRect.Z0, rr.Z0), Math.Max(dz.roofRect.X1, rr.X1), Math.Max(dz.roofRect.Z1, rr.Z1)); dz.roofY0 = Math.Min(dz.roofY0, y0); dz.roofY1 = Math.Max(dz.roofY1, y1); }
                }
                dz.Dress(b, k, ci, p);
            }
            if (f.DockGates != null) foreach (var g in f.DockGates) dz.GateFrame(g);
            var stops = r.Level.Mission != null ? r.Level.Mission.Stops : null;
            if (stops != null)
                for (int i = 0; i < stops.Length; i++)
                {
                    var st = stops[i]; if (st.Controls == null || st.Controls.Length == 0) continue;
                    var c = st.Controls[0];
                    if (st.Kind == StopKind.CraneGate && dz.console == null) { dz.console = dz.MakeBeacon("console beacon", new Vector3(c[0], dz.baseY + 3.3f, c[2]), 0.9f); dz.consoleStop = i; }
                    if (st.Kind == StopKind.Checkpoint && dz.cpStop < 0)
                    {
                        dz.cpStop = i; float rr = st.ControlR != null && st.ControlR.Length > 0 && st.ControlR[0] > 0 ? st.ControlR[0] : r.Tune.ControlR;
                        foreach (float sx in new[] { -1f, 1f })
                        {
                            var at = new Vector3(c[0] + sx * (rr + 3f), dz.baseY, c[2]);
                            dz.Part(dz.root, "alarm post", at + Vector3.up * 2f, new Vector3(0.5f, 4f, 0.5f), StatePalette.Gunmetal);
                            dz.cpBeacons.Add(dz.MakeBeacon("checkpoint beacon", at + Vector3.up * 4.4f, 1f));
                        }
                    }
                }
            dz.SetLit(dz.console, true);
            return dz;
        }

        Transform Part(Transform parent, string name, Vector3 pos, Vector3 size, Color c, bool glow = false, Quaternion? rot = null, PrimitiveType type = PrimitiveType.Cube)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = size; if (rot.HasValue) go.transform.localRotation = rot.Value;
            go.GetComponent<MeshFilter>().sharedMesh = PrimitiveMeshes.Get(type);
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat(c, glow); mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            return go.transform;
        }

        // A band of alternating hazard and ink strips from a to b (each `seg` long), `size` the strip's cross-section (x across, y up).
        void Bands(Transform parent, Vector3 a, Vector3 b, float seg, float across, float up)
        {
            var d = b - a; float len = d.magnitude; if (len < 0.1f) return; var q = Quaternion.LookRotation(d / len);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / seg));
            for (int i = 0; i < n; i++)
                Part(parent, "hazard band", a + d * ((i + 0.5f) / n), new Vector3(across, up, len / n), i % 2 == 0 ? StatePalette.HazardLight : StatePalette.Ink, false, q);
        }

        void Dress(int[] b, PropKind k, int ci, DistrictProfile p)
        {
            float x0 = b[0], y0 = baseY + b[1], z0 = b[2], w = b[3], h = b[4], d = b[5];
            var c = new Vector3(x0 + w * 0.5f, y0 + h * 0.5f, z0 + d * 0.5f);
            bool alongX = w >= d;
            var t = new GameObject(k.ToString()).transform; t.SetParent(root, false);
            const float e = 0.08f;   // trims stand this far off the voxel faces
            switch (k)
            {
                case PropKind.BayRoof:
                    // hazard bands on both long edges under the roof, and a sodium lamp hung at its centre (ASSET-097 cranes, ASSET-090 furnace)
                    if (alongX) { Bands(t, new Vector3(x0, y0 - e, z0 + 0.3f), new Vector3(x0 + w, y0 - e, z0 + 0.3f), 2f, 0.6f, 0.25f); Bands(t, new Vector3(x0, y0 - e, z0 + d - 0.3f), new Vector3(x0 + w, y0 - e, z0 + d - 0.3f), 2f, 0.6f, 0.25f); }
                    else { Bands(t, new Vector3(x0 + 0.3f, y0 - e, z0), new Vector3(x0 + 0.3f, y0 - e, z0 + d), 2f, 0.6f, 0.25f); Bands(t, new Vector3(x0 + w - 0.3f, y0 - e, z0), new Vector3(x0 + w - 0.3f, y0 - e, z0 + d), 2f, 0.6f, 0.25f); }
                    Part(t, "lamp cable", new Vector3(c.x, y0 - 0.7f, c.z), new Vector3(0.12f, 1.4f, 0.12f), StatePalette.GunmetalDark);
                    Part(t, "sodium lamp", new Vector3(c.x, y0 - 1.6f, c.z), new Vector3(2.2f, 0.4f, 1.0f), StatePalette.SodiumAmber, true);
                    break;
                case PropKind.BayWall:
                case PropKind.DockWall:
                    {
                        // a hazard band along the top, and on the bay's shed wall a State stencil plate (bone, a red bar)
                        var a = alongX ? new Vector3(x0, y0 + h + e, c.z) : new Vector3(c.x, y0 + h + e, z0); var bb = alongX ? new Vector3(x0 + w, y0 + h + e, c.z) : new Vector3(c.x, y0 + h + e, z0 + d);
                        Bands(t, a, bb, 2.5f, (alongX ? d : w) + 0.1f, 0.3f);
                        if (k == PropKind.BayWall) Stencil(t, c, alongX, w, d, 4f, 2f);
                        break;
                    }
                case PropKind.BayPost:
                case PropKind.DeckLeg:
                    Bands(t, new Vector3(c.x, y0 + 0.6f, c.z), new Vector3(c.x, y0 + 2.6f, c.z) + Vector3.forward * 0.001f, 0.5f, w + 0.15f, d + 0.15f);
                    break;
                case PropKind.DeckSlab:
                    {
                        // the gantry: hazard edges, and the Krew's way up lit pink: a ladder of rungs beside the west legs (ASSET-097)
                        Bands(t, new Vector3(x0, y0 + h + e, z0 + 0.3f), new Vector3(x0 + w, y0 + h + e, z0 + 0.3f), 2f, 0.6f, 0.2f);
                        Bands(t, new Vector3(x0, y0 + h + e, z0 + d - 0.3f), new Vector3(x0 + w, y0 + h + e, z0 + d - 0.3f), 2f, 0.6f, 0.2f);
                        float lx = x0 - 0.6f, lz = z0 + d * 0.5f;
                        Part(t, "ladder rail", new Vector3(lx, baseY + (y0 - baseY) * 0.5f, lz - 0.6f), new Vector3(0.15f, y0 - baseY + h, 0.15f), Brand.Pink, true);
                        Part(t, "ladder rail", new Vector3(lx, baseY + (y0 - baseY) * 0.5f, lz + 0.6f), new Vector3(0.15f, y0 - baseY + h, 0.15f), Brand.Pink, true);
                        for (float yy = baseY + 1f; yy < y0 + h; yy += 1.5f) Part(t, "rung", new Vector3(lx, yy, lz), new Vector3(0.12f, 0.12f, 1.2f), Brand.Pink, true);
                        break;
                    }
                case PropKind.Container:
                    {
                        // corrugation ribs on both long faces, a State stencil, a Krew tag one block in four
                        int ribs = Mathf.Max(2, Mathf.RoundToInt((alongX ? w : d) / 1.5f));
                        for (int i = 0; i < ribs; i++)
                        {
                            float u = (i + 0.5f) / ribs;
                            foreach (float s in new[] { -1f, 1f })
                            {
                                var pos = alongX ? new Vector3(x0 + w * u, c.y, c.z + s * (d * 0.5f + e)) : new Vector3(c.x + s * (w * 0.5f + e), c.y, z0 + d * u);
                                Part(t, "rib", pos, alongX ? new Vector3(0.25f, h * 0.9f, 0.12f) : new Vector3(0.12f, h * 0.9f, 0.25f), StatePalette.GunmetalDark);
                            }
                        }
                        Bands(t, alongX ? new Vector3(x0, y0 + h + e, c.z) : new Vector3(c.x, y0 + h + e, z0), alongX ? new Vector3(x0 + w, y0 + h + e, c.z) : new Vector3(c.x, y0 + h + e, z0 + d), 3f, (alongX ? d : w) + 0.1f, 0.2f);
                        if (KrewTag(ci)) Tag(t, c, alongX, w, d); else Stencil(t, c, alongX, w, d, 3f, 1.4f);
                        break;
                    }
                case PropKind.SlagCart:
                    {
                        // a slag cart: dark wheels at both ends and a glowing slag crust on top
                        foreach (float u in new[] { 0.15f, 0.85f })
                            foreach (float s in new[] { -1f, 1f })
                            {
                                var pos = alongX ? new Vector3(x0 + w * u, y0 + 0.7f, c.z + s * (d * 0.5f + 0.3f)) : new Vector3(c.x + s * (w * 0.5f + 0.3f), y0 + 0.7f, z0 + d * u);
                                Part(t, "wheel", pos, new Vector3(1.4f, 0.25f, 1.4f), StatePalette.GunmetalDark, false, Quaternion.Euler(alongX ? 90f : 0f, 0f, alongX ? 0f : 90f), PrimitiveType.Cylinder);
                            }
                        Part(t, "slag crust", new Vector3(c.x, y0 + h + 0.15f, c.z), new Vector3(alongX ? w * 0.8f : d + 0.2f, 0.3f, alongX ? d + 0.2f : d * 0.8f), StatePalette.SodiumAmber, true);
                        if (KrewTag(ci)) Tag(t, c, alongX, w, d);
                        break;
                    }
                case PropKind.Barrier:
                    {
                        // a road barrier: hazard stripes down both faces
                        var a = alongX ? new Vector3(x0, c.y, c.z) : new Vector3(c.x, c.y, z0); var bb = alongX ? new Vector3(x0 + w, c.y, c.z) : new Vector3(c.x, c.y, z0 + d);
                        Bands(t, a, bb, 1.5f, (alongX ? d : w) + 0.16f, h * 0.45f);
                        if (KrewTag(ci)) Tag(t, c, alongX, w, d);
                        break;
                    }
            }
        }

        // A State stencil: a bone plate with a red bar, on both faces across the block's thin axis.
        void Stencil(Transform t, Vector3 c, bool alongX, float w, float d, float pw, float ph)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                var pos = alongX ? new Vector3(c.x, c.y, c.z + s * (d * 0.5f + 0.1f)) : new Vector3(c.x + s * (w * 0.5f + 0.1f), c.y, c.z);
                var size = alongX ? new Vector3(pw, ph, 0.05f) : new Vector3(0.05f, ph, pw);
                Part(t, "state stencil", pos, size, StatePalette.Bone);
                Part(t, "state bar", pos + Vector3.up * (ph * 0.25f) + (alongX ? new Vector3(0f, 0f, s * 0.03f) : new Vector3(s * 0.03f, 0f, 0f)), alongX ? new Vector3(pw * 0.9f, ph * 0.18f, 0.05f) : new Vector3(0.05f, ph * 0.18f, pw * 0.9f), HlPaletteRed);
            }
        }

        // A Krew tag: a pink glowing slash on the lane-side face (the crew colour, never the State's red).
        void Tag(Transform t, Vector3 c, bool alongX, float w, float d)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                var pos = alongX ? new Vector3(c.x + 1f, c.y + 0.3f, c.z + s * (d * 0.5f + 0.12f)) : new Vector3(c.x + s * (w * 0.5f + 0.12f), c.y + 0.3f, c.z + 1f);
                Part(t, "krew tag", pos, alongX ? new Vector3(2.4f, 0.5f, 0.05f) : new Vector3(0.05f, 0.5f, 2.4f), Brand.Pink, true, Quaternion.Euler(alongX ? 0f : 18f, 0f, alongX ? 18f : 0f));
            }
        }

        static readonly Color HlPaletteRed = Hardlight.Runtime.Feel.HlPalette.GovGlow;

        // A gate frame over a dock gate's opening: two pillars, a lintel over a walking mech, and a red beacon on top.
        void GateFrame(Rect2 g)
        {
            var t = new GameObject("dock gate frame").transform; t.SetParent(root, false);
            float cx = (g.X0 + g.X1) * 0.5f, z0 = g.Z0 - 1f, z1 = g.Z1 + 1f;
            foreach (float z in new[] { z0, z1 })
            {
                Part(t, "gate pillar", new Vector3(cx, baseY + GateFrameH * 0.5f, z), new Vector3(1.6f, GateFrameH, 1.6f), StatePalette.Gunmetal);
                Bands(t, new Vector3(cx, baseY + 0.5f, z), new Vector3(cx, baseY + 3.5f, z) + Vector3.forward * 0.001f, 0.6f, 1.75f, 1.75f);
            }
            Part(t, "gate lintel", new Vector3(cx, baseY + GateFrameH + 0.5f, (z0 + z1) * 0.5f), new Vector3(1.6f, 1f, z1 - z0 + 1.6f), StatePalette.Gunmetal);
            gateBeacons.Add(MakeBeacon("gate beacon", new Vector3(cx, baseY + GateFrameH + 1.5f, (z0 + z1) * 0.5f), 1.2f));
        }

        Beacon MakeBeacon(string name, Vector3 at, float size)
        {
            var b = new Beacon { Root = new GameObject(name).transform };
            b.Root.SetParent(root, false); b.Root.position = at;
            Part(b.Root, "beacon base", new Vector3(0f, -0.3f * size, 0f), new Vector3(size, 0.3f * size, size), StatePalette.GunmetalDark);
            b.Lamp = Part(b.Root, "beacon lamp", Vector3.zero, new Vector3(0.7f, 0.6f, 0.7f) * size, StatePalette.Grey).GetComponent<Renderer>();
            b.Flare = Part(b.Root, "beacon flare", new Vector3(0f, 0f, 0f), new Vector3(2.6f * size, 0.18f * size, 0.3f * size), HlPaletteRed, true);
            b.Flare.gameObject.SetActive(false);
            return b;
        }

        void SetLit(Beacon b, bool on)
        {
            if (b == null || b.Lit == on) return;
            b.Lit = on; b.Lamp.sharedMaterial = mat(on ? HlPaletteRed : StatePalette.Grey, on); b.Flare.gameObject.SetActive(on);
        }

        static void Spin(Beacon b, float clock, bool reduced)
        {
            if (b == null || !b.Lit) return;
            b.Flare.localRotation = reduced ? Quaternion.identity : Quaternion.Euler(0f, Mathf.Repeat(clock * BeaconHz * 360f, 360f), 0f);
        }

        public void OnSim(in HlEvent e, Raid r)
        {
            if (e.Type != HlEv.StopDone) return;
            if (e.A == consoleStop) consoleDone = true;
            if (e.A == cpStop) cpDone = true;
        }

        public void Tick(Raid r, float clock, bool reduced)
        {
            TickRoof(r, Mathf.Max(0f, clock - lastClock)); lastClock = clock;
            bool gates = GatesLit(r);
            foreach (var b in gateBeacons) { SetLit(b, gates); Spin(b, clock, reduced); }
            bool held = !cpDone && CheckpointHeld(r, cpStop);
            foreach (var b in cpBeacons) { SetLit(b, held); Spin(b, clock, reduced); }
            SetLit(console, !consoleDone); Spin(console, clock, reduced || r.CurStop != consoleStop);
        }
    }
}
