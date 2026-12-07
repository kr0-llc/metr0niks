using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using InkKitInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime
{
    // ---- the uplink terminal (GDD-D103; lore place.extraction-point, the uplink node): a plain stand-in built from primitives in the ink kit's
    // materials until the art thread draws it (no new art assets). A stone plinth, a slate console with a slanted screen and a mast with a small
    // dish, about 8 m to the dish so it reads beside a 6.5 m mech. It stands on the point for the whole raid; its screen is dark until the
    // point lights (ExtractOpen), crew cyan while it waits and the zone grows, brighter with the local pilot's E hold, white-hot cyan at the
    // prompt. No colliders: the sim has no terminal body (the zone and the boss's drop share the point). Reads the raid only.
    public sealed partial class DistrictView
    {
        public const float TerminalScreenDim = 0.15f, TerminalScreenLit = 1.2f, TerminalScreenHeld = 3f;   // the screen's emission while dark, lit and at a full hold

        // 2026-12-07 (QA U2): a console the size of a mech's torso, a lattice mast about 11 m to the dish, a lamp, a flat ring at the hack reach and
        // one lock slab per relay on the mast (cyan once spliced). Static parts are merged per material: five draw calls for the whole node.
        public const float TerminalPadRadius = 5.5f, TerminalMastTop = 11f, TerminalLampHz = 0.8f;
        public const int TerminalMaxLocks = 8;

        Transform terminal; Material screenMat, lampMat, padMat, lockOnMat, lockOffMat; Raid terminalRaid;
        MeshRenderer[] lockSlabs = new MeshRenderer[0]; int locksLit = -1;
        public bool TerminalShown => terminal != null && terminal.gameObject.activeSelf;
        public Vector3 TerminalAt => terminal == null ? Vector3.zero : terminal.position;
        public float ScreenGlowShown { get; private set; }
        public int LockSlabCount => lockSlabs.Length;
        public int LockSlabsLit => Mathf.Max(0, locksLit);
        public float LampGlowShown { get; private set; }

        /// How many of n relays show lit on the mast: the spliced ones (all of them when the map has none, the terminal being open).
        public static int LocksLit(int placed, int spliced) => placed <= 0 ? 0 : Mathf.Clamp(spliced, 0, Mathf.Min(placed, TerminalMaxLocks));
        public static int LockCount(int placed) => Mathf.Clamp(placed, 0, TerminalMaxLocks);

        /// The lamp's glow: off-beat dim, a slow blink (under 1 Hz) while the point is lit; steady with reduced effects.
        public static float LampGlow(Raid r, float t, bool calm)
        {
            if (r == null || r.Phase == ExtractPhase.Waves) return 0.3f;
            if (calm) return 2.5f;
            return Mathf.Sin(t * 2f * Mathf.PI * TerminalLampHz) > 0f ? 4f : 0.6f;
        }

        /// The screen's glow: dim before the point lights, lit while it waits, rising with the local hold (0..1), full while the zone grows on.
        public static float ScreenGlow(Raid r, float hold)
        {
            if (r == null || r.Phase == ExtractPhase.Waves) return TerminalScreenDim;
            if (r.Phase == ExtractPhase.Approach) return Mathf.Lerp(TerminalScreenLit, TerminalScreenHeld, Mathf.Clamp01(hold));
            return TerminalScreenHeld;
        }

        void TickTerminal(Raid r)
        {
            if (r == null) { if (terminal != null && terminal.gameObject.activeSelf) terminal.gameObject.SetActive(false); return; }
            if (terminal == null) BuildTerminal();
            if (!terminal.gameObject.activeSelf) terminal.gameObject.SetActive(true);
            if (!ReferenceEquals(r, terminalRaid))
            {   // on the point, its screen turned to the Route's last leg (the way the crew comes in)
                terminalRaid = r; terminal.position = new Vector3(r.ExtractX, r.ExtractY, r.ExtractZ);
                var route = r.Level.Route; var from = route.Length > 1 ? route[route.Length - 2] : null;
                var dir = from == null ? Vector3.back : new Vector3(from[0] - r.ExtractX, 0, from[2] - r.ExtractZ);
                terminal.rotation = dir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(-dir.normalized, Vector3.up) : Quaternion.identity;
            }
            if (!ReferenceEquals(r, lockRaid)) BuildLocks(r);
            var m = LocalMech(r);
            float hold = m != null ? ExtractHud.HoldFill(m, r.Rules, 0f) : 0f;
            ScreenGlowShown = ScreenGlow(r, hold);
            var col = r.Phase == ExtractPhase.Waves ? InkKitInk.SlateDark : BeaconColour(r);
            screenMat.SetColor("_BaseColor", col);
            screenMat.SetColor("_EmissionColor", col * ScreenGlowShown);
            LampGlowShown = LampGlow(r, Time.time, Feel.FeelSettings.Reduced);
            lampMat.SetColor("_BaseColor", col); lampMat.SetColor("_EmissionColor", col * LampGlowShown);
            var pad = r.Phase == ExtractPhase.Waves ? InkKitInk.SlateDark : col;
            padMat.SetColor("_BaseColor", pad); padMat.SetColor("_EmissionColor", pad * (r.Phase == ExtractPhase.Waves ? 0.4f : Mathf.Lerp(1.2f, 2.4f, Mathf.Clamp01(hold))));
            int lit = LocksLit(lockSlabs.Length, r.RelaysSpliced);
            if (lit != locksLit) { locksLit = lit; for (int i = 0; i < lockSlabs.Length; i++) lockSlabs[i].sharedMaterial = i < lit ? lockOnMat : lockOffMat; }
        }

        static Mesh cubeMesh, cylMesh, ballMesh;
        static Mesh PrimMesh(PrimitiveType t, ref Mesh cache)
        {
            if (cache != null) return cache;
            var go = GameObject.CreatePrimitive(t); cache = go.GetComponent<MeshFilter>().sharedMesh; Gone(go); return cache;
        }

        struct Piece { public Mesh Mesh; public Matrix4x4 M; }

        static void AddBox(List<Piece> l, Vector3 at, Vector3 size, Quaternion rot) => l.Add(new Piece { Mesh = PrimMesh(PrimitiveType.Cube, ref cubeMesh), M = Matrix4x4.TRS(at, rot, size) });
        static void AddBall(List<Piece> l, Vector3 at, Vector3 size, Quaternion rot) => l.Add(new Piece { Mesh = PrimMesh(PrimitiveType.Sphere, ref ballMesh), M = Matrix4x4.TRS(at, rot, size) });
        /// A round strut from a to b (a cylinder is 2 m tall at scale 1).
        static void AddStrut(List<Piece> l, Vector3 a, Vector3 b, float d)
        {
            var v = b - a; if (v.sqrMagnitude < 1e-6f) return;
            l.Add(new Piece { Mesh = PrimMesh(PrimitiveType.Cylinder, ref cylMesh), M = Matrix4x4.TRS((a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, v), new Vector3(d, v.magnitude * 0.5f, d)) });
        }

        void Merged(string name, Material mat, List<Piece> pieces)
        {
            var ci = new CombineInstance[pieces.Count];
            for (int i = 0; i < ci.Length; i++) ci[i] = new CombineInstance { mesh = pieces[i].Mesh, transform = pieces[i].M };
            var mesh = new Mesh { name = "uplink " + name }; mesh.CombineMeshes(ci, true, true);
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(terminal, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat;
        }

        // a flat ring on the floor (up-facing), one mesh
        static Mesh RingMesh(float inner, float outer, int segs)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= segs; i++)
            {
                float a = i / (float)segs * 2f * Mathf.PI, sx = Mathf.Sin(a), cz = Mathf.Cos(a);
                v.Add(new Vector3(sx * inner, 0, cz * inner)); v.Add(new Vector3(sx * outer, 0, cz * outer)); n.Add(Vector3.up); n.Add(Vector3.up);
                if (i == 0) continue;
                int b = (i - 1) * 2; t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b + 1); t.Add(b + 3); t.Add(b + 2);
            }
            var m = new Mesh { name = "uplink pad ring" }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }

        void BuildTerminal()
        {
            terminal = new GameObject("uplink terminal").transform; terminal.SetParent(transform, false);
            var stone = InkKitInk.Mat(InkKitInk.Stone); var slate = InkKitInk.Mat(InkKitInk.SlateDeep); var rail = InkKitInk.Mat(InkKitInk.Slate);
            // copies: the kit caches its materials and these are recoloured every frame
            screenMat = new Material(InkKitInk.Glow(InkKitInk.Cyan, TerminalScreenDim)) { name = "uplink screen" };
            lampMat = new Material(InkKitInk.Glow(InkKitInk.Cyan, 0.3f)) { name = "uplink lamp" };
            padMat = new Material(InkKitInk.Glow(InkKitInk.Cyan, 0.4f)) { name = "uplink pad ring" };
            lockOnMat = InkKitInk.Glow(InkKitInk.Cyan, 3f); lockOffMat = InkKitInk.Glow(InkKitInk.SlateDark, 0.15f);
            var q = Quaternion.identity;
            // stone: the plinth and the console's cap
            var st = new List<Piece>();
            AddBox(st, new Vector3(0, 0.3f, 0), new Vector3(4.2f, 0.6f, 3.4f), q);
            AddBox(st, new Vector3(0, 4.1f, 0.1f), new Vector3(2.9f, 0.25f, 2f), q);
            Merged("plinth", stone, st);
            // slate: the console body, flanking panels, and the screen's bezel
            var sl = new List<Piece>();
            AddBox(sl, new Vector3(0, 2.3f, 0.2f), new Vector3(2.6f, 3.4f, 1.6f), q);
            AddBox(sl, new Vector3(-1.75f, 1.5f, -0.1f), new Vector3(0.9f, 1.8f, 1.4f), q);
            AddBox(sl, new Vector3(1.75f, 1.5f, -0.1f), new Vector3(0.9f, 1.8f, 1.4f), q);
            AddBox(sl, new Vector3(0, 3.35f, -0.78f), new Vector3(2.35f, 1.65f, 0.14f), Quaternion.Euler(-28f, 0, 0));
            Merged("console", slate, sl);
            // rail: the lattice mast (four tapering legs, rings and diagonals), the dish and its feed
            var ra = new List<Piece>(); var ms = new Vector3(0, 4.2f, 0.5f);
            float hb = 0.75f, ht = 0.22f, top = TerminalMastTop, h0 = ms.y;
            Vector3 Corner(int i, float y) { float k = Mathf.InverseLerp(h0, top, y), h = Mathf.Lerp(hb, ht, k); return new Vector3(ms.x + ((i & 1) == 0 ? -h : h), y, ms.z + ((i & 2) == 0 ? -h : h)); }
            for (int i = 0; i < 4; i++) AddStrut(ra, Corner(i, h0), Corner(i, top), 0.12f);
            float[] lv = { 4.2f, 6f, 7.8f, 9.6f, 11f };
            for (int k = 0; k < lv.Length; k++)
            {
                for (int i = 0; i < 4; i++) { int j = i == 0 ? 1 : i == 1 ? 3 : i == 3 ? 2 : 0; AddStrut(ra, Corner(i, lv[k]), Corner(j, lv[k]), 0.07f); }
                if (k + 1 < lv.Length) { AddStrut(ra, Corner(0, lv[k]), Corner(1, lv[k + 1]), 0.05f); AddStrut(ra, Corner(3, lv[k]), Corner(2, lv[k + 1]), 0.05f); }
            }
            var dishAt = new Vector3(ms.x, top + 0.9f, ms.z);
            AddBall(ra, dishAt, new Vector3(2.8f, 0.4f, 2.8f), Quaternion.Euler(-35f, 0, 0));
            AddStrut(ra, dishAt, dishAt + Quaternion.Euler(-35f, 0, 0) * Vector3.up * -0.9f + new Vector3(0, 1.4f, 0), 0.06f);
            Merged("mast", rail, ra);
            // the lamp on the dish, and the relay lock slabs up the mast's front (one shared mesh each, swapped between two materials)
            Ink(PrimitiveType.Sphere, "lamp", lampMat, dishAt + new Vector3(0, 1.45f, 0), Vector3.one * 0.45f);
            var screen = Ink(PrimitiveType.Cube, "screen", screenMat, new Vector3(0, 3.35f, -0.88f), new Vector3(2.1f, 1.35f, 0.06f)); screen.localRotation = Quaternion.Euler(-28f, 0, 0);
            var ring = new GameObject("pad ring", typeof(MeshFilter), typeof(MeshRenderer)); ring.transform.SetParent(terminal, false);
            ring.transform.localPosition = new Vector3(0, 0.14f, 0); ring.GetComponent<MeshFilter>().sharedMesh = RingMesh(TerminalPadRadius - 0.35f, TerminalPadRadius, 64);
            var rr = ring.GetComponent<MeshRenderer>(); rr.sharedMaterial = padMat; rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        Raid lockRaid;
        // one slab per relay up the front of the mast, lit cyan as each is spliced (SailOut's lock segments)
        void BuildLocks(Raid r)
        {
            lockRaid = r; locksLit = -1;
            foreach (var o in lockSlabs) if (o != null) Gone(o.gameObject);
            int n = LockCount(r.RelaysPlaced); lockSlabs = new MeshRenderer[n];
            for (int i = 0; i < n; i++)
            {
                float y = n == 1 ? 7f : Mathf.Lerp(5f, 9.4f, i / (float)(n - 1)), k = Mathf.InverseLerp(4.2f, TerminalMastTop, y), h = Mathf.Lerp(0.75f, 0.22f, k);
                var t = Ink(PrimitiveType.Cube, "lock " + (i + 1), lockOffMat, new Vector3(0, y, 0.5f - h - 0.08f), new Vector3(0.7f, 0.28f, 0.14f));
                lockSlabs[i] = t.GetComponent<MeshRenderer>();
            }
        }

        Transform Ink(PrimitiveType type, string name, Material mat, Vector3 at, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(type); go.name = name;
            var col = go.GetComponent<Collider>(); if (col != null) Gone(col);   // a view: nothing here for physics or the aim to hit
            go.transform.SetParent(terminal, false); go.transform.localPosition = at; go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }
    }
}
