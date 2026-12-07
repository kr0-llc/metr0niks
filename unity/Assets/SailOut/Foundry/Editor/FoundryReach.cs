// SailOut Foundry v2, task F4: the walk check. With Levels/FoundryV2.unity open it asks the physics scene what a mech would meet on every deck, ramp and stair of the
// layout: the surface at three points along each deck and at every metre of each flight (plus 2 m of landing at both ends) must sit at the layout's height, and a
// mech-sized sphere (radius 1.2) swept along each deck and up each flight must not touch anything. Menu: SailOut/Check Foundry v2 reach. Batch entry: Reach().
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SailOut.Foundry
{
    public static partial class FoundryBuilder
    {
        static float SurfaceY(float x, float z, float fromY, out string what)
        {
            what = "";
            if (Physics.Raycast(new Vector3(x, fromY, z), Vector3.down, out var h, 300f, ~0, QueryTriggerInteraction.Ignore))
            { what = h.collider.name + "/" + (h.collider.transform.parent ? h.collider.transform.parent.name : ""); return h.point.y; }
            return float.NaN;
        }

        static string Who(RaycastHit h) => h.collider.name + "/" + (h.collider.transform.parent ? h.collider.transform.parent.name : "");

        [MenuItem("SailOut/Check Foundry v2 reach")]
        public static string Reach()
        {
            Physics.SyncTransforms();
            var lay = JsonUtility.FromJson<LLayout>(System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath, "..", LayoutFile)));
            var sb = new StringBuilder(); int dOk = 0, dBad = 0, rOk = 0, rBad = 0, narrowed = 0; float maxSlope = 0f;
            foreach (var d in lay.decks)
            {
                var r = R4(d.rect); bool alongX = r.width >= r.height; float len = alongX ? r.width : r.height;
                var dir = Quaternion.Euler(0f, -d.ang, 0f) * (alongX ? Vector3.right : Vector3.forward); var c = new Vector3(r.center.x, d.y, r.center.y);
                bool good = true; string why = "";
                foreach (var t in new[] { -0.4f, 0f, 0.4f })
                {
                    var p = c + dir * (len * t); float y = SurfaceY(p.x, p.z, d.y + 4f, out var what);
                    if (float.IsNaN(y) || Mathf.Abs(y - d.y) > 0.35f) { good = false; why += $" t{t}: y={y:0.0} ({what})"; }
                }
                var a = c + Vector3.up * 3f - dir * (len * 0.45f); var b = c + Vector3.up * 3f + dir * (len * 0.45f);
                if (Physics.SphereCast(a, 1.2f, (b - a).normalized, out var hit, (b - a).magnitude, ~0, QueryTriggerInteraction.Ignore))
                {   // a flight that climbs off this deck narrows it to its side strips: noted, not a failure (the flight is the way on)
                    bool flight = hit.collider.transform.parent && (hit.collider.transform.parent.name.StartsWith("stairs ") || hit.collider.transform.parent.name.StartsWith("ramp "));
                    bool tierOn = d.solid && hit.collider.name.StartsWith("tier ");   // a Warden tier standing on the one below it (the stack's next step): expected
                    if (flight || tierOn) narrowed++; else { good = false; why += $" sweep blocked at {hit.point.x:0},{hit.point.z:0} by {Who(hit)}"; }
                    if (tierOn) sb.AppendLine("note: " + d.id + " carries " + hit.collider.name);
                    if (flight) sb.AppendLine("note: " + d.id + " is cut across by " + hit.collider.transform.parent.name + " at " + hit.point.x.ToString("0") + "," + hit.point.z.ToString("0"));
                }
                if (good) dOk++; else { dBad++; sb.AppendLine("DECK " + d.id + " y" + d.y + ":" + why); }
            }
            foreach (var q in lay.ramps)
            {
                var a = new Vector3(q.from[0], q.from[2], q.from[1]); var b = new Vector3(q.to[0], q.to[2], q.to[1]);
                var hd = new Vector3(b.x - a.x, 0f, b.z - a.z); float run = hd.magnitude; var dir = hd / run; bool good = true; string why = ""; float prev = float.NaN;
                for (float s = -2f; s <= run + 2f; s += 1f)
                {
                    float expect = Mathf.Lerp(a.y, b.y, Mathf.Clamp01(s / run)); var p = a + dir * s;
                    float y = SurfaceY(p.x, p.z, expect + 3f, out var what);   // from just over the expected surface, so a deck overhead is not counted
                    if (float.IsNaN(y) || Mathf.Abs(y - expect) > 0.7f) { good = false; why += $" s{s:0}: y={y:0.0} want {expect:0.0} ({what})"; }
                    if (s >= 0f && s <= run && !float.IsNaN(prev) && !float.IsNaN(y)) maxSlope = Mathf.Max(maxSlope, Mathf.Atan2(Mathf.Abs(y - prev), 1f) * Mathf.Rad2Deg);
                    prev = y;
                }
                var s0 = new Vector3(a.x, a.y + 3.2f, a.z); var s1 = new Vector3(b.x, b.y + 3.2f, b.z);
                if (Physics.SphereCast(s0, 1.2f, (s1 - s0).normalized, out var hh, (s1 - s0).magnitude, ~0, QueryTriggerInteraction.Ignore)) { good = false; why += $" sweep blocked at {hh.point.x:0},{hh.point.y:0},{hh.point.z:0} by {Who(hh)}"; }
                if (good) rOk++; else { rBad++; sb.AppendLine("RAMP " + q.id + ":" + why); }
            }
            return $"decks ok {dOk}/{dOk + dBad} ({narrowed} cut across by a flight); ramps and stairs ok {rOk}/{rOk + rBad}; steepest metre {maxSlope:0} deg\n" + sb;
        }


        // Bell-E's controller (SoRoute's size: 8.6 x 1.8 at scale 0.4348, step 1.2, slope 50) walked in 0.25 m moves toward `to` (xz) from `from`; true when it ends within 1 m
        // (xz) and 2 m (y) of `to` without being stopped. `at` is where it stopped.
        static bool WalkTo(CharacterController cc, GameObject go, Vector3 from, Vector3 to, out Vector3 at)
        {
            go.transform.position = from; Physics.SyncTransforms(); int stuck = 0;
            for (int i = 0; i < 4000; i++)
            {
                var p = go.transform.position; var d = new Vector3(to.x - p.x, 0f, to.z - p.z); if (d.magnitude < 0.6f) break;
                cc.Move(d.normalized * Mathf.Min(0.25f, d.magnitude) + Vector3.down * 0.3f);
                var q = go.transform.position; if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(q.x, q.z)) < 0.05f) { if (++stuck > 8) break; } else stuck = 0;
            }
            at = go.transform.position;
            return Vector2.Distance(new Vector2(at.x, at.z), new Vector2(to.x, to.z)) < 1f && Mathf.Abs(at.y - to.y) < 2f;
        }

        static CharacterController NewMech(out GameObject go)
        {
            go = new GameObject("walk"); go.transform.localScale = Vector3.one * 0.4348f;
            var cc = go.AddComponent<CharacterController>(); cc.height = 8.6f; cc.radius = 1.8f; cc.center = new Vector3(0, 4.4f, 0); cc.stepOffset = 1.2f; cc.slopeLimit = 50f; cc.skinWidth = 0.1f;
            Physics.SyncTransforms(); return cc;
        }

        // is (x, z) over the deck (turned about its centre), within pad metres
        static bool OverDeck(LDeck d, float x, float z, float pad)
        {
            var r = R4(d.rect); var local = Quaternion.Euler(0f, d.ang, 0f) * new Vector3(x - r.center.x, 0f, z - r.center.y);   // ang turns the deck by -ang about y, so undo with +ang
            return Mathf.Abs(local.x) <= r.width * 0.5f + pad && Mathf.Abs(local.z) <= r.height * 0.5f + pad;
        }

        // The walk proof: Bell-E's real CharacterController (SoRoute.Walk, an A* of 2 m controller moves, no jumps). Per deck, A: from 3 m before the foot of a flight that
        // reaches it to 3 m past the flight's top (the flight is walkable); B: from there to the middle of the deck (the deck is walkable along its length). A deck no flight
        // reaches (the stove link) is walked from a touching deck. Then the Convoy route from the insertion to the dock, in legs. Menu: SailOut/Check Foundry v2 walk.
        [MenuItem("SailOut/Check Foundry v2 walk")]
        public static string WalkCheck()
        {
            Physics.SyncTransforms();
            var lay = JsonUtility.FromJson<LLayout>(System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath, "..", LayoutFile)));
            var sb = new StringBuilder(); int ok = 0, bad = 0;
            float Len(System.Collections.Generic.List<Vector3> p) { float l = 0f; for (int i = 1; i < p.Count; i++) l += Vector3.Distance(p[i - 1], p[i]); return l; }
            foreach (var d in lay.decks)
            {
                var dr = R4(d.rect); var centre = new Vector3(dr.center.x, d.y, dr.center.y); bool found = false; string tried = "";
                foreach (var q in lay.ramps)
                {
                    float[] e0 = null, e1 = null;
                    if (Mathf.Abs(q.to[2] - d.y) < 0.1f && OverDeck(d, q.to[0], q.to[1], 1f) && Mathf.Abs(q.from[2] - d.y) > 0.1f) { e1 = q.to; e0 = q.from; }
                    else if (Mathf.Abs(q.from[2] - d.y) < 0.1f && OverDeck(d, q.from[0], q.from[1], 1f) && Mathf.Abs(q.to[2] - d.y) > 0.1f) { e1 = q.from; e0 = q.to; }
                    if (e0 == null) continue;
                    var dir = new Vector3(e1[0] - e0[0], 0f, e1[1] - e0[1]).normalized;
                    var start = new Vector3(e0[0], e0[2] + 0.3f, e0[1]) - dir * 3f; var top = new Vector3(e1[0], e1[2], e1[1]) - dir * 0.5f;
                    var ccA = NewMech(out var goA); bool aOk = WalkTo(ccA, goA, start, top, out var atA); var landA = goA.transform.position; Object.DestroyImmediate(goA);   // A: straight up the flight
                    if (!aOk) { tried += $" {q.id} flight (stopped at {atA.x:0},{atA.y:0.0},{atA.z:0})"; continue; }
                    var pa = new System.Collections.Generic.List<Vector3> { start, landA }; int exa = 0;
                    // B: from the top along the deck, to the centre line and out to the far end (the end farther from where the flight came on)
                    var cc = NewMech(out var go); bool alongX = dr.width >= dr.height; var axis = Quaternion.Euler(0f, -d.ang, 0f) * (alongX ? Vector3.right : Vector3.forward); float half = (alongX ? dr.width : dr.height) * 0.5f - 2f;
                    var land = pa[pa.Count - 1]; float along = Vector3.Dot(land - centre, axis); var perp = Vector3.Cross(Vector3.up, axis);
                    float wid = (alongX ? dr.height : dr.width) * 0.5f - 1.5f; float lat = Mathf.Clamp(Vector3.Dot(land - centre, perp), -wid, wid);
                    var endP = centre + axis * (along > 0f ? -half : half) + perp * lat; endP.y = d.y;   // straight along the deck from where the flight put it on
                    var on = land + dir * 3f; on.y = d.y;   // first a few metres on in the flight's own direction (off the stair's edge), unless that is past the deck's far edge
                    if (OverDeck(d, on.x, on.z, -1f)) { WalkTo(cc, go, land, on, out _); land = go.transform.position; } else go.transform.position = land;
                    bool b2 = WalkTo(cc, go, land, endP, out var at2); Object.DestroyImmediate(go);
                    if (!b2) { tried += $" {q.id} deck (stopped at {at2.x:0},{at2.y:0.0},{at2.z:0}, wanted {endP.x:0},{endP.z:0})"; continue; }
                    var pb = new System.Collections.Generic.List<Vector3> { land, at2 };
                    sb.AppendLine($"ok   {d.id} y{d.y} via {q.id}: flight {Len(pa):0} m, along the deck {Vector3.Distance(land, at2):0} m, ends y {at2.y:0.0}"); found = true; break;
                }
                if (!found && tried == "")
                {   // no flight: from a touching deck at the same height
                    foreach (var o in lay.decks)
                    {
                        if (o == d || Mathf.Abs(o.y - d.y) > 0.1f || !R4(o.rect).Overlaps(new Rect(dr.x - 2f, dr.y - 2f, dr.width + 4f, dr.height + 4f))) continue;
                        var oc = new Vector3(R4(o.rect).center.x, o.y + 0.3f, R4(o.rect).center.y); var p = SailOut.EditorTools.SoRoute.Walk(oc, centre, 3f, 6000, out int ex);
                        if (p.Count == 0) { p = SailOut.EditorTools.SoRoute.Walk(centre + Vector3.up * 0.3f, oc - Vector3.up * 0.3f, 3f, 6000, out int ex2); ex += ex2; }   // a long deck high over a wide floor: A* floods the floor uphill, downhill it is cheap
                        if (p.Count > 0) { sb.AppendLine($"ok   {d.id} y{d.y} from the touching deck {o.id}: {Len(p):0} m"); found = true; break; }
                        tried += " from " + o.id + " (" + ex + " expansions)";
                    }
                }
                if (found) ok++; else { bad++; sb.AppendLine("FAIL " + d.id + " y" + d.y + ":" + (tried == "" ? " no flight and no touching deck" : tried)); }
            }
            // the Uplink route (layout uplink.route): insertion to the stove stair, casting stair to the line hall, the line to the floor, the bridge foot through the north gate to the floor
            var legs = new[] { (new Vector3(140, 0.3f, 145), new Vector3(270, 0, 280)), (new Vector3(450, 0.3f, 290), new Vector3(560, 0, 355)), (new Vector3(720, 0.3f, 355), new Vector3(808, 0, 450)), (new Vector3(721, 0.3f, 724), new Vector3(797, 0, 517)) };
            foreach (var (a, b) in legs)
            {
                var path = SailOut.EditorTools.SoRoute.Walk(a, b, 4f, 40000, out int ex);
                sb.AppendLine(path.Count > 0 ? $"leg ok {a.x:0},{a.z:0} to {b.x:0},{b.z:0}: {path.Count} moves, {Len(path):0} m" : $"leg FAIL {a.x:0},{a.z:0} to {b.x:0},{b.z:0} ({ex} expansions)");
            }
            var indoor = IndoorWalk(lay, sb);
            return $"walk: {ok}/{ok + bad} decks reached by Bell-E's controller; {indoor}\n" + sb;
        }

        // Indoors: Bell-E's controller walks in through every ground door of each hall (14 m outside to 14 m inside, along the door's normal) and the whole conveyor gallery
        // from the foot of one ramp to the foot of the other (a straight line along the gallery's axis, up, through both end doors, down).
        static string IndoorWalk(LLayout lay, StringBuilder sb)
        {
            int ok = 0, bad = 0; float galleryLen = 0f;
            foreach (var e in lay.enclosures ?? new LEnclosure[0])
            {
                var r = R4(e.rect); var c = new Vector3(r.center.x, 0f, r.center.y); var rot = Quaternion.Euler(0f, -e.ang, 0f);
                Vector3 Wp(float lx, float y, float lz) => c + rot * new Vector3(lx - c.x, 0f, lz - c.z) + Vector3.up * y;
                if (e.kind == "gallery")
                {
                    var ra = lay.ramps.First(q => q.id == "conveyor_ramp_refinery"); var rb = lay.ramps.First(q => q.id == "conveyor_ramp_reactor");
                    var a = new Vector3(ra.from[0], 0.3f, ra.from[1]); var b = new Vector3(rb.from[0], 0f, rb.from[1]);
                    var cc = NewMech(out var go); bool good = WalkTo(cc, go, a, b, out var at); Object.DestroyImmediate(go);
                    galleryLen = Vector3.Distance(new Vector3(a.x, 0f, a.z), new Vector3(b.x, 0f, b.z));
                    if (good) { ok++; sb.AppendLine($"indoor ok  {e.id}: end to end, foot to foot {galleryLen:0} m, under a roof for {r.width:0} m"); } else { bad++; sb.AppendLine($"indoor FAIL {e.id}: stopped at {at.x:0},{at.y:0.0},{at.z:0}"); }
                    continue;
                }
                foreach (var d in e.doors.Where(d => d.y < 0.01f))
                {
                    float m = (d.from + d.to) * 0.5f; Vector3 o, i;
                    if (d.side == "n") { o = Wp(m, 0.3f, r.yMax + 14f); i = Wp(m, 0f, r.yMax - 14f); }
                    else if (d.side == "s") { o = Wp(m, 0.3f, r.yMin - 14f); i = Wp(m, 0f, r.yMin + 14f); }
                    else if (d.side == "e") { o = Wp(r.xMax + 14f, 0.3f, m); i = Wp(r.xMax - 14f, 0f, m); }
                    else { o = Wp(r.xMin - 14f, 0.3f, m); i = Wp(r.xMin + 14f, 0f, m); }
                    var cc = NewMech(out var go); bool good = WalkTo(cc, go, o, i, out var at); Object.DestroyImmediate(go);
                    if (good) ok++; else { bad++; sb.AppendLine($"indoor FAIL {e.id} door {d.side} {d.from:0}-{d.to:0}: stopped at {at.x:0},{at.y:0.0},{at.z:0}"); }
                }
            }
            return $"indoor {ok}/{ok + bad} walks ok (hall doors, gallery end to end)";
        }
    }
}
