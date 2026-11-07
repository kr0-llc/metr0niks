using System.Collections.Generic;
using Metr0niks.MetroLab.GenBase;
using UnityEngine;
using UnityEngine.Rendering;

namespace Metr0niks.MetroLab
{
    // View knobs (they never touch the plan): zone tint, network colours, the network graph in Netsight cyan,
    // type labels, and the metro x-ray. Each overlay is one mesh rebuilt when the plan changes.
    [RequireComponent(typeof(MetroLabRunner))]
    public sealed class MetroOverlays : MonoBehaviour
    {
        MetroLabRunner runner; MetroPlan built;
        GameObject zones, networks, graph, metro;
        Camera cam;

        static readonly byte[] ZoneInk = { 0, MetroInk.GovRed, Ink.Holo, Ink.Rust, Ink.Indigo, Ink.AwnTeal, Ink.NeonPink, Ink.Slate, Ink.AwnRed };

        void Awake() { runner = GetComponent<MetroLabRunner>(); Debug.Assert(runner != null, nameof(runner), this); cam = Camera.main; }

        void Update()
        {
            if (runner.Plan == null) return;
            if (built != runner.Plan) Rebuild();
            Show(zones, runner.OverlayZones); Show(networks, runner.OverlayNetworks); Show(graph, runner.OverlayGraph); Show(metro, runner.ShowMetro);
        }

        void OnDestroy() { foreach (var g in new[] { zones, networks, graph, metro }) if (g) { var mf = g.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) Destroy(mf.sharedMesh); } }

        static void Show(GameObject g, bool on) { if (g && g.activeSelf != on) g.SetActive(on); }

        void Rebuild()
        {
            foreach (var g in new[] { zones, networks, graph, metro }) if (g) { Destroy(g.GetComponent<MeshFilter>().sharedMesh); Destroy(g); }
            var p = built = runner.Plan;
            var b = new List<(float, float, float, float, float, float, int)>();
            if (p.Zones != null)
            {
                int tx = MetroZones.TilesX(p);
                for (int k = 0; k < p.Zones.Length; k++)
                    if (p.Zones[k] != 0)
                    {
                        float x = (k % tx) * MetroZones.Tile, z = (k / tx) * MetroZones.Tile;
                        b.Add((x + 4, .3f, z + 4, x + MetroZones.Tile - 4, .5f, z + MetroZones.Tile - 4, ZoneInk[p.Zones[k]]));
                    }
            }
            zones = Make("overlay zones", b);
            b.Clear();
            foreach (var l in p.Net.Lines)
            {
                int c = l.Kind == NetKind.Highway ? MetroInk.GovRed : l.Kind == NetKind.Ramp ? MetroInk.Sodium : l.Kind == NetKind.Stair ? Ink.WinWarm : l.Name == "Line 1" ? Ink.NeonPink : Ink.NeonCyan;
                foreach (var r in l.Runs) b.Add((r.X0, Mathf.Max(r.YA, r.YB) + .5f, r.Z0, r.X1, Mathf.Max(r.YA, r.YB) + 1, r.Z1, c));
            }
            networks = Make("overlay networks", b);
            b.Clear();
            foreach (var (a, c) in p.Net.Edges())
            {
                var n = p.Net.Nodes[a]; var m = p.Net.Nodes[c];
                if (n.Kind == NodeKind.Ground || m.Kind == NodeKind.Ground) continue;
                float y = Mathf.Max(n.Y, m.Y) + 6;
                b.Add((Mathf.Min(n.X, m.X) - 1, y, n.Z - 1, Mathf.Max(n.X, m.X) + 1, y + 1, n.Z + 1, Ink.NeonCyan));
                b.Add((m.X - 1, y, Mathf.Min(n.Z, m.Z) - 1, m.X + 1, y + 1, Mathf.Max(n.Z, m.Z) + 1, Ink.NeonCyan));
                b.Add((n.X - 3, y - 2, n.Z - 3, n.X + 3, y + 3, n.Z + 3, Ink.Holo));
            }
            graph = Make("overlay graph", b);
            b.Clear();
            foreach (var t in p.Tubes)
            {
                b.Add((t.X0, -24, t.Z0, t.X1, -18, t.Z1, Ink.NeonCyan));
                foreach (var (x, z) in t.Stations) b.Add((x - 12, -26, z - 48, x + 12, -16, z + 48, Ink.Holo));
            }
            metro = Make("overlay metro", b);
        }

        GameObject Make(string name, List<(float, float, float, float, float, float, int)> boxes)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var mesh = new Mesh { name = name };
            var data = MetroMesh.Boxes(boxes);
            data.Upload(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            var d = mesh.subMeshCount; var mats = new Material[d];
            for (int i = 0; i < d; i++) mats[i] = runner.Material(data.Colours[i]);
            mr.sharedMaterials = mats; mr.shadowCastingMode = ShadowCastingMode.Off;
            go.SetActive(false);
            return go;
        }

        // Type labels for typed lots and sites within 600 m of the camera.
        void OnGUI()
        {
            if (!runner.OverlayLabels || built == null || cam == null) return;
            var p = built; var cp = cam.transform.position;
            void Label(float x, float y, float z, string text)
            {
                var w = new Vector3(x, y, z);
                if ((w - cp).sqrMagnitude > 600 * 600) return;
                var s = cam.WorldToScreenPoint(w);
                if (s.z <= 0) return;
                GUI.Label(new Rect(s.x - 60, Screen.height - s.y - 10, 120, 20), text);
            }
            foreach (var l in p.Lots)
                if (l != null && l.Use != Use.Ordinary && l.Use != Use.Slum)
                    Label((l.X0 + l.X1) / 2f, l.Roof + 8, (l.Z0 + l.Z1) / 2f, l.Use.ToString());
            foreach (var s in p.Sites) Label((s.X0 + s.X1) / 2f, 60, (s.Z0 + s.Z1) / 2f, s.Kind == SiteKind.Base ? "Security base" : s.Kind.ToString());
            if (p.Zones != null)
            {
                int tx = MetroZones.TilesX(p);
                for (int k = 0; k < p.Zones.Length; k++)
                    if (p.Zones[k] == (byte)Zone.Slum) Label((k % tx) * 128 + 64, 4, (k / tx) * 128 + 64, "Slum");
            }
        }
    }
}
