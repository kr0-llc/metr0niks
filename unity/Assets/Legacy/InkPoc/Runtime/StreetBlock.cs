using System.Collections.Generic;
using UnityEngine;

namespace InkPoc
{
    /// One small Hardlight Raid street block, built from primitives: a street of government facades running
    /// north (+Z), a glass walkway on pillars across it, and a plaza with a colonnaded ministry at the end.
    public class StreetBlock
    {
        public readonly Transform Root;
        /// Building footprints in XZ, for the holo minimap and Netsight.
        public readonly List<Rect> Footprints = new List<Rect>();
        public readonly List<Light> Neons = new List<Light>();
        /// The far towers; hidden in Netsight so the overview sees the block.
        public Transform SkylineRoot;
        readonly System.Random rng = new System.Random(7);

        public const float RoadHalf = 7f, WalkHalf = 10f, StreetStart = -34f, PlazaStart = 26f, PlazaEnd = 56f, PlazaHalf = 24f;

        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        public StreetBlock(Transform parent)
        {
            Root = Ink.Pivot(parent, "StreetBlock", Vector3.zero);
            Ground();
            Street();
            Walkway(4f);
            Plaza();
            Skyline();
        }

        void Ground()
        {
            var road = Ink.Mat(Ink.Hex("4a4d63"));
            var walk = Ink.Mat(Ink.Hex("6d6f86"));
            var mark = Ink.Mat(Ink.Hex("d9d2bf"));
            Ink.Box(Root, new Vector3(0, -0.5f, 10), new Vector3(120, 1, 160), road, collider: true, name: "Ground");
            foreach (var s in new[] { -1, 1 })
            {
                Ink.Box(Root, new Vector3(s * (RoadHalf + WalkHalf) * 0.5f, 0.1f, (StreetStart + PlazaStart) * 0.5f),
                    new Vector3(WalkHalf - RoadHalf, 0.2f, PlazaStart - StreetStart), walk, collider: true, name: "Sidewalk");
                Ink.Box(Root, new Vector3(s * RoadHalf, 0.12f, (StreetStart + PlazaStart) * 0.5f), new Vector3(0.25f, 0.24f, PlazaStart - StreetStart), Ink.Mat(Ink.Stone));
            }
            for (float z = StreetStart + 2; z < PlazaStart - 3; z += 5)
                Ink.Box(Root, new Vector3(0, 0.01f, z), new Vector3(0.2f, 0.02f, 2.2f), mark);
            for (float x = -6; x <= 6; x += 1.5f)
                Ink.Box(Root, new Vector3(x, 0.01f, PlazaStart - 2f), new Vector3(0.8f, 0.02f, 3f), mark);
            // plaza paving: a cream-stone field with darker bands
            Ink.Box(Root, new Vector3(0, 0.05f, (PlazaStart + PlazaEnd) * 0.5f), new Vector3(PlazaHalf * 2, 0.1f, PlazaEnd - PlazaStart), Ink.Mat(Ink.Hex("8a8798")), collider: true);
            for (float z = PlazaStart + 3; z < PlazaEnd; z += 6)
                Ink.Box(Root, new Vector3(0, 0.11f, z), new Vector3(PlazaHalf * 2, 0.02f, 0.5f), Ink.Mat(Ink.Hex("6a6880")));
            // rubble from the walkway breach
            var rubble = Ink.Mat(Ink.Hex("a6a3b2"));
            for (int i = 0; i < 14; i++)
                Ink.Box(Root, new Vector3(R(-5, 5), 0.2f, R(2, 8)), new Vector3(R(0.3f, 1.1f), R(0.2f, 0.6f), R(0.3f, 1f)), rubble, new Vector3(R(0, 40), R(0, 180), R(0, 40)));
        }

        void Street()
        {
            Color[] facade = { Ink.Hex("7b7f9c"), Ink.Hex("9593a6"), Ink.Hex("5f6380"), Ink.Hex("86809f") };
            int k = 0;
            foreach (var side in new[] { -1, 1 })
            {
                float z = StreetStart;
                while (z < PlazaStart - 4)
                {
                    float len = R(9, 14);
                    len = Mathf.Min(len, PlazaStart - z);
                    float h = R(14, 30);
                    Facade(side, WalkHalf, z, len, h, facade[(k++) % facade.Length], k);
                    z += len + 0.4f;
                }
            }
        }

        /// A government facade: stone podium with shutters, pilasters, a window grid (a few lit), a cornice, and
        /// sometimes a vertical neon sign with its own light.
        void Facade(int side, float faceX, float z0, float len, float h, Color body, int seed)
        {
            var t = Ink.Pivot(Root, "Facade" + seed, new Vector3(side * faceX, 0, z0));
            float depth = 14f;
            var bodyM = Ink.Mat(body, Ink.Cyan * 0.0f);
            Ink.Box(t, new Vector3(side * depth * 0.5f, h * 0.5f, len * 0.5f), new Vector3(depth, h, len), bodyM, collider: true, name: "Mass");
            Footprints.Add(new Rect(side > 0 ? faceX : -faceX - depth, z0, depth, len));

            float podium = 4.5f;
            var stone = Ink.Mat(Ink.Hex("a7a2ad"));
            Ink.Box(t, new Vector3(side * -0.2f, podium * 0.5f, len * 0.5f), new Vector3(0.4f, podium, len), stone);
            // roll shutters with ribs
            var shutter = Ink.Mat(Ink.Hex("8c8fa3"));
            for (float s = 1.2f; s + 3f < len; s += 4.5f)
            {
                Ink.Box(t, new Vector3(side * -0.45f, 1.6f, s + 1.5f), new Vector3(0.1f, 3.2f, 3f), shutter);
                for (float y = 0.3f; y < 3.1f; y += 0.4f)
                    Ink.Box(t, new Vector3(side * -0.52f, y, s + 1.5f), new Vector3(0.05f, 0.06f, 3f), Ink.Mat(Ink.Hex("5d6078")));
            }
            // pilasters and windows
            var pil = Ink.Mat(Color.Lerp(body, Ink.Cream, 0.25f));
            var win = Ink.Mat(Ink.Hex("2f3248"));
            var lit = Ink.Glow(Ink.Hex("e6d7a8"), 0.55f);
            var litCyan = Ink.Glow(Ink.Hex("8fe9e6"), 0.6f);
            float bay = 2.6f;
            for (float s = 0; s <= len + 0.01f; s += bay)
                Ink.Box(t, new Vector3(side * -0.15f, (podium + h) * 0.5f, s), new Vector3(0.3f, h - podium, 0.4f), pil);
            for (float y = podium + 1.6f; y < h - 2f; y += 3.2f)
            {
                Ink.Box(t, new Vector3(side * -0.1f, y - 1.25f, len * 0.5f), new Vector3(0.2f, 0.25f, len), pil); // sill band
                for (float s = bay * 0.5f; s < len; s += bay)
                {
                    double roll = rng.NextDouble();
                    var m = roll < 0.12 ? lit : roll < 0.18 ? litCyan : win;
                    Ink.Box(t, new Vector3(side * -0.05f, y, s), new Vector3(0.1f, 1.8f, 1.5f), m);
                }
            }
            // cornice and parapet
            Ink.Box(t, new Vector3(side * -0.35f, h - 0.4f, len * 0.5f), new Vector3(0.7f, 0.8f, len + 0.4f), stone);
            Ink.Box(t, new Vector3(side * 0.6f, h + 0.5f, len * 0.5f), new Vector3(1.2f, 1f, len), Ink.Mat(Color.Lerp(body, Ink.SlateDeep, 0.3f)));
            // rooftop clutter: AC boxes, an antenna
            Ink.Box(t, new Vector3(side * R(3, 9), h + 0.8f, R(2, len - 2)), new Vector3(R(1.5f, 3), 1.6f, R(1.5f, 3)), Ink.Mat(Ink.Hex("6e7088")));
            Ink.Cyl(t, new Vector3(side * R(2, 6), h + 3f, R(1, len - 1)), 0.12f, 6f, Ink.Mat(Ink.Hex("3c3f55")));

            if (rng.NextDouble() < 0.7)
            {
                bool pink = rng.NextDouble() < 0.5;
                var col = pink ? Ink.Pink : Ink.Cyan;
                float sy = R(6, 10), sz = R(1.5f, len - 1.5f);
                Ink.Box(t, new Vector3(side * -1.2f, sy, sz), new Vector3(0.35f, 5.4f, 1.4f), Ink.Mat(Ink.Ink0));
                Ink.Box(t, new Vector3(side * -1.4f, sy, sz), new Vector3(0.1f, 4.8f, 1.0f), Ink.Glow(col, 2.4f));
                for (int g = 0; g < 4; g++) // hand-painted glyph blocks on the sign
                    Ink.Box(t, new Vector3(side * -1.47f, sy + 1.6f - g * 1.1f, sz), new Vector3(0.04f, 0.5f, 0.55f), Ink.Mat(Ink.Hex("fff3f8")));
                Ink.Box(t, new Vector3(side * -0.7f, sy, sz), new Vector3(1f, 0.15f, 0.15f), Ink.Mat(Ink.Ink0));
                AddLight(t.TransformPoint(new Vector3(side * -3f, sy, sz)), col, 9f, 3.5f);
            }
            if (rng.NextDouble() < 0.5) // a wide shop sign over the podium
            {
                bool pink = rng.NextDouble() < 0.5;
                var col = pink ? Ink.Pink : Ink.Cyan;
                float sz = R(3, len - 3);
                Ink.Box(t, new Vector3(side * -0.6f, podium + 0.6f, sz), new Vector3(0.3f, 1.3f, 4.5f), Ink.Mat(Ink.Ink0));
                Ink.Box(t, new Vector3(side * -0.77f, podium + 0.6f, sz), new Vector3(0.06f, 1.0f, 4.1f), Ink.Glow(col, 1.9f));
                AddLight(t.TransformPoint(new Vector3(side * -2.5f, podium, sz)), col, 7f, 2.5f);
            }
        }

        /// The glass walkway across the street on four pillars: deck, glass sides with mullions, a steel truss,
        /// and a breached span with shards hanging in the air (the ink gameplay board's set piece).
        void Walkway(float z)
        {
            var t = Ink.Pivot(Root, "Walkway", new Vector3(0, 7f, z));
            var steel = Ink.Mat(Ink.Hex("5a5e78"));
            var glass = Ink.Mat(Ink.Glass, Ink.Cyan * 0.5f);
            var deck = Ink.Mat(Ink.Hex("8f8ca0"));
            float span = WalkHalf * 2 + 2f, w = 3.6f;
            Ink.Box(t, new Vector3(0, 0.3f, 0), new Vector3(span, 0.6f, w), deck, collider: true, name: "Deck");
            Ink.Box(t, new Vector3(0, 3.1f, 0), new Vector3(span, 0.3f, w + 0.3f), steel);
            foreach (var s in new[] { -1, 1 })
            {
                Ink.Box(t, new Vector3(0, 1.75f, s * w * 0.5f), new Vector3(span, 2.5f, 0.08f), glass);
                for (float x = -span * 0.5f; x <= span * 0.5f + 0.01f; x += 2.2f)
                    Ink.Box(t, new Vector3(x, 1.75f, s * (w * 0.5f + 0.05f)), new Vector3(0.14f, 2.7f, 0.14f), steel);
                for (float x = -span * 0.5f + 1.1f; x < span * 0.5f; x += 2.2f) // truss diagonals
                    Ink.Box(t, new Vector3(x, 1.75f, s * (w * 0.5f + 0.12f)), new Vector3(0.1f, 3.0f, 0.1f), steel, new Vector3(0, 0, ((int)(x / 2.2f) % 2 == 0 ? 36 : -36)));
                Ink.Box(t, new Vector3(0, 0.55f, s * (w * 0.5f + 0.12f)), new Vector3(span, 0.2f, 0.2f), steel);
                Ink.Box(t, new Vector3(0, 2.95f, s * (w * 0.5f + 0.12f)), new Vector3(span, 0.2f, 0.2f), steel);
                foreach (var px in new[] { -8.5f, 8.5f })
                {
                    var pillar = Ink.Cyl(Root, new Vector3(px, 3.5f, z + s * 1.2f), 0.7f, 7f, Ink.Mat(Ink.Hex("9b97a8")), collider: true);
                    pillar.name = "Pillar";
                    Ink.Box(Root, new Vector3(px, 0.25f, z + s * 1.2f), new Vector3(1.2f, 0.5f, 1.2f), Ink.Mat(Ink.Hex("6f6c80")));
                }
            }
            // the breach: dark hole on the near glass, shards and chunks frozen mid-fall
            Ink.Box(t, new Vector3(1.5f, 1.6f, -w * 0.5f - 0.06f), new Vector3(3.2f, 2.2f, 0.04f), Ink.Mat(Ink.Hex("2a2c42")), new Vector3(0, 0, 12));
            var shard = Ink.Mat(Ink.Hex("c4dbe6"), Ink.Cyan * 0.5f);
            for (int i = 0; i < 16; i++)
                Ink.Box(t, new Vector3(R(-0.5f, 4f), R(-5.5f, 1f), R(-3.5f, -1.8f)), new Vector3(R(0.15f, 0.6f), R(0.3f, 0.9f), 0.04f), shard, new Vector3(R(0, 360), R(0, 360), R(0, 360)));
            for (int i = 0; i < 6; i++)
                Ink.Box(t, new Vector3(R(0, 3.5f), R(-4f, -0.5f), R(-2.8f, -1.5f)), Vector3.one * R(0.3f, 0.8f), Ink.Mat(Ink.Hex("a8a5b5")), new Vector3(R(0, 360), R(0, 360), R(0, 360)));
            AddLight(new Vector3(0, 9f, z), Ink.Cyan, 10f, 1.6f);
        }

        void Plaza()
        {
            var stone = Ink.Mat(Ink.Hex("b3adb7"));
            var dark = Ink.Mat(Ink.Hex("5c5f7a"));
            // side blocks set back around the plaza
            foreach (var side in new[] { -1, 1 })
            {
                Facade(side, PlazaHalf, PlazaStart + 1f, 13f, 22f, Ink.Hex("6f7392"), 90 + side);
                Facade(side, PlazaHalf, PlazaStart + 14.5f, 15f, 18f, Ink.Hex("8b88a0"), 95 + side);
                // corner walls joining the street to the plaza
                Ink.Box(Root, new Vector3(side * (WalkHalf + PlazaHalf) * 0.5f + side * 7, 9f, PlazaStart + 0.5f), new Vector3(PlazaHalf - WalkHalf + 14, 18f, 1f), Ink.Mat(Ink.Hex("6a6d88")), collider: true);
            }
            // the ministry: steps, a colonnade, a pediment and a pink banner
            var m = Ink.Pivot(Root, "Ministry", new Vector3(0, 0, PlazaEnd));
            Ink.Box(m, new Vector3(0, 12f, 9f), new Vector3(40f, 24f, 18f), Ink.Mat(Ink.Hex("9e9aae")), collider: true);
            Footprints.Add(new Rect(-20, PlazaEnd, 40, 18));
            for (int i = 0; i < 4; i++)
                Ink.Box(m, new Vector3(0, 0.25f + i * 0.5f, -1.5f - (3 - i) * 0.9f), new Vector3(26f, 0.5f, 1f + (3 - i) * 1.8f), stone, collider: true);
            for (float x = -11; x <= 11.01f; x += 2.75f)
            {
                Ink.Cyl(m, new Vector3(x, 8.5f, -1.2f), 1.1f, 13f, Ink.Mat(Ink.Hex("d8d0c6")), collider: true);
                Ink.Box(m, new Vector3(x, 15.2f, -1.2f), new Vector3(1.5f, 0.5f, 1.5f), stone);
            }
            Ink.Box(m, new Vector3(0, 16f, -1.2f), new Vector3(26f, 1.2f, 2.2f), stone);
            Ink.Box(m, new Vector3(-6.5f, 18.6f, -1.2f), new Vector3(14f, 1.2f, 2f), stone, new Vector3(0, 0, 14));
            Ink.Box(m, new Vector3(6.5f, 18.6f, -1.2f), new Vector3(14f, 1.2f, 2f), stone, new Vector3(0, 0, -14));
            Ink.Box(m, new Vector3(0, 18f, -0.1f), new Vector3(24f, 3.2f, 0.4f), Ink.Mat(Ink.Hex("8e899f")));
            Ink.Box(m, new Vector3(-15.5f, 11f, -0.3f), new Vector3(2.4f, 9f, 0.2f), Ink.Glow(Ink.Pink, 0.9f));
            Ink.Box(m, new Vector3(15.5f, 11f, -0.3f), new Vector3(2.4f, 9f, 0.2f), Ink.Glow(Ink.Pink, 0.9f));
            // monument, planters, lamps, barricades
            float cz = (PlazaStart + PlazaEnd) * 0.5f;
            Ink.Box(Root, new Vector3(0, 0.8f, cz), new Vector3(5f, 1.6f, 5f), stone, collider: true);
            Ink.Box(Root, new Vector3(0, 3.6f, cz), new Vector3(1.6f, 4f, 1.6f), dark);
            Ink.Ball(Root, new Vector3(0, 6.4f, cz), Vector3.one * 2f, Ink.Glow(Ink.Cyan, 1.3f));
            AddLight(new Vector3(0, 6.5f, cz), Ink.Cyan, 12f, 2.5f);
            var leaf = Ink.Mat(Ink.Hex("7d9b86"));
            foreach (var p in new[] { new Vector2(-12, 32), new Vector2(12, 32), new Vector2(-12, 49), new Vector2(12, 49) })
            {
                Ink.Box(Root, new Vector3(p.x, 0.6f, p.y), new Vector3(3, 1.2f, 3), stone, collider: true);
                Ink.Ball(Root, new Vector3(p.x, 2.6f, p.y), new Vector3(3.2f, 2.8f, 3.2f), leaf);
            }
            foreach (var p in new[] { new Vector2(-8.6f, -22), new Vector2(8.6f, -10), new Vector2(-8.6f, 12), new Vector2(8.6f, 20), new Vector2(-18, 40), new Vector2(18, 40) })
                Lamp(new Vector3(p.x, 0, p.y), p.x < 0 ? 1 : -1);
            var white = Ink.Mat(Ink.EnemyWhite);
            var blue = Ink.Mat(Ink.EnemyBlue);
            for (int i = 0; i < 5; i++)
            {
                var b = Ink.Pivot(Root, "Barricade", new Vector3(-6 + i * 3f, 0, PlazaStart + 5.5f), new Vector3(0, R(-12, 12), 0));
                Ink.Box(b, new Vector3(0, 0.9f, 0), new Vector3(2.6f, 0.5f, 0.15f), white);
                Ink.Box(b, new Vector3(-0.65f, 0.9f, -0.01f), new Vector3(0.5f, 0.5f, 0.15f), blue);
                Ink.Box(b, new Vector3(0.65f, 0.9f, -0.01f), new Vector3(0.5f, 0.5f, 0.15f), blue);
                Ink.Box(b, new Vector3(-1.1f, 0.5f, 0), new Vector3(0.12f, 1f, 0.6f), white);
                Ink.Box(b, new Vector3(1.1f, 0.5f, 0), new Vector3(0.12f, 1f, 0.6f), white);
            }
        }

        void Lamp(Vector3 p, int facing)
        {
            var pole = Ink.Mat(Ink.Hex("3c3f56"));
            Ink.Cyl(Root, p + new Vector3(0, 3.5f, 0), 0.22f, 7f, pole);
            Ink.Box(Root, p + new Vector3(facing * 0.9f, 7f, 0), new Vector3(1.9f, 0.15f, 0.2f), pole);
            Ink.Box(Root, p + new Vector3(facing * 1.7f, 6.85f, 0), new Vector3(0.9f, 0.25f, 0.45f), Ink.Glow(Ink.Orange, 1.8f));
            AddLight(p + new Vector3(facing * 1.7f, 6.3f, 0), Ink.Orange, 11f, 2.2f);
        }

        /// Far towers behind the block so the street doesn't end in empty sky.
        void Skyline()
        {
            SkylineRoot = Ink.Pivot(Root, "Skyline", Vector3.zero);
            var far = Ink.Mat(Ink.Hex("4b4c6e"));
            var farLit = Ink.Glow(Ink.Hex("f1a0c4"), 0.5f);
            for (int i = 0; i < 18; i++)
            {
                float x = R(-70, 70), z = R(85, 120), h = R(30, 75), w = R(8, 18);
                Ink.Box(SkylineRoot, new Vector3(x, h * 0.5f, z), new Vector3(w, h, R(8, 16)), far);
                if (i % 3 == 0) Ink.Box(SkylineRoot, new Vector3(x, h * 0.8f, z - 8.2f), new Vector3(w * 0.3f, 1.2f, 0.2f), farLit);
            }
            foreach (var side in new[] { -1, 1 })
                for (int i = 0; i < 6; i++)
                {
                    float h = R(30, 55);
                    Ink.Box(SkylineRoot, new Vector3(side * R(34, 50), h * 0.5f, R(-40, 70)), new Vector3(10, h, 12), far);
                }
        }

        public void AddLight(Vector3 pos, Color c, float range, float intensity)
        {
            var go = new GameObject("NeonLight");
            go.transform.SetParent(Root, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            Neons.Add(l);
        }
    }
}
