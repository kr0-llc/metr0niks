using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime
{
    public enum TripoPart { Torso, Minigun, Bunker, Leg, Walker, Drone, Thigh, Shin, Housing, Barrels, WalkerBody, WalkerLeg, Rubble, AcUnit, Skybridge, Dumpster,
        JugTorso, JugUpperArm, JugForearm, JugSmallArm, JugThigh, JugShin, TickHull, TickLeg,   // ASSET-048 Juggernaut parts, ASSET-049 tick drone
        TickLegLod1,
        BreakerPelvis, BreakerR5Thigh, BreakerR5Shin }   // ASSET-051 r5 (kr0 keep 2026-11-21): baked in torso units by art/hardlight/meshes/breaker/export-unity.py (TripoRig.R5)   // the tick leg decimated to 998 tris (1,044 verts) for the far LOD (art/hardlight/meshes/tick-drone/leg-lod1.glb); shares TickLeg's texture

    // A view that has a Tripo-mesh look and a primitive look; F1 flips them all (ActorViews.Update).
    public interface ITripoView { void ApplyTripo(bool on); }

    public sealed class TripoAsset { public string Name; public Mesh Mesh; public Texture Tex; public bool HadTexture; }

    // The Scenario Tripo ink meshes (art/hardlight/meshes, ASSET-017) in the views. The GLBs sit in Art/Meshes (glTFast imports them)
    // and Resources/HlMeshRefs.asset points at each mesh and a 2048 px texture. Each is one rigid mesh with its ink baked into a 4096 px texture; this
    // takes the mesh and the texture, shrinks the texture to 2048 and compresses it, and mounts the mesh on a pivot: the pivot is
    // given as fractions of the mesh's own bounds (the README's u, v, w), the mesh is turned to face +Z and scaled to the rig.
    // Shaded by Hardlight/InkLit with the texture as albedo, so the outline pass, hatching and grade apply as for everything else.
    public static class TripoKit
    {
        public static bool Enabled = true;                 // default Tripo; F1 flips it
        public const int TextureSize = 2048;

        static readonly string[] files = { "breaker-torso", "breaker-arm-minigun", "breaker-arm-bunker", "breaker-leg", "police-walker", "riot-drone",
            "breaker-thigh", "breaker-shin", "breaker-minigun-housing", "breaker-barrels", "walker-body", WalkerLegPart, "rubble-pile", "ac-unit", "skybridge", "dumpster-crates",
            "juggernaut-torso", "juggernaut-super-upper-arm", "juggernaut-super-forearm", "juggernaut-small-arm", "juggernaut-thigh", "juggernaut-shin", "tick-hull", "tick-leg",
            "tick-leg-lod1", "breaker-r5-pelvis", "breaker-r5-thigh", "breaker-r5-shin" };
        // Total yaw about Y that turns each mesh to face +Z in Unity: 90 degrees is the GLB's scene node (Tripo's -90 about Y in
        // glTF), then each mesh's own forward axis (README table; glTF yaw reads with the opposite sign after glTFast's handedness flip).
        public static readonly float[] Yaw = { 90f, 90f, 180f, 90f, 0f, 90f, 90f, 90f, 0f, 180f, 0f, 0f, 0f, 0f, 0f, 0f,   // v2 parts (ASSET-033): code yaw = 90 - README yaw (the v1 rule), tuned on import
            // ASSET-048/049: exactly the GLB's two scene nodes (Tripo's -90 about Y, then the mesh node's own small yaw), so the mesh sits in
            // the scene frame the rig files measure in (JuggernautRig.NodeYaw; HardlightJuggernautViewTests checks them against the import)
            // r9 (2026-11-13): the super upper arm, super forearm and shin GLBs were remade; their mesh nodes' yaw and scale changed (JuggernautBody.NodeScale)
            88.78f, 86.70f, 88.96f, 92.66f, 115.08f, 115.98f, 113.22f, 61.38f,
            61.38f,   // tick-leg-lod1: decimated in place, the same nodes as tick-leg
            0f, 0f, 0f };   // breaker-r5-*: one identity node, vertices already in the assembly frame (+Z front)
        static readonly TripoAsset[] cache = new TripoAsset[files.Length];
        static readonly bool[] tried = new bool[files.Length];
        static readonly List<ITripoView> views = new List<ITripoView>();

        public static bool Available(TripoPart p) => Get(p) != null;

        // Loads all six now (about 2.5 s in the Editor), so no first walker or drone spawns mid-raid with a hitch.
        public static void Prewarm() { foreach (TripoPart p in System.Enum.GetValues(typeof(TripoPart))) Get(p); }

        public static TripoAsset Get(TripoPart p)
        {
            int i = (int)p;
            // a scene change unloads unused assets; the mesh and texture are kept alive by flags, and reloaded if something got through
            if (cache[i] != null && cache[i].Mesh != null && (cache[i].Tex != null || !cache[i].HadTexture)) return cache[i];
            if (cache[i] == null && tried[i]) return null;
            tried[i] = true; cache[i] = null;
            Mesh mesh; Texture tex = null;
            if (HlMeshRefs.TryGet(files[i], out var refMesh, out var refTex)) { mesh = refMesh; tex = refTex; }
            else
            {
                // A model not yet in HlMeshRefs (Hardlight > Build > Rebuild Mesh Refs): the prefab from a GLB left in Resources/Meshes.
                var prefab = Resources.Load<GameObject>("Meshes/" + files[i]);
                if (prefab == null) return null;
                var mf = prefab.GetComponentInChildren<MeshFilter>(true);
                var mr = prefab.GetComponentInChildren<MeshRenderer>(true);
                if (mf == null || mr == null || mf.sharedMesh == null) return null;
                mesh = mf.sharedMesh;
                var src = mr.sharedMaterial;
                if (src != null)
                    foreach (var prop in new[] { "baseColorTexture", "_BaseMap", "_MainTex" })
                        if (src.HasProperty(prop) && src.GetTexture(prop) != null) { tex = src.GetTexture(prop); break; }
            }
            mesh.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            if (tex == null && p == TripoPart.TickLegLod1) { var full = Get(TripoPart.TickLeg); if (full != null) { cache[i] = new TripoAsset { Name = files[i], Mesh = mesh, Tex = full.Tex, HadTexture = full.HadTexture }; return cache[i]; } }
            var shrunk = Shrink(tex, TextureSize);
            if (shrunk != null) shrunk.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            cache[i] = new TripoAsset { Name = files[i], Mesh = mesh, Tex = shrunk, HadTexture = shrunk != null };
            return cache[i];
        }

        // 4096 px RGB24 is 64 MB with mips; 2048 DXT1 is under 3 MB and reads the same at game distance.
        static Texture Shrink(Texture src, int size)
        {
            if (src == null || src.width <= size) return src;
            var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            try
            {
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                var t = new Texture2D(size, size, TextureFormat.RGBA32, true, false) { name = src.name + " " + size, anisoLevel = 4 };
                t.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                t.Apply(true);
                t.Compress(true);
                t.Apply(false, true);
                return t;
            }
            finally { RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt); }
        }

        public static float Saturation = 1.35f, Gamma = 1.45f, Hatch = 0.9f, Brightness = 1.2f;   // the baked ink is pale; the night grade wants it deeper

        // How a Tripo bake is shown: the map's saturation, gamma and brightness, and an optional ramp (HlInkLit _Grade*) that maps the
        // bake's luma onto stops while keeping its saturated red (the keep reads red-minus-green). Walker is today's defaults (the pale
        // walker bake wants deepening). Boss (H3 plan item 6, finding 6): the Juggernaut's bake is already saturated, so a lighter touch,
        // and a ramp from gunmetal #3b4048 up to the pale head with the government red kept as painted; no new shader variant.
        public struct LookProfile
        {
            public string Name; public float Saturation, Gamma, Brightness, Hatch;
            public float GradeAmount, GradeKeep, GradeKeepLo, GradeKeepHi, GradeGamma, GradeGain;
            public Color GradeDark, GradeMid, GradeLight;

            public static LookProfile Walker => new LookProfile { Name = "walker", Saturation = TripoKit.Saturation, Gamma = TripoKit.Gamma, Brightness = TripoKit.Brightness, Hatch = TripoKit.Hatch };
            public static readonly LookProfile Boss = new LookProfile
            {
                Name = "boss", Saturation = 1.05f, Gamma = 1.15f, Brightness = 1.0f, Hatch = 0.9f,
                GradeAmount = 0.8f, GradeKeep = 1f, GradeKeepLo = 0.12f, GradeKeepHi = 0.30f, GradeGamma = 0.7f, GradeGain = 1.25f,
                GradeDark = Feel.HlPalette.Hex("23262c"), GradeMid = Feel.HlPalette.Hex("3b4048"), GradeLight = Feel.HlPalette.Hex("e6dfd3"),
            };
        }
        /// The State patrol car (kr0 web report a806c888: "missing colors, looks anachronistic"). The baked car is near-white, so the walker
        /// look blows it to a flat white 1950s sedan; this look tints the white to armoured steel blue, deepens it and lifts the saturation so the painted red lamps and
        /// stripe show, so it reads as the State's issued vehicle (art/bible.md: issued, identical, red). View only.
        public static readonly LookProfile StateCar = new LookProfile
        {
            Name = "state-car", Saturation = 2.2f, Gamma = 1.3f, Brightness = 0.8f, Hatch = 0.9f,   // no ramp: the bake's own reds stay, its white goes steel through the tint below
        };
        public static readonly Color StateCarTint = new Color(0.8f, 0.78f, 0.84f, 1f);

        /// The government red the boss's plates and ricochet glow use (hardlight-ink.md: #e0283c).
        public static readonly Color BossRed = Feel.HlPalette.Hex("e0283c");
        /// A/B (eval in Play: TripoKit.BossLook = false; BossView.ApplyLook re-grades): the Boss profile on the Juggernaut, else the walker defaults.
        public static bool BossLook = true;

        public static Material MakeMaterial(TripoAsset a, Color net) => MakeMaterial(a, net, LookProfile.Walker);

        public static Material MakeMaterial(TripoAsset a, Color net, in LookProfile look)
        {
            var m = new Material(Feel.HlPalette.Lit) { name = "tripo " + a.Name };
            m.SetTexture("_BaseMap", a.Tex);
            m.SetColor("_NetColor", net);
            m.SetFloat("_SeeThrough", 0f);          // actors are what the stipple keeps in view, never what it fades
            m.enableInstancing = true;
            Apply(m, look);
            if (a.Name == WalkerLegPart) MarkLeg(m);
            return m;
        }

        /// Writes a look profile onto a Tripo material (live: the A/B flips call it again).
        public static void Apply(Material m, in LookProfile look)
        {
            m.SetColor("_BaseColor", new Color(look.Brightness, look.Brightness, look.Brightness, 1f));
            m.SetFloat("_HatchDensity", look.Hatch);
            m.SetFloat("_MapSaturation", look.Saturation);
            m.SetFloat("_MapGamma", look.Gamma);
            m.SetFloat("_GradeAmount", look.GradeAmount);
            if (look.GradeAmount <= 0f) return;
            m.SetFloat("_GradeKeep", look.GradeKeep); m.SetFloat("_GradeKeepLo", look.GradeKeepLo); m.SetFloat("_GradeKeepHi", look.GradeKeepHi);
            m.SetFloat("_GradeGamma", look.GradeGamma); m.SetFloat("_GradeGain", look.GradeGain);
            m.SetColor("_GradeDark", look.GradeDark); m.SetColor("_GradeMid", look.GradeMid); m.SetColor("_GradeLight", look.GradeLight);
            m.SetVector("_GradeSplitAt", new Vector4(0.04f, 0.14f, 0f, 0f));   // one ramp, no body/accent split
        }

        // The crew's mech in the boards' colours: warm tan and rust through a gradient map, pink lights kept (HlInkLit _Grade*).
        // Ink look v2 (finding 4, HlLook.InkV2) reads the two-tone values instead: body and accent blocks in the frame's colours
        // (CrewPalettes, picked by CrewFrame). Both sets are written, so the toggle flips them live.
        public static float CrewGrade = 0.9f;
        public static void GradeCrew(Material m)
        {
            m.SetFloat("_GradeAmount", CrewGrade);
            m.SetFloat("_MapSaturation", 1f); m.SetFloat("_MapGamma", 1f);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_GradeGamma", 0.62f); m.SetFloat("_GradeGain", 1.3f);      // look 4: the baked texture is dark; lift it so the tan and rust read in light values
            m.SetColor("_GradeDark", new Color(0.6f, 0.43f, 0.38f)); m.SetColor("_GradeMid", new Color(0.82f, 0.58f, 0.38f)); m.SetColor("_GradeLight", new Color(0.97f, 0.86f, 0.7f));
            var p = CrewPalette(CrewFrame);
            m.SetVector("_GradeSplitAt", new Vector4(0.04f, 0.14f, 1f, 0f));
            m.SetColor("_GradeBodyDark", p.BodyDark); m.SetColor("_GradeBodyLight", p.BodyLight);
            m.SetColor("_GradeAccDark", p.AccentDark); m.SetColor("_GradeAccLight", p.AccentLight);
        }

        // Two colour blocks per crew frame (art/style/hardlight-ink.md: Tim-o salmon and sage, Breaker pink and slate, Runner pale
        // grey and cyan, the support frame lime and olive, Longshot burnt orange and tan). Each block is a dark and a light; the
        // dark is hue-shifted, not just darker (salmon to violet-rose, sage to teal). Working values until the art director marks
        // them; no block may read as government red (InkLookTests).
        public struct FramePalette
        {
            public string Frame; public Color BodyDark, BodyLight, AccentDark, AccentLight;
            public FramePalette(string f, string bd, string bl, string ad, string al)
            { Frame = f; BodyDark = Feel.HlPalette.Hex(bd); BodyLight = Feel.HlPalette.Hex(bl); AccentDark = Feel.HlPalette.Hex(ad); AccentLight = Feel.HlPalette.Hex(al); }
        }

        public static readonly FramePalette[] CrewPalettes =
        {
            new FramePalette("breaker", "9c5c78", "eea6bc", "4a5468", "8a93a3"),   // dusty pink body, slate accent
            new FramePalette("tim-o", "9c6672", "e8a07e", "4f7a78", "a9c7a0"),     // salmon over violet-rose, sage over teal
            new FramePalette("runner", "6e7484", "d4d8de", "2a7f96", "7fdcef"),    // pale grey, cyan
            new FramePalette("support", "5f6a3a", "c8dc78", "3e4a34", "8e9a6a"),   // lime, olive
            new FramePalette("longshot", "8a4e3a", "e0a070", "7a6450", "d8c4a0"),  // burnt orange, tan
        };

        /// The frame whose palette GradeCrew uses (the Tripo crew meshes are Breaker's).
        public static string CrewFrame = "breaker";

        public static FramePalette CrewPalette(string frame)
        {
            foreach (var p in CrewPalettes) if (p.Frame == frame) return p;
            return CrewPalettes[0];
        }

        // The government units in State red (art/bible.md Identity: issued, identical, red; ASSET-024 security-base-v1, BOARD.md District
        // ambience item 4): a deep red ramp on the hull block, slate on the legs, through the crew's two-block split (HlInkLit _GradeSplitAt:
        // the bake's bluish panels take the accent block). The ramp colours are ours; _GradeKeep (how much baked hue survives) is the
        // caller's and is left alone, so EnemyView.Tripo's 0.08/0.05 carry through (CR-2 raises them). LookProfile.StateSkin off draws
        // the old off-white and grey shells (GovGradeOld) in one block; RegradeGov re-applies the ramp on every graded material live.
        public static readonly Color[] GovGrade = { Feel.HlPalette.Hex("3a0f1c"), Feel.HlPalette.Hex("b8283c"), Feel.HlPalette.Hex("c84a56") };   // round 2: light end c84a56 (was e8808a, read salmon under the cream key)
        public static readonly Color[] GovGradeOld = { new Color(0.42f, 0.44f, 0.54f), new Color(0.8f, 0.82f, 0.88f), new Color(0.97f, 0.97f, 0.99f) };
        /// The legs' slate block (dark, light) and the hazard stripe colour for the accent block (not drawn yet: HlInkLit has two blocks; see BOARD).
        public static readonly Color GovLegDark = Feel.HlPalette.Hex("2a2236"), GovLegLight = Feel.HlPalette.Hex("4a4256"), GovHazard = Feel.HlPalette.Hex("ffc21a");
        // Every material a view graded (one per enemy view): a set, pruned of destroyed ones when it grows and emptied by ResetGrade at each raid
        // start, so a long session of raids and the tests never carry the last raid's materials.
        static readonly HashSet<Material> govMats = new HashSet<Material>();
        static readonly HashSet<Material> eliteMats = new HashSet<Material>();
        static readonly HashSet<Material> legMats = new HashSet<Material>();
        static readonly Dictionary<Material, StateRole> roleOf = new Dictionary<Material, StateRole>();   // the State unit a graded material is (the family grade's colours)
        static readonly HashSet<Material> tickMats = new HashSet<Material>();                           // tick hull and legs: bake straight until StateFleet 2
        const int PruneAt = 128;
        public static int GradedCount => govMats.Count;

        /// Forgets every graded, Elite and leg material (a raid started; the old views and their materials are gone).
        public static void ResetGrade() { govMats.Clear(); eliteMats.Clear(); legMats.Clear(); roleOf.Clear(); tickMats.Clear(); }

        static void Prune()
        {
            govMats.RemoveWhere(m => m == null); eliteMats.RemoveWhere(m => m == null); legMats.RemoveWhere(m => m == null); tickMats.RemoveWhere(m => m == null);
            if (roleOf.Count > 0) { var dead = new List<Material>(); foreach (var k in roleOf.Keys) if (k == null) dead.Add(k); foreach (var k in dead) roleOf.Remove(k); }
        }

        public static void GradeGov(Material m) => GradeGov(m, StateRole.Generic);

        /// Grades a government walker or drone material for its role: the family colours at StateFleet 2, the old red ramp or grey below.
        public static void GradeGov(Material m, StateRole role)
        {
            m.SetFloat("_MapSaturation", 1f); m.SetFloat("_MapGamma", 1f);
            m.SetFloat("_GradeAmount", 0.9f); m.SetFloat("_GradeKeep", StatePalette.LegacyKeep(role)); m.SetFloat("_GradeKeepLo", 0.78f); m.SetFloat("_GradeKeepHi", 1.0f);
            m.SetFloat("_GradeGamma", 0.7f); m.SetFloat("_GradeGain", 1.25f);
            m.SetColor("_BaseColor", Color.white);
            if (role != StateRole.Generic || !roleOf.ContainsKey(m)) roleOf[m] = role;   // a Generic grade (the showroom) never flips a unit's role (review #3)
            SetGovRamp(m);
            if (govMats.Count >= PruneAt) Prune();
            govMats.Add(m);
        }

        /// The tick's hull and legs: the bake as it was (no grade) until StateFleet 2 gives them the family; RegradeGov flips them live.
        /// True while a tick material is on the regrade set (a test reads it). Ticks are not pooled (EnemyViewPool.Poolable): every tick view is
        /// made fresh, and EnemyView.ShareTripoMaterials re-registers the canon material on each make, so a ResetGrade is healed by the next tick.
        public static bool IsTickGraded(Material m) => m != null && tickMats.Contains(m);
        public static StateRole RoleFor(Material m) => RoleOf(m);

        public static void GradeTick(Material m, StateRole role)
        {
            roleOf[m] = role;
            if (tickMats.Count >= PruneAt) Prune();
            tickMats.Add(m);
            SetTickGrade(m);
        }

        static void SetTickGrade(Material m)
        {
            if (FleetLevel < 2)
            {
                Apply(m, LookProfile.Walker);        // the bake straight, as MakeMaterial made it
                ClearFamily(m);
                return;
            }
            m.SetFloat("_MapSaturation", 1f); m.SetFloat("_MapGamma", 1f);
            m.SetFloat("_GradeAmount", 0.9f); m.SetFloat("_GradeKeepHi", 1.0f);
            m.SetFloat("_GradeGamma", 0.7f); m.SetFloat("_GradeGain", 1.25f);
            m.SetColor("_BaseColor", Color.white);
            SetFamily(m, LookRole(m));
        }

        static int FleetLevel => Dressing.LookProfile.Fleet;
        static StateRole RoleOf(Material m) => m != null && roleOf.TryGetValue(m, out var r) ? r : StateRole.Generic;
        // the colours a role draws in the family: a Generic material is the walker's, a flagged leg the walker's legs
        static StateRole LookRole(Material m) { var r = RoleOf(m); return r == StateRole.Generic && IsLegMaterial(m) ? StateRole.WalkerLeg : r; }

        // Writes the family: red body block, gunmetal accent block, hazard and bone trim, the sodium amber lamp repaint (K).
        static void SetFamily(Material m, StateRole role)
        {
            var b = StatePalette.Of(role);
            m.SetColor("_GradeDark", b.RedDark); m.SetColor("_GradeMid", b.RedMid); m.SetColor("_GradeLight", b.RedLight);
            m.SetVector("_GradeSplitAt", new Vector4(b.RedLo, b.RedHi, 1f, 1f));   // family: xy are the role's redness threshold
            m.SetColor("_GradeBodyDark", b.RedDark); m.SetColor("_GradeBodyLight", b.RedLight);
            m.SetColor("_GradeAccDark", b.MetalDark); m.SetColor("_GradeAccLight", b.MetalLight);
            m.SetFloat("_GradeKeep", b.Keep); m.SetFloat("_GradeKeepLo", b.KeepLo);
            m.SetVector("_GradeTrimAt", new Vector4(0.22f, 0.38f, b.Hazard ? 1f : 0f, 0.45f));
            m.SetColor("_GradeHazDark", StatePalette.HazardDark); m.SetColor("_GradeHazLight", StatePalette.HazardLight);
            var bone = StatePalette.Bone; bone.a = b.Bone; m.SetColor("_GradeBone", bone);
            // the bake's cyan lamps become the unit's sensor colour: sodium amber here, the view's property block turns it red on a hunt
            m.SetColor("_SkinTag", Color.clear); m.SetColor("_SkinLight", StatePalette.SodiumAmber);
            m.SetVector("_SkinGlow", new Vector4(0f, StatePalette.LampGlow, 0.38f, 0.55f));
            m.SetFloat("_SkinRim", 0f);
        }

        // The old fleets: no trim, no accent-by-redness, no lamp repaint (the shader then reads exactly as before this slice).
        static void ClearFamily(Material m)
        {
            m.SetVector("_GradeTrimAt", new Vector4(0.22f, 0.38f, 0f, 0.45f));
            var bone = StatePalette.Bone; bone.a = 0f; m.SetColor("_GradeBone", bone);
            m.SetColor("_SkinTag", Color.clear); m.SetColor("_SkinLight", Color.clear);
        }

        /// The part name of the walker's legs: MakeMaterial flags its materials, so a rename of the material cannot turn the legs red-hulled.
        public const string WalkerLegPart = "walker-leg";
        /// A walker leg material (flagged by MakeMaterial or MarkLeg): slate body block, the red on its accent.
        public static bool IsLegMaterial(Material m) => m != null && legMats.Contains(m);
        public static void MarkLeg(Material m) { if (m != null) legMats.Add(m); }

        static void SetGovRamp(Material m)
        {
            int fleet = FleetLevel;
            var role = RoleOf(m);
            if (fleet == 0)
            {
                m.SetColor("_GradeDark", GovGradeOld[0]); m.SetColor("_GradeMid", GovGradeOld[1]); m.SetColor("_GradeLight", GovGradeOld[2]);
                m.SetVector("_GradeSplitAt", new Vector4(0.04f, 0.14f, 0f, 0f));   // one block: shells stay grey, the kept red is the accent
                m.SetFloat("_GradeKeep", StatePalette.LegacyKeep(role)); m.SetFloat("_GradeKeepLo", 0.78f);
                ClearFamily(m);
                return;
            }
            if (fleet >= 2) { SetFamily(m, LookRole(m)); return; }
            bool leg = IsLegMaterial(m);
            m.SetColor("_GradeDark", GovGrade[0]); m.SetColor("_GradeMid", GovGrade[1]); m.SetColor("_GradeLight", GovGrade[2]);
            m.SetVector("_GradeSplitAt", new Vector4(0.04f, 0.14f, 1f, 0f));
            // hull: red body, slate panels; legs: slate body, red panels (the hazard stripe waits on a third block)
            m.SetColor("_GradeBodyDark", leg ? GovLegDark : GovGrade[0]); m.SetColor("_GradeBodyLight", leg ? GovLegLight : GovGrade[2]);
            m.SetColor("_GradeAccDark", leg ? GovGrade[0] : GovLegDark); m.SetColor("_GradeAccLight", leg ? GovGrade[1] : GovLegLight);
            m.SetFloat("_GradeKeep", StatePalette.LegacyKeep(role)); m.SetFloat("_GradeKeepLo", 0.78f);
            ClearFamily(m);
        }

        /// EliteSkin.ApplyGrade marks its materials so a regrade keeps them Elite.
        public static void MarkElite(Material m) { if (m != null) eliteMats.Add(m); }

        /// Re-applies the ramp (StateSkin on or off) on every material GradeGov touched that still exists; keep values untouched.
        public static int RegradeGov()
        {
            Prune();
            foreach (var m in govMats) { SetGovRamp(m); if (eliteMats.Contains(m)) EliteSkin.ApplyGrade(m); }
            foreach (var m in tickMats) SetTickGrade(m);
            return govMats.Count;
        }

        /// Rubble keeps the grey it always had (the old government ramp, one block), whatever StateSkin says: rubble is not an issued body.
        public static readonly Color[] RubbleGrade = GovGradeOld;
        public static void GradeRubble(Material m)
        {
            m.SetFloat("_MapSaturation", 1f); m.SetFloat("_MapGamma", 1f);
            m.SetFloat("_GradeAmount", 0.8f); m.SetFloat("_GradeKeep", 0.22f); m.SetFloat("_GradeKeepLo", 0.78f); m.SetFloat("_GradeKeepHi", 1.0f);
            m.SetFloat("_GradeGamma", 0.7f); m.SetFloat("_GradeGain", 1.25f);
            m.SetColor("_BaseColor", Color.white);
            m.SetColor("_GradeDark", RubbleGrade[0]); m.SetColor("_GradeMid", RubbleGrade[1]); m.SetColor("_GradeLight", RubbleGrade[2]);
            m.SetVector("_GradeSplitAt", new Vector4(0.04f, 0.14f, 0f, 0f));
        }

        /// Actor parts (mechs and enemies) get the actor rendering layer, so the ink pass draws the jump-flood silhouette round
        /// them; set dressing (rubble, AC units, the skybridge, dumpsters) does not.
        public static bool IsActor(TripoAsset a)
        {
            if (a == null) return false;
            int i = System.Array.IndexOf(files, a.Name);
            return i >= 0 && (i < (int)TripoPart.Rubble || i > (int)TripoPart.Dumpster);
        }

        // The mesh's bounds after turning it by yaw (unscaled). A fraction (u across, v up, w along +Z) reads off this box.
        public static Bounds Oriented(TripoAsset a, float yaw)
        {
            var rot = Quaternion.Euler(0, yaw, 0);
            var c = a.Mesh.bounds.center; var e = a.Mesh.bounds.extents;
            var b = new Bounds(rot * c, Vector3.zero);
            for (int i = 0; i < 8; i++)
                b.Encapsulate(rot * (c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z)));
            return b;
        }

        public static Vector3 Frac(Bounds b, Vector3 uvw) => b.min + Vector3.Scale(b.size, uvw);

        // A mesh child of parent whose point uvw (fractions of its bounds, facing +Z) sits at target (parent space) at the given scale.
        // enemy: the part joins the actor mask as an enemy (EnemyLayer only, the thinner line), never ActorLayer; shadows: On unless a view says otherwise.
        public static GameObject Mount(Transform parent, TripoAsset a, float yaw, float scale, Vector3 uvw, Vector3 target, Material m, string name,
            bool enemy = false, ShadowCastingMode shadows = ShadowCastingMode.On)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = Vector3.one * scale;
            go.transform.localPosition = target - scale * Frac(Oriented(a, yaw), uvw);
            go.AddComponent<MeshFilter>().sharedMesh = a.Mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m; mr.shadowCastingMode = shadows; mr.receiveShadows = true;
            if (enemy) mr.renderingLayerMask = (mr.renderingLayerMask & ~Feel.HlLook.ActorLayer) | Feel.HlLook.EnemyLayer;
            else if (IsActor(a)) mr.renderingLayerMask |= Feel.HlLook.ActorLayer;   // ink v2 actor silhouette (harmless with InkV2 off)
            return go;
        }

        // Where another fraction of a mounted mesh lands, in the same parent space.
        public static Vector3 Point(TripoAsset a, float yaw, float scale, Vector3 uvw, Vector3 target, Vector3 other)
        {
            var o = Oriented(a, yaw);
            return target + scale * (Frac(o, other) - Frac(o, uvw));
        }

        // ---- the F1 switch

        static readonly HashSet<ITripoView> viewSet = new HashSet<ITripoView>();   // beside the list: Register was a List.Contains, a scan per spawn
        /// The one hook for a Tripo material that many views share (EnemyView.ShareTripoMaterials calls it for each canon material): puts it in the grade
        /// sets it belongs to, so RegradeGov reaches it (and keeps an Elite one Elite, a leg one a leg) however it got here. Government walker and drone parts
        /// only; the tick, the boss and the rest are never graded. Safe to call twice.
        public static void RegisterShared(Material m, bool elite = false)
        {
            if (m == null || !m.name.StartsWith("tripo ")) return;
            string part = m.name.Substring(6);
            if (part == "tick-hull" || part == "tick-leg" || part == "tick-leg-lod1")
            {
                if (!roleOf.ContainsKey(m)) roleOf[m] = part == "tick-hull" ? StateRole.Tick : StateRole.TickLeg;
                tickMats.Add(m); SetTickGrade(m);
                return;
            }
            bool leg = part == WalkerLegPart;
            if (!(leg || part == "walker-body" || part == "police-walker" || part == "riot-drone")) return;
            govMats.Add(m);
            if (leg) legMats.Add(m);
            if (!roleOf.ContainsKey(m)) roleOf[m] = part == "riot-drone" ? StateRole.Drone : leg ? StateRole.WalkerLeg : StateRole.Walker;
            if (elite) eliteMats.Add(m);
            SetGovRamp(m); if (elite) EliteSkin.ApplyGrade(m);   // the canon may have been made under another StateSkin setting
        }

        public static void Register(ITripoView v) { if (viewSet.Add(v)) views.Add(v); }
        public static void Unregister(ITripoView v) { if (viewSet.Remove(v)) views.Remove(v); }
        public static int ViewCount => views.Count;

        public static void Set(bool on)
        {
            Enabled = on;
            // an enemy view builds its primitive twin on first use inside ApplyTripo(false); then every look is told it changed
            for (int i = views.Count - 1; i >= 0; i--) {
                if (i >= views.Count) continue;
                // a view whose object Unity has destroyed (EditMode tests leave them registered; OnDestroy does not run there) is dropped, not called
                if (views[i] is Object o && !o) { viewSet.Remove(views[i]); views.RemoveAt(i); continue; }
                views[i].ApplyTripo(on);
            }
            EnemyView.LooksChanged();
        }

        public static void Toggle() => Set(!Enabled);
    }
}
