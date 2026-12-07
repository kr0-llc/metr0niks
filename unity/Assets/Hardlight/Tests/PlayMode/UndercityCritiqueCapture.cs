#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // Undercity critique captures (thread "Critique and plan Hardlight Undercity visuals", 2026-12-01; run by hand, never in a suite). Env: UCCR_OUT
    // (folder; if empty, the first line of Temp/uccr-out.txt), UCCR_ONLY or Temp/uccr-only.txt (comma list of station name prefixes, e.g. a2,r1,t0; a line `noday`
    // there, or UCCR_NODAY=1, skips the day pass). Every UCCR line also goes to <out>/run.log; a dressing census is logged once after the night pass. Read-only on the game: the raid is paused, waves off, the camera free. Shoots the stations below at night (the Undercity default) and a
    // few by day: shoulder lens (the default camera, rebuilt from CameraViews: 12.6 m back, 7.6 m up, 6.6 m right, pitch 12, FOV 60), eye-level frames
    // for clearances and sign reading, high corner views for the edges and roads, and an orthographic top-down. The plan's tasks
    // (design/plans/2026-12-01-undercity-visual-plan.md) reuse these stations for their before and after frames: keep the names stable.
    [Explicit("capture harness: needs a GPU and UCCR_OUT")]
    public class UndercityCritiqueCapture
    {
        public enum Lens { Shoulder, Eye, Free }

        // name, lens, mech (feet), yaw; Free: cam position and pitch, FOV
        public static readonly (string Name, Lens Lens, Vector3 Mech, float Yaw, Vector3 Cam, float Pitch, float Fov)[] Views =
        {
            // edges: what the player sees at each side
            ("e1-west-insertion", Lens.Shoulder, new Vector3(30f, 1f, 418f), 270f, default, 0f, 0f),
            ("e1b-west-spine-end", Lens.Shoulder, new Vector3(25f, 1f, 205f), 270f, default, 0f, 0f),
            ("e2-north-edge", Lens.Shoulder, new Vector3(200f, 1f, 470f), 0f, default, 0f, 0f),
            ("e3-east-edge-podium", Lens.Shoulder, new Vector3(730f, 21f, 262f), 90f, default, 0f, 0f),
            ("e4-south-edge", Lens.Shoulder, new Vector3(160f, 1f, 40f), 180f, default, 0f, 0f),
            ("e5-avenue-south-end", Lens.Shoulder, new Vector3(450f, 1f, 40f), 180f, default, 0f, 0f),
            ("e6-avenue-north-end", Lens.Shoulder, new Vector3(450f, 1f, 470f), 0f, default, 0f, 0f),
            // high corners and top-down: the edges and the road network at once
            ("h1-high-sw", Lens.Free, new Vector3(160f, 1f, 205f), 45f, new Vector3(-80f, 150f, -80f), 32f, 60f),
            ("h2-high-se", Lens.Free, new Vector3(450f, 1f, 205f), -45f, new Vector3(850f, 150f, -80f), 32f, 60f),
            ("h3-high-ne", Lens.Free, new Vector3(450f, 1f, 300f), -135f, new Vector3(850f, 150f, 590f), 32f, 60f),
            ("h4-high-nw", Lens.Free, new Vector3(160f, 1f, 300f), 135f, new Vector3(-80f, 150f, 590f), 32f, 60f),
            // roads: junctions, kerbs, markings, street ends
            ("r1-spine-junction", Lens.Shoulder, new Vector3(270f, 1f, 205f), 90f, default, 0f, 0f),
            ("r2-avenue-junction", Lens.Shoulder, new Vector3(450f, 1f, 80f), 0f, default, 0f, 0f),
            ("r3-row-street-87", Lens.Shoulder, new Vector3(120f, 1f, 97f), 90f, default, 0f, 0f),
            ("r4-west-ramp", Lens.Shoulder, new Vector3(313f, 1f, 400f), 180f, default, 0f, 0f),
            ("r5-deck-top", Lens.Shoulder, new Vector3(347f, 17f, 330f), 0f, default, 0f, 0f),
            ("r6-podium-approach", Lens.Shoulder, new Vector3(480f, 1f, 262f), 90f, default, 0f, 0f),
            ("r8-podium-door-301", Lens.Shoulder, new Vector3(480f, 1f, 311f), 90f, default, 0f, 0f),   // wave 2 (E5): the z 301 street meets the podium wall
            ("r7-slum-lane", Lens.Shoulder, new Vector3(140f, 1f, 280f), 0f, default, 0f, 0f),
            // clearances: eye level (4.55 m, the mech's torso), the mech standing under the structure for scale
            ("c1-under-deck-relay", Lens.Eye, new Vector3(330f, 1f, 470f), 0f, new Vector3(330f, 4.55f, 440f), 4f, 70f),
            ("c2-under-deck-mid", Lens.Eye, new Vector3(347f, 1f, 300f), 0f, new Vector3(347f, 4.55f, 270f), 4f, 70f),
            ("c3-walled-gateway", Lens.Eye, new Vector3(244f, 1f, 232f), 0f, new Vector3(244f, 4.55f, 205f), 6f, 70f),
            ("c4-skybridge-262", Lens.Eye, new Vector3(269f, 1f, 159f), 0f, new Vector3(269f, 4.55f, 130f), 6f, 70f),
            ("c5-bridge-158", Lens.Eye, new Vector3(167f, 1f, 170f), 0f, new Vector3(167f, 4.55f, 140f), 6f, 70f),
            ("c6-lane-cables", Lens.Eye, new Vector3(140f, 1f, 300f), 0f, new Vector3(140f, 4.55f, 270f), 8f, 70f),
            ("c7-market-overhead", Lens.Eye, new Vector3(175f, 1f, 212f), 90f, new Vector3(145f, 4.55f, 212f), 8f, 70f),
            ("c8-street-banners", Lens.Eye, new Vector3(100f, 1f, 205f), 90f, new Vector3(70f, 4.55f, 205f), 8f, 70f),
            // ads: are they facing the street, readable from the play view
            ("a1-screen-street-x440", Lens.Shoulder, new Vector3(458.3f, 1f, 105f), 0f, default, 0f, 0f),
            ("a2-market-screens", Lens.Shoulder, new Vector3(120f, 1f, 205f), 90f, default, 0f, 0f),
            ("a3-hologram-from-avenue", Lens.Shoulder, new Vector3(470f, 1f, 230f), 45f, default, 0f, 0f),
            ("a4-megablock-state-screens", Lens.Shoulder, new Vector3(420f, 1f, 300f), 90f, default, 0f, 0f),
            ("a5-slum-signs-eye", Lens.Eye, new Vector3(100f, 1f, 300f), 0f, new Vector3(100f, 4.55f, 265f), 6f, 70f),
            ("a6-podium-plaza", Lens.Shoulder, new Vector3(600f, 21f, 200f), 60f, default, 0f, 0f),
            ("a7-kerb-strip-boards", Lens.Shoulder, new Vector3(270f, 1f, 300f), 90f, default, 0f, 0f),
            // wave 1 (A1): the overhead cloth on seed 4242, looking up a slum side lane from eye level
            ("a8-laundry-lane", Lens.Eye, new Vector3(260f, 1f, 383f), 180f, new Vector3(260f, 4.55f, 388f), -50f, 70f),   // w1 fix: the laundry (253..266, 14 m, z 381.5) in its court, looking up from the south
            ("a9-tarp-lane", Lens.Eye, new Vector3(147f, 1f, 72f), 180f, new Vector3(147f, 4.55f, 84f), -20f, 70f),   // w1 fix: the tarp (140..154, 15 m, z 59.5) over the open lane x 140-153
            ("r9b-insertion-ads", Lens.Shoulder, new Vector3(72f, 1f, 427.3f), 90f, default, 0f, 0f),   // round 4 (ads): kr0 report ee21e71c, district seed 4
            ("r9c-insertion-board-close", Lens.Free, new Vector3(72f, 1f, 427.3f), 90f, new Vector3(66f, 12f, 428f), -2f, 40f),   // round 4 (ads): the circled board up close
            ("r9c-slum-insertion-bare", Lens.Shoulder, new Vector3(64f, 1f, 400f), 180f, default, 0f, 0f),   // round 4 (slum): kr0 report 38faf25a, the alley mouth south of the insertion street
            ("r9-insertion-kit-wall", Lens.Eye, new Vector3(52f, 1f, 418f), 0f, new Vector3(80f, 7f, 421f), -3f, 60f),   // round 4 (kitview): a kit building near (80, 441), kr0 report c12b6bbe; shot again after scripted hits
            // ads takeover slice 2, 7a (2026-12-06): the hand-placed sites (ext.ads) and the wayfinding plates under the deck
            ("a10-street-301", Lens.Shoulder, new Vector3(150f, 1f, 311f), 90f, default, 0f, 0f),   // the z 301 street, west of the avenue: walls, masts and a corner down its length
            ("a11-x-junction-corner", Lens.Shoulder, new Vector3(450f, 1f, 150f), 0f, default, 0f, 0f),   // x 440 coming into the z 195 crossing: its corner wraps and the plaza wall
            ("a12-x440-relay-east", Lens.Free, new Vector3(452f, 1f, 326f), 144f, new Vector3(452f, 6f, 326f), 12f, 70f),   // slice 3a: the megablocks relay looking north-east, the UPLINK plate on the block's south face and the cue's chevrons east along the z 301 street
            ("a13-x440-relay-topdown", Lens.Free, new Vector3(470f, 1f, 318f), 180f, new Vector3(470f, 42f, 346f), 56f, 55f),   // slice 3a review: the UPLINK plate and the cue from the top-down play camera's angle
            ("a14-ad-copy-x440", Lens.Free, new Vector3(452f, 1f, 76f), 270f, new Vector3(458f, 10f, 76f), 4f, 60f),   // slice 3a review: an ad board's word band carries ad copy (x4-1w)
            ("b1-blade-stack-x440-north", Lens.Shoulder, new Vector3(452f, 1f, 140f), 0f, default, 0f, 0f),   // slice 3c: the blade stack g-x440-0-175 (x 439, z 175) seen at street level from the north end, the chase lens
            ("b1b-blade-stack-x440-south", Lens.Shoulder, new Vector3(452f, 1f, 215f), 180f, default, 0f, 0f),   // the same stack from the south end: its other face
            ("b2-blade-stack-z195-west", Lens.Shoulder, new Vector3(365f, 1f, 205f), 90f, default, 0f, 0f),   // the blade stack g-z195-2-402 (x 402, z 184) from the west end of the z 195 street
            ("b2b-blade-stack-z195-east", Lens.Shoulder, new Vector3(440f, 1f, 205f), 270f, default, 0f, 0f),   // and from the east end
            ("b3-pole-x440", Lens.Free, new Vector3(463f, 1f, 165f), 180f, new Vector3(463f, 8f, 172f), -18f, 80f),   // the five-board pole at the x 440 kerb (g-pole-x440-2-138)
            ("c9-under-deck-signs", Lens.Eye, new Vector3(337f, 1f, 130f), 14f, new Vector3(337f, 4.55f, 138f), 2f, 60f),   // the State's wayfinding plates on the pillars, the metro and the podium
        };

        static readonly string[] DayToo = { "h1-high-sw", "h3-high-ne", "r1-spine-junction", "c1-under-deck-relay", "a7-kerb-strip-boards", "r9b-insertion-ads", "r9c-insertion-board-close" };


        // The raid seed is pinned (the dressing is rebuilt on it after the drop-in: the campaign's own seed is random) so before and after frames and counts see the same dressing: UCCR_SEED, or the first line of Temp/uccr-seed.txt, or 4242.
        static string PinSeed() { var e = System.Environment.GetEnvironmentVariable("UCCR_SEED"); if (string.IsNullOrWhiteSpace(e)) e = FirstLine(TempFile("uccr-seed.txt")); return string.IsNullOrWhiteSpace(e) ? "4242" : e.Trim(); }

        static string outDirG;
        static void Log(string line)
        {
            Debug.Log(line);
            try { if (outDirG != null) File.AppendAllText(Path.Combine(outDirG, "run.log"), line + "\n"); } catch { }
        }

        static string TempFile(string name)
        {
            try { var f = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Temp", name); return File.Exists(f) ? f : null; } catch { return null; }
        }

        static string FirstLine(string f) { if (f == null) return ""; foreach (var l in File.ReadAllLines(f)) if (l.Trim().Length > 0) return l.Trim(); return ""; }

        /// 3b-2 visibility pass: a board is READABLE from the lens when it faces the camera, is at least 12 px wide and 600 px2 on the 1920 x 1080 frame, lies within 150 m, and at least one of nine sample
        /// points on its face is in line of sight (the voxel grid, stepped every 0.4 m: a solid cell on the way blocks it). inFrame is the old centre-in-frustum count.
        static void ReadableCount(Hardlight.Sim.District d, Camera cam, out int ready, out int readyNeon, out int inFrame, out int inFrameNeon)
        {
            ready = readyNeon = inFrame = inFrameNeon = 0; var g = d.Grid; var cp = cam.transform.position;
            foreach (var sc in UndercityLandmark.PlanScreens(d))
            {
                var cv = cam.WorldToViewportPoint(sc.Pos);
                if (!(cv.z > 0f && cv.z < 150f && cv.x > 0f && cv.x < 1f && cv.y > 0f && cv.y < 1f)) continue;
                if (sc.Neon) inFrameNeon++; else inFrame++;
                UndercityLandmark.Basis(sc, out var right, out var up, out var nf, out var ctr);
                if (Vector3.Dot(nf, cp - ctr) <= 0.05f) continue;   // back-facing
                Vector2 P(float x, float y) { var v = cam.WorldToViewportPoint(ctr + right * x + up * y + nf * 0.05f); return new Vector2(v.x * 1920f, v.y * 1080f); }
                float hw = sc.W * 0.5f, hh = sc.H * 0.5f; Vector2 a = P(-hw, -hh), b = P(hw, -hh), c = P(hw, hh), e = P(-hw, hh);
                float area = Mathf.Abs((a.x * b.y - b.x * a.y) + (b.x * c.y - c.x * b.y) + (c.x * e.y - e.x * c.y) + (e.x * a.y - a.x * e.y)) * 0.5f;
                float wpx = Mathf.Max(Mathf.Abs(Mathf.Max(a.x, b.x, c.x, e.x) - Mathf.Min(a.x, b.x, c.x, e.x)), 0f);
                if (wpx < 12f || area < 600f) continue;
                bool seen = false;
                for (int i = 0; i < 9 && !seen; i++)
                {
                    var pt = ctr + right * ((i % 3 - 1) * hw * 0.8f) + up * ((i / 3 - 1) * hh * 0.8f) + nf * 0.4f; var dv = pt - cp; float len = dv.magnitude, step = 0.4f; bool blocked = false;
                    for (float t = 1f; t < len - 0.5f; t += step) { var q = cp + dv * (t / len); if (g.Get(Mathf.FloorToInt(q.x), Mathf.FloorToInt(q.y), Mathf.FloorToInt(q.z)) != 0) { blocked = true; break; } }
                    if (!blocked) seen = true;
                }
                if (seen) { if (sc.Neon) readyNeon++; else ready++; }
            }
        }

        static List<string> only = new List<string>(); static bool noDay;
        static void ReadFilter()
        {
            only.Clear(); noDay = System.Environment.GetEnvironmentVariable("UCCR_NODAY") == "1";
            var list = new List<string>();
            var env = System.Environment.GetEnvironmentVariable("UCCR_ONLY"); if (!string.IsNullOrWhiteSpace(env)) list.Add(env);
            var f = TempFile("uccr-only.txt"); if (f != null) foreach (var l in File.ReadAllLines(f)) if (l.Trim().Length > 0) list.Add(l.Trim());
            foreach (var l in list)
                foreach (var tok in l.Split(','))
                {
                    var t = tok.Trim().ToLowerInvariant();
                    if (t == "noday") noDay = true; else if (t.Length > 0) only.Add(t);
                }
        }
        static bool Wanted(string name) { if (only.Count == 0) return true; foreach (var o in only) if (name.StartsWith(o)) return true; return false; }


        // The finer class of a placed piece: CableLine and Counter are unions (UndercityPlan.Street.cs encodes the sub-kind in Group, Colour and Size).
        public static string ClassOf(in UcPiece p)
        {
            if (p.Band == UcBand.Line)
            {
                if (UndercityPlan.IsGroundMark(p)) return "ground mark " + UndercityPlan.MarkOf(p);
                if (UndercityPlan.IsLaneWall(p)) return "lane wall " + (p.Group - UndercityPlan.LaneGroup);
                if (UndercityPlan.IsMarketStall(p)) { int sub = (p.Group - UndercityPlan.MarketGroup) >> 16; string[] n = { "market stall (canvas awning)", "market cart", "market kiosk", "market vehicle", "market barrels", "market pole pair" }; return n[Mathf.Clamp(sub, 0, 5)]; }
                if (p.Group != 0) return "roof line " + p.Shape;
                if (UndercityPlan.IsSail(p)) return "plaza sail (cloth)";
                string pre = p.Dir >= 0 ? "swag " : "span ";
                if (UndercityPlan.IsLaneWire(p)) return "lane wire";
                if (UndercityPlan.IsTarp(p)) return pre + (p.Colour == UcColour.StateRed ? "banner (cloth)" : "tarp (cloth)");
                if (UndercityPlan.IsLights(p)) return pre + "string lights";
                return pre + (p.Shape == UcShape.LaundryLine ? "laundry" : "cable");
            }
            if (UndercityPlan.IsKerbAwning(p)) return "kerb awning";
            if (UndercityPlan.IsPile(p)) return "kerb pile (counter canvas)";
            if (p.Shape == UcShape.SignBlade && p.Big) return "corner stack blade (unlit)";
            return p.Shape + " " + p.Band;
        }

        static bool Solid(Hardlight.Gen.VoxelGrid g, float x, float y, float z) => g.Get(Mathf.FloorToInt(x), Mathf.FloorToInt(y), Mathf.FloorToInt(z)) != 0;

        // an approximate support test: wall pieces need wall at their height behind them, roof pieces a roof under, ground pieces ground; flat marks and lines are skipped
        static bool Floats(Hardlight.Gen.VoxelGrid g, in UcPiece p)
        {
            if (p.Band == UcBand.Line || p.Band == UcBand.Ground) return false;
            if (p.Band == UcBand.RoofClutter || p.Shape == UcShape.RoofFrame) return !Solid(g, p.Pos.x, Mathf.Max(0f, (p.Band == UcBand.RoofClutter ? p.Floor : p.Base) - 1.5f), p.Pos.z);
            if (p.Dir < 0) return false;
            var n = p.Normal; var back = p.Pos - n * (p.Size.z * 0.5f + 0.35f);
            float y0 = p.Bottom + 0.15f, y1 = p.Top - 0.15f;
            if (p.Band == UcBand.Mouth && p.Shape == UcShape.Counter) return !Solid(g, p.Pos.x, p.Floor - 1f, p.Pos.z);
            return !(Solid(g, back.x, y0, back.z) && Solid(g, back.x, y1, back.z) && Solid(g, back.x, p.Pos.y, back.z));
        }

        // the distance of a ground point from the middle of its street (the lane centre): the free run each side across the narrower axis
        static float LaneOffset(Hardlight.Gen.VoxelGrid g, Vector3 at, out float width)
        {
            int x = Mathf.FloorToInt(at.x), z = Mathf.FloorToInt(at.z); const int Max = 60;
            int fe = HlDressing.FreeRun(g, x, 1, z, 0, Max), fw = HlDressing.FreeRun(g, x, 1, z, 1, Max), fn = HlDressing.FreeRun(g, x, 1, z, 2, Max), fs = HlDressing.FreeRun(g, x, 1, z, 3, Max);
            int wx = fe + fw + 1, wz = fn + fs + 1;
            if (wx <= wz) { width = wx; return Mathf.Abs(fe - fw) * 0.5f; }
            width = wz; return Mathf.Abs(fn - fs) * 0.5f;
        }

        static List<(string Cls, Vector3 At)> viewPieces = new List<(string, Vector3)>();
        static void LogView(string file, Camera cam)
        {
            var planes = GeometryUtility.CalculateFrustumPlanes(cam); var cnt = new SortedDictionary<string, int>();
            foreach (var (cls, at) in viewPieces)
            {
                if ((at - cam.transform.position).sqrMagnitude > 110f * 110f) continue;
                if (!GeometryUtility.TestPlanesAABB(planes, new Bounds(at, Vector3.one * 2f))) continue;
                cnt[cls] = cnt.TryGetValue(cls, out var n) ? n + 1 : 1;
            }
            foreach (var kv in cnt) Log($"UCCR view {file} {kv.Key} n {kv.Value}");
        }

        static string Strip(string n) => Regex.Replace(n ?? "", "[0-9]+", "#");

        // the dressing census: every renderer grouped by its top two ancestors and its own name (digits stripped), the placed pieces by class
        static void Census(HlRunner run, Hardlight.Sim.District d)
        {
            var rend = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude);
            var cls = new SortedDictionary<string, long[]>(); long tr = 0, tv = 0; int draws = 0;
            foreach (var r in rend)
            {
                if (!r.enabled || r.gameObject == null) continue;
                var chain = new List<string>(); for (var t = r.transform; t != null; t = t.parent) chain.Add(Strip(t.name)); chain.Reverse();
                string key = chain.Count <= 3 ? string.Join("/", chain) : chain[0] + "/" + chain[1] + "/.../" + chain[chain.Count - 1];
                long v = 0;
                if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null) v = smr.sharedMesh.vertexCount;
                else if (r is MeshRenderer) { var mf = r.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) v = mf.sharedMesh.vertexCount; }
                else if (r is LineRenderer lr) v = lr.positionCount;
                if (!cls.TryGetValue(key, out var a)) cls[key] = a = new long[2];
                a[0]++; a[1] += v; tr++; tv += v;
            }
            foreach (var kv in cls) Log($"UCCR census {kv.Key} renderers {kv.Value[0]} verts {kv.Value[1]}");
            Log($"UCCR census total renderers {tr} verts {tv} classes {cls.Count}");
            { var wf = Hardlight.Runtime.Dressing.UndercityWayfinding.Instance; Log("UCCR wayfinding " + (wf != null ? "mounted: " + wf.SignCount + " plates, " + wf.Draws + " draws, " + wf.Triangles + " tris, parent " + (wf.transform.parent != null ? wf.transform.parent.name : "none") : "not mounted") + "; screens " + UndercityLandmark.PlanScreens(d).Count); }
            int lights = 0; foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.enabled) lights++;
            Log($"UCCR census lights {lights}");

            // the planned pieces, straight from the pure placement (what Place returns), by shape and band
            var dr = run.FeelLayer.Dressing;
            var plan = UndercityPlan.Place(d, run.Seed);
            var pc = new SortedDictionary<string, int>();
            foreach (var p in plan) { var k = p.Shape + " " + p.Band; pc[k] = pc.TryGetValue(k, out var n) ? n + 1 : 1; }
            foreach (var kv in pc) Log($"UCCR plan {kv.Key} n {kv.Value}");
            Log($"UCCR plan total n {plan.Count}");
            var live = new SortedDictionary<string, int>();
            foreach (var p in dr.Uc) { var k = p.Shape + " " + p.Band; live[k] = live.TryGetValue(k, out var n) ? n + 1 : 1; }
            foreach (var kv in live) Log($"UCCR drawn {kv.Key} n {kv.Value}");
            Log($"UCCR drawn total n {dr.Uc.Count}");
            var ic = new SortedDictionary<string, int>();
            foreach (var it in dr.Items) { var k = it.Kind + (it.Hidden ? " hidden" : "") + (dr.UcHidesItem(it) ? " ucHidden" : ""); ic[k] = ic.TryGetValue(k, out var n) ? n + 1 : 1; }
            foreach (var kv in ic) Log($"UCCR items {kv.Key} n {kv.Value}");
            var sc = new SortedDictionary<string, int>();
            foreach (var p in dr.StreetPropList) { var k = p.Kind.ToString(); sc[k] = sc.TryGetValue(k, out var n) ? n + 1 : 1; }
            foreach (var kv in sc) Log($"UCCR streetprop {kv.Key} n {kv.Value}");
            var bc = new SortedDictionary<string, int>();
            foreach (var b in dr.Boards) { var k = b.Kind + " " + b.Fac + (b.Torn ? " torn" : ""); bc[k] = bc.TryGetValue(k, out var n) ? n + 1 : 1; }
            foreach (var kv in bc) Log($"UCCR board {kv.Key} n {kv.Value}");
            var st = UndercityState.Plan(d);
            foreach (StKind k in System.Enum.GetValues(typeof(StKind))) Log($"UCCR state {k} n {st.Count(k)}");
            Log($"UCCR state cams {st.Cams.Count} clad {st.Clad.Count}");
            int mast = 0, route = 0, market = 0, wall = 0; foreach (var s in UndercityLandmark.PlanScreens(d)) { if (s.Mast) mast++; if (s.Route) route++; if (s.Market) market++; if (!s.Mast) wall++; }
            Log($"UCCR screens wall {wall} mast {mast} route {route} market {market}");
            Log($"UCCR holos n {UndercityLandmark.PlanHolos(d).Count}");

            // the finer classes of the drawn pieces: counts, by x band (0 to 153, 153 to 306, 306 to 388, 388 to 515, 515 up), floating, ground pieces within 6 m of a street's middle
            var g = d.Grid; var bandAt = new[] { 153f, 306f, 388f, 515f };
            var cc = new SortedDictionary<string, int[]>(); var fl = new SortedDictionary<string, int>(); var ln = new SortedDictionary<string, int[]>();
            viewPieces.Clear();
            foreach (var p in dr.Uc)
            {
                var k = ClassOf(p);
                if (!cc.TryGetValue(k, out var a)) cc[k] = a = new int[6];
                a[0]++; int b = 0; while (b < 4 && p.Pos.x >= bandAt[b]) b++; a[1 + b]++;
                if (Floats(g, p)) fl[k] = fl.TryGetValue(k, out var f0) ? f0 + 1 : 1;
                bool ground = p.Band == UcBand.Mouth || UndercityPlan.IsMarketStall(p);
                if (ground)
                {
                    float off = LaneOffset(g, p.Pos, out float wid);
                    if (!ln.TryGetValue(k, out var l)) ln[k] = l = new int[4];   // n, within 6 m of the middle, min offset x10, narrowest width
                    l[0]++; if (off <= 6f && wid >= 14f) l[1]++; l[2] = l[0] == 1 ? Mathf.RoundToInt(off * 10f) : Mathf.Min(l[2], Mathf.RoundToInt(off * 10f)); l[3] = l[0] == 1 ? (int)wid : Mathf.Min(l[3], (int)wid);
                }
                var at = p.Band == UcBand.Line && p.End != Vector3.zero && p.Group == 0 ? (p.Pos + p.End) * 0.5f : p.Pos;
                viewPieces.Add((k, at));
            }
            foreach (var kv in cc) Log($"UCCR class {kv.Key} n {kv.Value[0]} bands {kv.Value[1]} {kv.Value[2]} {kv.Value[3]} {kv.Value[4]} {kv.Value[5]} floats {(fl.TryGetValue(kv.Key, out var ff) ? ff : 0)}");
            foreach (var kv in ln) Log($"UCCR lane {kv.Key} ground n {kv.Value[0]} within6 {kv.Value[1]} minoffset_dm {kv.Value[2]} narrowest {kv.Value[3]}");

            // street props and State masts one by one: where they stand, how far from the street's middle, whether the wall or floor holds them
            foreach (var sp in dr.StreetPropList)
            {
                float off = LaneOffset(g, sp.Pos, out float wid);
                Log($"UCCR sprop {sp.Kind} pos {sp.Pos.x:F0} {sp.Pos.y:F0} {sp.Pos.z:F0} offset {off:F1} width {wid:F0} stands {HlDressing.StreetPropStands(g, sp)}");
            }
            foreach (var sp in st.Pieces)
                if (sp.Kind == StKind.Mast || sp.Kind == StKind.Banner || sp.Kind == StKind.Screen)
                {
                    float off = LaneOffset(g, sp.Pos, out float wid);
                    Log($"UCCR stpiece {sp.Kind} pos {sp.Pos.x:F0} {sp.Pos.y:F0} {sp.Pos.z:F0} offset {off:F1} width {wid:F0}");
                }

            // the hanging cloth the builder draws (UndercityDressing.Line/Sail): laundry cloths, tarp strips, sail strips, banners (K3 removes these flat panels)
            int lp = 0, lc = 0, tp = 0, tb = 0, sp2 = 0, sb = 0, bp = 0;
            foreach (var p in dr.Uc)
            {
                if (p.Band != UcBand.Line || p.Group != 0) continue;
                float spn3 = (p.End - p.Pos).magnitude;
                if (UndercityPlan.IsSail(p)) { sp2++; sb += Mathf.Clamp(Mathf.CeilToInt(spn3 / 2f), 3, 8); continue; }
                if (UndercityPlan.IsTarp(p)) { if (p.Colour == UcColour.StateRed) bp++; else { tp++; tb += Mathf.Clamp(Mathf.CeilToInt(spn3 / 2.5f), 4, UndercityDressing.LineSegments); } }
                if (p.Shape != UcShape.LaundryLine) continue;
                var flat = p.End - p.Pos; flat.y = 0f; float span = flat.magnitude; if (span < 2f) continue;
                lp++; int ck = Mathf.Clamp(Mathf.FloorToInt(span / 1.7f) - 1, 1, 16);
                for (int i = 1; i <= ck; i++) if ((HlDressing.Hash(p.Cx, p.Cz, i, p.Variant, 77) & 3) != 0) lc++;
            }
            Log($"UCCR cloth laundry lines {lp} cloths {lc}"); Log($"UCCR cloth tarp lines {tp} strips {tb}"); Log($"UCCR cloth sail pieces {sp2} strips {sb}"); Log($"UCCR cloth banner pieces {bp}");
            var hc = new SortedDictionary<string, int>();
            foreach (var h in dr.Housing) { var k = h.Shape + " " + h.Course; hc[k] = hc.TryGetValue(k, out var n) ? n + 1 : 1; }
            foreach (var kv in hc) Log($"UCCR housing {kv.Key} n {kv.Value}");
            Log($"UCCR housing total n {dr.Housing.Count}");
            int cells = 0, mx = Mathf.Min(g.W, 768);
            for (int z = 0; z < g.D; z++) for (int x = 0; x < mx; x++) { if (g.Get(x, 0, z) == 0) continue; bool open = true; for (int y = 1; y <= 10 && open; y++) if (g.Get(x, y, z) != 0) open = false; if (open) cells++; }
            Log($"UCCR streetcells open {cells} grid {g.W}x{g.D}");
        }

        // the shoulder lens (CameraViews.For Shoulder on the play defaults: 21 x 0.6 back, 9.5 x 0.8 up, 4.2 + 2.4 right)
        static void ShoulderLens(Vector3 mech, float yaw, out Vector3 pos, out Quaternion rot)
        {
            var q = Quaternion.Euler(0f, yaw, 0f); var fwd = q * Vector3.forward; var right = q * Vector3.right;
            pos = mech - fwd * 12.6f + right * 6.6f + Vector3.up * 7.6f;
            rot = Quaternion.Euler(12f, yaw, 0f);
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator Capture()
        {
            var outDir = System.Environment.GetEnvironmentVariable("UCCR_OUT");
            if (string.IsNullOrEmpty(outDir)) outDir = FirstLine(TempFile("uccr-out.txt"));
            Assert.IsNotEmpty(outDir);
            LogAssert.ignoreFailingMessages = true;   // a capture run: another worktree's method-reload watcher may log an error mid-run
            Directory.CreateDirectory(outDir); outDirG = outDir; ReadFilter();
            File.WriteAllText(Path.Combine(outDir, "run.log"), "");
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var run = Object.FindFirstObjectByType<HlRunner>(); var game = HlGame.Instance;
            game.NewCampaign();  game.ShowGarage(); game.DropIn(); yield return null;
            { run.Spec = Hardlight.Sim.RaidSpec.Uplink(1); run.Restart(game.Campaign.ToLoadout(), 1, Metr0niks.Core.LevelPlan.For(4242, 1), 4242); yield return null; }   // a new campaign opens on First Light's walled slum (GDD-D255): every station is the full Undercity, so the raid is an Uplink one
            run.Raid.WavesOn = false; run.Raid.Enemies.Clear(); run.Raid.Queue.Clear(); run.Paused = true; run.CameraFree = true; Time.timeScale = 0f;
            for (int i = 0; i < 20; i++) yield return null;
            var cam = run.Cam; var rt = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 };
            var d = run.Raid.District;
            run.Seed = int.Parse(PinSeed()); run.FeelLayer.Dressing.Build(d, run.Seed); for (int i = 0; i < 10; i++) yield return null;
            Log("UCCR district " + d.Level.Profile + " t " + Time.timeSinceLevelLoad + " only " + string.Join(",", only) + " noday " + noDay + " seed " + PinSeed() + " raidSeed " + game.RaidSeed + " runSeed " + run.Seed + " raid.Seed " + run.Raid.Seed);
            float far0 = cam.farClipPlane;

            IEnumerator Render(string file)
            {
                { float t0 = Time.realtimeSinceStartup; int f = 0; while (f++ < 8 || Time.realtimeSinceStartup - t0 < 1.0f) yield return null; }
                var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render();
                int dc = UnityEditor.UnityStats.drawCalls, tr = UnityEditor.UnityStats.triangles;
                var old = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply(); RenderTexture.active = old;
                cam.targetTexture = prev;
                File.WriteAllBytes(Path.Combine(outDir, file + ".jpg"), tex.EncodeToJPG(85)); Object.Destroy(tex);
                if (viewPieces.Count > 0 && file.StartsWith("night")) LogView(file, cam);
                int vis = 0, visNeon = 0, ready = 0, readyNeon = 0; ReadableCount(d, cam, out ready, out readyNeon, out vis, out visNeon);   // the screens in frustum, and the READABLE ones
                Log($"UCCR shot {file} cam {cam.transform.position} rot {cam.transform.eulerAngles} fov {cam.fieldOfView} draws {dc} tris {tr} screens {vis} neon {visNeon} readable {ready} readableNeon {readyNeon}");
            }

            IEnumerator Shot(string prefix, (string Name, Lens Lens, Vector3 Mech, float Yaw, Vector3 Cam, float Pitch, float Fov) v)
            {
                var m0 = run.Raid.Mechs[0]; m0.X = v.Mech.x; m0.Y = v.Mech.y; m0.Z = v.Mech.z; m0.Grounded = true; run.Actors.Stand(0, v.Mech);
                cam.orthographic = false;
                if (v.Lens == Lens.Shoulder)
                {
                    ShoulderLens(v.Mech, v.Yaw, out var p, out var r); cam.transform.SetPositionAndRotation(p, r); cam.fieldOfView = 60f; cam.farClipPlane = far0;
                }
                else
                {
                    float yaw = v.Lens == Lens.Eye ? v.Yaw : v.Yaw;
                    cam.transform.SetPositionAndRotation(v.Cam, Quaternion.Euler(v.Pitch, yaw, 0f)); cam.fieldOfView = v.Fov;
                    cam.farClipPlane = v.Lens == Lens.Free ? Mathf.Max(far0, 1500f) : far0;
                }
                yield return Render(prefix + "--" + v.Name);
            }

            // round 4 (kitview): hit the chunk of the kit building at (80, 441) and shoot the frame again at a scratch, a quarter gone and two thirds gone
            IEnumerator KitHits((string Name, Lens Lens, Vector3 Mech, float Yaw, Vector3 Cam, float Pitch, float Fov) v)
            {
                Hardlight.Sim.Chunk ch = null; int hx = 80, hy = 3, hz = 441;
                foreach (var lot in d.Level.Under.Lots) if (Mathf.Abs(lot.KX - 80) < 40 && Mathf.Abs(lot.KZ - 441) < 40) Log($"UCCR kithits lot kind {lot.Kind} shape {lot.Shape} KX {lot.KX} KZ {lot.KZ} W {lot.KW} D {lot.KD} Y {lot.Y}");
                for (int dz = 0; dz < 30 && ch == null; dz++) for (int dx = -8; dx <= 8 && ch == null; dx += 2) { var c = d.ChunkAtCell(hx + dx, hy, 431 + dz); if (c != null && c.Kind == Hardlight.Sim.ChunkKind.Block) { ch = c; hx += dx; hz = 431 + dz; } }
                if (ch == null) { Log("UCCR kithits no chunk at 80,441"); yield break; }
                Log($"UCCR kithits chunk {ch.Id} kind {ch.Kind} hp {ch.Hp} max {ch.MaxHp} cells {ch.Cells.Count} destroyable {UndercityKitView.Destroyable(d, ch)} whole {UndercityKitView.Whole(d, ch)}");
                foreach (var (tag, frac) in new[] { ("scratch", 0.05f), ("quarter", 0.20f), ("stage", 0.25f) })
                {
                    d.Damage(hx, hy, hz, ch.MaxHp * frac, 0);
                    for (int i = 0; i < 6; i++) yield return null;
                    Log($"UCCR kithits {tag} hp {ch.Hp:0.0}/{ch.MaxHp:0} stage {ch.Stage} whole {UndercityKitView.Whole(d, ch)} state {ch.State}");
                    yield return Shot("hit-" + tag, v);
                }
            }

            IEnumerator TopDown(string prefix)
            {
                var m0 = run.Raid.Mechs[0]; m0.X = 384f; m0.Y = 1f; m0.Z = 256f; run.Actors.Stand(0, new Vector3(384f, 1f, 256f));
                cam.orthographic = true; cam.orthographicSize = 266f; cam.farClipPlane = 1500f;
                cam.transform.SetPositionAndRotation(new Vector3(384f, 400f, 256f), Quaternion.Euler(90f, 0f, 0f));
                yield return Render(prefix + "--t0-topdown");
                cam.orthographic = false; cam.farClipPlane = far0;
            }

            LookProfile.SetNight(NightMode.On); for (int i = 0; i < 30; i++) yield return null;
            Census(run, d);
            foreach (var v in Views)
            {
                if (!Wanted(v.Name)) continue;
                yield return Shot("night", v);
                if (v.Name.Contains("kit-wall")) yield return KitHits(v);
            }
            if (Wanted("t0")) yield return TopDown("night");

            LookProfile.SetNight(NightMode.Off); for (int i = 0; i < 30; i++) yield return null;
            if (!noDay)
            {
                foreach (var v in Views) if (System.Array.IndexOf(DayToo, v.Name) >= 0 && Wanted(v.Name)) yield return Shot("day", v);
                if (Wanted("t0")) yield return TopDown("day");
            }

            // the planned screens and holograms, for the ad placement check
            foreach (var h in UndercityLandmark.PlanHolos(d)) Log($"UCCR holo {h.Name} at {h.Foot}");
            foreach (var s in UndercityLandmark.PlanScreens(d)) Log($"UCCR screen look {s.Look} route {s.Route} market {s.Market} mast {s.Mast} pos {s.Pos} n {s.N} {s.W}x{s.H} cant {s.Cant}");

            LookProfile.SetNight(NightMode.Auto);
            cam.orthographic = false; cam.farClipPlane = far0;
            Log("UCCR done"); outDirG = null;
            rt.Release(); Time.timeScale = 1f; HlGame.SaveDirOverride = null;
        }
    }
}
#endif
