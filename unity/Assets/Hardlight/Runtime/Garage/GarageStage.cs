using UnityEngine;
using static Hardlight.Runtime.Garage.GarageKit;

namespace Hardlight.Runtime.Garage
{
    // The garage as a built ink workshop, after art/boards-hardlight/ink-garage.jpg: a concrete bay cut away at the front and
    // right like a diorama, a gantry crane over the mech, pillars with tags, neon tubes, shelves of salvage, a workbench,
    // a pegboard, cables on the floor, hologram screens and the crew at work. Local frame: the mech stands at the origin on
    // the floor (y = 0), the room extends to +Z (back wall) and -X (left wall). View only; nothing here is read by the sim.
    public sealed class GarageStage : MonoBehaviour
    {
        public const float Floor = 0f, WallH = 15.5f, BackZ = 18f, LeftX = -24f;
        // concept ASSET-044 #1 (kr0 2026-11-08): the mech stands large on the left of the frame, the crew behind it
        public static readonly Vector3 CamPos = new Vector3(4.9f, 6.0f, -10.4f), CamLook = new Vector3(0f, 3.7f, 0.5f);
        public const float CamYawShift = 19f;     // turns the view so the mech sits left of centre, clear of the panel
        public const float CamFov = 52f;
        // UI S4 (kr0's 11-16 canon garage-bay-v1, "a view from the front of it, like we transition to it from the title"): the bay straight on,
        // the mech left of centre, the floor line at the top of the PARTS shelf; the old three-quarter pose above stays for the tests and tools
        public static readonly Vector3 FrontPos = new Vector3(0.3f, 5.5f, -17.5f), FrontLook = new Vector3(0.3f, 4.0f, 0f);   // garage rework: the frame centre-stage between the slot rail and the data column
        public const float FrontFov = 46f;
        /// The breathing drift's reach (metres) round FrontPos.
        public static readonly Vector3 FrontDrift = new Vector3(0.5f, 0.25f, 0.3f);

        /// The garage camera's pose (N1, verifier pass 2: after a raid the bay showed only sky): FrontPos with the slow breathing drift at time t,
        /// looking at FrontLook plus half the slot nudge. A pure function of the garage's own numbers, so nothing a raid left on the lens (pitch,
        /// a held hit-stop pose) can reach it; HlGame poses the camera with it on entry and every frame.
        public static void FrontPose(Vector3 garagePos, float t, Vector3 nudge, out Vector3 pos, out Quaternion rot)
        {
            pos = garagePos + FrontPos + new Vector3(Mathf.Sin(t * 0.21f) * FrontDrift.x, Mathf.Sin(t * 0.17f) * FrontDrift.y, Mathf.Sin(t * 0.13f) * FrontDrift.z);
            var look = garagePos + FrontLook + nudge * 0.5f;
            rot = Quaternion.LookRotation(look - pos, Vector3.up);
        }

        Transform r;
        System.Random rng;
        // palette (the boards: grey-lavender and slate concrete, cream, rust and tan salvage, pastel pink and cyan tubes)
        static readonly Color Concrete = Hex("6f7a98"), ConcreteDark = Hex("5a6480"), Slab = Hex("6a7390"), Steel = Hex("7a84a8"), SteelDark = Hex("66709a"),
            Cream = Hex("e4dccb"), Rust = Hex("b0785a"), Tan = Hex("c9a47a"), Ink = Hex("4a4e6a"), Pink = Hex("ff4f9a"), Cyan = Hex("44e0ff"),
            PinkSoft = Hex("f08ab4"), CyanSoft = Hex("7fdcec"), Teal = Hex("5aa6a8"), Yellow = Hex("e8c16a");

        public static GarageStage Build(Transform parent)
        {
            var go = new GameObject("workshop");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<GarageStage>();
            s.r = go.transform; s.rng = new System.Random(7);
            s.Make();
            return s;
        }

        // look 4: the workshop is busy (shelves, pipes, tools), so the same brush weight reads as a dark mass; lighter lines while it shows
        float lineSil, lineInt; bool linesEased;
        // look 6: eased every frame (the runner's InkGrade and the feel layer set the weights after OnEnable, which left the bay at full weight)
        void LateUpdate()
        {
            var look = HlRunner.Instance != null && HlRunner.Instance.FeelLayer != null ? HlRunner.Instance.FeelLayer.Look : null;
            if (look == null) return;
            if (!linesEased) { lineSil = look.Silhouette; lineInt = look.Interior; linesEased = true; }
            look.Silhouette = Mathf.Min(lineSil, 3.8f) * 0.55f; look.Interior = Mathf.Min(lineInt, 1.2f) * 0.5f;
        }

        void OnDisable()
        {
            if (!linesEased) return;
            var look = HlRunner.Instance != null && HlRunner.Instance.FeelLayer != null ? HlRunner.Instance.FeelLayer.Look : null;
            if (look != null) { look.Silhouette = lineSil; look.Interior = lineInt; }
            linesEased = false;
        }

        // garage rework r3: the painted bay plate (GarageBayPlate) replaces the built room; the room's renderers, crew motion and ambient
        // rain hide under it, and only the sparks and puffs the feel layer fires at the frame stay on
        Renderer[] roomRenderers; bool roomShown = true;
        public bool RoomShown => roomShown;
        public void ShowRoom(bool on)
        {
            if (roomShown == on) return;
            roomShown = on;
            if (roomRenderers == null) roomRenderers = GetComponentsInChildren<Renderer>(true);
            foreach (var x in roomRenderers)
            {
                if (x == null) continue;
                bool keep = x is ParticleSystemRenderer && (x.name == "fx sparks" || x.name == "fx puffs");
                if (!keep) x.enabled = on;
            }
            if (CrewMotion != null) CrewMotion.enabled = on;   // no welding at a hidden bench
        }

        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        /// The bay's ambient motion (GarageAmbient): built first, so every prop can register with it.
        public GarageAmbient Ambient { get; private set; }

        /// Every crew tag painted in the bay (lore-grounded, no new proper noun: the Krew, the brand, Chinglish lines; Garage finish slice b
        /// replaced NEO-SCRAP, THE SCRAPYARD and HACK THE PLANET). The tests check this list.
        public static readonly string[] WallTags = { "KREW", "FREE", "SCRAP\nTO\nMECH", "KREW\nONLY", Brand.WordmarkCaps };
        /// The Chinese lines under them (shown only where the machine has a Chinese font): freedom; our own people; scrap becomes mech.
        public static readonly string[] WallTagsZh = { "自由", "自己人", "廢鐵變機甲" };

        void Make()
        {
            Ambient = gameObject.AddComponent<GarageAmbient>();
            Room(); Ceiling(); Gantry(); Pillars(); BackWall(); LeftWall(); Shelves(); Bench(); Props(); Floorwork(); Crew(); Lights(); Weather();
        }

        // ---- the shell: a slab, a back wall and a left wall, cut away at the front and right

        void Room()
        {
            float w = BackZ - (-16f), cz = (BackZ + -16f) * 0.5f, lenX = 48f;
            var slab = Mat(Slab);
            Box(r, new Vector3(0, -1.4f, cz), new Vector3(lenX, 2.8f, w), slab);                       // the floor, a thick cut slab
            Box(r, new Vector3(0, -2.6f, cz), new Vector3(lenX + 1.2f, 0.8f, w + 1.2f), Mat(ConcreteDark));   // its darker footing
            var wall = Mat(Concrete, 0, 9f);
            Box(r, new Vector3(0, WallH * 0.5f, BackZ + 0.8f), new Vector3(lenX + 1.6f, WallH, 1.6f), wall);   // back wall
            Box(r, new Vector3(LeftX - 0.8f, WallH * 0.5f, cz), new Vector3(1.6f, WallH, w + 1.6f), wall);    // left wall
            // panel seams and lower wainscot bands
            var seam = Mat(ConcreteDark);
            for (int i = -5; i <= 5; i++) Box(r, new Vector3(i * 4.4f, 8f, BackZ - 0.04f), new Vector3(0.14f, 15f, 0.1f), seam, null, false);
            for (int i = 0; i < 8; i++) Box(r, new Vector3(LeftX + 0.04f, 8f, -12f + i * 4.2f), new Vector3(0.1f, 15f, 0.14f), seam, null, false);
            Box(r, new Vector3(0, 1.6f, BackZ - 0.05f), new Vector3(lenX, 3.2f, 0.12f), Mat(Hex("8f91a8")), null, false);
            Box(r, new Vector3(LeftX + 0.05f, 1.6f, cz), new Vector3(0.12f, 3.2f, w), Mat(Hex("8f91a8")), null, false);
            // a cut-away top rim on the left wall and back wall
            Box(r, new Vector3(0, WallH + 0.25f, BackZ + 0.4f), new Vector3(lenX + 1.6f, 0.5f, 2.2f), Mat(SteelDark));
            Box(r, new Vector3(LeftX - 0.2f, WallH + 0.25f, cz), new Vector3(2.2f, 0.5f, w + 1.6f), Mat(SteelDark));
        }

        void Ceiling()
        {
            var beam = Mat(Steel); var dark = Mat(SteelDark);
            // a deep header beam across the back, I-beams over the bay
            Box(r, new Vector3(0, WallH - 1.6f, BackZ - 1.1f), new Vector3(48f, 3.2f, 2.2f), Mat(ConcreteDark), null, false);
            Box(r, new Vector3(LeftX + 1.1f, WallH - 1.6f, 1f), new Vector3(2.2f, 3.2f, 34f), Mat(ConcreteDark), null, false);
            for (int i = 0; i < 3; i++)
            {
                float z = -9f + i * 11f;
                Box(r, new Vector3(0, WallH - 1.3f, z), new Vector3(48f, 1.0f, 0.6f), dark, null, false);                    // web
                Box(r, new Vector3(0, WallH - 0.7f, z), new Vector3(48f, 0.25f, 2.0f), beam, null, false);                  // top flange
                Box(r, new Vector3(0, WallH - 1.9f, z), new Vector3(48f, 0.25f, 2.0f), beam, null, false);                  // bottom flange
            }
            // pipes and a conduit along the header
            Cyl(r, new Vector3(0, WallH - 3.9f, BackZ - 0.9f), 0.35f, 46f, Mat(Hex("7a82a6")), new Vector3(0, 0, 90));
            Cyl(r, new Vector3(0, WallH - 4.6f, BackZ - 0.7f), 0.2f, 46f, Mat(Rust), new Vector3(0, 0, 90));
            for (int i = -4; i <= 4; i++) Box(r, new Vector3(i * 5.2f, WallH - 4.25f, BackZ - 0.8f), new Vector3(0.3f, 1.2f, 0.4f), dark);   // pipe clamps
        }

        // ---- the gantry crane over the mech

        void Gantry()
        {
            var steel = Mat(Steel); var dark = Mat(SteelDark); var stripe = Mat(Yellow);
            float zg = 1.5f, h = 12.6f;
            foreach (int sx in new[] { -1, 1 })
            {
                float x = sx * 9.4f;
                Stand(r, new Vector3(x, 0, zg), new Vector3(1.5f, h, 1.5f), steel);
                Stand(r, new Vector3(x, 0, zg), new Vector3(2.4f, 0.5f, 2.4f), dark);                            // foot plate
                for (int k = 0; k < 4; k++) Box(r, new Vector3(x, 1.2f + k * 3.4f, zg - 0.78f), new Vector3(1.55f, 0.55f, 0.1f), stripe, null, false);   // hazard bands
                Box(r, new Vector3(x - sx * 0.2f, 6f, zg - 0.8f), new Vector3(0.9f, 1.5f, 0.12f), Mat(Ink), null, false);                         // a control box
            }
            Box(r, new Vector3(0, h + 0.4f, zg), new Vector3(21f, 1.5f, 1.8f), steel, null, false);                                       // the top beam
            Box(r, new Vector3(0, h + 1.3f, zg), new Vector3(21f, 0.3f, 2.4f), dark, null, false);
            for (int k = -4; k <= 4; k++) Box(r, new Vector3(k * 2.2f, h + 0.4f, zg - 0.92f), new Vector3(0.18f, 1.5f, 0.1f), dark, null, false);
            // the trolley and hoist
            Box(r, new Vector3(0.6f, h - 0.7f, zg), new Vector3(3.4f, 1.5f, 2.6f), dark, null, false);
            Box(r, new Vector3(0.6f, h - 1.9f, zg), new Vector3(1.6f, 1.2f, 1.6f), Mat(Rust), null, false);
            Strut(r, new Vector3(0.6f, h - 2.4f, zg), new Vector3(0.6f, 10.2f, zg), 0.14f, Mat(Ink));
            Ball(r, new Vector3(0.6f, 9.9f, zg), Vector3.one * 0.9f, Mat(Ink));
            foreach (int sx in new[] { -1, 1 })
                Strut(r, new Vector3(0.6f, 9.7f, zg), new Vector3(sx * 2.0f, 8.6f, 0.2f), 0.09f, Mat(Ink));       // slings to the shoulders
            // a spare trolley that creeps along the beam, a hook swinging under it (GarageAmbient)
            var tr = new GameObject("spare trolley").transform; tr.SetParent(r, false); tr.localPosition = new Vector3(5.2f, h - 0.6f, zg);
            Box(tr, Vector3.zero, new Vector3(2.0f, 1.2f, 2.2f), dark, null, false);
            Box(tr, new Vector3(0, -0.2f, -1.12f), new Vector3(1.6f, 0.3f, 0.06f), stripe, null, false);
            var hook = new GameObject("hook").transform; hook.SetParent(tr, false); hook.localPosition = new Vector3(0, -0.6f, 0);
            Strut(hook, Vector3.zero, new Vector3(0, -1.8f, 0), 0.07f, Mat(Ink), false);                                    // short: the hook stays above the mech's reach and the REFIT BAY board
            Box(hook, new Vector3(0, -1.95f, 0), new Vector3(0.7f, 0.35f, 0.5f), Mat(Rust), null, false);
            Cyl(hook, new Vector3(0, -2.35f, 0), 0.32f, 0.12f, Mat(Ink), new Vector3(90, 0, 0), false);
            Ambient.SetTrolley(tr, hook, new Vector3(3.6f, 0, zg), new Vector3(7.4f, 0, zg));   // its edge stays clear of the leg (8.65)
        }

        // ---- pillars with tags

        void Pillars()
        {
            var conc = Mat(Concrete, 0, 9f); var cap = Mat(ConcreteDark);
            Pillar(new Vector3(-14.5f, 0, 11.5f), conc, cap);
            Pillar(new Vector3(15.5f, 0, 12.5f), conc, cap);
            // the crew's own tag down the left pillar, in cyan: KREW, and freedom in Chinese (or FREE with no Chinese font)
            var p = new Vector3(-14.5f, 0, 11.5f - 1.9f);
            // release pass 2026-11-18: small and low, so the frame's left edge and the top-left HUD never cut it
            Tag(r, WallTags[0], p + new Vector3(0.35f, 7.6f, -0.06f), 0f, 1.3f, CyanSoft, FontStyle.BoldAndItalic, TextAnchor.MiddleCenter, 4f);
            if (ZhTag(r, WallTagsZh[0], p + new Vector3(0.35f, 6.1f, -0.07f), 0f, 1.1f, Pink, -3f) == null)
                Tag(r, WallTags[1], p + new Vector3(0.35f, 6.2f, -0.07f), 0f, 0.9f, Pink, FontStyle.BoldAndItalic, TextAnchor.MiddleCenter, -3f);
            Ball(r, p + new Vector3(-0.2f, 3.5f, -0.02f), new Vector3(1.4f, 1.5f, 0.05f), Mat(Cream, 0, 0));           // skull tag
            Ball(r, p + new Vector3(-0.55f, 3.6f, -0.08f), new Vector3(0.38f, 0.42f, 0.05f), Mat(Ink));
            Ball(r, p + new Vector3(0.15f, 3.6f, -0.08f), new Vector3(0.38f, 0.42f, 0.05f), Mat(Ink));
            Box(r, p + new Vector3(-0.2f, 3.0f, -0.05f), new Vector3(0.7f, 0.4f, 0.05f), Mat(Cream));
            // hazard sign on the right pillar, the tag in pink
            var q = new Vector3(15.5f, 0, 12.5f - 1.9f);
            Tag(r, WallTags[2], q + new Vector3(0, 8.4f, -0.06f), 0f, 1.25f, PinkSoft, FontStyle.BoldAndItalic, TextAnchor.MiddleCenter, -3f);   // what the Krew does (lore faction.crew)
            ZhTag(r, WallTagsZh[2], q + new Vector3(0, 6.2f, -0.07f), 0f, 0.7f, CyanSoft, 2f);
            // no hazard diamond here: from the front camera it sat on Dao's head at the counter (garage after pass 2026-11-20)
            // a poster and a sticker or two
            Box(r, q + new Vector3(-0.8f, 2.3f, -0.05f), new Vector3(0.9f, 1.2f, 0.06f), Mat(Cream), new Vector3(0, 0, 6), false);
            Box(r, p + new Vector3(0.9f, 1.9f, -0.05f), new Vector3(0.7f, 0.9f, 0.06f), Mat(PinkSoft), new Vector3(0, 0, -5), false);
        }

        void Pillar(Vector3 foot, Material conc, Material cap)
        {
            Stand(r, foot, new Vector3(3.8f, WallH - 3.2f, 3.8f), conc);
            Stand(r, foot, new Vector3(4.4f, 0.9f, 4.4f), cap);                                       // base
            Box(r, foot + new Vector3(0, WallH - 3.6f, 0), new Vector3(4.4f, 0.8f, 4.4f), cap);       // capital
            // a conduit and a junction box on the pillar
            Cyl(r, foot + new Vector3(1.55f, 6f, -1.6f), 0.14f, 12f, Mat(Hex("7a82a6")));
            Box(r, foot + new Vector3(1.55f, 5.5f, -1.75f), new Vector3(0.9f, 1.2f, 0.4f), Mat(SteelDark));
        }

        void Hazard(Vector3 c)
        {
            Box(r, c, new Vector3(1.4f, 1.4f, 0.06f), Mat(Cream), new Vector3(0, 0, 45), false);   // a diamond sign
            Box(r, c, new Vector3(1.0f, 1.0f, 0.08f), Mat(Hex("e0475f")), new Vector3(0, 0, 45), false);
            Tag(r, "!", c + new Vector3(0, 0, -0.07f), 0f, 0.9f, Cream);
        }

        // ---- the back wall: header sign, roller door, pegboard

        void BackWall()
        {
            float z = BackZ - 0.1f;
            // the brand on a hung sign board right of the mech, the 0 in pink, lit; low enough that the garage's top bar never covers it
            // (QA 2026-11-20 U14: on the header it sat under the tabs in every framing)
            var board = new Vector3(8.6f, 9.95f, BackZ - 1.9f);
            Box(r, board + new Vector3(0, 0, 0.12f), new Vector3(8.4f, 1.9f, 0.18f), Mat(Hex("2c2a3e")), null, false);
            Box(r, board + new Vector3(0, -0.98f, 0.08f), new Vector3(8.6f, 0.08f, 0.1f), Mat(Pink, 1.6f), null, false);
            foreach (int sx in new[] { -1, 1 }) Strut(r, board + new Vector3(sx * 3.6f, 0.95f, 0.12f), board + new Vector3(sx * 3.6f, 2.0f, 0.4f), 0.05f, Mat(Ink), false);
            Tag(r, Brand.WordmarkCaps + "  <size=40>REFIT BAY</size>", board + new Vector3(0, 0.05f, -0.02f), 0f, 1.15f, Cream, FontStyle.BoldAndItalic);
            // roller shutter
            var sh = Mat(Hex("8d90ac"));
            Box(r, new Vector3(-6.5f, 4.7f, z), new Vector3(10.6f, 9.4f, 0.3f), Mat(SteelDark));
            for (int i = 0; i < 14; i++) Box(r, new Vector3(-6.5f, 0.6f + i * 0.62f, z - 0.2f), new Vector3(10.2f, 0.34f, 0.15f), sh, null, false);
            Box(r, new Vector3(-6.5f, 0.35f, z - 0.3f), new Vector3(10.4f, 0.5f, 0.3f), Mat(Yellow));
            Tag(r, "AUTHORISED SCRAPPERS ONLY", new Vector3(-6.5f, 9.9f, z - 0.2f), 0f, 0.55f, Cream, FontStyle.Bold);
            // kr0 2026-12-02 (63abd0ee): the kr0 tag on the shutter is gone
            // pegboard with tools
            var pegC = Hex("7d86a8");
            Box(r, new Vector3(9.6f, 6.6f, z - 0.1f), new Vector3(8.6f, 5.6f, 0.25f), Mat(pegC));
            Box(r, new Vector3(9.6f, 6.6f, z - 0.25f), new Vector3(8.8f, 5.8f, 0.1f), Mat(SteelDark), null, false);
            var hole = Mat(SteelDark);
            for (int ix = 0; ix < 12; ix++) for (int iy = 0; iy < 8; iy++)
                Box(r, new Vector3(5.8f + ix * 0.68f, 4.2f + iy * 0.68f, z - 0.25f), new Vector3(0.08f, 0.08f, 0.04f), hole, null, false);
            Tools(new Vector3(9.6f, 6.6f, z - 0.3f));
            // electrical panel and a notice
            Box(r, new Vector3(0.6f, 6.5f, z - 0.2f), new Vector3(1.6f, 2.4f, 0.4f), Mat(SteelDark));
            Box(r, new Vector3(0.6f, 7.2f, z - 0.45f), new Vector3(1.0f, 0.5f, 0.06f), Mat(Cyan, 1.8f), null, false);
            Box(r, new Vector3(0.6f, 6.0f, z - 0.45f), new Vector3(1.0f, 0.8f, 0.06f), Mat(Cream), null, false);
            Box(r, new Vector3(18.2f, 6.8f, z - 0.2f), new Vector3(1.3f, 1.7f, 0.06f), Mat(Cream), new Vector3(0, 0, 3), false);
        }

        void Tools(Vector3 o)
        {
            var steel = Mat(Hex("c4c8dc")); var red = Mat(Hex("d2587d")); var tealM = Mat(Teal); var dark = Mat(Ink);
            // spanners
            for (int i = 0; i < 4; i++)
            {
                float x = -3.2f + i * 0.78f, h = 2.0f + i * 0.2f;
                Box(r, o + new Vector3(x, 0.9f, -0.12f), new Vector3(0.16f, h, 0.08f), steel, new Vector3(0, 0, (i - 1.5f) * 4f), false);
                Ball(r, o + new Vector3(x + (i - 1.5f) * 0.07f, 0.9f + h * 0.5f, -0.12f), new Vector3(0.44f, 0.44f, 0.08f), steel, false);
            }
            // screwdrivers
            for (int i = 0; i < 3; i++)
            {
                float x = 0.2f + i * 0.6f;
                Box(r, o + new Vector3(x, 1.4f, -0.12f), new Vector3(0.1f, 1.3f, 0.07f), steel, null, false);
                Box(r, o + new Vector3(x, 0.1f, -0.12f), new Vector3(0.28f, 0.95f, 0.1f), i == 1 ? tealM : red, null, false);
            }
            // a hammer, a coil, pliers
            Box(r, o + new Vector3(3.0f, 0.5f, -0.12f), new Vector3(0.14f, 2.2f, 0.07f), Mat(Tan), null, false);
            Box(r, o + new Vector3(3.0f, 1.7f, -0.12f), new Vector3(0.9f, 0.4f, 0.1f), dark, null, false);
            Cyl(r, o + new Vector3(-2.0f, -1.7f, -0.2f), 0.5f, 0.2f, Mat(Pink), new Vector3(90, 0, 0), false);
            Box(r, o + new Vector3(0.6f, -1.6f, -0.12f), new Vector3(0.7f, 1.2f, 0.07f), Mat(Hex("5d6798")), new Vector3(0, 0, 18), false);
            Box(r, o + new Vector3(2.0f, -1.6f, -0.12f), new Vector3(0.7f, 1.2f, 0.07f), Mat(Hex("5d6798")), new Vector3(0, 0, -18), false);
        }

        // ---- the left wall: big tag, pipes, a hologram

        void LeftWall()
        {
            float x = LeftX + 0.1f;
            Tag(r, Brand.WordmarkCaps, new Vector3(x + 0.2f, 11f, 2f), -90f, 2.4f, PinkSoft, FontStyle.BoldAndItalic, TextAnchor.MiddleCenter, 4f);
            Tag(r, WallTags[3], new Vector3(x + 0.2f, 6.4f, 8.5f), 90f, 1.4f, Cream, FontStyle.Bold);
            ZhTag(r, WallTagsZh[1], new Vector3(x + 0.2f, 4.6f, 8.5f), 90f, 0.9f, CyanSoft);
            for (int i = 0; i < 3; i++) Cyl(r, new Vector3(x + 0.6f + i * 0.5f, 7.4f - i * 0.4f, -2f), 0.22f, 24f, Mat(i == 1 ? Rust : Hex("7a82a6")), new Vector3(90, 0, 0), false);
            Hologram(new Vector3(x + 2.0f, 6.4f, -4.4f), -80f, 5.2f, 3.4f, 0);
            Hologram(new Vector3(-12.5f, 6.4f, 15.9f), 0f, 3.6f, 2.4f, 1);
            // steam from the pipe run's open joint, drips from the header pipe and the cut-away's roof edge
            Ambient.AddVent(new Vector3(-15.5f, WallH - 4.6f, BackZ - 1.4f), new Vector3(0.3f, -0.4f, -0.8f), 5.5f, 4, 1.4f);
            Ambient.AddVent(new Vector3(12.4f, 0.2f, 0.4f), new Vector3(0f, 1.1f, 0f), 6.5f, 3, 1.2f);   // a floor grate by Spooky J's bench
            Ambient.AddDrip(new Vector3(-9.0f, WallH - 4.8f, BackZ - 0.7f), 0f, 1.6f);
            Ambient.AddDrip(new Vector3(13.6f, WallH - 4.8f, BackZ - 0.7f), 0f, 2.1f);
            for (int i = 0; i < 4; i++) Ambient.AddDrip(new Vector3(23.6f, WallH + 0.1f, -6f + i * 6.5f), 0f, 1.1f + i * 0.35f);
        }

        // ---- shelves of salvage, a workbench

        void Shelves()
        {
            Shelf(new Vector3(20.0f, 0, 12.5f), 0f);          // right of the pillar, against the back wall
            Shelf(new Vector3(-21.4f, 0, -2.4f), -90f);        // on the left wall
        }

        void Shelf(Vector3 foot, float yaw)
        {
            var g = new GameObject("shelf").transform; g.SetParent(r, false); g.localPosition = foot; g.localRotation = Quaternion.Euler(0, yaw, 0);
            var post = Mat(SteelDark); var board = Mat(Steel);
            float w = 7.4f, d = 2.6f, h = 8.6f;
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                Stand(g, new Vector3(sx * w * 0.5f, 0, sz * d * 0.5f), new Vector3(0.3f, h, 0.3f), post);
            float[] ys = { 0.5f, 3.2f, 5.9f, h };
            foreach (var y in ys) Box(g, new Vector3(0, y, 0), new Vector3(w, 0.3f, d), board);
            // salvaged parts on the shelves: rotary barrels, plates, horns, a tread
            var rust = Mat(Rust); var tan = Mat(Tan); var steel = Mat(Hex("8b92b4")); var teal = Mat(Teal);
            // bottom shelf: a rotary cannon and a plate
            Cyl(g, new Vector3(-1.6f, 1.55f, 0), 0.8f, 3.4f, rust, new Vector3(0, 0, 90));
            Cyl(g, new Vector3(-1.6f, 1.55f, 0), 0.45f, 3.6f, Mat(Ink), new Vector3(0, 0, 90), false);
            for (int i = 0; i < 6; i++) { float a = i * 60f * Mathf.Deg2Rad; Cyl(g, new Vector3(0.4f, 1.55f + Mathf.Sin(a) * 0.55f, Mathf.Cos(a) * 0.55f), 0.13f, 1.3f, steel, new Vector3(0, 0, 90), false); }
            Box(g, new Vector3(2.4f, 1.1f, 0), new Vector3(1.7f, 1.2f, 1.7f), tan, new Vector3(0, 15, 0));
            // middle: shoulder plates and a drum
            Ball(g, new Vector3(-2.3f, 4.0f, 0), new Vector3(1.8f, 1.3f, 1.8f), Mat(Hex("d7948a")));
            Ball(g, new Vector3(-0.2f, 3.9f, 0.1f), new Vector3(1.6f, 1.1f, 1.6f), tan);
            Cyl(g, new Vector3(2.2f, 4.2f, 0), 0.75f, 1.9f, teal);
            // top: horn spikes and fins
            for (int i = 0; i < 3; i++) Box(g, new Vector3(-2.8f + i * 0.5f, 7.1f, 0), new Vector3(0.18f, 2.4f, 1.4f), Mat(Cream), new Vector3(0, 0, -12 + i * 8));
            var horn = Cyl(g, new Vector3(0.6f, 7.0f, 0), 0.45f, 2.4f, Mat(Cream), new Vector3(0, 0, 25));
            horn.transform.localScale = new Vector3(0.9f, 1.2f, 0.9f);
            for (int i = 0; i < 4; i++) Box(g, new Vector3(2.0f + i * 0.4f, 7.1f, 0), new Vector3(0.12f, 2.1f, 1.6f), steel, new Vector3(0, 0, 8));
        }

        void Bench()
        {
            var g = new GameObject("bench").transform; g.SetParent(r, false); g.localPosition = new Vector3(9.8f, 0, 14.6f);
            var top = Mat(Hex("8a8fae")); var leg = Mat(SteelDark);
            Box(g, new Vector3(0, 3.1f, 0), new Vector3(9.2f, 0.45f, 3.2f), top);
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                Stand(g, new Vector3(sx * 4.3f, 0, sz * 1.4f), new Vector3(0.35f, 3.0f, 0.35f), leg);
            Box(g, new Vector3(0, 1.2f, 0), new Vector3(8.4f, 0.25f, 2.6f), Mat(Steel));
            Box(g, new Vector3(-2.2f, 0.55f, 0), new Vector3(2.4f, 1.1f, 2.0f), Mat(Rust));     // a parts crate under
            // a stolen gov-issue module with a pink strip, a laptop, tools, a plasma cutter and its spark
            Box(g, new Vector3(-0.6f, 3.65f, 0.1f), new Vector3(3.0f, 0.7f, 1.7f), Mat(Hex("33334a")), new Vector3(0, 8, 0));
            Box(g, new Vector3(-0.6f, 4.03f, 0.1f), new Vector3(2.4f, 0.06f, 0.35f), Mat(Pink, 2.4f), new Vector3(0, 8, 0), false);
            Box(g, new Vector3(3.0f, 3.5f, 0.3f), new Vector3(1.6f, 0.12f, 1.1f), Mat(Hex("4c4f6c")));
            Box(g, new Vector3(3.0f, 4.1f, 0.85f), new Vector3(1.6f, 1.1f, 0.1f), Mat(Hex("4c4f6c")), new Vector3(-12, 0, 0));
            Box(g, new Vector3(3.0f, 4.1f, 0.78f), new Vector3(1.4f, 0.9f, 0.04f), Mat(Cyan, 1.8f), new Vector3(-12, 0, 0), false);
            Cyl(g, new Vector3(-3.4f, 3.55f, -0.2f), 0.2f, 1.6f, Mat(Hex("c4c8dc")), new Vector3(0, 0, 90));
            Ball(g, new Vector3(-2.5f, 3.62f, -0.2f), Vector3.one * 0.28f, Mat(Cyan, 3.5f), false);
            PointLight(g, new Vector3(-2.5f, 4.2f, -0.6f), Cyan, 9f, 5f);
            Hologram(new Vector3(9.8f, 7.6f, 13.0f), 0f, 3.8f, 2.0f, 2);
        }

        // ---- floor props, drums, crates, a rolling tool chest, a tread

        void Props()
        {
            var rust = Mat(Rust); var teal = Mat(Teal); var tan = Mat(Tan); var steel = Mat(Hex("7a82a6"));
            // oil drums and crates in the front-left corner
            Drum(new Vector3(-19.5f, 0, -8.5f), rust); Drum(new Vector3(-17.7f, 0, -9.6f), teal); Drum(new Vector3(-20.6f, 0, -6.2f), steel);
            Stand(r, new Vector3(-17.2f, 0, -6.4f), new Vector3(2.6f, 2.2f, 2.6f), tan, 12f);
            Stand(r, new Vector3(-17.0f, 2.2f, -6.2f), new Vector3(2.0f, 1.6f, 2.0f), Mat(Hex("8a93a3")), -9f);
            // rolling tool chest by the mech
            var chest = new Vector3(-12.6f, 0, -1.4f);
            Stand(r, chest + Vector3.up * 0.4f, new Vector3(3.0f, 3.4f, 1.8f), Mat(Hex("d2587d")), 20f);
            for (int i = 0; i < 4; i++) Box(r, chest + new Vector3(0, 1.0f + i * 0.78f, 0) + Quaternion.Euler(0, 20, 0) * new Vector3(0, 0, -0.93f), new Vector3(2.6f, 0.06f, 0.06f), Mat(Ink), new Vector3(0, 20, 0), false);
            // a tread segment on the floor and tyres
            var tread = new Vector3(-8.2f, 0, 8.4f);
            for (int i = 0; i < 7; i++) Box(r, tread + new Vector3(i * 0.6f - 1.8f, 0.55f + Mathf.Sin(i * 0.5f) * 0.1f, 0), new Vector3(0.5f, 0.9f, 2.2f), Mat(i % 2 == 0 ? SteelDark : Steel), new Vector3(0, 0, Mathf.Sin(i * 0.5f) * 10f));
            Cyl(r, new Vector3(-3.4f, 0.75f, 9.8f), 1.5f, 1.4f, Mat(SteelDark), new Vector3(90, 0, 25));
            Cyl(r, new Vector3(-3.4f, 0.75f, 9.8f), 0.7f, 1.5f, Mat(Hex("8b92b4")), new Vector3(90, 0, 25), false);
            // a salvaged limb leaning on the pillar
            Box(r, new Vector3(-12.6f, 2.6f, 9.1f), new Vector3(1.5f, 4.6f, 1.5f), Mat(Hex("d7948a")), new Vector3(-12, 20, 8));
            Ball(r, new Vector3(-12.9f, 5.0f, 9.0f), Vector3.one * 1.7f, Mat(Hex("d7948a")));
            // a cable drum
            Cyl(r, new Vector3(5.8f, 0.9f, 8.6f), 1.5f, 1.8f, Mat(Hex("aeb3cc")));
            Cyl(r, new Vector3(5.8f, 0.9f, 8.6f), 1.1f, 1.9f, Mat(Pink), null, false);
            // scatter: bolts, plates, cans
            for (int i = 0; i < 26; i++)
            {
                var p = new Vector3(R(-22f, 22f), 0, R(-14f, 16f));
                if (new Vector2(p.x, p.z).magnitude < 7f) continue;
                if (i % 3 == 0) Cyl(r, p + Vector3.up * 0.14f, R(0.14f, 0.3f), R(0.4f, 0.8f), Mat(i % 2 == 0 ? Tan : Teal), null, false);
                else Box(r, p + Vector3.up * 0.1f, new Vector3(R(0.3f, 1f), R(0.1f, 0.3f), R(0.3f, 1f)), Mat(i % 2 == 0 ? Steel : Rust), new Vector3(0, R(0, 90), 0), false);
            }
        }

        void Drum(Vector3 foot, Material m)
        {
            Cyl(r, foot + Vector3.up * 1.5f, 1.0f, 3.0f, m);
            Cyl(r, foot + Vector3.up * 2.4f, 1.03f, 0.18f, Mat(Ink), null, false);
            Cyl(r, foot + Vector3.up * 0.6f, 1.03f, 0.18f, Mat(Ink), null, false);
        }

        // ---- the floor: the turntable, safety lines, stains, cables

        void Floorwork()
        {
            // turntable ring under the mech, with a pink edge light
            Cyl(r, new Vector3(0, 0.07f, 0), 6.2f, 0.14f, Mat(Hex("6d7092")), null, false);
            Cyl(r, new Vector3(0, 0.16f, 0), 5.8f, 0.06f, Mat(Hex("8d90ae")), null, false);
            for (int i = 0; i < 24; i++)
            {
                float a = i * 15f * Mathf.Deg2Rad;
                Box(r, new Vector3(Mathf.Cos(a) * 6.0f, 0.2f, Mathf.Sin(a) * 6.0f), new Vector3(0.9f, 0.08f, 0.18f), Mat(i % 2 == 0 ? Yellow : Ink), new Vector3(0, -i * 15f + 90f, 0), false);
            }
            Cyl(r, new Vector3(0, 0.02f, 0), 7.0f, 0.04f, Mat(Pink, 1.8f), null, false);
            // painted safety lines
            var line = Mat(Cream);
            Box(r, new Vector3(0, 0.03f, -12.8f), new Vector3(47f, 0.04f, 0.28f), line, null, false);
            Box(r, new Vector3(-22.2f, 0.03f, 1f), new Vector3(0.28f, 0.04f, 30f), line, null, false);
            Box(r, new Vector3(0, 0.03f, 8.5f), new Vector3(24f, 0.04f, 0.22f), Mat(Yellow), null, false);
            // stains and wear
            var stain = Mat(Hex("8587a0"));
            for (int i = 0; i < 9; i++) Cyl(r, new Vector3(R(-20f, 20f), 0.025f, R(-11f, 15f)), R(0.8f, 2.2f), 0.03f, stain, null, false);
            // cables: power runs from the wall to the mech, and out to the bench
            var pink = Mat(Pink); var dark = Mat(Ink); var cyan = Mat(Teal);
            Run(r, new[] { new Vector3(-3.5f, 0.2f, 17f), new Vector3(-3f, 0.2f, 12f), new Vector3(-1f, 0.25f, 8f), new Vector3(1.5f, 0.2f, 4.5f), new Vector3(0.5f, 0.25f, 1.5f) }, 0.2f, pink);
            Run(r, new[] { new Vector3(11f, 0.2f, 13.3f), new Vector3(8f, 0.22f, 10f), new Vector3(5f, 0.2f, 6.5f), new Vector3(2.2f, 0.25f, 3.0f), new Vector3(-0.3f, 0.25f, 1.6f) }, 0.17f, dark);
            Run(r, new[] { new Vector3(-8f, 0.2f, 17f), new Vector3(-9f, 0.2f, 11f), new Vector3(-6f, 0.22f, 5f), new Vector3(-3f, 0.24f, 1f) }, 0.15f, cyan);
            Run(r, new[] { new Vector3(10f, 0.2f, -1f), new Vector3(7f, 0.22f, -3f), new Vector3(4.5f, 0.2f, -1.2f), new Vector3(2.5f, 0.24f, -0.5f) }, 0.15f, dark);
            // hanging cable loops from the beams
            Cable(r, new Vector3(-4f, WallH - 2f, 3f), new Vector3(2.5f, WallH - 2f, 5f), 3.4f, 0.16f, dark, 12);
            Cable(r, new Vector3(5f, WallH - 2f, -2f), new Vector3(15f, WallH - 2f, -2f), 3.8f, 0.14f, pink, 12);
            Cable(r, new Vector3(-20f, WallH - 2f, 6f), new Vector3(-14f, WallH - 2f, 6f), 3.0f, 0.14f, cyan, 10);
            Cable(r, new Vector3(2f, WallH - 2f, 4f), new Vector3(0.6f, 14f, 1.5f), 2.0f, 0.12f, dark, 8);
            FrontRightProps();
        }

        // round 4 GF-7: the bare floor at the front right (the lens's bottom right corner) gets a corner of work: stacked crates with a
        // tarp, a coil of cable, a tyre, a jerry can and an oil stain, all out of the frame's reach (> 8 m from the pad's centre)
        void FrontRightProps()
        {
            var tan = Mat(Tan, 0, 8f); var ink = Mat(Ink); var rust = Mat(Rust);
            var g = new GameObject("front right props").transform; g.SetParent(r, false); g.localPosition = new Vector3(10.2f, 0f, -2.6f); g.localRotation = Quaternion.Euler(0, -18f, 0); g.localScale = Vector3.one * 0.8f;
            Stand(g, new Vector3(0f, 0f, 0f), new Vector3(2.0f, 1.6f, 1.6f), tan);                                      // crates
            Stand(g, new Vector3(1.9f, 0f, 0.3f), new Vector3(1.5f, 1.2f, 1.4f), Mat(Hex("b98f5c"), 0, 8f));
            Stand(g, new Vector3(0.3f, 1.6f, 0.1f), new Vector3(1.4f, 1.1f, 1.2f), tan);
            Box(g, new Vector3(0.2f, 2.75f, 0.05f), new Vector3(1.6f, 0.08f, 1.4f), Mat(Teal), new Vector3(0, 0, 4), false);   // a tarp on top
            Box(g, new Vector3(-0.6f, 0.8f, -0.82f), new Vector3(0.7f, 0.5f, 0.03f), Mat(Cream), null, false);                 // a stencil plate
            // a coil of cable: stacked rings
            for (int i = 0; i < 4; i++) Cyl(g, new Vector3(-2.8f, 0.08f + i * 0.13f, -0.6f), 0.9f - i * 0.05f, 0.11f, ink, null, false);
            Cyl(g, new Vector3(-2.8f, 0.6f, -0.6f), 0.45f, 0.06f, Mat(SteelDark), null, false);
            // a tyre leaning on the crates and a jerry can
            Cyl(g, new Vector3(1.2f, 0.95f, -1.0f), 0.95f, 0.45f, Mat(Hex("2b2a3e")), new Vector3(80, 0, 0));
            Cyl(g, new Vector3(1.2f, 0.95f, -1.25f), 0.45f, 0.06f, Mat(Steel), new Vector3(80, 0, 0), false);
            Stand(g, new Vector3(-1.6f, 0f, -1.3f), new Vector3(0.5f, 0.75f, 0.3f), rust);
            // an oil stain spreading from the crates toward the pad
            Cyl(g, new Vector3(-1.4f, 0.03f, -2.2f), 1.6f, 0.02f, Mat(Hex("5b5d78")), null, false);
            Cyl(g, new Vector3(-2.5f, 0.032f, -2.9f), 0.7f, 0.02f, Mat(Hex("5b5d78")), null, false);
        }

        // ---- the crew at work

        // The named crew at their stations (lore place.garage: Spooky J's bench, Dz33's rig, Dao's counter; Garage finish slice b), clear of
        // the mech's reach as it sways on the turntable (QA 2026-11-20 B9: the rail rifle poked through a figure), and two unnamed Krew
        // walking short lines behind the mech, never in front of it (kr0 2026-11-08).
        public GarageCrew CrewMotion { get; private set; }
        /// Where Spooky J's arc meets the work on his bench (stage local): the sparks stream from here.
        public static Vector3 SparkAt => GarageCrew.OnStandee(SpookyJAt, CrewH, CrewH * SpookyAspect, TorchU, TorchV, FrontLook - FrontPos);
        /// The named crew's standee height (the bench, rig and counter are built for crew this tall beside the 8 m frame); Dz33 is shorter.
        public const float CrewH = 4.8f, Dz33H = 4.15f, SpookyAspect = 274f / 640f;
        /// Spooky J's torch tip on his cut-out (u from the left, v from the foot): the weld sparks stream from it.
        public const float TorchU = 0.03f, TorchV = 0.33f, BenchTop = 1.75f;
        public static readonly Vector3 BenchAt = new Vector3(6.4f, 0f, 5.2f), SpookyJAt = new Vector3(7.4f, 0f, 6.3f), Dz33At = new Vector3(-6.6f, 0f, 6.8f), DaoAt = new Vector3(14.6f, 0f, 8.6f);

        void Crew()
        {
            CrewMotion = gameObject.AddComponent<GarageCrew>();
            CrewMotion.Ambient = Ambient;
            WeldBench(); HackRig(); Counter();
            // garage round 3: the three named crew are their canon standees (Resources/Ui/Garage/Crew); the block figures stay as the fallback
            var spooky = GarageCrew.Standee(r, "Spooky J", "spooky-j", SpookyJAt, CrewH) ?? GarageCrew.SpookyJ(r, SpookyJAt, -12f);
            var arc = PointLight(r, SparkAt + new Vector3(0f, 0.5f, -0.8f), Hex("7fe9ff"), 8f, 3f);
            Ball(r, SparkAt, Vector3.one * 0.26f, Mat(Cyan, 3.5f), false).name = "arc";
            CrewMotion.AddCrew(spooky, GarageCrew.Work.Weld, 1.1f, arc);
            CrewMotion.AddCrew(GarageCrew.Standee(r, "Dz33", "dz33", Dz33At, Dz33H) ?? GarageCrew.Dz33(r, Dz33At, -22f), GarageCrew.Work.Rig, 0.4f);
            CrewMotion.AddCrew(GarageCrew.Standee(r, "Dao Mandela", "dao-mandela", DaoAt, CrewH) ?? GarageCrew.Dao(r, DaoAt, 14f), GarageCrew.Work.Counter, 2.3f);
            GarageFeeds.Build(r, new[] { SpookyJAt, Dz33At, DaoAt }, FrontPos);   // the crew tabs' webcam feeds (garage rework, direction C)
            // round 3: the two unnamed block walkers are gone; beside the three canon standees they read as placeholders
            if (!GarageCrew.HasStandees)
            {
                var bench = Person(new Vector3(8.6f, 0, 11.4f), 180f, Hex("5fc5d8"), Hex("2b2a3e"), 3);      // from the back bench to the shelf and back
                CrewMotion.AddWalker(bench, new Vector3(7.4f, 0, 11.6f), new Vector3(12.0f, 0, 11.0f), 1.3f, 2.5f, 0f);
                var carrier = Person(new Vector3(-6f, 0, 8.2f), 90f, Hex("e8c16a"), Hex("5b3a3a"), 3);      // carries a crate across the back of the bay
                Box(carrier, new Vector3(0, 3.3f, -1.3f), new Vector3(1.4f, 1.0f, 1.0f), Mat(Tan));
                CrewMotion.AddWalker(carrier, new Vector3(-6.5f, 0, 8.4f), new Vector3(4.4f, 0, 8.4f), 1.6f, 1.8f, 3.5f);
            }
        }

        // Spooky J's weld bench: a steel top on legs, a salvaged forearm clamped in a vise, a gas bottle
        void WeldBench()
        {
            var g = new GameObject("weld bench").transform; g.SetParent(r, false); g.localPosition = BenchAt;   // round 3: in the open between the frame and the gantry leg (behind the leg the lens never saw it) g.localRotation = Quaternion.Euler(0, -12f, 0);
            // round 3: a low bench (top 1.75 m), so the standee's torch, at his hip, meets the work on it
            Box(g, new Vector3(0, BenchTop, 0), new Vector3(3.6f, 0.3f, 1.8f), Mat(Hex("8a8fae")));
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) Stand(g, new Vector3(sx * 1.6f, 0, sz * 0.75f), new Vector3(0.25f, BenchTop - 0.15f, 0.25f), Mat(SteelDark));
            Box(g, new Vector3(0, 0.65f, 0), new Vector3(3.2f, 0.2f, 1.5f), Mat(Steel));
            Cyl(g, new Vector3(0.1f, BenchTop + 0.4f, 0), 0.38f, 1.9f, Mat(Hex("d7948a")), new Vector3(0, 0, 90));      // the salvaged forearm on the bench
            Box(g, new Vector3(-1.2f, BenchTop + 0.4f, 0), new Vector3(0.5f, 0.6f, 0.7f), Mat(Ink));                      // the vise
            Cyl(g, new Vector3(-2.3f, 1.3f, 0.4f), 0.4f, 2.6f, Mat(Teal));                                      // the gas bottle (round 3: at the left end, Spooky J works the right)
            Cyl(g, new Vector3(-2.3f, 2.7f, 0.4f), 0.15f, 0.3f, Mat(Ink), null, false);
        }

        // Dz33's rig: a low desk with a glowing keyboard, three screens on a frame behind her (their lines scroll with GarageAmbient), a
        // floating holo panel angled toward the mech, and her cables to the floor run
        void HackRig()
        {
            var g = new GameObject("hack rig").transform; g.SetParent(r, false); g.localPosition = Dz33At; g.localRotation = Quaternion.Euler(0, -22f, 0);
            Box(g, new Vector3(0, 1.75f, -1.35f), new Vector3(3.2f, 0.22f, 1.2f), Mat(Hex("4c4f6c")));
            foreach (int sx in new[] { -1, 1 }) Stand(g, new Vector3(sx * 1.4f, 0, -1.35f), new Vector3(0.22f, 1.65f, 1.0f), Mat(SteelDark));
            Box(g, new Vector3(0, 1.9f, -1.5f), new Vector3(1.6f, 0.06f, 0.5f), Mat(Cyan, 1.6f), null, false);                       // the keyboard glow
            foreach (int sx in new[] { -1, 1 }) Stand(g, new Vector3(sx * 2.1f, 0, 1.3f), new Vector3(0.22f, 7.4f, 0.22f), Mat(SteelDark));
            Box(g, new Vector3(0, 7.3f, 1.3f), new Vector3(4.6f, 0.22f, 0.3f), Mat(SteelDark));
            HoloIn(g, new Vector3(-1.0f, 4.5f, 1.2f), 0f, 1.9f, 1.4f, 3);
            HoloIn(g, new Vector3(1.0f, 4.5f, 1.2f), 0f, 1.9f, 1.4f, 4);
            HoloIn(g, new Vector3(0f, 6.3f, 1.2f), 0f, 3.6f, 1.6f, 5);
            HoloIn(g, new Vector3(2.9f, 4.6f, -0.2f), -35f, 1.6f, 1.2f, 6);                                                         // the floating panel
            Run(r, new[] { Dz33At + new Vector3(0.6f, 0.2f, 1.6f), Dz33At + new Vector3(3f, 0.2f, 2.4f), new Vector3(-3f, 0.24f, 1f) }, 0.12f, Mat(Teal));
        }

        // a hologram under a station's own transform (the same look as Hologram, in the rig group)
        void HoloIn(Transform parent, Vector3 pos, float yaw, float w, float h, int variant)
        {
            var keep = r; r = parent;
            Hologram(pos, yaw, w, h, variant, GarageAmbient.RigScreens);
            r = keep;
        }

        // Dao's counter: a salvage counter with a pink stripe, a register with a drawer (it slides out on a buy), a desk lamp, a crate of parts
        void Counter()
        {
            var g = new GameObject("counter").transform; g.SetParent(r, false); g.localPosition = DaoAt + new Vector3(0f, 0f, -1.5f); g.localRotation = Quaternion.Euler(0, 14f, 0);
            Box(g, new Vector3(0, 1.3f, 0), new Vector3(4.6f, 2.6f, 1.4f), Mat(Rust));
            Box(g, new Vector3(0, 2.7f, 0), new Vector3(4.9f, 0.2f, 1.7f), Mat(Hex("8a8fae")));
            Box(g, new Vector3(0, 1.9f, -0.72f), new Vector3(4.6f, 0.18f, 0.06f), Mat(Pink, 1.4f), null, false);
            Box(g, new Vector3(0, 0.9f, -0.72f), new Vector3(3.8f, 0.9f, 0.05f), Mat(Cream), null, false);                          // a paper notice on the front
            var reg = new GameObject("register").transform; reg.SetParent(g, false); reg.localPosition = new Vector3(-1.9f, 2.8f, 0f);   // round 3: left of Dao, clear of their shoulder
            Box(reg, new Vector3(0, 0.45f, 0.1f), new Vector3(1.4f, 0.9f, 1.0f), Mat(Hex("3b3f52")));
            Box(reg, new Vector3(0, 1.05f, 0.3f), new Vector3(1.0f, 0.5f, 0.1f), Mat(Cyan, 1.6f), new Vector3(-15, 0, 0), false);
            var drawer = Box(reg, new Vector3(0, 0.15f, -0.25f), new Vector3(1.3f, 0.28f, 0.9f), Mat(Hex("5d6798"))).transform;
            CrewMotion.SetDrawer(drawer);
            Strut(g, new Vector3(1.6f, 2.8f, 0.3f), new Vector3(1.3f, 4.2f, 0f), 0.06f, Mat(Ink), false);                               // the desk lamp's arm
            Cyl(g, new Vector3(1.1f, 4.15f, -0.15f), 0.32f, 0.35f, Mat(Ink), new Vector3(30, 0, 0), false);
            PointLight(g, new Vector3(1.0f, 3.6f, -0.4f), Hex("ffe2b0"), 6f, 2.6f);
            Stand(g, new Vector3(2.9f, 0f, 0.9f), new Vector3(1.6f, 1.4f, 1.4f), Mat(Tan), 8f);                                       // the parts crate
            Cyl(g, new Vector3(2.9f, 1.6f, 0.9f), 0.4f, 0.5f, Mat(Hex("8b92b4")), new Vector3(0, 0, 90));
        }

        // pose 0: crouch, 1: stand holding a tablet, 2: stand, arms forward (welder), 3: stand at the bench
        Transform Person(Vector3 foot, float yaw, Color jacket, Color hair, int pose)
        {
            var g = new GameObject("crew").transform; g.SetParent(r, false); g.localPosition = foot; g.localRotation = Quaternion.Euler(0, yaw, 0);
            var skin = Mat(Hex("c58c6e")); var jk = Mat(jacket); var pants = Mat(Hex("3c3f5c")); var hr = Mat(hair); var boot = Mat(Ink);
            float h = pose == 0 ? 0.62f : 1f;
            float legH = 1.9f * h, torsoH = 1.8f;
            foreach (int sx in new[] { -1, 1 })
            {
                Box(g, new Vector3(sx * 0.32f, legH * 0.5f, 0), new Vector3(0.52f, legH, 0.55f), pants);
                Box(g, new Vector3(sx * 0.32f, 0.17f, -0.12f), new Vector3(0.58f, 0.34f, 0.8f), boot);
            }
            float ty = legH + torsoH * 0.5f;
            if (pose == 0) { Box(g, new Vector3(0, legH + 0.5f, 0.4f), new Vector3(1.2f, 0.7f, 1.0f), pants); ty = legH + torsoH * 0.5f + 0.2f; }
            Box(g, new Vector3(0, ty, 0), new Vector3(1.3f, torsoH, 0.85f), jk);
            Box(g, new Vector3(0, ty + 0.1f, -0.45f), new Vector3(0.9f, 0.14f, 0.08f), Mat(Ink), null, false);
            Ball(g, new Vector3(0, ty + torsoH * 0.5f + 0.55f, 0), Vector3.one * 0.95f, skin);
            Ball(g, new Vector3(0, ty + torsoH * 0.5f + 0.78f, 0.1f), new Vector3(1.0f, 0.62f, 1.0f), hr);
            Box(g, new Vector3(0, ty + torsoH * 0.5f + 0.6f, -0.42f), new Vector3(0.7f, 0.22f, 0.12f), Mat(pose == 2 ? Hex("ffd08a") : Cyan, 1.6f), null, false);   // visor
            foreach (int sx in new[] { -1, 1 })
            {
                var sh = new Vector3(sx * 0.85f, ty + torsoH * 0.4f, 0);
                Vector3 hand = pose == 1 ? new Vector3(sx * 0.35f, ty - 0.1f, -0.9f) : pose == 2 ? new Vector3(sx * 0.4f, ty + 0.1f, -1.4f) : pose == 3 ? new Vector3(sx * 0.6f, ty + 0.3f, -1.1f) : new Vector3(sx * 0.9f, ty - 0.5f, -0.8f);
                Strut(g, sh, hand, 0.24f, jk);
                Ball(g, hand, Vector3.one * 0.36f, skin);
                if (pose == 1 && sx == 1) Box(g, hand + new Vector3(0, 0.1f, -0.1f), new Vector3(0.8f, 0.55f, 0.06f), Mat(Cyan, 1.8f), new Vector3(-20, 0, 0), false).name = "tablet";
            }
            if (pose == 2)
            {
                PointLight(g, new Vector3(0, ty + 0.1f, -2.0f), Cyan, 6f, 3f);
                Ball(g, new Vector3(0, ty + 0.1f, -1.7f), Vector3.one * 0.3f, Mat(Cyan, 3.5f), false).name = "spark";   // the arc at the torch
            }
            return g;
        }

        // ---- holograms: flat cyan screens with code lines and a graph (ink-solid, not transparent)

        void Hologram(Vector3 pos, float yaw, float w, float h, int variant, int group = GarageAmbient.WallScreens)
        {
            var g = new GameObject("holo").transform; g.SetParent(r, false); g.localPosition = pos; g.localRotation = Quaternion.Euler(0, yaw, 0);
            Box(g, Vector3.zero, new Vector3(w + 0.25f, h + 0.25f, 0.06f), Mat(Hex("2d6f80")), null, false);
            Box(g, new Vector3(0, 0, -0.04f), new Vector3(w, h, 0.05f), Mat(Hex("8ee6f2"), 0.95f), null, false);
            var line = Mat(Hex("e8fdff"), 1.8f);
            var rr = new System.Random(variant * 13 + 5);
            int lines = Mathf.Max(5, Mathf.RoundToInt(h * 2.2f));
            for (int i = 0; i < lines; i++)
            {
                float len = (0.25f + (float)rr.NextDouble() * 0.6f) * w * (variant == 1 ? 0.8f : 0.55f);
                float x = -w * 0.5f + 0.25f + len * 0.5f + ((i % 3 == 0) ? 0.3f : 0f);
                var ln = Box(g, new Vector3(x - (variant == 1 ? 0 : w * 0.1f), h * 0.5f - 0.42f - i * (h - 0.9f) / lines, -0.08f), new Vector3(len, 0.09f, 0.03f), line, null, false);
                Ambient.AddLine(ln.transform, h * 0.5f - 0.3f, -h * 0.5f + 0.3f, group);   // the lines scroll up and wrap (GarageAmbient)
            }
            if (variant != 1 && w >= 3f)
            {   // a bar graph and a ring on the right of the screen
                for (int i = 0; i < 5; i++) { float bh = 0.2f + (float)rr.NextDouble() * 0.5f; Box(g, new Vector3(w * 0.22f + i * 0.2f, -h * 0.25f + bh * 0.5f, -0.08f), new Vector3(0.13f, bh, 0.03f), Mat(Pink, 1.8f), null, false); }
                Cyl(g, new Vector3(w * 0.28f, h * 0.2f, -0.08f), 0.45f, 0.03f, Mat(Hex("3d9fb3"), 1.0f), new Vector3(90, 0, 0), false);
            }
            if (w >= 3f) PointLight(g, new Vector3(0, 0, -2.2f), Cyan, 9f, 2.2f);   // the rig's small screens share the big one's light
        }

        // ---- neon tubes and their pools of light

        void Lights()
        {
            // tubes under the header and the beam, and on the left wall (as in the board: pink slanted over the mech, cyan on the left)
            // pools (each tube's pool dims with it: GarageAmbient)
            var pinkBack = PointLight(r, new Vector3(-4f, 12.5f, 16f), Pink, 20f, 5.5f);
            var cyanBack = PointLight(r, new Vector3(11f, 14f, 16f), Cyan, 18f, 4.6f);
            var cyanLeft = PointLight(r, new Vector3(-21f, 13f, 8f), Cyan, 18f, 4.5f);
            // kr0 2026-12-02 (71f971e2, "i don't quite like the way we are shading the mech"): the pink front fill washed the frame pink, so it drops to a
            // whisper (its tube pool keeps its glow); a softer, wider, near-neutral key comes from high on the lens-left, and a cool rim from behind-right
            // draws the frame's edge off the dark back wall. The tubes' pink and cyan stay on the walls and the floor, not as the mech's main light.
            var pinkFront = PointLight(r, new Vector3(0f, 13f, -8f), PinkSoft, 22f, 1.6f);
            PointLight(r, new Vector3(-6f, 10f, -7f), Hex("fff6ea"), 30f, 4.4f);   // the key: soft, wide, neutral warm
            PointLight(r, new Vector3(5f, 6.5f, 5.5f), Hex("9fefff"), 16f, 2.6f);   // the rim: cool, from behind
            // the tubes hum; the back-left pink one has a bad ballast and stutters now and then (never a strobe)
            Ambient.AddNeon(Tube(new Vector3(-9f, WallH - 3.6f, BackZ - 2.4f), new Vector3(1f, WallH - 3.6f, BackZ - 2.4f), Pink), Pink, 1.5f, true, pinkBack);
            Ambient.AddNeon(Tube(new Vector3(6f, WallH - 3.6f, BackZ - 2.4f), new Vector3(15f, WallH - 3.6f, BackZ - 2.4f), Cyan), Cyan, 1.5f, false, cyanBack);
            Ambient.AddNeon(Tube(new Vector3(LeftX + 2.4f, WallH - 3.6f, 14f), new Vector3(LeftX + 2.4f, WallH - 3.6f, 3f), Cyan), Cyan, 1.5f, false, cyanLeft);
            Ambient.AddNeon(Tube(new Vector3(-6f, WallH - 3.2f, -9f), new Vector3(8f, WallH - 3.2f, -9f), Pink), Pink, 1.5f, false, pinkFront);
            Ambient.AddNeon(Tube(new Vector3(-3f, WallH - 3.2f, 3.5f), new Vector3(3f, WallH - 3.2f, 3.5f), PinkSoft), PinkSoft, 1.5f, false, null);
            Ambient.AddNeon(Tube(new Vector3(LeftX + 0.4f, 1.0f, 14f), new Vector3(LeftX + 0.4f, 1.0f, -10f), Pink, 0.12f), Pink, 1.5f, false, null);   // a skirting glow
        }

        Renderer Tube(Vector3 a, Vector3 b, Color c, float radius = 0.28f)
        {
            var glow = Box(r, (a + b) * 0.5f, new Vector3(Mathf.Max(0.3f, Mathf.Abs(b.x - a.x) + radius * 2), radius * 2, Mathf.Max(0.3f, Mathf.Abs(b.z - a.z) + radius * 2)), Mat(c, 1.5f), null, false);
            foreach (var e in new[] { a, b }) Box(r, e, new Vector3(radius * 2.6f, radius * 3.4f, radius * 2.6f), Mat(SteelDark), null, false);
            Box(r, (a + b) * 0.5f + new Vector3(0, radius * 2.2f, 0), new Vector3(Mathf.Max(0.3f, Mathf.Abs(b.x - a.x)) + 0.2f, 0.16f, Mathf.Max(0.3f, Mathf.Abs(b.z - a.z)) + 0.2f), Mat(SteelDark), null, false);
            return glow.GetComponent<Renderer>();
        }

        // rain past the cut-away on the right and over the back wall; dust in the work light over the mech (GarageAmbient)
        void Weather()
        {
            Ambient.Init(SparkAt, new Vector3(2f, 7f, -4f), new Vector3(12f, 8f, 6f),
                new Vector3(31f, 12f, 2f), new Vector3(12f, 1f, 36f), new Vector3(3f, WallH + 6f, BackZ + 4f), new Vector3(60f, 1f, 6f));
        }
    }
}
