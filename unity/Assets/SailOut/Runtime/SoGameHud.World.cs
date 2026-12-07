using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SailOut
{
    // SoGameHud, the world layer: beam labels with distance, edge arrows for off-screen goals (cyan) and shooters (red),
    // the hold-E key cap over the reachable object, the cursor ring (heat left, heavy right), the hold fill ring and the Breaker's heavy ring.
    public partial class SoGameHud
    {
        bool Proj(Vector3 p, out Vector2 g, out float depth)
        {
            g = default; depth = 0f;
            var cam = Camera.main; if (!cam) return false;
            var s = cam.WorldToScreenPoint(p); depth = s.z;
            g = new Vector2(s.x / sc, (Screen.height - s.y) / sc);
            return s.z > 0.1f;
        }

        // A point's place on the screen, or on its edge (the direction from the centre, flipped when behind), and whether it was on screen.
        bool EdgePoint(Vector3 p, out Vector2 at, out Vector2 dir)
        {
            var cam = Camera.main; at = default; dir = default;
            if (!cam) return true;
            var s = cam.WorldToScreenPoint(p);
            float w = sw, h = 1080f;
            var g = new Vector2(s.x / sc, (Screen.height - s.y) / sc);
            if (s.z < 0f) g = new Vector2(w - g.x, h - g.y);   // behind: mirror through the centre so it points the right way round
            var c = new Vector2(w * 0.5f, h * 0.5f);
            bool on = s.z > 0f && g.x > 40f && g.x < w - 40f && g.y > 40f && g.y < h - 40f;
            dir = g - c; if (dir.sqrMagnitude < 1f) dir = Vector2.up; dir.Normalize();
            if (on) { at = g; return true; }
            float mx = w * 0.5f - 70f, my = h * 0.5f - 90f;
            float t = Mathf.Min(Mathf.Abs(dir.x) > 0.001f ? mx / Mathf.Abs(dir.x) : 1e9f, Mathf.Abs(dir.y) > 0.001f ? my / Mathf.Abs(dir.y) : 1e9f);
            at = c + dir * t;
            return false;
        }

        struct Goal { public Vector3 At; public string Name; public Color Col; public bool Terminal; }
        readonly List<Goal> goals = new List<Goal>();

        void Goals()
        {
            goals.Clear();
            string ph = mis.PhaseName;
            if (ph == "Relays")
            {
                for (int i = 0; i < mis.RelayCount; i++) if (!mis.RelayDone(i)) goals.Add(new Goal { At = mis.RelayBase(i), Name = mis.RelayName(i).ToUpperInvariant(), Col = SoHudDraw.Cyan });
                goals.Add(new Goal { At = mis.TerminalBase, Name = "UPLINK · LOCKED", Col = SoHudDraw.Pink, Terminal = true });
            }
            else if (ph == "Ready") goals.Add(new Goal { At = mis.TerminalBase, Name = "UPLINK TERMINAL", Col = SoHudDraw.Pink, Terminal = true });
            else if (ph == "Charging" && mis.ZoneGrown >= 1f && !mis.InZone) goals.Add(new Goal { At = mis.TerminalBase, Name = "THE ZONE", Col = SoHudDraw.Pink, Terminal = true });
        }

        void World()
        {
            var mech = mis.Mech;
            Goals();
            KeepOut();
            edges.Clear(); labels.Clear();
            foreach (var g in goals)
            {
                float dist = mech ? Vector3.Distance(mech.transform.position, g.At) : 0f;
                var lookAt = g.At + Vector3.up * (g.Terminal ? 34f : 30f);
                bool on = EdgePoint(lookAt, out var at, out var dir);
                string d = Mathf.RoundToInt(dist) + " M";
                if (on)
                {
                    if (mis.PhaseName == "Charging") continue;   // the zone's own ring marks it
                    labels.Add(new Edge { At = at, Name = g.Name, Dist = d, Col = g.Col, Goal = true });
                }
                else edges.Add(new Edge { At = at, Dir = dir, Name = g.Name, Dist = d, Col = g.Col, Goal = true });
            }

            // shooters off screen
            foreach (var s in shooters)
            {
                bool on = EdgePoint(s.From + Vector3.up * 2f, out var at, out var dir);
                if (on) continue;
                edges.Add(new Edge { At = at, Dir = dir, Name = "SHOOTER", Dist = null, Col = SoHudDraw.State, Goal = false });
            }
            PlaceEdges();
            foreach (var l in labels)
            {
                SoHudDraw.Shout(new Rect(l.At.x - 220f, l.At.y - 34f, 440f, 34f), l.Name, 33, l.Col);
                SoHudDraw.Shout(new Rect(l.At.x - 120f, l.At.y - 4f, 240f, 30f), l.Dist, 28);
            }
            foreach (var e in edges) EdgeArrow(e.At, e.Dir, e.Name, e.Dist, e.Col, e.Goal);

            HoldCap();
        }

        // Q4 (QA 2026-12-07, SailOut Foundry): off-screen markers clamped onto one spot and over the ARMOUR and ROCKETS bars ("UPLINK · LOCKED" on
        // "RELAY WAR WORKS FLOOR", two relays drawn on each other read as a doubled "RRELAY ..."). As Hardlight's HudKeepOut: each marker's footprint
        // (arrow and label) is pushed out of the HUD panels, then markers are placed in a stable order (goals first, in mission order) and each one
        // that lands on a panel or a placed one slides along its screen edge toward the middle until it is clear.
        struct Edge { public Vector2 At, Dir; public string Name, Dist; public Color Col; public bool Goal; }
        readonly List<Edge> edges = new List<Edge>(), labels = new List<Edge>();   // labels: goals on screen, a name over a distance at the beam
        readonly List<Rect> keepOut = new List<Rect>(), placed = new List<Rect>();
        float barsBottom = 140f, stripBottom = 90f;
        public static string LastEdges = "";   // the last frame's placed edge markers (SoUplinkCheck and the dev console read it)

        void KeepOut()
        {
            keepOut.Clear();
            keepOut.Add(new Rect(0f, 0f, 36f + 486f + 190f, barsBottom + 12f));                       // ARMOUR, ROCKETS or HEAT, OVERCLOCK (top left)
            keepOut.Add(new Rect(sw * 0.5f - 530f, 0f, 1060f, stripBottom + 12f));                   // the objective strip and the boss bar (top centre)
            keepOut.Add(new Rect(sw - 440f, 0f, 440f, 100f));                                       // scrap (top right)
            float rr = RadarR + 20f; var rc = new Vector2(sw - 36f - RadarR - 4f, 1080f - 36f - RadarR - 4f);
            keepOut.Add(new Rect(rc.x - rr, rc.y - rr, rr * 2f + 40f, rr * 2f + 40f));                 // the radar (bottom right)
        }

        // the screen box an edge marker covers: its arrow and its label (as EdgeArrow lays them out)
        static Rect Foot(Vector2 at, Vector2 dir, bool hasDist)
        {
            bool horiz = Mathf.Abs(dir.x) > 0.55f; const float w = 260f; float h = hasDist ? 64f : 40f;
            if (horiz)
            {
                float x0 = dir.x > 0 ? at.x - w - 34f - 26f : at.x - 26f;
                return new Rect(x0, at.y - Mathf.Max(h * 0.5f, 28f), w + 60f, Mathf.Max(h, 56f));
            }
            float y0 = dir.y > 0 ? at.y - 58f - h * 0.5f - 6f : at.y - 26f;
            return new Rect(at.x - w * 0.5f, y0, w, h + 58f);
        }

        // a goal's on-screen label: the name over the distance, centred on the beam point
        static Rect LabelFoot(Vector2 at) => new Rect(at.x - 170f, at.y - 36f, 340f, 64f);

        void PlaceEdges()
        {
            placed.Clear();
            // on-screen labels first, at their beams: one that lands on a panel or another label climbs (drops under a top panel) until it is clear
            for (int i = 0; i < labels.Count; i++)
            {
                var l = labels[i]; var at = l.At;
                for (int tries = 0; tries < 40; tries++)
                {
                    var f = LabelFoot(at); Rect? hitR = null;
                    foreach (var k in keepOut) if (f.Overlaps(k)) { hitR = k; break; }
                    if (hitR.HasValue && hitR.Value.center.y < 540f) { at.y = hitR.Value.yMax + 38f; continue; }   // under a top panel
                    bool hit = hitR.HasValue; if (!hit) foreach (var p in placed) if (f.Overlaps(p)) { hit = true; break; }
                    if (!hit) break;
                    at.y -= 26f; if (at.y < 60f) { at.y = 60f; at.x += 30f; }
                }
                placed.Add(LabelFoot(at)); l.At = at; labels[i] = l;
            }
            for (int i = 0; i < edges.Count; i++)
            {
                var e = edges[i]; bool horiz = Mathf.Abs(e.Dir.x) > 0.55f; bool dist = e.Dist != null;
                // slide along the edge toward its middle (out of the corner panels): down a side edge from the upper half, up from the lower; along the top and bottom inward
                Vector2 step = horiz ? new Vector2(0f, e.At.y > 540f ? -1f : 1f) : new Vector2(e.At.x > sw * 0.5f ? -1f : 1f, 0f);
                var at = e.At;
                for (int tries = 0; tries < 40; tries++)
                {
                    var f = Foot(at, e.Dir, dist); bool hit = false;
                    foreach (var k in keepOut) if (f.Overlaps(k)) { hit = true; break; }
                    if (!hit) foreach (var p in placed) if (f.Overlaps(p)) { hit = true; break; }
                    if (!hit) break;
                    at += step * 24f;
                    at.x = Mathf.Clamp(at.x, 70f, sw - 70f); at.y = Mathf.Clamp(at.y, 90f, 990f);
                }
                placed.Add(Foot(at, e.Dir, dist)); e.At = at; edges[i] = e;
            }
            var sb = new System.Text.StringBuilder(); sb.Append("sw " + sw.ToString("0") + ": ");
            foreach (var e in edges) sb.Append(e.Name + " at " + e.At.ToString("0") + " dir " + e.Dir.ToString("0.00") + "; ");
            foreach (var l in labels) sb.Append(l.Name + " label at " + l.At.ToString("0") + "; ");
            LastEdges = sb.ToString();
        }

        void EdgeArrow(Vector2 at, Vector2 dir, string name, string dist, Color col, bool goal)
        {
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            SoHudDraw.Arrow(at, ang, goal ? 44f : 38f, col);
            bool horiz = Mathf.Abs(dir.x) > 0.55f;
            var inward = -dir;
            float w = 260f;
            Vector2 lc = horiz ? new Vector2(at.x + (dir.x > 0 ? -w * 0.5f - 34f : w * 0.5f + 34f), at.y) : new Vector2(at.x, at.y + (dir.y > 0 ? -58f : 58f));
            var tc = goal ? col : SoHudDraw.Hex("ffb3b8");
            var a = horiz ? (dir.x > 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft) : TextAnchor.MiddleCenter;
            float x0 = horiz ? (dir.x > 0 ? lc.x + w * 0.5f - w : lc.x - w * 0.5f) : lc.x - w * 0.5f;
            SoHudDraw.Shout(new Rect(x0, lc.y - (dist != null ? 26f : 15f), w, 30f), name, goal ? 27 : 24, tc, a);
            if (dist != null) SoHudDraw.Shout(new Rect(x0, lc.y + 2f, w, 28f), dist, 25, null, a);
            _ = inward;
        }

        // ---------------------------------------------------------------- hold E

        bool holdOn; Vector3 holdAt; string holdWord; float holdProg; Color holdCol; float holdPop = 99f; bool holdHeld;

        void HoldUpdate()
        {
            holdOn = false; var mech = mis ? mis.Mech : null;
            var k = Keyboard.current;
            holdHeld = mis && mis.EHeld;
            if (!mech || !mech.Controlled || mis.Over) return;
            var mp = mech.transform.position; float best = 1e9f;
            string ph = mis.PhaseName;
            if (ph == "Relays")
                for (int i = 0; i < mis.RelayCount; i++)
                {
                    if (mis.RelayDone(i)) continue;
                    var b = mis.RelayBase(i); var d = mp - b;
                    float pl = new Vector2(d.x, d.z).magnitude;
                    if (pl > mis.SpliceReach || Mathf.Abs(d.y) > mis.SpliceHeight || pl >= best) continue;
                    best = pl; holdOn = true; holdAt = b + Vector3.up * 8f; holdWord = "SPLICE"; holdProg = mis.RelayProgress01(i); holdCol = SoHudDraw.Cyan;
                }
            if (ph == "Ready")
            {
                var b = mis.TerminalBase; var d = mp - b; float pl = new Vector2(d.x, d.z).magnitude;
                if (pl <= mis.ActivateReach && Mathf.Abs(d.y) <= mis.ActivateHeight && pl < best) { best = pl; holdOn = true; holdAt = b + Vector3.up * 8f; holdWord = "HACK"; holdProg = mis.TerminalHold01; holdCol = SoHudDraw.Pink; }
            }
            var vault = SoVault.Instance;
            if (vault && (ph == "Relays" || ph == "Ready"))
                for (int i = 0; i < vault.Count; i++)
                {
                    if (!vault.InReachOf(i)) continue;
                    float pl = Vector3.Distance(mp, vault.Door(i));
                    if (pl >= best) continue;
                    best = pl; holdOn = true; holdAt = vault.Door(i) + Vector3.up * 2.6f; holdWord = "CRACK"; holdProg = vault.Progress01(i); holdCol = SoHudDraw.Heat;
                }
            foreach (var dd in SoMaintDroid.All)
            {
                if (!dd || dd.Mode == SoMaintDroid.State.Spent || dd.Dist > SoMaintDroid.Reach || dd.Dist >= best) continue;
                bool fix = dd.CanFix, use = dd.CanUse;
                if (!fix && !use) continue;
                best = dd.Dist; holdOn = true; holdAt = (fix ? dd.Home : dd.transform.position) + Vector3.up * 3.6f;
                holdWord = fix ? "FIX" : "USE"; holdProg = fix ? dd.Fixed01 : 0f; holdCol = SoHudDraw.Green;
            }
            if (holdOn && k != null && k.eKey.wasPressedThisFrame) holdPop = 0f;
            holdPop += Time.unscaledDeltaTime;
        }

        void HoldCap()
        {
            if (!holdOn) return;
            if (!Proj(holdAt, out var g, out float depth)) return;
            g.x = Mathf.Clamp(g.x, 60f, sw - 60f); g.y = Mathf.Clamp(g.y, 120f, 960f);
            float pop = holdPop < 0.18f ? Mathf.Lerp(1.2f, 1f, holdPop / 0.18f) : holdHeld ? 1.08f : 1f;
            SoHudDraw.KeyCap(g, "E", pop);
            SoHudDraw.Shout(new Rect(g.x - 120f, g.y + 40f, 240f, 34f), holdWord, 30);
        }

        // ---------------------------------------------------------------- the cursor

        void Cursor()
        {
            var c = new Vector2(sw * 0.5f, 540f);
            bool bellOwn = BellFrame && bell && mis.Mech && mis.Mech.Armed;
            if (!bellOwn)
            {
                SoHudDraw.Ring(c, 20f, 6f, SoHudDraw.Ink); SoHudDraw.Ring(c, 20f, 3f, SoHudDraw.Pink);
                SoHudDraw.Fill(new Rect(c.x - 1.5f, c.y - 9f, 3f, 18f), SoHudDraw.Pink); SoHudDraw.Fill(new Rect(c.x - 9f, c.y - 1.5f, 18f, 3f), SoHudDraw.Pink);
            }
            // arcs: heat left, the heavy's charge right
            float lf = -1f, rf = -1f; Color lc = SoHudDraw.Heat, rc = SoHudDraw.Cyan;
            if (Breaker && brk.Has)
            {
                lf = brk.Num("Heat"); if (brk.Flag("Overheated")) lc = SoHudDraw.State;
                rf = brk.Num("Atb"); if (rf < 1f) rc = SoHudDraw.Pink;
            }
            else if (BellFrame && bell && !bell.UsingArty) { rf = 1f - Mathf.Clamp01(bell.RocketLeft / Mathf.Max(0.01f, bell.RocketCooldown)); if (rf < 1f) rc = SoHudDraw.Pink; }
            if (lf >= 0f) { SoHudDraw.InkArc(c, 70f, 125f, 235f, 7f, new Color(1f, 1f, 1f, 0.35f)); SoHudDraw.Arc(c, 70f, 125f, 125f + 110f * Mathf.Clamp01(lf), 7f, lc); }
            if (rf >= 0f) { SoHudDraw.InkArc(c, 70f, -55f, 55f, 7f, new Color(1f, 1f, 1f, 0.35f)); SoHudDraw.Arc(c, 70f, 55f - 110f * Mathf.Clamp01(rf), 55f, 7f, rc); }

            // hold ring on the reticle with the percent
            if (holdOn && (holdProg > 0.001f || holdHeld))
            {
                float p = Mathf.Clamp01(holdProg);
                SoHudDraw.Arc(c, 52f, -90f, 270f, 16f, SoHudDraw.Ink);
                SoHudDraw.Arc(c, 52f, -90f, 270f, 9f, new Color(1f, 1f, 1f, 0.35f));
                SoHudDraw.Arc(c, 52f, -90f, -90f + 360f * p, 11f, holdCol);
                for (int i = 0; i < 4; i++) { float a = (i * 90f - 90f) * Mathf.Deg2Rad; var q = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 64f; SoHudDraw.Fill(new Rect(q.x - 3f, q.y - 3f, 6f, 6f), SoHudDraw.Ink); }
                SoHudDraw.Shout(new Rect(c.x + 86f, c.y - 24f, 120f, 48f), Mathf.RoundToInt(p * 100f) + "%", 39, holdCol, TextAnchor.MiddleLeft);
            }

            // the Breaker's heavy timing ring
            if (Breaker && brk.Has && brk.Flag("RingActive")) HeavyRing(c, brk.Num("RingT"));
        }

        // A white ring starts wide and closes on the target ring over 1.0 s; amber in the Good window, cyan in the Perfect one (0.31 s, 0.086 s).
        void HeavyRing(Vector2 c, float t)
        {
            const float R = 93f;
            float d = Mathf.Abs(t - 1f);
            bool perfect = d <= 0.086f, good = d <= 0.31f;
            var col = perfect ? SoHudDraw.Cyan : good ? SoHudDraw.Heat : SoHudDraw.Pink;
            SoHudDraw.Circle(c, R * 1.45f, new Color(col.r, col.g, col.b, perfect ? 0.2f : 0.1f));
            SoHudDraw.Ring(c, R, 11f, SoHudDraw.Ink); SoHudDraw.Ring(c, R, 6f, col);
            float pulse = perfect ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 40f) : 0f;
            float cr = t <= 1f ? Mathf.Lerp(R * 3.2f, R, Mathf.SmoothStep(0f, 1f, t)) : R * Mathf.Max(0.35f, 1f - (t - 1f) * 1.6f);
            SoHudDraw.Ring(c, cr, 4f, new Color(1f, 1f, 1f, Mathf.Clamp01(0.4f + t * 0.8f)));
            if (perfect) SoHudDraw.Ring(c, R * (1.06f + 0.05f * pulse), 4f, Color.white);
            SoHudDraw.Shout(new Rect(c.x - 120f, c.y + R + 8f, 240f, 36f), "PILE-BUNKER", 27);
        }
    }
}
