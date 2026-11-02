using Metr0niks.Micro;
using System.Collections.Generic;
using UnityEngine;

namespace Metr0niks.ArtBoards
{
    public enum SubjectKind { Hero, Enemy, Building, Ground }

    public sealed class Subject
    {
        public string Id, Name, Recast, Line, Sub;
        public SubjectKind Kind;
        public Faction Faction;
        public readonly List<Part> Parts = new List<Part>();
        public int InsetCount = 1;     // how many the game-camera inset shows (a Scuttler pack is 4)
        public float Nominal;          // the height the building label states, when the measured top includes a mast or tank
        public float Perch;            // stands on a roof this high (the rooftop sniper); the roof is scenery, not the enemy
        public bool TwoUp;             // the main panel shows it twice: from the front and from behind (the Bulwark's open back)
    }

    // Part-list builder. Every subject faces +Z with its feet on y = 0; its own right hand is +X.
    // Scale multiplies the geometry you pass in (characters are authored in the sim's 1.6 m units and scaled to the
    // 10 m mech); VoxScale multiplies the minVox / maxVox limits (which name a voxel size on the 1.6 m mech).
    public sealed class Parts
    {
        public readonly List<Part> List;
        public readonly float Scale, VoxScale;
        public Parts(List<Part> list, float scale = 1, float voxScale = 1) { List = list; Scale = scale; VoxScale = voxScale; }

        // A part in real metres, no scaling.
        public Parts Raw(Shape shape, Mode mode, Vector3 c, Vector3 s, uint rgb, Quaternion rot, byte glow = 0, PartFlags f = PartFlags.None, float tip = 0, float minVox = 0, float maxVox = 0)
        {
            List.Add(new Part { Shape = shape, Mode = mode, Center = c, Size = s, Rot = rot, Rgb = rgb, Glow = glow, Flags = f, Tip = tip, MinVoxel = minVox, MaxVoxel = maxVox });
            return this;
        }

        public Parts Add(Shape shape, Mode mode, Vector3 c, Vector3 s, uint rgb, Vector3 rot = default, byte glow = 0, PartFlags f = PartFlags.None, float tip = 0, float minVox = 0, float maxVox = 0)
            => Raw(shape, mode, c * Scale, s * Scale, rgb, Quaternion.Euler(rot), glow, f, tip, minVox * VoxScale, maxVox * VoxScale);

        public Parts Box(Vector3 c, Vector3 s, uint rgb, Vector3 rot = default, byte glow = 0, PartFlags f = PartFlags.None, float minVox = 0, float maxVox = 0) => Add(Shape.Box, Mode.Add, c, s, rgb, rot, glow, f, 0, minVox, maxVox);
        public Parts Ball(Vector3 c, Vector3 s, uint rgb, Vector3 rot = default, byte glow = 0, PartFlags f = PartFlags.None, float minVox = 0, float maxVox = 0) => Add(Shape.Sphere, Mode.Add, c, s, rgb, rot, glow, f, 0, minVox, maxVox);
        public Parts Cyl(Vector3 c, Vector3 s, uint rgb, Vector3 rot = default, byte glow = 0, PartFlags f = PartFlags.None, float minVox = 0, float maxVox = 0) => Add(Shape.Cylinder, Mode.Add, c, s, rgb, rot, glow, f, 0, minVox, maxVox);
        public Parts Cone(Vector3 c, Vector3 s, float tip, uint rgb, Vector3 rot = default, byte glow = 0, PartFlags f = PartFlags.None) => Add(Shape.Cone, Mode.Add, c, s, rgb, rot, glow, f, tip);
        public Parts PaintBox(Vector3 c, Vector3 s, uint rgb, Vector3 rot = default, byte glow = 0, PartFlags f = PartFlags.None, float minVox = 0, float maxVox = 0) => Add(Shape.Box, Mode.Paint, c, s, rgb, rot, glow, f, 0, minVox, maxVox);
        public Parts PaintBall(Vector3 c, Vector3 s, uint rgb, byte glow = 0, PartFlags f = PartFlags.None) => Add(Shape.Sphere, Mode.Paint, c, s, rgb, default, glow, f);

        // A rod from a to b: a box when it runs along an axis, else a cylinder.
        public Parts Rod(Vector3 a, Vector3 b, float t, uint rgb, byte glow = 0, PartFlags f = PartFlags.None)
        {
            var d = b - a; float len = d.magnitude;
            var mid = (a + b) * .5f;
            if (Mathf.Abs(d.x) < 1e-4f && Mathf.Abs(d.z) < 1e-4f) return Box(mid, new Vector3(t, len, t), rgb, default, glow, f);
            if (Mathf.Abs(d.y) < 1e-4f && Mathf.Abs(d.z) < 1e-4f) return Box(mid, new Vector3(len, t, t), rgb, default, glow, f);
            if (Mathf.Abs(d.x) < 1e-4f && Mathf.Abs(d.y) < 1e-4f) return Box(mid, new Vector3(t, t, len), rgb, default, glow, f);
            return Raw(Shape.Cylinder, Mode.Add, mid * Scale, new Vector3(t, len, t) * Scale, rgb, Quaternion.FromToRotation(Vector3.up, d), glow, f);
        }
    }

    public static class BoardSubjects
    {
        // The boards show a 10 m mech. The sim's mech is 1.6 m, so every character is authored in sim units and scaled by
        // MechScale; buildings and streets are authored in real metres.
        public const float MechHeight = 10f, SimMechHeight = 1.6f, MechScale = 6.25f;   // MechHeight / SimMechHeight; a test checks it
        // Board A's voxel (0.2 m on the 1.6 m mech): the hand-placed cells snap to it
        public const float CellA = .2f * MechScale;

        // Tim-o (art/characters/tim-o/canon/hero-v1.webp and turnaround/four-view.png)
        public const uint Salmon = 0xEE9F78, Sage = 0x8DB59C, Cream = 0xD9C7A0, GunGrey = 0x4B4E55, GunDark = 0x2E3036, Lens = 0x15181D, Spike = 0x6A6D72;
        // government
        public const uint Navy = 0x26304A, PoliceWhite = 0xD5DAE2, GovDark = 0x171A22, Steel = 0x5B6270, Lamp = 0xFF8A1F, Red = 0xFF2A2A, Hazard = 0xD9A93B;
        // city
        public const uint Asphalt = 0x2A2D33, Kerb = 0x5F5F5C, Concrete = 0x8A8780, Brick = 0x6E4A3F, Glass = 0x2D4660, Warm = 0xFFC070;

        // ---- the cast per style ----

        public static Subject Hero(BoardStyle st) => st.Proto ? BrawlerP1() : TimO();

        public static Subject[] Enemies(BoardStyle st)
        {
            var list = st.Proto
                ? new[] { PatrolBotP1(), LoaderP1(), SniperP1(), ScuttlerP1(), BulwarkP1() }
                : new[] { RiotDrone(), PoliceWalker(), RooftopSniper(), TickDrone(), RiotShieldWalker() };
            foreach (var e in list) e.Nominal = (float)System.Math.Round(TuneHeight(e.Name) / SimMechHeight * MechHeight * 10 + 1e-3, System.MidpointRounding.AwayFromZero) / 10;   // the same on every board
            return list;
        }

        // Tune.cs: the enemy's height in sim metres
        public static float TuneHeight(string name)
        {
            var t = new Metr0niks.Sim.Tune();
            switch (name)
            {
                case "Patrol bot": return t.BotHeight;
                case "Heavy loader": return t.LoaderHeight;
                case "Bounty sniper": return t.SniperHeight;
                case "Scuttler": return t.ScuttlerHeight;
                default: return t.BulwarkHeight;
            }
        }

        public static Subject[] Buildings(BoardStyle st) => st.Proto
            ? new[] { TownHousesP1(), TallBlockP1(), ShopP1(), OverpassP1(), CrateStackP1(), BrokenSpanP1() }
            : new[] { Tenement(), GlassTower(), TransitDeck(), Substation(), ContainerYard(st.Voxel), Billboard(st.Voxel) };

        // One authored height per building, the same on every board (the label reads it, not the voxel-snapped top).
        static Subject Bld(string id, string name, Faction f, float height) => new Subject { Id = id, Name = name, Kind = SubjectKind.Building, Faction = f, Nominal = height };

        public static Subject TimO()
        {
            var s = new Subject { Id = "tim-o", Name = "Tim-o", Kind = SubjectKind.Hero, Faction = Faction.Crew, Line = "The crew's mech: salvaged, round, one eye" };
            var b = new Parts(s.Parts, MechScale, MechScale);
            // legs (feet first, so the shins sit on them)
            for (int side = -1; side <= 1; side += 2)
            {
                float x = .2f * side;
                b.Box(new Vector3(x, .045f, .04f), new Vector3(.27f, .09f, .36f), Salmon, default, 0, PartFlags.Trim);
                b.PaintBox(new Vector3(x, .045f, .2f), new Vector3(.3f, .1f, .08f), Sage, default);                // toe cap
                b.Cone(new Vector3(x, .26f, 0), new Vector3(.27f, .36f, .28f), .78f, Salmon);           // shin, flared at the foot
                b.PaintBox(new Vector3(x, .1f, 0), new Vector3(.3f, .06f, .3f), Sage, default);                   // sage band over the foot
                b.Ball(new Vector3(x, .43f, .07f), new Vector3(.2f, .19f, .15f), Sage, default, 0, PartFlags.Trim);   // knee pad
                b.Ball(new Vector3(x + .02f * side, .43f, .15f), new Vector3(.07f, .07f, .03f), Cream, default, 0, PartFlags.None, 0, .05f);
                b.Box(new Vector3(x, .58f, 0), new Vector3(.2f, .26f, .22f), Salmon);                    // thigh
                b.Ball(new Vector3(.16f * side, .7f, 0), new Vector3(.13f, .13f, .13f), Cream);          // hip
            }
            // pelvis and waist ring
            b.Ball(new Vector3(0, .79f, 0), new Vector3(.5f, .3f, .4f), Salmon);
            b.PaintBox(new Vector3(0, .76f, .17f), new Vector3(.22f, .14f, .1f), Sage, default);
            b.Cyl(new Vector3(0, .91f, 0), new Vector3(.44f, .08f, .38f), Sage, default, 0, PartFlags.Trim);
            // torso: round salmon ball with the sage swoosh over the top, the sage chin plate and the eye socket
            b.Ball(new Vector3(0, 1.17f, 0), new Vector3(.68f, .62f, .62f), Salmon, default, 0, PartFlags.Trim);
            b.PaintBox(new Vector3(.02f, 1.38f, -.02f), new Vector3(.9f, .1f, .9f), Sage, new Vector3(0, 0, -24));
            b.PaintBox(new Vector3(0, 1.0f, .2f), new Vector3(.44f, .15f, .3f), Sage, default);
            b.PaintBall(new Vector3(0, 1.28f, .27f), new Vector3(.21f, .2f, .2f), Sage);
            // the eye: cream ring, dark lens, a white glint
            b.Cyl(new Vector3(0, 1.28f, .29f), new Vector3(.17f, .06f, .17f), Cream, new Vector3(90, 0, 0), 0, PartFlags.None, 0, .05f);
            b.Ball(new Vector3(0, 1.28f, .315f), new Vector3(.12f, .12f, .06f), Lens, default, 0, PartFlags.None, 0, .05f);
            b.Box(new Vector3(.025f, 1.3f, .345f), new Vector3(.03f, .03f, .02f), 0xFFFFFF, default, 60, PartFlags.None, 0, .05f);
            // at 0.1 m: a round cream ring that glows softly around a 2 x 2 dark lens
            b.Cyl(new Vector3(0, 1.3f, .27f), new Vector3(.4f, .14f, .4f), Cream, new Vector3(90, 0, 0), 30, PartFlags.None, .1f, .1f);
            b.Box(new Vector3(0, 1.3f, .33f), new Vector3(.19f, .19f, .14f), Lens, default, 0, PartFlags.None, .1f, .1f);
            // small vents
            b.PaintBox(new Vector3(-.17f, 1.42f, .2f), new Vector3(.08f, .05f, .1f), GunDark, default, 0, PartFlags.None, 0, .05f);
            // reactor pack: back plate and two tall cylinders with round lights on top
            b.Box(new Vector3(0, 1.18f, -.3f), new Vector3(.5f, .46f, .18f), Salmon, default, 0, PartFlags.Trim);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Cyl(new Vector3(.15f * side, 1.33f, -.37f), new Vector3(.18f, .52f, .18f), Salmon, default, 0, PartFlags.Trim);
                b.Cyl(new Vector3(.15f * side, 1.61f, -.37f), new Vector3(.18f, .05f, .18f), Cream, default, 18);
                b.Cyl(new Vector3(.15f * side, 1.04f, -.37f), new Vector3(.12f, .06f, .12f), GunGrey);
            }
            // shoulders and upper arms
            for (int side = -1; side <= 1; side += 2)
            {
                b.Ball(new Vector3(.35f * side, 1.24f, 0), new Vector3(.16f, .16f, .16f), Cream);
                b.Ball(new Vector3(.43f * side, 1.3f, 0), new Vector3(.25f, .2f, .32f), Sage, default, 0, PartFlags.Trim);
                b.Cyl(new Vector3(.45f * side, 1.1f, 0), new Vector3(.11f, .26f, .11f), Cream);
                b.Ball(new Vector3(.46f * side, .97f, .01f), new Vector3(.13f, .13f, .13f), GunGrey);
            }
            // right arm (+X, the viewer's left in the canon frame): forearm and minigun
            b.Box(new Vector3(.47f, .8f, .04f), new Vector3(.23f, .32f, .27f), Salmon, new Vector3(-10, 0, 0), 0, PartFlags.Trim);
            b.PaintBox(new Vector3(.47f, .74f, .05f), new Vector3(.25f, .14f, .29f), Sage, new Vector3(-10, 0, 0));
            b.Cyl(new Vector3(.47f, .6f, .08f), new Vector3(.16f, .1f, .16f), GunGrey, new Vector3(-10, 0, 0));
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120 * Mathf.Deg2Rad;
                b.Cyl(new Vector3(.47f + Mathf.Cos(a) * .035f, .5f, .1f + Mathf.Sin(a) * .035f), new Vector3(.045f, .18f, .045f), GunDark, new Vector3(-10, 0, 0), 0, PartFlags.None, 0, .05f);
            }
            b.Cyl(new Vector3(.47f, .5f, .1f), new Vector3(.12f, .18f, .12f), GunDark, new Vector3(-10, 0, 0), 0, PartFlags.None, .1f);
            // left arm (-X, the viewer's right): forearm, piston and the pile-bunker spike
            b.Box(new Vector3(-.48f, .82f, .06f), new Vector3(.23f, .34f, .3f), Salmon, new Vector3(-16, 0, 0), 0, PartFlags.Trim);
            b.PaintBox(new Vector3(-.6f, .82f, .06f), new Vector3(.04f, .22f, .22f), Sage, new Vector3(-16, 0, 0));
            b.Cyl(new Vector3(-.48f, .62f, .12f), new Vector3(.13f, .16f, .13f), GunGrey, new Vector3(-16, 0, 0));
            b.Cone(new Vector3(-.48f, .45f, .17f), new Vector3(.11f, .24f, .11f), .1f, Spike, new Vector3(180 - 16, 0, 0));
            // crew tags (Grime Micro only)
            b.PaintBox(new Vector3(-.2f, .28f, .14f), new Vector3(.12f, .04f, .03f), StyleFx.Pink, new Vector3(0, 0, 12), 0, PartFlags.Tag);
            b.PaintBox(new Vector3(-.21f, .22f, .14f), new Vector3(.06f, .04f, .03f), StyleFx.Pink, new Vector3(0, 0, -20), 0, PartFlags.Tag);
            b.PaintBox(new Vector3(.12f, 1.25f, -.39f), new Vector3(.14f, .04f, .03f), StyleFx.Cyan, new Vector3(0, 0, 30), 0, PartFlags.Tag);
            OnlyFine(b, .1f);
            TimOCoarse(b);
            return s;
        }

        // Keeps every part so far to voxel sizes up to max (a voxel size on the 1.6 m mech); the hand-placed coarse
        // version takes over above it.
        static void OnlyFine(Parts b, float max)
        {
            max *= b.VoxScale;
            var parts = b.List;
            parts.RemoveAll(p => p.MinVoxel > max);   // coarse stand-ins in the fine list give way to the hand-placed version
            for (int i = 0; i < parts.Count; i++)
            {
                var p = parts[i];
                if (p.MaxVoxel <= 0 || p.MaxVoxel > max) p.MaxVoxel = max;
                parts[i] = p;
            }
        }

        // A box over whole board-A cells (1.25 m): x cell k is centred at 0.625 + 1.25k (so odd widths centre on
        // x = 0.625), y cell j spans 1.25j to 1.25j + 1.25, z cell like x. Used only at board A's voxel size.
        static void Cells(Parts b, int k0, int k1, int j0, int j1, int z0, int z1, uint rgb, Mode mode = Mode.Add, byte glow = 0, PartFlags f = PartFlags.None)
        {
            const float c = CellA;
            var center = new Vector3((k0 + k1 + 1) * .5f * c, (j0 + j1 + 1) * .5f * c, (z0 + z1 + 1) * .5f * c);
            var size = new Vector3((k1 - k0 + 1) * c * .98f, (j1 - j0 + 1) * c * .98f, (z1 - z0 + 1) * c * .98f);
            b.Raw(Shape.Box, mode, center, size, rgb, Quaternion.identity, glow, f, 0, c, 0);
        }

        // Tim-o at 8 voxels tall, placed by hand: the same parts and colours, read at street-block scale.
        static void TimOCoarse(Parts b)
        {
            for (int k = -1; k <= 1; k += 2)
            {
                Cells(b, k, k, 0, 0, -1, 1, Salmon, Mode.Add, 0, PartFlags.Trim);       // feet
                Cells(b, k, k, 0, 0, 1, 1, Sage, Mode.Paint);                            // toe caps
                Cells(b, k, k, 1, 2, -1, 0, Salmon);                                     // shins
                Cells(b, k, k, 2, 2, 1, 1, Sage, Mode.Add, 0, PartFlags.Trim);          // knee pads
            }
            Cells(b, -1, 1, 3, 3, -1, 0, Salmon);                                        // pelvis
            Cells(b, -1, 1, 4, 4, -1, 1, Sage, Mode.Add, 0, PartFlags.Trim);            // waist ring
            Cells(b, -2, 2, 5, 6, -1, 1, Salmon, Mode.Add, 0, PartFlags.Trim);          // torso
            Cells(b, -1, 1, 7, 7, -1, 1, Sage, Mode.Add, 0, PartFlags.Trim);            // sage cap over the top
            Cells(b, 1, 2, 6, 6, 1, 1, Sage, Mode.Paint);                                // swoosh beside the eye
            Cells(b, 0, 0, 6, 6, 1, 1, Lens, Mode.Paint);                                // the eye
            // arms end at row 3, clear of the legs; the weapons point forward so their sides read
            for (int k = -3; k <= 3; k += 6)
            {
                Cells(b, k, k, 6, 6, -1, 0, Sage, Mode.Add, 0, PartFlags.Trim);         // shoulder pads
                Cells(b, k, k, 5, 5, 0, 0, Cream);                                       // upper arms
                Cells(b, k, k, 4, 4, -1, 1, Salmon, Mode.Add, 0, PartFlags.Trim);       // forearms
                Cells(b, k, k, 3, 3, 0, 1, Sage);                                        // sage cuffs
            }
            Cells(b, 3, 3, 3, 3, 2, 3, GunDark);                                         // minigun barrels, forward (right arm, +X)
            Cells(b, -3, -3, 3, 3, 2, 2, GunGrey);                                       // pile-bunker piston (left arm, -X)
            Cells(b, -3, -3, 3, 3, 3, 3, Spike);                                         // and its spike tip, forward
            Cells(b, -1, -1, 4, 6, -2, -2, Salmon, Mode.Add, 0, PartFlags.Trim);        // reactor pack cylinders
            Cells(b, 1, 1, 4, 6, -2, -2, Salmon, Mode.Add, 0, PartFlags.Trim);
            Cells(b, 0, 0, 4, 5, -2, -2, Salmon);
            Cells(b, -1, -1, 7, 7, -2, -2, Cream, Mode.Add, 18);                         // round lights on top
            Cells(b, 1, 1, 7, 7, -2, -2, Cream, Mode.Add, 18);
        }

        // ---- enemies for boards A, B and C (the Hardlight recasts), authored in sim units ----
        // Each is sized so its height against the 10 m mech matches Tune.cs against the 1.6 m mech: bot 1.05, loader 1.3,
        // sniper 1.0, Scuttler 0.55, Bulwark 1.4 sim metres. k shrinks a model that was drawn too tall.

        static Parts EnemyParts(Subject s, float k) => new Parts(s.Parts, MechScale * k, MechScale);

        public static Subject RiotDrone()
        {
            var s = new Subject { Id = "riot-drone", Name = "Patrol bot", Recast = "Riot drone", Kind = SubjectKind.Enemy, Faction = Faction.Government,
                Sub = "GDD: Patrol bot", Line = "Hover quad,\norange lamp eye" };
            var b = EnemyParts(s, 1.05f / 1.33f);
            b.Box(new Vector3(0, 1.15f, 0), new Vector3(.5f, .24f, .62f), Navy, default, 0, PartFlags.Trim);
            b.PaintBox(new Vector3(0, 1.22f, 0), new Vector3(.52f, .16f, .66f), PoliceWhite);
            b.Ball(new Vector3(0, 1.14f, .32f), new Vector3(.2f, .14f, .1f), Lamp, default, 120);
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? -1 : 1, sz = (i & 2) == 0 ? -1 : 1;
                b.Rod(new Vector3(.18f * sx, 1.2f, .2f * sz), new Vector3(.44f * sx, 1.24f, .46f * sz), .06f, Steel, 0, PartFlags.Accent);
                b.Cyl(new Vector3(.44f * sx, 1.27f, .46f * sz), new Vector3(.36f, .03f, .36f), GovDark, default, 0, PartFlags.Trim);
                b.Cyl(new Vector3(.44f * sx, 1.3f, .46f * sz), new Vector3(.08f, .06f, .08f), Steel);
            }
            b.Ball(new Vector3(0, .98f, .1f), new Vector3(.2f, .18f, .2f), Steel);
            b.Cyl(new Vector3(0, .98f, .27f), new Vector3(.08f, .2f, .08f), GovDark, new Vector3(90, 0, 0));
            b.Ball(new Vector3(0, .98f, .38f), new Vector3(.07f, .07f, .07f), Lamp, default, 110);
            OnlyFine(b, .1f);
            RiotDroneCoarse(b);
            return s;
        }

        static void WalkerLegs(Parts b, float hx, float hz, float hipY)
        {
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? -1 : 1, sz = (i & 2) == 0 ? -1 : 1;
                var hip = new Vector3(hx * sx, hipY, hz * sz);
                var knee = new Vector3((hx + .22f) * sx, hipY - .25f, (hz + .08f) * sz);
                var foot = new Vector3((hx + .2f) * sx, .1f, (hz + .1f) * sz);
                b.Ball(hip, new Vector3(.2f, .2f, .2f), Steel);
                b.Rod(hip, knee, .15f, GovDark);
                b.Ball(knee, new Vector3(.17f, .17f, .17f), Steel);
                b.Rod(knee, foot, .17f, Steel, 0, PartFlags.Accent);
                b.Box(foot - new Vector3(0, .05f, 0), new Vector3(.3f, .1f, .34f), GovDark);
            }
        }

        public static Subject PoliceWalker()
        {
            var s = new Subject { Id = "police-walker", Name = "Heavy loader", Recast = "Police walker", Kind = SubjectKind.Enemy, Faction = Faction.Government,
                Sub = "GDD: Heavy loader", Line = "Armoured van\non legs, ram plow" };
            var b = EnemyParts(s, 1.3f / 1.895f);
            WalkerLegs(b, .38f, .5f, .85f);
            b.Box(new Vector3(0, 1.25f, -.05f), new Vector3(1.0f, .78f, 1.5f), Navy, default, 0, PartFlags.Trim);
            b.Box(new Vector3(0, 1.72f, -.25f), new Vector3(.86f, .18f, .9f), Navy, default, 0, PartFlags.Trim);
            b.PaintBox(new Vector3(0, 1.2f, -.05f), new Vector3(1.04f, .16f, 1.3f), PoliceWhite, default, 0, PartFlags.Accent);
            b.Box(new Vector3(0, 1.45f, .71f), new Vector3(.82f, .26f, .1f), 0x1C2A3A, default, 0, PartFlags.Glass);
            b.Box(new Vector3(-.17f, 1.85f, -.1f), new Vector3(.3f, .09f, .18f), Lamp, default, 120);
            b.Box(new Vector3(.17f, 1.85f, -.1f), new Vector3(.3f, .09f, .18f), Red, default, 120);
            // ram plow
            b.Box(new Vector3(0, .95f, .85f), new Vector3(1.25f, .52f, .14f), Steel, new Vector3(22, 0, 0), 0, PartFlags.Trim);
            for (int i = -2; i <= 2; i++)
                b.PaintBox(new Vector3(i * .24f, .95f, .92f), new Vector3(.09f, .6f, .1f), Hazard, new Vector3(22, 0, 35));
            b.Rod(new Vector3(-.35f, 1.0f, .55f), new Vector3(-.35f, 1.0f, .8f), .1f, GovDark);
            b.Rod(new Vector3(.35f, 1.0f, .55f), new Vector3(.35f, 1.0f, .8f), .1f, GovDark);
            OnlyFine(b, .1f);
            PoliceWalkerCoarse(b);
            return s;
        }

        // The roof perch is 2 sim metres up (12.5 m): about two mechs, so the sniper reads as a roof-edge unit and
        // still fits the game-camera inset.
        public const float PerchHeight = 2f * MechScale;

        public static Subject RooftopSniper()
        {
            var s = new Subject { Id = "rooftop-sniper", Name = "Bounty sniper", Recast = "Rooftop sniper", Kind = SubjectKind.Enemy, Faction = Faction.Government, Perch = PerchHeight,
                Sub = "GDD: Bounty sniper", Line = "Hops roofs; red\nbeam tells shot" };
            var b = EnemyParts(s, 1.0f / 1.02f);
            // two reverse-jointed hopping legs
            for (int side = -1; side <= 1; side += 2)
            {
                var hip = new Vector3(.2f * side, .58f, -.08f);
                var knee = new Vector3(.24f * side, .36f, .16f);
                var ankle = new Vector3(.22f * side, .14f, -.14f);
                b.Ball(hip, new Vector3(.14f, .14f, .14f), Steel);
                b.Rod(hip, knee, .08f, GovDark);
                b.Rod(knee, ankle, .07f, Steel, 0, PartFlags.Accent);
                b.Rod(ankle, new Vector3(.22f * side, .04f, .08f), .06f, GovDark);
                b.Box(new Vector3(.22f * side, .03f, .06f), new Vector3(.14f, .06f, .3f), GovDark);
            }
            // a crouched white-and-navy body with a scope head
            b.Box(new Vector3(0, .72f, 0), new Vector3(.5f, .3f, .66f), PoliceWhite, default, 0, PartFlags.Trim);
            b.PaintBox(new Vector3(0, .62f, 0), new Vector3(.54f, .12f, .7f), Navy);
            b.Box(new Vector3(0, .94f, .1f), new Vector3(.2f, .16f, .32f), GovDark, default, 0, PartFlags.Trim);
            b.Ball(new Vector3(0, .94f, .28f), new Vector3(.08f, .08f, .05f), Red, default, 127);
            // the long barrel and the tell beam, angled down at a target below the roof
            b.Rod(new Vector3(0, .74f, .33f), new Vector3(0, .74f, 1.5f), .07f, Steel);
            b.Box(new Vector3(0, .74f, 1.53f), new Vector3(.12f, .12f, .1f), GovDark);
            b.Rod(new Vector3(0, .72f, 1.6f), new Vector3(0, -.4f, 2.9f), .03f, Red, 127, PartFlags.Holo);
            OnlyFine(b, .1f);
            RooftopSniperCoarse(b);
            return s;
        }

        // The roof edge the sniper stands on: scenery (map voxels in the game), not part of the enemy. Real metres.
        public static Subject Roof(BoardStyle st, float height, bool compact = false)
        {
            var s = new Subject { Id = "roof-" + st.Letter + (compact ? "-c" : ""), Name = "Roof", Kind = SubjectKind.Building, Faction = Faction.Neutral };
            int h = Mathf.RoundToInt(height);
            if (st.Proto)
            {
                var p = new Parts(s.Parts);
                int x0 = compact ? -4 : -6, x1 = compact ? 3 : 5, z0 = compact ? -6 : -11;
                Slab(p, x0, x1, 0, h - 2, z0, 1, P1.Concrete);
                Slab(p, x0, x1, h - 1, h - 1, z0, 1, P1.Steel);
                return s;
            }
            var b = new Parts(s.Parts);
            float w = compact ? 10f : 16.25f, d = compact ? 6.5f : 15f;
            b.Box(new Vector3(0, height * .5f, 1.25f - d * .5f), new Vector3(w, height, d), 0x4A4D55, default, 0, PartFlags.Trim);
            b.Box(new Vector3(0, height - .3f, 1.25f - d * .5f), new Vector3(w + .65f, .6f, d + .6f), Concrete);
            for (int i = -1; i <= 1; i++) b.PaintBox(new Vector3(i * (w / 3.25f), height * .5f, 1.2f), new Vector3(3f, Mathf.Min(4.4f, height * .6f), .6f), 0x1A1E24, default, 0, PartFlags.Glass);
            return s;
        }

        public static Subject TickDrone()
        {
            var s = new Subject { Id = "tick-drone", Name = "Scuttler", Recast = "Tick drones", Kind = SubjectKind.Enemy, Faction = Faction.Government, InsetCount = 4,
                Sub = "GDD: Scuttler", Line = "Fast bombs,\npacks of 4" };
            var b = EnemyParts(s, .55f / .6f);
            var lean = new Vector3(14, 0, 0);   // nose down, running
            // low, splayed legs
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? -1 : 1, sz = (i & 2) == 0 ? -1 : 1;
                var hip = new Vector3(.2f * sx, .26f, .16f * sz);
                var knee = new Vector3(.44f * sx, .34f, .32f * sz);
                var foot = new Vector3(.58f * sx, .02f, (sz > 0 ? .5f : .3f) * sz);
                b.Rod(hip, knee, .06f, Steel);
                b.Rod(knee, foot, .06f, GovDark, 0, PartFlags.Accent);
            }
            // a round hazard-striped bomb body with a red cap and one strong strobe
            b.Ball(new Vector3(0, .3f, 0), new Vector3(.62f, .38f, .66f), Hazard, lean, 0, PartFlags.Trim | PartFlags.Accent);
            for (int k = -1; k <= 1; k += 2) b.PaintBox(new Vector3(0, .3f, k * .13f), new Vector3(.7f, .5f, .07f), GovDark, lean);
            b.PaintBall(new Vector3(0, .46f, -.02f), new Vector3(.34f, .14f, .34f), Red);
            b.Ball(new Vector3(0, .53f, -.02f), new Vector3(.16f, .14f, .16f), Red, default, 127);
            b.Ball(new Vector3(0, .26f, .33f), new Vector3(.1f, .07f, .05f), Lamp, default, 110);
            // speed cues: three streaks and a puff of street dust behind it
            for (int i = -1; i <= 1; i++)
                b.Box(new Vector3(i * .16f, .3f + (i == 0 ? .1f : 0), -.78f - Mathf.Abs(i) * .12f), new Vector3(.03f, .03f, .5f - Mathf.Abs(i) * .15f), 0xC9D2DC, default, 30);
            b.Ball(new Vector3(.1f, .06f, -.62f), new Vector3(.18f, .1f, .16f), 0x77746E);
            b.Ball(new Vector3(-.14f, .05f, -.82f), new Vector3(.13f, .08f, .12f), 0x77746E);
            OnlyFine(b, .1f);
            TickDroneCoarse(b);
            return s;
        }

        public static Subject RiotShieldWalker()
        {
            var s = new Subject { Id = "riot-shield-walker", Name = "Bulwark", Recast = "Riot-shield walker", Kind = SubjectKind.Enemy, Faction = Faction.Government,
                Sub = "GDD: Bulwark", Line = "Shields its front;\nopen back", TwoUp = true };
            var b = EnemyParts(s, 1.4f / 1.73f);
            WalkerLegs(b, .32f, .36f, .75f);
            b.Box(new Vector3(0, 1.08f, -.15f), new Vector3(.86f, .66f, 1.0f), Navy, default, 0, PartFlags.Trim);
            b.PaintBox(new Vector3(0, 1.05f, -.15f), new Vector3(.9f, .12f, .9f), PoliceWhite, default, 0, PartFlags.Accent);
            b.Box(new Vector3(0, 1.5f, -.05f), new Vector3(.4f, .2f, .34f), GovDark, default, 0, PartFlags.Trim);
            b.Box(new Vector3(0, 1.5f, .13f), new Vector3(.3f, .06f, .04f), Lamp, default, 120);
            // the open back: an exposed glowing power core behind a broken frame
            b.Box(new Vector3(0, 1.08f, -.68f), new Vector3(.62f, .5f, .08f), GovDark, default, 0, PartFlags.Trim);
            b.Ball(new Vector3(0, 1.08f, -.67f), new Vector3(.36f, .3f, .14f), Lamp, default, 110);
            b.Rod(new Vector3(-.2f, .9f, -.7f), new Vector3(-.3f, .7f, -.62f), .05f, Red, 60);
            b.Rod(new Vector3(.2f, .9f, -.7f), new Vector3(.32f, .74f, -.6f), .05f, Red, 60);
            b.Rod(new Vector3(-.4f, 1.1f, .2f), new Vector3(-.4f, 1.1f, .62f), .1f, Steel);
            b.Rod(new Vector3(.4f, 1.1f, .2f), new Vector3(.4f, 1.1f, .62f), .1f, Steel);
            // the riot slab: a dark frame, a pale face and POLICE across it (one font pixel is one 0.31 m voxel, so the word shows on board B)
            b.Box(new Vector3(0, .98f, .7f), new Vector3(1.7f, 1.5f, .1f), GovDark, default, 0, PartFlags.Trim);
            b.Box(new Vector3(0, .98f, .77f), new Vector3(1.54f, 1.34f, .06f), 0x9FB2C8, default, 0, PartFlags.Holo);
            b.Box(new Vector3(0, 1.38f, .8f), new Vector3(1.54f, .26f, .04f), Navy, default, 0, PartFlags.Holo, .1f);   // coarse styles: a band where the word goes
            Text(b, "POLICE", new Vector3(0, 1.38f, .82f), .3125f, Navy, PartFlags.Holo);
            b.Box(new Vector3(0, .62f, .82f), new Vector3(1.54f, .08f, .04f), Lamp, default, 60, PartFlags.Holo);
            OnlyFine(b, .1f);
            RiotShieldWalkerCoarse(b);
            return s;
        }

        // ---- the same enemies at board A's voxel (1.25 m), placed cell by cell: 5, 6, 5, 3 and 7 voxels tall ----

        static void RiotDroneCoarse(Parts b)
        {
            Cells(b, -1, 1, 3, 3, -1, 1, Navy, Mode.Add, 0, PartFlags.Trim);
            Cells(b, -1, 1, 4, 4, -1, 0, PoliceWhite);
            Cells(b, 0, 0, 3, 3, 2, 2, Lamp, Mode.Add, 120);                  // lamp eye
            for (int i = 0; i < 4; i++)
            {
                int k = (i & 1) == 0 ? -2 : 2, z = (i & 2) == 0 ? -2 : 2;
                Cells(b, k, k, 4, 4, z, z, GovDark, Mode.Add, 0, PartFlags.Trim);   // rotors on the corners
            }
            Cells(b, 0, 0, 2, 2, 0, 0, Steel);                                  // orb gun
            Cells(b, 0, 0, 2, 2, 1, 1, Lamp, Mode.Add, 110);
        }

        static void PoliceWalkerCoarse(Parts b)
        {
            for (int i = 0; i < 4; i++)
            {
                int k = (i & 1) == 0 ? -2 : 2, z = (i & 2) == 0 ? -2 : 2;
                Cells(b, k, k, 1, 1, z, z, Steel, Mode.Add, 0, PartFlags.Trim);
                Cells(b, k, k, 0, 0, z, z + 1, GovDark);
            }
            Cells(b, -2, 2, 2, 4, -3, 3, Navy, Mode.Add, 0, PartFlags.Trim);    // the van
            Cells(b, -2, 2, 3, 3, -3, 2, PoliceWhite, Mode.Paint, 0, PartFlags.Accent);
            Cells(b, -1, 1, 4, 4, 3, 3, 0x1C2A3A, Mode.Paint, 0, PartFlags.Glass);
            Cells(b, -1, -1, 5, 5, -1, 0, Lamp, Mode.Add, 120);                 // light bar
            Cells(b, 1, 1, 5, 5, -1, 0, Red, Mode.Add, 120);
            Cells(b, -3, 3, 1, 3, 4, 4, Steel, Mode.Add, 0, PartFlags.Trim);    // ram plow
            for (int k = -3; k <= 3; k += 2) Cells(b, k, k, 1, 3, 4, 4, Hazard, Mode.Paint);
        }

        static void RooftopSniperCoarse(Parts b)
        {
            Cells(b, -1, -1, 0, 1, -1, 0, Steel, Mode.Add, 0, PartFlags.Accent);      // hopping legs
            Cells(b, 1, 1, 0, 1, -1, 0, Steel, Mode.Add, 0, PartFlags.Accent);
            Cells(b, -1, 1, 2, 2, -1, 1, Navy, Mode.Add, 0, PartFlags.Trim);           // body
            Cells(b, -1, 1, 3, 3, -1, 0, PoliceWhite);
            Cells(b, 0, 0, 4, 4, -1, 0, GovDark, Mode.Add, 0, PartFlags.Trim);        // scope head
            Cells(b, 0, 0, 4, 4, 1, 1, Red, Mode.Add, 127);                             // scope lens
            Cells(b, 0, 0, 3, 3, 1, 6, Steel);                                          // long barrel
            Cells(b, 0, 0, 3, 3, 7, 7, Red, Mode.Add, 127, PartFlags.Holo);            // the tell beam, falling away
            Cells(b, 0, 0, 2, 2, 8, 9, Red, Mode.Add, 127, PartFlags.Holo);
            Cells(b, 0, 0, 1, 1, 10, 11, Red, Mode.Add, 127, PartFlags.Holo);
            Cells(b, 0, 0, 0, 0, 12, 13, Red, Mode.Add, 127, PartFlags.Holo);
        }

        static void TickDroneCoarse(Parts b)
        {
            Cells(b, -1, 1, 1, 1, -1, 1, Hazard, Mode.Add, 0, PartFlags.Trim | PartFlags.Accent);   // the bomb
            Cells(b, -1, 1, 1, 1, 0, 0, GovDark, Mode.Paint);                                       // stripe
            Cells(b, 0, 0, 2, 2, 0, 0, Red, Mode.Add, 127);                                          // the strobe
            Cells(b, 0, 0, 1, 1, 2, 2, Lamp, Mode.Add, 90);                                          // front sensor
            Cells(b, -2, -2, 0, 0, -1, -1, Steel); Cells(b, 2, 2, 0, 0, -1, -1, Steel);              // splayed legs
            Cells(b, -2, -2, 0, 0, 2, 2, Steel); Cells(b, 2, 2, 0, 0, 2, 2, Steel);
            Cells(b, -1, -1, 1, 1, -3, -3, 0xC9D2DC, Mode.Add, 30);                                  // speed streaks
            Cells(b, 1, 1, 1, 1, -4, -4, 0xC9D2DC, Mode.Add, 30);
        }

        static void RiotShieldWalkerCoarse(Parts b)
        {
            for (int i = 0; i < 4; i++)
            {
                int k = (i & 1) == 0 ? -2 : 2, z = (i & 2) == 0 ? -3 : -1;
                Cells(b, k, k, 0, 2, z, z, Steel, Mode.Add, 0, PartFlags.Trim);
            }
            Cells(b, -2, 2, 3, 5, -3, 0, Navy, Mode.Add, 0, PartFlags.Trim);
            Cells(b, -2, 2, 4, 4, -3, 0, PoliceWhite, Mode.Paint, 0, PartFlags.Accent);
            Cells(b, -1, 1, 6, 6, -2, -1, GovDark, Mode.Add, 0, PartFlags.Trim);
            Cells(b, 0, 0, 6, 6, 0, 0, Lamp, Mode.Add, 120);
            Cells(b, -3, 3, 1, 6, 2, 2, GovDark, Mode.Add, 0, PartFlags.Trim);    // the riot slab
            Cells(b, -2, 2, 2, 5, 2, 2, PoliceWhite, Mode.Paint);                  // police white, not the crew's sage
            Cells(b, -2, -2, 4, 4, 1, 1, Steel); Cells(b, 2, 2, 4, 4, 1, 1, Steel);   // arms to the slab
            Cells(b, -1, 1, 3, 5, -4, -4, GovDark, Mode.Add, 0, PartFlags.Trim);      // open back: the exposed core
            Cells(b, 0, 0, 4, 4, -4, -4, Lamp, Mode.Add, 110);
            Cells(b, -2, 2, 5, 5, 2, 2, Navy, Mode.Paint);                         // band where POLICE goes at finer sizes
            Cells(b, -2, 2, 2, 2, 2, 2, Lamp, Mode.Paint, 60);
        }

        // Writes text centred on c (sim units, scaled with the model) on a face looking +Z, in Add mode so it stands
        // proud of the face. px is the real size of one font pixel, in metres.
        static void Text(Parts b, string text, Vector3 c, float px, uint rgb, PartFlags f, byte glow = 0, Vector3? normal = null, bool real = false)
        {
            var n = normal ?? Vector3.forward;
            var right = Vector3.Cross(n, Vector3.up).normalized;   // the viewer's right, facing the text: -X on a +Z face
            float w = VoxelFont.Width(text, px);
            var centre = real ? c : c * b.Scale;
            var origin = centre - right * (w * .5f) + Vector3.up * (2.5f * px);
            var tmp = new List<Part>();
            VoxelFont.Write(tmp, text, origin, right, Vector3.down, n, px, px, rgb, glow, Mode.Add, f);
            b.List.AddRange(tmp);
        }

        // ---- buildings for boards A, B and C, in real metres: floors 3.5 m, a 10 m mech beside each ----

        const float Floor = 3.5f;


        public static Subject Tenement()
        {
            var s = Bld("tenement", "Tenement block", Faction.Crew, 32);
            var b = new Parts(s.Parts);
            const float W = 18, D = 12, GroundFloor = 4;
            float H = GroundFloor + 8 * Floor;   // nine floors, 32 m
            b.Box(new Vector3(0, H / 2, 0), new Vector3(W, H, D), Brick, default, 0, PartFlags.Trim);
            b.Box(new Vector3(0, H + .4f, 0), new Vector3(W + 1.2f, .8f, D + 1.2f), Concrete, default, 0, PartFlags.Trim);
            b.PaintBox(new Vector3(0, 2.0f, D / 2 - .1f), new Vector3(16.4f, 3.2f, .5f), 0x1A1E24, default, 0, PartFlags.Glass);   // shop fronts
            b.Box(new Vector3(0, 4.1f, D / 2 + 1f), new Vector3(17.6f, .5f, 2f), Concrete);                                      // awning
            b.Box(new Vector3(4.8f, 3.4f, D / 2 + .2f), new Vector3(5f, .9f, .3f), StyleFx.Pink, default, 110, PartFlags.Holo);     // neon sign
            for (int floor = 1; floor <= 8; floor++)
            {
                float y = GroundFloor + (floor - 1) * Floor + 1.9f;
                for (int i = 0; i < 5; i++)
                {
                    float x = -7.2f + i * 3.6f;
                    bool on = (StyleFx.Hash(i, floor, 7) & 3) == 0 || (floor == 4 && i == 2);
                    b.PaintBox(new Vector3(x, y, D / 2 - .1f), new Vector3(2f, 2.1f, .5f), on ? Warm : 0x161A22u, default, (byte)(on ? 70 : 0), PartFlags.Glass);
                    b.Box(new Vector3(x, y - 1.25f, D / 2 + .2f), new Vector3(2.5f, .3f, .5f), Concrete);
                    if ((i + floor) % 2 == 0) b.Box(new Vector3(x + .9f, y - .8f, D / 2 + .6f), new Vector3(1.3f, .9f, 1f), 0xA8A9A6, default, 0, PartFlags.Trim);
                }
                for (int i = 0; i < 3; i++)
                {
                    float z = -3.6f + i * 3.6f;
                    bool on = (StyleFx.Hash(i, floor, 11) & 3) == 0;
                    b.PaintBox(new Vector3(W / 2 - .1f, y, z), new Vector3(.5f, 2.1f, 2f), on ? Warm : 0x161A22u, default, (byte)(on ? 70 : 0), PartFlags.Glass);
                }
                // fire escape on the right: a landing and rail at each floor
                float ly = GroundFloor + (floor - 1) * Floor + .3f;
                b.Box(new Vector3(W / 2 + .95f, ly, 0), new Vector3(1.9f, .25f, 8.4f), GunDark);
                b.Rod(new Vector3(W / 2 + 1.8f, ly, -4.1f), new Vector3(W / 2 + 1.8f, ly + 1.1f, -4.1f), .2f, GunDark);
                b.Rod(new Vector3(W / 2 + 1.8f, ly, 4.1f), new Vector3(W / 2 + 1.8f, ly + 1.1f, 4.1f), .2f, GunDark);
                b.Rod(new Vector3(W / 2 + 1.8f, ly + 1.1f, -4.1f), new Vector3(W / 2 + 1.8f, ly + 1.1f, 4.1f), .2f, GunDark);
            }
            b.PaintBox(new Vector3(W / 2 - .1f, 1.5f, 2f), new Vector3(.5f, 3f, 2.2f), 0x2A2F38);   // side door
            // water tank on legs
            for (int i = 0; i < 4; i++) b.Rod(new Vector3(2.4f + (i & 1) * 3f, H + .8f, -3f + (i >> 1) * 3f), new Vector3(2.4f + (i & 1) * 3f, H + 2.2f, -3f + (i >> 1) * 3f), .25f, GunDark);
            b.Cyl(new Vector3(3.9f, H + 3.8f, -1.5f), new Vector3(4.2f, 3.2f, 4.2f), 0x5A4636, default, 0, PartFlags.Trim);
            b.Cone(new Vector3(3.9f, H + 6.0f, -1.5f), new Vector3(4.4f, 1.4f, 4.4f), .1f, 0x3E3128);
            // tags at street level
            b.PaintBox(new Vector3(-7.2f, 2.2f, D / 2 + .05f), new Vector3(3.6f, 1.5f, .5f), StyleFx.Pink, new Vector3(0, 0, 8), 0, PartFlags.Tag);
            b.PaintBox(new Vector3(W / 2 + .05f, 2.4f, -3.4f), new Vector3(.5f, 1.8f, 3.6f), StyleFx.Cyan, new Vector3(10, 0, 0), 0, PartFlags.Tag);
            return s;
        }

        public static Subject GlassTower()
        {
            var s = Bld("glass-tower", "Glass tower", Faction.Government, 60);
            var b = new Parts(s.Parts);
            const float Podium = 8, Shaft = 14 * Floor, S = 15;   // a 49 m shaft of 14 floors on an 8 m podium
            b.Box(new Vector3(0, Podium / 2, 0), new Vector3(20, Podium, 20), 0x2C313A, default, 0, PartFlags.Trim);
            b.PaintBox(new Vector3(0, 3.5f, 10f), new Vector3(10f, 6.5f, .5f), 0x8FB4D6, default, 30, PartFlags.Glass);
            b.Box(new Vector3(0, Podium + Shaft / 2, 0), new Vector3(S, Shaft, S), Glass, default, 0, PartFlags.Glass | PartFlags.Trim);
            for (int f = 0; f <= 14; f++)
                b.PaintBox(new Vector3(0, Podium + f * Floor, 0), new Vector3(S + .1f, .5f, S + .1f), 0x58606E, default, 0, PartFlags.Accent);
            for (int i = -3; i <= 3; i++)
            {
                b.PaintBox(new Vector3(i * 2f, Podium + Shaft / 2, 0), new Vector3(.4f, Shaft, S + .1f), 0x58606E);
                b.PaintBox(new Vector3(0, Podium + Shaft / 2, i * 2f), new Vector3(S + .1f, Shaft, .4f), 0x58606E);
            }
            for (int k = 0; k < 40; k++)
            {
                uint h = StyleFx.Hash(k, 3, 9);
                float y = Podium + 1.5f + (h % 14) * Floor; float x = -5f + ((h >> 4) % 6) * 2f + 1f;
                bool side = ((h >> 8) & 1) == 0;
                if (side) b.PaintBox(new Vector3(x, y, S / 2), new Vector3(1.7f, 2.6f, .5f), 0xB9D7FF, default, 45);
                else b.PaintBox(new Vector3(S / 2, y, x), new Vector3(.5f, 2.6f, 1.7f), 0xB9D7FF, default, 45);
            }
            float top = Podium + Shaft;
            b.Box(new Vector3(0, top + 1f, 0), new Vector3(12.6f, 2f, 12.6f), 0x2C313A, default, 0, PartFlags.Trim);
            b.Rod(new Vector3(3.6f, top + 2f, 2.4f), new Vector3(3.6f, top + 3.4f, 2.4f), .4f, Steel);
            b.Ball(new Vector3(3.6f, top + 3.7f, 2.4f), new Vector3(.9f, .9f, .9f), Lamp, default, 127);
            // the ministry sign over the lobby
            b.Box(new Vector3(0, 8.7f, 10.2f), new Vector3(10f, 1.3f, .4f), Lamp, default, 90, PartFlags.Holo);
            return s;
        }

        public static Subject TransitDeck()
        {
            var s = Bld("transit-deck", "Transit deck", Faction.Government, 20);
            var b = new Parts(s.Parts);
            const float Clear = 12f;   // a mech walks under 12 m of clearance
            for (int i = -1; i <= 1; i++)
                for (int side = -1; side <= 1; side += 2)
                    b.Box(new Vector3(i * 13f, Clear / 2, 4.2f * side), new Vector3(1.8f, Clear, 1.8f), Concrete, default, 0, PartFlags.Trim);
            for (int i = -1; i <= 1; i++)
                b.Box(new Vector3(i * 13f, Clear + .6f, 0), new Vector3(2.6f, 1.2f, 12.6f), Concrete, default, 0, PartFlags.Trim);
            b.Box(new Vector3(0, Clear + 2f, 0), new Vector3(40f, 1.6f, 12f), 0x77746E, default, 0, PartFlags.Trim);
            b.PaintBox(new Vector3(0, Clear + 1.4f, 6f), new Vector3(40.1f, .4f, .4f), Lamp, default, 0, PartFlags.Accent);
            float deck = Clear + 2.8f;
            for (int side = -1; side <= 1; side += 2)
            {
                b.Rod(new Vector3(-19.6f, deck + 1.7f, 5.6f * side), new Vector3(19.6f, deck + 1.7f, 5.6f * side), .25f, Steel);
                for (int i = 0; i <= 16; i++) b.Rod(new Vector3(-19.6f + i * 2.45f, deck, 5.6f * side), new Vector3(-19.6f + i * 2.45f, deck + 1.7f, 5.6f * side), .2f, Steel);
            }
            // a tram car, 3.5 m tall and 16 m long
            float ty = deck + .4f + 1.75f;
            b.Box(new Vector3(1.5f, ty, 0), new Vector3(16f, 3.5f, 3.2f), PoliceWhite, default, 0, PartFlags.Trim);
            b.PaintBox(new Vector3(1.5f, ty + .6f, 0), new Vector3(16.1f, 1.3f, 3.3f), 0x1C2A3A, default, 0, PartFlags.Glass);
            b.PaintBox(new Vector3(1.5f, ty - 1.2f, 0), new Vector3(16.1f, .4f, 3.3f), Lamp, default, 0, PartFlags.Accent);
            b.Rod(new Vector3(1.5f, ty + 1.75f, 0), new Vector3(3.5f, ty + 3.2f, 0), .2f, GunDark);
            b.Box(new Vector3(-6f, Clear + .8f, 6.1f), new Vector3(1.2f, .5f, .5f), Lamp, default, 127);
            b.Box(new Vector3(6f, Clear + .8f, 6.1f), new Vector3(1.2f, .5f, .5f), Lamp, default, 127);
            b.PaintBox(new Vector3(-13f, 4.5f, 5.15f), new Vector3(2.4f, 3f, .4f), StyleFx.Pink, new Vector3(0, 0, -10), 0, PartFlags.Tag);
            return s;
        }

        // The substation, authored at 1.0 and drawn 1.5 times larger: the lattice tower is 8 m tall.
        public static Subject Substation()
        {
            var s = Bld("substation", "Substation", Faction.Government, 8);
            var b = new Parts(s.Parts, 1.5f);
            b.Box(new Vector3(0, .1f, 0), new Vector3(6.4f, .2f, 5.2f), Concrete, default, 0, PartFlags.Trim);
            for (int i = 0; i < 2; i++)
            {
                float x = -1.6f + i * 1.9f;
                b.Box(new Vector3(x, 1.0f, -.6f), new Vector3(1.4f, 1.6f, 1.2f), 0x4F5D55, default, 0, PartFlags.Trim);
                for (int f = -2; f <= 2; f++) b.Box(new Vector3(x + f * .26f, .95f, .05f), new Vector3(.08f, 1.3f, .14f), 0x3E4A43);
                for (int k = -1; k <= 1; k++)
                {
                    b.Cyl(new Vector3(x + k * .4f, 2.05f, -.6f), new Vector3(.14f, .5f, .14f), 0xC9C3B4);
                    b.Ball(new Vector3(x + k * .4f, 2.32f, -.6f), new Vector3(.12f, .08f, .12f), 0x8A6A3A);
                }
                b.PaintBox(new Vector3(x, 1.3f, 0), new Vector3(.4f, .3f, .1f), Hazard);
            }
            // lattice tower
            var tb = new Vector3(2.0f, 0, -1.2f);
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? -1 : 1, sz = (i & 2) == 0 ? -1 : 1;
                b.Rod(tb + new Vector3(.6f * sx, .2f, .6f * sz), tb + new Vector3(.2f * sx, 5.2f, .2f * sz), .08f, Steel);
            }
            for (int k = 0; k < 4; k++)
            {
                float y = 1.2f + k * 1.2f, w = .6f - (y - .2f) / 5 * .4f;
                b.Box(tb + new Vector3(0, y, w), new Vector3(2 * w, .06f, .06f), Steel);
                b.Box(tb + new Vector3(0, y, -w), new Vector3(2 * w, .06f, .06f), Steel);
                b.Box(tb + new Vector3(w, y, 0), new Vector3(.06f, .06f, 2 * w), Steel);
                b.Box(tb + new Vector3(-w, y, 0), new Vector3(.06f, .06f, 2 * w), Steel);
            }
            b.Box(tb + new Vector3(0, 4.6f, 0), new Vector3(2.4f, .1f, .1f), Steel);
            b.Ball(tb + new Vector3(0, 5.35f, 0), new Vector3(.22f, .22f, .22f), Lamp, default, 127);
            // control hut
            b.Box(new Vector3(-2.1f, 1.1f, 1.5f), new Vector3(1.6f, 2.0f, 1.4f), Concrete, default, 0, PartFlags.Trim);
            b.PaintBox(new Vector3(-2.1f, .9f, 2.2f), new Vector3(.6f, 1.4f, .1f), 0x2A2F38);
            b.Box(new Vector3(-2.1f, 1.95f, 2.25f), new Vector3(.3f, .12f, .1f), Lamp, default, 110);
            // fence
            for (int i = 0; i <= 6; i++)
            {
                float x = -3.1f + i * 1.033f;
                b.Rod(new Vector3(x, .2f, 2.5f), new Vector3(x, 1.8f, 2.5f), .05f, Steel);
            }
            b.Rod(new Vector3(-3.1f, 1.75f, 2.5f), new Vector3(3.1f, 1.75f, 2.5f), .05f, Steel);
            b.Rod(new Vector3(-3.1f, .55f, 2.5f), new Vector3(3.1f, .55f, 2.5f), .05f, Steel);
            for (int i = 0; i < 12; i++) b.Rod(new Vector3(-3.1f + i * .52f, .55f, 2.5f), new Vector3(-3.1f + i * .52f + .52f, 1.75f, 2.5f), .03f, 0x707680);
            b.PaintBox(new Vector3(1.5f, 1.1f, 2.5f), new Vector3(.9f, .4f, .2f), StyleFx.Cyan, default, 0, PartFlags.Tag);
            return s;
        }

        // A 40 ft container: 2.44 m wide, 2.6 m tall, 12.2 m long, with ribs at a pitch the voxel can show.
        static void Container(Parts b, Vector3 c, float yaw, uint rgb, float voxel)
        {
            var rot = new Vector3(0, yaw, 0);
            var q = Quaternion.Euler(rot);
            b.Box(c, new Vector3(2.44f, 2.6f, 12.2f), rgb, rot, 0, PartFlags.Trim);
            uint rib = StyleFx.Scale(rgb, .72f);
            float pitch = voxel <= .35f ? .6f : voxel <= .7f ? 1.25f : 2.5f;
            for (float z = -5.6f; z <= 5.7f; z += pitch)
                b.PaintBox(c + q * new Vector3(0, 0, z), new Vector3(2.5f, 2.3f, Mathf.Min(.3f, pitch * .4f)), rib, rot);
            b.PaintBox(c + q * new Vector3(0, 0, 6.1f), new Vector3(2.2f, 2.4f, .3f), rib, rot);
        }

        public static Subject ContainerYard(float voxel)
        {
            var s = Bld("container-yard", "Container yard", Faction.Neutral, 12);
            var b = new Parts(s.Parts);
            Container(b, new Vector3(-2.6f, 1.3f, 0), 0, 0x8A3F2C, voxel);
            Container(b, new Vector3(2.6f, 1.3f, 1.5f), 0, 0x2F6B6B, voxel);
            Container(b, new Vector3(0f, 3.9f, -.6f), 0, 0xB8932D, voxel);
            Container(b, new Vector3(13.5f, 1.3f, 3f), 90, 0x3A4A6A, voxel);
            // gantry crane over the stacks, 11 m to the beam
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? -8.5f : 8.5f, sz = (i & 2) == 0 ? -8f : 8f;
                b.Box(new Vector3(sx, 5.5f, sz), new Vector3(.9f, 11f, .9f), Hazard, default, 0, PartFlags.Trim);
            }
            b.Box(new Vector3(0, 11f, -8f), new Vector3(18.5f, 1f, 1f), Hazard, default, 0, PartFlags.Trim);
            b.Box(new Vector3(0, 11f, 8f), new Vector3(18.5f, 1f, 1f), Hazard, default, 0, PartFlags.Trim);
            b.Box(new Vector3(1.2f, 11f, 0), new Vector3(1.4f, 1f, 17f), Hazard, default, 0, PartFlags.Trim);
            b.Box(new Vector3(1.2f, 9.9f, .6f), new Vector3(2.2f, 1.4f, 2.2f), GunDark);
            b.Rod(new Vector3(1.2f, 9.2f, .6f), new Vector3(1.2f, 6.4f, .6f), .2f, GunDark);
            b.Box(new Vector3(-8.5f, 11.8f, -8f), new Vector3(.9f, .4f, .6f), Lamp, default, 127);
            b.PaintBox(new Vector3(-2.6f, 1.6f, 6.2f), new Vector3(2f, 1.2f, .3f), StyleFx.Pink, new Vector3(0, 0, 6), 0, PartFlags.Tag);
            return s;
        }

        // The ad word is sized to the voxel: "AD" on board A (one 1.25 m pixel per font pixel), ORDER on B and C
        // with 0.63 m pixels, plus the crew's kr0 tag (pink 0) where a tag can resolve (B and C).
        public static Subject Billboard(float voxel)
        {
            var s = Bld("billboard", "Billboard frame", Faction.Government, 18);
            var b = new Parts(s.Parts);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Box(new Vector3(5.5f * side, 6f, 0), new Vector3(.9f, 12f, .9f), Steel, default, 0, PartFlags.Trim);
                b.Box(new Vector3(5.5f * side, .5f, 0), new Vector3(2.4f, 1f, 2.4f), Concrete);
                b.Rod(new Vector3(5.5f * side, 3f, 0), new Vector3(3.2f * side, 11.2f, 0), .3f, Steel);
            }
            b.Box(new Vector3(0, 11.3f, .9f), new Vector3(15f, .3f, 1.6f), GunDark);
            b.Rod(new Vector3(-7.5f, 12.4f, 1.6f), new Vector3(7.5f, 12.4f, 1.6f), .15f, Steel);
            b.Box(new Vector3(0, 14.6f, 0), new Vector3(15f, 7.2f, .8f), GunDark, default, 0, PartFlags.Trim);        // 11 to 18.2 m
            b.Box(new Vector3(0, 14.6f, .5f), new Vector3(14.2f, 6.4f, .2f), Navy, default, 0, PartFlags.Holo);
            b.Box(new Vector3(0, 11.6f, .6f), new Vector3(14.2f, .4f, .15f), Lamp, default, 90, PartFlags.Holo);
            bool a = voxel > 1f;
            if (a) Text(b, "AD", new Vector3(0, 14.6f, .62f), voxel, Lamp, PartFlags.Holo, 110, null, true);
            else
            {
                float px = voxel < .5f ? voxel * 2 : voxel;   // 0.63 m pixels on both B and C: ORDER is 11.9 m wide
                Text(b, "ORDER", new Vector3(0, 16.1f, .62f), px, Lamp, PartFlags.Holo, 110, null, true);
                // the crew's tag: kr0 with the pink 0, one voxel per font pixel
                Text(b, "kr", new Vector3(-2 * voxel, 12.9f, .62f), voxel, 0xE9E4DA, PartFlags.None, 50, null, true);
                Text(b, "0", new Vector3(4 * voxel, 12.9f, .62f), voxel, StyleFx.Pink, PartFlags.None, 110, null, true);
            }
            for (int i = -2; i <= 2; i++) b.Box(new Vector3(i * 3.3f, 11.5f, 1.5f), new Vector3(.6f, .3f, .4f), Lamp, default, 127);
            return s;
        }

        // A diorama street tile in real metres: asphalt, a kerb strip at the back, a lane line, and puddles. Board D
        // has its own: a dark plinth with a cyan grid for the characters, or a pavement and road for the buildings.
        public static Subject Ground(BoardStyle st, float w, float d, int seed, bool street = false)
        {
            w = Mathf.Round(w); d = Mathf.Round(d);
            var s = new Subject { Id = $"ground-{st.Letter}-{w}x{d}-{seed}-{(street ? 1 : 0)}", Name = "Street", Kind = SubjectKind.Ground, Faction = Faction.Neutral };
            if (st.Proto) return GroundP1(s, Mathf.RoundToInt(w), Mathf.RoundToInt(d), street);
            var b = new Parts(s.Parts, MechScale, MechScale);
            w /= MechScale; d /= MechScale;
            b.Box(new Vector3(0, -.2f, 0), new Vector3(w, .4f, d), Asphalt);
            b.Box(new Vector3(0, .05f, -d * .5f + .5f), new Vector3(w, .1f, 1.0f), Kerb);
            b.PaintBox(new Vector3(0, .1f, -d * .5f + 1.0f), new Vector3(w, .02f, .1f), 0x77746E);
            for (float x = -w * .5f + .3f; x < w * .5f - .6f; x += 1.2f)
                b.PaintBox(new Vector3(x + .3f, 0, d * .5f - .55f), new Vector3(.6f, .1f, .12f), 0xC9A23A);
            for (int i = 0; i < 3; i++)
            {
                uint h = StyleFx.Hash(seed, i, 5);
                float px = ((h & 255) / 255f - .5f) * w * .7f, pz = (((h >> 8) & 255) / 255f - .2f) * d * .5f;
                float r = .5f + ((h >> 16) & 255) / 255f * .7f;
                b.Add(Shape.Sphere, Mode.Paint, new Vector3(px, -.02f, pz), new Vector3(r * 1.6f, .1f, r), 0x15181D, default, 0, PartFlags.Wet);
            }
            return s;
        }

        // ====================================================================================================
        // Board D, Prototype One: the original prototype's look (art/prototype/{mechs,enemies,world}.png).
        // Flat slab voxels of 1 m, a 12-colour palette, no noise, AO, gloss or bloom. Everything is hand-placed on
        // whole 1 m cells, so the 10 m mech is exactly 10 voxels tall. Names are the GDD names, no recasts.
        // ====================================================================================================

        public static class P1
        {
            public const uint DarkSteel = 0x363C47, GunBlue = 0x5C6A80, Steel = 0x8D949D, Orange = 0xE8742A, Cyan = 0x2EE6FF, Yellow = 0xD9A82B,
                Red = 0xFF5A48, Tan = 0xD9B97A, Green = 0x6E9A4A, Terracotta = 0xB4532F, Concrete = 0x8F8D86, Brown = 0x7A5C46;
        }

        // A box over whole 1 m cells, used only at board D's voxel size. Cells x0..x1 span metres x0 to x1 + 1.
        static void Slab(Parts b, int x0, int x1, int y0, int y1, int z0, int z1, uint rgb, Mode mode = Mode.Add, byte glow = 0, PartFlags f = PartFlags.None)
        {
            var c = new Vector3(x0 + x1 + 1, y0 + y1 + 1, z0 + z1 + 1) * .5f;
            var size = new Vector3(x1 - x0 + 1, y1 - y0 + 1, z1 - z0 + 1) * .98f;
            b.Raw(Shape.Box, mode, c, size, rgb, Quaternion.identity, glow, f, 0, 1f, 1f);
        }

        static Subject Cast(string id, string name, SubjectKind kind, Faction f, string sub, string line)
            => new Subject { Id = id, Name = name, Recast = name, Kind = kind, Faction = f, Sub = sub, Line = line };

        // The prototype Brawler (mechs.png): gunmetal body, orange shoulder panels and head cap, a cyan visor, a minigun
        // on the viewer's left, a pile-bunker spike on the right, and a small cyan reactor. 10 voxels tall, 7 wide.
        public static Subject BrawlerP1()
        {
            var s = Cast("brawler-p1", "Brawler", SubjectKind.Hero, Faction.Crew, "The prototype hero", "Gunmetal, orange panels, cyan visor");
            var b = new Parts(s.Parts);
            for (int x = -2; x <= 1; x += 3)                                    // two thick legs: two voxels wide, three deep
            {
                Slab(b, x, x + 1, 0, 0, -1, 2, P1.Steel);                       // big light grey foot
                Slab(b, x, x + 1, 1, 2, -1, 1, P1.GunBlue);                     // shin
                Slab(b, x, x + 1, 2, 2, 2, 2, P1.Steel);                        // knee plate
                Slab(b, x, x + 1, 3, 3, -1, 1, P1.GunBlue);                     // thigh
            }
            Slab(b, -2, 2, 4, 4, -1, 1, P1.GunBlue);                            // pelvis
            Slab(b, -2, 2, 5, 5, -1, 1, P1.DarkSteel);                          // dark abdomen
            Slab(b, -2, 2, 6, 7, -1, 1, P1.GunBlue);                            // torso
            Slab(b, -1, 1, 5, 7, -2, -2, P1.DarkSteel);                         // back plate
            Slab(b, -1, 1, 8, 8, -1, 1, P1.GunBlue);                            // head module
            Slab(b, 0, 1, 9, 9, -1, 1, P1.Orange);                              // orange head cap
            Slab(b, 0, 0, 8, 8, 1, 1, P1.Cyan, Mode.Paint, 45);                 // visor
            Slab(b, 0, 0, 6, 6, 1, 1, P1.Cyan, Mode.Paint, 35);                 // chest slot
            Slab(b, -3, -2, 7, 8, -1, 1, P1.Orange);                            // shoulder panels, two voxels each way
            Slab(b, 2, 3, 7, 8, -1, 1, P1.Orange);
            Slab(b, -2, -2, 9, 9, -1, -1, P1.Cyan, Mode.Add, 55);               // small reactor, up on the back of the viewer's right shoulder
            // right arm (+X, the viewer's left): forearm and the minigun, a dark housing with a 2 x 2 steel barrel cluster pointing forward
            Slab(b, 3, 3, 5, 6, 0, 0, P1.GunBlue);
            Slab(b, 3, 3, 3, 4, 0, 1, P1.GunBlue);
            Slab(b, 3, 3, 3, 4, 2, 3, P1.DarkSteel);
            Slab(b, 3, 3, 3, 4, 4, 5, P1.Steel);
            Slab(b, 3, 3, 4, 4, 2, 2, P1.Cyan, Mode.Paint, 40);                 // sight
            // left arm (-X, the viewer's right): forearm, bunker and a spike that tapers to a tip: two cells, then one
            Slab(b, -3, -3, 5, 6, 0, 0, P1.GunBlue);
            Slab(b, -3, -3, 3, 4, 0, 1, P1.GunBlue);
            Slab(b, -3, -3, 3, 4, 2, 3, P1.DarkSteel);
            Slab(b, -3, -3, 3, 4, 4, 4, P1.Steel);
            Slab(b, -3, -3, 3, 3, 5, 5, P1.Steel);
            return s;
        }

        // enemies.png: Patrol bot. 7 voxels tall (Tune.cs: 1.05 of the mech's 1.6, so 6.6 m).
        public static Subject PatrolBotP1()
        {
            var s = Cast("patrol-bot-p1", "Patrol bot", SubjectKind.Enemy, Faction.Government, "from enemies.png", "Box head, red eye,\narm gun");
            var b = new Parts(s.Parts);
            for (int x = -1; x <= 1; x += 2)
            {
                Slab(b, x, x, 0, 0, 0, 1, P1.DarkSteel);                        // feet
                Slab(b, x, x, 1, 2, 0, 0, P1.GunBlue);                          // thin legs
            }
            Slab(b, -1, 1, 3, 5, -1, 1, P1.GunBlue);                            // box body
            Slab(b, 0, 0, 6, 6, 0, 0, P1.DarkSteel);                            // vent cap
            Slab(b, 0, 0, 4, 4, 1, 1, P1.Red, Mode.Paint, 28);                 // red window
            Slab(b, 2, 2, 4, 4, 0, 1, P1.DarkSteel);                            // gun arm
            Slab(b, 2, 2, 4, 4, 2, 3, P1.DarkSteel);
            Slab(b, -2, -2, 3, 4, 0, 0, P1.GunBlue);                            // other arm
            Slab(b, -2, -2, 4, 4, 0, 0, P1.Red, Mode.Paint, 28);
            return s;
        }

        // enemies.png: Heavy loader. 8 voxels tall (1.3 / 1.6 = 8.1 m): broad, yellow-banded, crates on its back, red eyes.
        public static Subject LoaderP1()
        {
            var s = Cast("heavy-loader-p1", "Heavy loader", SubjectKind.Enemy, Faction.Government, "from enemies.png", "Yellow bands,\ncrates on its back");
            var b = new Parts(s.Parts);
            Slab(b, -2, -1, 0, 0, -1, 1, P1.DarkSteel); Slab(b, 1, 2, 0, 0, -1, 1, P1.DarkSteel);     // feet
            Slab(b, -2, -1, 1, 2, -1, 0, P1.DarkSteel); Slab(b, 1, 2, 1, 2, -1, 0, P1.DarkSteel);     // legs
            Slab(b, -1, -1, 1, 1, 0, 0, P1.Red, Mode.Paint, 28); Slab(b, 2, 2, 1, 1, 0, 0, P1.Red, Mode.Paint, 28);   // leg vents
            Slab(b, -2, 2, 3, 5, -2, 1, P1.DarkSteel);                          // body
            Slab(b, -2, 2, 4, 4, -2, 1, P1.Yellow, Mode.Paint);                 // yellow waist band
            Slab(b, -1, 1, 6, 6, -1, 0, P1.DarkSteel);                          // head
            Slab(b, -1, -1, 6, 6, 0, 0, P1.Red, Mode.Paint, 28); Slab(b, 1, 1, 6, 6, 0, 0, P1.Red, Mode.Paint, 28);   // red eyes
            Slab(b, -2, -2, 6, 6, -1, 0, P1.DarkSteel); Slab(b, 2, 2, 6, 6, -1, 0, P1.DarkSteel);     // shoulders
            for (int x = -3; x <= 3; x += 6)
            {
                Slab(b, x, x, 1, 5, -1, 0, P1.DarkSteel);                       // arms
                Slab(b, x, x, 2, 3, -1, 0, P1.Yellow, Mode.Paint);              // yellow-banded forearm
            }
            Slab(b, 3, 3, 1, 1, -1, 0, P1.Red, Mode.Paint, 28);                 // glowing fist
            Slab(b, -2, -1, 6, 7, -3, -2, P1.Brown);                            // crates on its back
            Slab(b, 0, 1, 6, 7, -3, -2, P1.Tan);
            return s;
        }

        // enemies.png: Bounty sniper, crouched, long rifle, antennae. 6 voxels tall (6.25 m). Stands on a roof.
        public static Subject SniperP1()
        {
            var s = Cast("bounty-sniper-p1", "Bounty sniper", SubjectKind.Enemy, Faction.Government, "from enemies.png", "Roof sniper,\nlong rifle");
            s.Perch = 12;
            var b = new Parts(s.Parts);
            Slab(b, -1, -1, 0, 0, -2, -1, P1.DarkSteel); Slab(b, -1, -1, 1, 1, -1, -1, P1.GunBlue);    // back leg
            Slab(b, 1, 1, 0, 0, 0, 1, P1.DarkSteel); Slab(b, 1, 1, 1, 1, 0, 0, P1.GunBlue);            // front leg
            Slab(b, -1, 1, 2, 3, -1, 0, P1.DarkSteel);                          // crouched body
            Slab(b, 0, 0, 2, 2, 0, 0, P1.Red, Mode.Paint, 28);                 // chest light
            Slab(b, 0, 0, 4, 4, -1, 0, P1.DarkSteel);                           // head
            Slab(b, 0, 0, 4, 4, 0, 0, P1.Red, Mode.Paint, 28);                 // red window
            Slab(b, -1, -1, 4, 5, -1, -1, P1.DarkSteel); Slab(b, 1, 1, 4, 5, -1, -1, P1.DarkSteel);     // antennae
            Slab(b, 2, 2, 3, 3, -1, 6, P1.DarkSteel);                           // long rifle
            Slab(b, 2, 2, 3, 3, 7, 7, P1.Steel);                                // muzzle
            Slab(b, 2, 2, 4, 4, 1, 1, P1.Red, Mode.Add, 28);                   // scope
            return s;
        }

        // New, in the same language: a small squat crate on stubby legs with a red-lit cap. 3 voxels tall (3.4 m).
        public static Subject ScuttlerP1()
        {
            var s = Cast("scuttler-p1", "Scuttler", SubjectKind.Enemy, Faction.Government, "new, same family", "Red-eyed bomb,\npacks of 4");
            s.InsetCount = 4;
            var b = new Parts(s.Parts);
            for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2) Slab(b, x, x, 0, 0, z, z, P1.DarkSteel);   // stubby legs
            Slab(b, -1, 1, 1, 1, -1, 1, P1.DarkSteel);                          // dark body, low at the nose
            Slab(b, 0, 0, 2, 2, -1, 1, P1.DarkSteel); Slab(b, -1, 1, 2, 2, 0, 0, P1.DarkSteel);   // a plus-shaped hump: a round bomb
            Slab(b, -1, 1, 1, 1, -1, -1, P1.Yellow, Mode.Paint);                // hazard band at the back, like the loader's
            Slab(b, 0, 0, 1, 1, 1, 1, P1.Red, Mode.Paint, 28);                  // one small lit red window at the nose
            return s;
        }

        // New, in the same language: a loader body behind a big flat gunmetal slab, with a red core at the back.
        // 9 voxels tall (1.4 / 1.6 = 8.75 m).
        public static Subject BulwarkP1()
        {
            var s = Cast("bulwark-p1", "Bulwark", SubjectKind.Enemy, Faction.Government, "new, same family", "Slab in front;\nred core behind");
            s.TwoUp = true;
            var b = new Parts(s.Parts);
            Slab(b, -2, -1, 0, 2, -1, 0, P1.DarkSteel); Slab(b, 1, 2, 0, 2, -1, 0, P1.DarkSteel);      // legs
            Slab(b, -1, -1, 1, 1, 0, 0, P1.Red, Mode.Paint, 28); Slab(b, 1, 1, 1, 1, 0, 0, P1.Red, Mode.Paint, 28);
            Slab(b, -2, 2, 3, 6, -3, 1, P1.DarkSteel);                          // body
            Slab(b, -2, 2, 4, 4, -3, 1, P1.Yellow, Mode.Paint);                 // yellow band
            Slab(b, -1, 1, 7, 8, -1, 0, P1.DarkSteel);                          // head
            Slab(b, -1, -1, 7, 7, 0, 0, P1.Red, Mode.Paint, 28); Slab(b, 1, 1, 7, 7, 0, 0, P1.Red, Mode.Paint, 28);   // red eyes
            Slab(b, -3, 3, 1, 6, 2, 2, P1.GunBlue);                             // the big flat slab
            Slab(b, -3, 3, 3, 3, 2, 2, P1.Yellow, Mode.Paint);                  // hazard stripe across it
            Slab(b, -3, -3, 4, 4, 0, 1, P1.DarkSteel); Slab(b, 3, 3, 4, 4, 0, 1, P1.DarkSteel);        // arms to the slab
            Slab(b, -2, 2, 3, 6, -4, -4, P1.DarkSteel);                         // the open back, a frame around the core
            Slab(b, -1, 1, 4, 5, -4, -4, P1.Red, Mode.Paint, 28);               // red core, three voxels wide
            return s;
        }

        static void House(Parts b, int x0, int x1, int h, uint rgb, uint accent)
        {
            Slab(b, x0, x1, 0, h - 1, -3, 3, rgb);
            int xm = (x0 + x1) / 2;
            Slab(b, xm, xm, 0, 1, 3, 3, P1.Brown, Mode.Paint);                                  // door
            for (int row = 3; row < h; row += 3)
            {
                Slab(b, x0 + 1, x0 + 1, row, row, 3, 3, P1.Cyan, Mode.Paint, 40);              // cyan windows
                Slab(b, x1 - 1, x1 - 1, row, row, 3, 3, P1.Cyan, Mode.Paint, 40);
            }
            Slab(b, x0 + 1, x0 + 1, 1, 1, 3, 3, P1.Cyan, Mode.Paint, 40); Slab(b, x1 - 1, x1 - 1, 1, 1, 3, 3, P1.Cyan, Mode.Paint, 40);
            Slab(b, x0 + 1, x1 - 1, h, h, -1, 1, accent);                                       // a roof hatch
        }

        public static Subject TownHousesP1()
        {
            var s = Bld("town-houses-p1", "Town houses", Faction.Neutral, 7);
            var b = new Parts(s.Parts);
            House(b, -9, -5, 7, P1.Tan, P1.Terracotta);
            House(b, -4, 0, 7, P1.Green, P1.Tan);
            House(b, 1, 5, 4, P1.Terracotta, P1.Brown);
            Slab(b, 6, 6, 0, 0, 1, 1, P1.Tan); Slab(b, 6, 6, 0, 0, 2, 2, P1.Brown); Slab(b, 7, 7, 0, 0, 2, 2, P1.Tan);   // scrap crates
            return s;
        }

        public static Subject TallBlockP1()
        {
            var s = Bld("tall-block-p1", "Tall block", Faction.Neutral, 17);
            var b = new Parts(s.Parts);
            Slab(b, -4, 3, 0, 14, -3, 3, P1.Tan);                                // four floors, 15 m
            foreach (int row in new[] { 1, 4, 8, 11 })
                foreach (int x in new[] { -3, -1, 1, 3 })
                    Slab(b, x, x, row, row + 1, 3, 3, P1.Cyan, Mode.Paint, 40);
            foreach (int row in new[] { 1, 4, 8, 11 })
                foreach (int z in new[] { -1, 1 }) Slab(b, 3, 3, row, row + 1, z, z, P1.Cyan, Mode.Paint, 40);   // windows on the side too
            Slab(b, -4, 3, 14, 14, -3, 3, P1.Terracotta, Mode.Paint);            // terracotta roof
            Slab(b, 1, 2, 15, 16, -2, -1, P1.Brown);                             // water tank
            Slab(b, 0, 1, 0, 1, 3, 3, P1.Brown, Mode.Paint);                     // door
            return s;
        }

        public static Subject ShopP1()
        {
            var s = Bld("shop-p1", "Shop with awning", Faction.Neutral, 7);
            var b = new Parts(s.Parts);
            Slab(b, -5, 4, 0, 5, -3, 3, P1.Terracotta);
            Slab(b, -4, -2, 1, 2, 3, 3, P1.Cyan, Mode.Paint, 40); Slab(b, 2, 3, 1, 2, 3, 3, P1.Cyan, Mode.Paint, 40);   // shop windows
            Slab(b, 0, 0, 0, 1, 3, 3, P1.Brown, Mode.Paint);                     // door
            Slab(b, -3, -3, 4, 4, 3, 3, P1.Cyan, Mode.Paint, 40); Slab(b, 0, 0, 4, 4, 3, 3, P1.Cyan, Mode.Paint, 40); Slab(b, 3, 3, 4, 4, 3, 3, P1.Cyan, Mode.Paint, 40);
            Slab(b, -5, 4, 3, 3, 4, 5, P1.Brown);                                // the wood awning
            Slab(b, -5, -5, 0, 2, 5, 5, P1.Brown); Slab(b, 4, 4, 0, 2, 5, 5, P1.Brown);   // posts
            Slab(b, -5, 4, 6, 6, -3, 3, P1.Green, Mode.Add);                      // a green rooftop box
            Slab(b, 6, 6, 0, 0, 2, 2, P1.Tan); Slab(b, 7, 7, 0, 0, 3, 3, P1.Tan); Slab(b, 6, 6, 1, 1, 2, 2, P1.Brown);   // crates
            return s;
        }

        // Deck rows 12 and 13 on pillars 12 m tall: a mech walks under. Yellow rails, grey pillars, the prototype's APC.
        static void SpanDeck(Parts b, int x0, int x1)
        {
            Slab(b, x0, x1, 12, 13, -4, 4, P1.DarkSteel);                        // asphalt deck
            Slab(b, x0, x1, 14, 14, -4, -4, P1.Yellow); Slab(b, x0, x1, 14, 14, 4, 4, P1.Yellow); Slab(b, x0, x1, 14, 14, 0, 0, P1.Yellow);   // rails
            for (int x = x0 + 1; x <= x1; x += 4) { Slab(b, x, x, 13, 13, -2, -2, P1.Steel, Mode.Paint); Slab(b, x, x, 13, 13, 2, 2, P1.Steel, Mode.Paint); }   // lane dashes
        }

        static void Pillars(Parts b, int x0, int x1, int top)
        {
            Slab(b, x0, x1, 0, top, -3, -2, P1.Concrete); Slab(b, x0, x1, 0, top, 2, 3, P1.Concrete);
            Slab(b, x0, x1, top, top, -3, 3, P1.Concrete);                       // cross beam
        }

        public static Subject OverpassP1()
        {
            var s = Bld("overpass-p1", "Overpass", Faction.Neutral, 16);
            var b = new Parts(s.Parts);
            SpanDeck(b, -10, 9);
            Pillars(b, -7, -5, 11); Pillars(b, 4, 6, 11);
            Slab(b, 0, 3, 14, 14, -3, -2, P1.Tan); Slab(b, 0, 1, 15, 15, -3, -2, P1.Tan);          // the APC
            Slab(b, 0, 3, 14, 14, -3, -3, P1.DarkSteel, Mode.Paint);
            Slab(b, -8, -5, 14, 14, 2, 3, P1.Tan); Slab(b, -8, -7, 15, 15, 2, 3, P1.Tan);
            return s;
        }

        public static Subject CrateStackP1()
        {
            var s = Bld("crate-stack-p1", "Crate stack", Faction.Neutral, 6);
            var b = new Parts(s.Parts);
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) Slab(b, i * 2, i * 2 + 1, 0, 1, j * 2, j * 2 + 1, (i + j) % 2 == 0 ? P1.Tan : P1.Brown);
            for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) Slab(b, 1 + i * 2, 2 + i * 2, 2, 3, 1 + j * 2, 2 + j * 2, (i + j) % 2 == 0 ? P1.Brown : P1.Tan);
            Slab(b, 2, 3, 4, 5, 2, 3, P1.Tan);
            Slab(b, 7, 7, 0, 0, 0, 0, P1.Tan); Slab(b, 7, 7, 0, 0, 1, 1, P1.Brown); Slab(b, 8, 8, 0, 0, 3, 3, P1.Tan);
            Slab(b, -2, -2, 0, 0, 1, 1, P1.Brown); Slab(b, -2, -2, 1, 1, 1, 1, P1.Tan); Slab(b, -2, -2, 0, 0, 4, 4, P1.Tan);
            return s;
        }

        // The overpass broken: the left half stands, the right half hangs down in steps to the ground.
        public static Subject BrokenSpanP1()
        {
            var s = Bld("broken-span-p1", "Broken span", Faction.Neutral, 15);
            var b = new Parts(s.Parts);
            SpanDeck(b, -12, -3);
            Pillars(b, -9, -7, 11);
            for (int k = 0; k <= 9; k++)
            {
                int x0 = -2 + k, row = 11 - k;
                Slab(b, x0, x0, row, row + 1, -4, 4, P1.DarkSteel);              // the dropped slab, a ramp of one-voxel steps
                Slab(b, x0, x0, row + 2, row + 2, -4, -4, P1.Yellow); Slab(b, x0, x0, row + 2, row + 2, 4, 4, P1.Yellow);
            }
            Slab(b, 9, 11, 0, 5, -3, -2, P1.Concrete); Slab(b, 9, 11, 0, 3, 2, 3, P1.Concrete);   // a broken pillar
            Slab(b, 9, 9, 0, 0, 0, 0, P1.Concrete); Slab(b, 10, 10, 0, 0, 5, 5, P1.Concrete);       // rubble
            Slab(b, 3, 3, 0, 0, 6, 6, P1.Tan); Slab(b, 8, 8, 0, 0, -5, -5, P1.Concrete); Slab(b, 6, 6, 0, 0, 7, 7, P1.Brown);
            return s;
        }

        static Subject GroundP1(Subject s, int w, int d, bool street)
        {
            var b = new Parts(s.Parts);
            int x0 = -w / 2, x1 = x0 + w - 1, z0 = -d / 2, z1 = z0 + d - 1;
            if (!street)
            {
                // a dark plinth with the prototype sheets' cyan floor grid
                Slab(b, x0, x1, -1, -1, z0, z1, 0x1B212B);
                for (int x = x0 + 2; x <= x1; x += 6) Slab(b, x, x, -1, -1, z0, z1, 0x17525E, Mode.Paint, 6);
                for (int z = z0 + 2; z <= z1; z += 6) Slab(b, x0, x1, -1, -1, z, z, 0x17525E, Mode.Paint, 6);
            }
            else
            {
                // pavement with a road along the front and a kerb
                Slab(b, x0, x1, -1, -1, z0, z1, P1.Concrete);
                Slab(b, x0, x1, -1, -1, z1 - 5, z1, P1.DarkSteel);
                for (int x = x0 + 1; x <= x1; x += 4) Slab(b, x, x, -1, -1, z1 - 3, z1 - 3, P1.Steel, Mode.Paint);
                Slab(b, x0, x1, 0, 0, z0, z0, 0x77746E);
            }
            return s;
        }
    }
}
