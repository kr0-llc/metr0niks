using System;
using Hardlight.Runtime.Mission;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // Convoy fun round 2 (GDD-D195 (9)): the truck runner's tell, views only. A door walker with Enemy.Runner set is going for the truck, not for the pilots; the
    // player must see which ones, to choose between peeling it off (a hit, or a pilot within 10 m) and killing it. Each living runner wears a truck-red chevron
    // (State red) over its head, bobbing; while it is under LineR of the truck a faint red line runs from it to the truck. Both drop the frame the sim clears
    // Runner or the walker dies. Pooled (Pool views built once a raid), no allocation per frame, steady (no blink) and no bob when reduced effects are on.
    public static class RunnerFeel
    {
        public const int Pool = 16;
        public const float LineR = 60f, Up = 2.6f, BobM = 0.25f, BobHz = 1.5f, LineW = 0.14f, Pop = 0.15f;

        /// A chevron is due over this enemy: alive, a runner, and a truck to run for.
        public static bool Due(Raid r, Enemy e) => r != null && r.Truck != null && !r.Delivered && e != null && e.Alive && e.Runner;
        /// The line to the truck shows inside LineR metres of it.
        public static bool LineDue(float metres) => metres <= LineR;
        /// The chevron's grow-in over its first Pop seconds (1 at once when reduced).
        public static float PopScale(float age, bool reduced) => reduced ? 1f : Mathf.Clamp01(age / Pop);
    }

    public sealed class RunnerTells
    {
        sealed class Slot { public Transform Root, Line; public int Id = -1; public float Age; }

        readonly Slot[] slots = new Slot[RunnerFeel.Pool];
        readonly Transform root;
        float clock;

        /// How many chevrons show now, and the line's state for slot i (what the tests read).
        public int Shown { get; private set; }
        public bool LineShown(int i) => slots[i].Root.gameObject.activeSelf && slots[i].Line.gameObject.activeSelf;
        public int IdAt(int i) => slots[i].Root.gameObject.activeSelf ? slots[i].Id : -1;
        public Transform Root => root;

        public RunnerTells(Transform parent, Func<Color, bool, Material> mat)
        {
            root = new GameObject("truck runner tells").transform; root.SetParent(parent, false);
            var red = mat(ConvoyLook.Red, true);
            for (int i = 0; i < slots.Length; i++)
            {
                var s = new Slot { Root = new GameObject("runner chevron " + i).transform };
                s.Root.SetParent(root, false);
                Bar(s.Root, new Vector3(-0.6f, 0.6f, 0f), Quaternion.Euler(0f, 0f, 40f), red);
                Bar(s.Root, new Vector3(0.6f, 0.6f, 0f), Quaternion.Euler(0f, 0f, -40f), red);
                s.Line = Bar(root, Vector3.zero, Quaternion.identity, red); s.Line.name = "runner line " + i; s.Line.gameObject.SetActive(false);
                s.Root.gameObject.SetActive(false);
                slots[i] = s;
            }
        }

        static Transform Bar(Transform parent, Vector3 pos, Quaternion rot, Material m)
        {
            var go = new GameObject("bar", typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = rot; go.transform.localScale = new Vector3(0.38f, 1.6f, 0.38f);
            go.GetComponent<MeshFilter>().sharedMesh = PrimitiveMeshes.Get(PrimitiveType.Cube);
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            return go.transform;
        }

        public void Destroy()
        {
            if (root == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(root.gameObject); else UnityEngine.Object.DestroyImmediate(root.gameObject);
        }

        /// One frame: a slot per living runner (the first Pool of them), the rest hidden. Reads sim state only.
        public void Tick(float dt, Raid r, Camera cam, bool reduced)
        {
            clock += dt;
            int n = 0;
            if (r != null && r.Truck != null)
            {
                var camRot = cam != null ? cam.transform.rotation : Quaternion.identity;
                var t = r.Truck; var tp = new Vector3(t.X, t.Y + 1.2f, t.Z);
                for (int i = 0; i < r.Enemies.Count && n < slots.Length; i++)
                {
                    var e = r.Enemies[i];
                    if (!RunnerFeel.Due(r, e)) continue;
                    var s = slots[n++];
                    if (!s.Root.gameObject.activeSelf || s.Id != e.Id) { s.Id = e.Id; s.Age = 0f; s.Root.gameObject.SetActive(true); }
                    s.Age += dt;
                    float bob = reduced ? 0f : RunnerFeel.BobM * Mathf.Sin(clock * Mathf.PI * 2f * RunnerFeel.BobHz);
                    var head = new Vector3(e.X, e.Y + e.H + RunnerFeel.Up + bob, e.Z);
                    s.Root.position = head; s.Root.rotation = camRot; s.Root.localScale = Vector3.one * RunnerFeel.PopScale(s.Age, reduced);
                    float dx = tp.x - e.X, dz = tp.z - e.Z, d = Mathf.Sqrt(dx * dx + dz * dz);
                    bool line = RunnerFeel.LineDue(d) && d > 1f;
                    if (s.Line.gameObject.activeSelf != line) s.Line.gameObject.SetActive(line);
                    if (line)
                    {
                        var from = new Vector3(e.X, e.Y + 0.4f, e.Z); var to = new Vector3(tp.x, from.y, tp.z); var dir = to - from;
                        s.Line.position = from + dir * 0.5f; s.Line.rotation = Quaternion.LookRotation(dir); s.Line.localScale = new Vector3(RunnerFeel.LineW, RunnerFeel.LineW, dir.magnitude);
                    }
                }
            }
            for (int i = n; i < slots.Length; i++) if (slots[i].Root.gameObject.activeSelf) { slots[i].Root.gameObject.SetActive(false); slots[i].Line.gameObject.SetActive(false); slots[i].Id = -1; }
            Shown = n;
        }
    }
}
