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

        Transform terminal; Material screenMat; Raid terminalRaid;
        public bool TerminalShown => terminal != null && terminal.gameObject.activeSelf;
        public Vector3 TerminalAt => terminal == null ? Vector3.zero : terminal.position;
        public float ScreenGlowShown { get; private set; }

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
            var m = LocalMech(r);
            float hold = m != null ? ExtractHud.HoldFill(m, r.Rules, 0f) : 0f;
            ScreenGlowShown = ScreenGlow(r, hold);
            var col = r.Phase == ExtractPhase.Waves ? InkKitInk.SlateDark : BeaconColour(r);
            screenMat.SetColor("_BaseColor", col);
            screenMat.SetColor("_EmissionColor", col * ScreenGlowShown);
        }

        void BuildTerminal()
        {
            terminal = new GameObject("uplink terminal").transform; terminal.SetParent(transform, false);
            var stone = InkKitInk.Mat(InkKitInk.Stone); var slate = InkKitInk.Mat(InkKitInk.SlateDeep); var rail = InkKitInk.Mat(InkKitInk.Slate);
            screenMat = new Material(InkKitInk.Glow(InkKitInk.Cyan, TerminalScreenDim)) { name = "uplink screen" };   // a copy: the kit caches its materials
            Prim(PrimitiveType.Cube, "plinth", stone, new Vector3(0, 0.3f, 0), new Vector3(2.6f, 0.6f, 2.6f), Quaternion.identity);
            Prim(PrimitiveType.Cube, "console", slate, new Vector3(0, 2.1f, 0), new Vector3(1.5f, 3f, 1.1f), Quaternion.identity);
            Prim(PrimitiveType.Cube, "screen", screenMat, new Vector3(0, 3.3f, -0.62f), new Vector3(1.25f, 0.95f, 0.08f), Quaternion.Euler(-28f, 0, 0));
            Prim(PrimitiveType.Cube, "cap", stone, new Vector3(0, 3.7f, 0.05f), new Vector3(1.7f, 0.2f, 1.3f), Quaternion.identity);
            Prim(PrimitiveType.Cylinder, "mast", rail, new Vector3(0.45f, 5.6f, 0.3f), new Vector3(0.18f, 1.9f, 0.18f), Quaternion.identity);
            Prim(PrimitiveType.Sphere, "dish", rail, new Vector3(0.45f, 7.6f, 0.3f), new Vector3(1.6f, 0.35f, 1.6f), Quaternion.Euler(-25f, 0, 0));
            Prim(PrimitiveType.Cube, "lamp", screenMat, new Vector3(0.45f, 7.9f, 0.3f), new Vector3(0.25f, 0.25f, 0.25f), Quaternion.identity);
        }

        void Prim(PrimitiveType type, string name, Material mat, Vector3 at, Vector3 size, Quaternion rot)
        {
            var go = GameObject.CreatePrimitive(type); go.name = name;
            var col = go.GetComponent<Collider>(); if (col != null) Gone(col);   // a view: nothing here for physics or the aim to hit
            go.transform.SetParent(terminal, false);
            go.transform.localPosition = at; go.transform.localRotation = rot; go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
    }
}
