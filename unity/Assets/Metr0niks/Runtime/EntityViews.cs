using System.Collections.Generic;
using Metr0niks.Sim;
using UnityEngine;
using Metr0niks.Core;

namespace Metr0niks
{
    // Draws sim entities: mechs, enemies, shots, scrap cubes and pods. Reads state, never writes it.
    public sealed class EntityViews : MonoBehaviour
    {
        public ModelStyle Style = ModelStyle.Blocky;
        readonly Dictionary<Mech, Rig> mechs = new Dictionary<Mech, Rig>();
        readonly Dictionary<Enemy, Rig> enemies = new Dictionary<Enemy, Rig>();
        readonly Dictionary<Enemy, LineRenderer> tells = new Dictionary<Enemy, LineRenderer>();
        readonly List<Transform> shotPool = new List<Transform>(), scrapPool = new List<Transform>();
        readonly Dictionary<Pod, Transform> pods = new Dictionary<Pod, Transform>();
        Transform shotRoot, scrapRoot;
        Material lineMat, shotMat, orbMat, scrapMat;
        LineRenderer aimLine;
        MaterialPropertyBlock mpb;
        public static readonly Color P1 = new Color(.88f, .44f, .17f), P2 = new Color(.25f, .84f, .91f);

        public void Init()
        {
            foreach (Transform c in transform) Destroy(c.gameObject);
            mechs.Clear(); enemies.Clear(); tells.Clear(); shotPool.Clear(); scrapPool.Clear(); pods.Clear();
            mpb = new MaterialPropertyBlock();
            shotRoot = new GameObject("shots").transform; shotRoot.SetParent(transform, false);
            scrapRoot = new GameObject("scrap").transform; scrapRoot.SetParent(transform, false);
            lineMat = Fx.ParticleMat(false, 0);
            shotMat = Models.ColorMat(new Color(1, .85f, .5f), 2.5f);
            orbMat = Models.ColorMat(new Color(1, .3f, .25f), 2.5f);
            scrapMat = Models.ColorMat(new Color(.95f, .76f, .19f), .6f);
            aimLine = Line(new Color(.88f, .44f, .17f, .5f), .03f);
        }

        LineRenderer Line(Color c, float w)
        {
            var go = new GameObject("line"); go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>(); lr.sharedMaterial = lineMat; lr.startColor = lr.endColor = c; lr.widthMultiplier = w; lr.positionCount = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return lr;
        }

        public void Restyle(ModelStyle s)
        {
            Style = s;
            foreach (var r in mechs.Values) Destroy(r.Root.gameObject);
            foreach (var r in enemies.Values) Destroy(r.Root.gameObject);
            mechs.Clear(); enemies.Clear();
        }

        public void Tick(Match m, float alpha)
        {
            // mechs
            foreach (var p in m.Players)
            {
                if (!mechs.TryGetValue(p, out var r)) { r = Models.Mech(transform, Style, p.Idx == 0 ? P1 : P2); mechs[p] = r; }
                r.Root.gameObject.SetActive(p.Alive);
                if (!p.Alive) continue;
                r.Root.localPosition = Coords.U(p.X, p.Y, p.Z);
                r.Body.localRotation = Quaternion.Euler(0, Coords.Yaw(p.Leg), 0);
                r.Torso.rotation = Quaternion.Euler(0, Coords.Yaw(p.Aim), 0);
                float sw = Mathf.Sin(p.Step * 3.2f) * 28;
                r.LegL.localRotation = Quaternion.Euler(sw, 0, 0); r.LegR.localRotation = Quaternion.Euler(-sw, 0, 0);
                r.Torso.localPosition = new Vector3(0, 1.08f + Mathf.Abs(Mathf.Cos(p.Step * 3.2f)) * .04f, 0);
                r.Spike.localPosition = new Vector3(0, -.08f, .36f + (p.PileT > 0 ? .5f : p.Retract > 0 ? -.1f : 0));
                r.Barrel.localRotation = Quaternion.Euler(90, 0, 0) * Quaternion.Euler(0, Time.time * (p.Cool > -.1f ? 1500 : 0), 0);
                r.Muzzle.intensity = p.Muzzle > 0 ? 6 : 0;
                Flash(r, p.Flash > 0 ? 1 : p.Over > 0 ? .25f + .2f * Mathf.Sin(Time.time * 20) : 0);
                if (p.Idx == 0)
                {
                    aimLine.SetPosition(0, Coords.U(p.X, p.Y, 1.1f));
                    aimLine.SetPosition(1, Coords.U(p.Ax, p.Ay, Mathf.Max(.05f, p.Az)));
                }
            }
            // enemies
            var seen = new HashSet<Enemy>();
            foreach (var b in m.Bots)
            {
                seen.Add(b);
                if (!enemies.TryGetValue(b, out var r))
                {
                    r = b.Kind == EnemyKind.Loader ? Models.Loader(transform, Style) : b.Kind == EnemyKind.Scuttler ? Models.Scuttler(transform, Style) : b.Kind == EnemyKind.Bulwark ? Models.Bulwark(transform, Style) : b.Kind == EnemyKind.Sniper ? Models.Sniper(transform, Style) : Models.Bot(transform, Style);
                    enemies[b] = r;
                }
                r.Root.localPosition = Coords.U(b.X, b.Y, b.Z);
                r.Body.localRotation = Quaternion.Euler(0, Coords.Yaw(b.Kind == EnemyKind.Sniper ? b.Aim : b.Head), 0);
                if (b.Kind == EnemyKind.Bot) r.Torso.rotation = Quaternion.Euler(0, Coords.Yaw(b.Aim), 0);
                if (r.LegL != null) { float sw = Mathf.Sin(b.Step * 3) * 25; r.LegL.localRotation = Quaternion.Euler(sw, 0, 0); r.LegR.localRotation = Quaternion.Euler(-sw, 0, 0); }
                if (r.Shield != null) r.Shield.gameObject.SetActive(b.ShieldEnd <= m.Tick);
                bool tell = b.State == EState.Tell || b.Tell > 0, fuse = b.State == EState.Flash;
                Flash(r, b.Flash > 0 ? 1 : fuse ? .5f + .5f * Mathf.Sin(Time.time * 50) : b.BashT > 0 ? .5f : tell ? .35f + .3f * Mathf.Sin(Time.time * 30) : b.Stag > 0 ? .3f : 0);
                // telegraphs: a loader's charge lane, a sniper's laser
                if (tell)
                {
                    if (!tells.TryGetValue(b, out var lr)) { lr = Line(new Color(1, .2f, .15f, .45f), .06f); tells[b] = lr; }
                    lr.gameObject.SetActive(true);
                    if (b.Kind == EnemyKind.Loader) { lr.SetPosition(0, Coords.U(b.X, b.Y, .05f)); lr.SetPosition(1, Coords.U(b.X + b.Cx * 6, b.Y + b.Cy * 6, .05f)); lr.widthMultiplier = .9f; }
                    else { var t = NearestMech(m, b); lr.SetPosition(0, Coords.U(b.X, b.Y, b.Z + .8f)); lr.SetPosition(1, Coords.U(t.X, t.Y, .9f)); lr.widthMultiplier = .04f; }
                }
                else if (tells.TryGetValue(b, out var lr2)) lr2.gameObject.SetActive(false);
            }
            var gone = new List<Enemy>();
            foreach (var kv in enemies) if (!seen.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (var b in gone) { Destroy(enemies[b].Root.gameObject); enemies.Remove(b); if (tells.TryGetValue(b, out var lr)) { Destroy(lr.gameObject); tells.Remove(b); } }

            // shots
            int si = 0;
            foreach (var s in m.Shots)
            {
                var t = Pooled(shotPool, shotRoot, si++);
                t.localPosition = Coords.U(s.X, s.Y, s.Z);
                var v = Coords.U(s.Vx, s.Vy, s.Vz);
                if (v.sqrMagnitude > 1e-4f) t.rotation = Quaternion.LookRotation(v);
                var mr = t.GetComponent<MeshRenderer>();
                if (s.Kind == ShotKind.Bullet) { t.localScale = new Vector3(.06f, .06f, .5f); mr.sharedMaterial = shotMat; }
                else if (s.Kind == ShotKind.Orb) { float k = s.Big ? .3f : .2f; t.localScale = new Vector3(k, k, k); mr.sharedMaterial = orbMat; }
                else { t.localScale = new Vector3(.2f, .2f, .32f); mr.sharedMaterial = shotMat; }
            }
            for (int i = si; i < shotPool.Count; i++) shotPool[i].gameObject.SetActive(false);

            // scrap
            int ci = 0;
            foreach (var s in m.Scraps)
            {
                var t = Pooled(scrapPool, scrapRoot, ci++);
                t.GetComponent<MeshRenderer>().sharedMaterial = scrapMat;
                t.localPosition = Coords.U(s.X, s.Y, s.Z + .1f); t.localScale = Vector3.one * .2f; t.localRotation = Quaternion.Euler(s.Spin * 40, s.Spin * 57, 0);
            }
            for (int i = ci; i < scrapPool.Count; i++) scrapPool[i].gameObject.SetActive(false);

            // pods: a marker ring while counting down, then the crate
            var live = new HashSet<Pod>();
            foreach (var o in m.Pods)
            {
                live.Add(o);
                if (!pods.TryGetValue(o, out var t)) { t = PodObject(o); pods[o] = t; }
                t.localPosition = Coords.U(o.X, o.Y, 0);
                t.GetChild(0).localPosition = new Vector3(0, o.Z + .35f, 0);
                t.GetChild(1).gameObject.SetActive(!o.Landed);
                t.GetChild(1).localScale = new Vector3(1.4f, .02f, 1.4f) * (1 + .15f * Mathf.Sin(Time.time * 10));
            }
            var podGone = new List<Pod>();
            foreach (var kv in pods) if (!live.Contains(kv.Key)) podGone.Add(kv.Key);
            foreach (var o in podGone) { Destroy(pods[o].gameObject); pods.Remove(o); }
        }

        static Mech NearestMech(Match m, Enemy b)
        {
            Mech best = m.Players[0]; float bd = 1e9f;
            foreach (var q in m.Players) { if (!q.Alive) continue; float d = (q.X - b.X) * (q.X - b.X) + (q.Y - b.Y) * (q.Y - b.Y); if (d < bd) { bd = d; best = q; } }
            return best;
        }

        Transform PodObject(Pod o)
        {
            var root = new GameObject("pod " + o.Type).transform; root.SetParent(transform, false);
            var crate = new GameObject("crate"); crate.transform.SetParent(root, false);
            crate.AddComponent<MeshFilter>().sharedMesh = MeshKit.Cube;
            crate.AddComponent<MeshRenderer>().sharedMaterial = Models.ColorMat(o.Type == PodType.Repair ? new Color(.3f, .85f, .5f) : new Color(.25f, .84f, .91f), .8f);
            crate.transform.localScale = new Vector3(.6f, .7f, .6f);
            var ring = new GameObject("marker"); ring.transform.SetParent(root, false);
            ring.AddComponent<MeshFilter>().sharedMesh = MeshKit.Cylinder;
            ring.AddComponent<MeshRenderer>().sharedMaterial = Models.ColorMat(new Color(.25f, .84f, .91f), 1.5f);
            return root;
        }

        Transform Pooled(List<Transform> pool, Transform parent, int i)
        {
            if (i < pool.Count) { pool[i].gameObject.SetActive(true); return pool[i]; }
            var go = new GameObject("p"); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = MeshKit.Cube;
            var mr = go.AddComponent<MeshRenderer>(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pool.Add(go.transform);
            return go.transform;
        }

        void Flash(Rig r, float f)
        {
            mpb.SetFloat("_Flash", f);
            foreach (var rr in r.Renderers) if (rr) rr.SetPropertyBlock(mpb);
        }

        public Rig MechRig(Mech p) => mechs.TryGetValue(p, out var r) ? r : null;
    }
}
