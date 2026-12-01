using System.Collections.Generic;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // Signs at three heights (ASSET-100 sign kit): stall signs 2 to 4 m flat on the wall (box, pill, round plate over a mouth, at most 0.6 m
    // proud), blade signs 4 to 10 m (blade on an arm, a 3-blade stack, an arrow, wire letters on a grille, at most 1.2 m proud and never inside
    // the street's 16 m lane), roof frames 12 m and up (UndercityPlan.Roofs). One sign per 4 m shop bay and a second on a quarter of them: about
    // 2.5 per 8 m of shop frontage. Colour by the shop: food amber, repair cyan or lime, bars violet or white, crew-friendly pink, all inside the
    // shop-neon allowance; a wall the allowance does not cover gets an unlit State notice now and then (white on red), never neon.
    public static partial class UndercityPlan
    {
        public const int ExtraShare = 15, NoticeShare = 18;   // K2: the second sign on a bay, was 25

        /// The shop kinds by share (orchestrator round 3): food 35, repair 25, bar 30, crew-friendly 10 percent of fronts.
        public const int FoodShare = 35, RepairShare = 25, BarShare = 30, CrewShare = 10;
        public static UcShop ShopOf(uint h)
        {
            uint k = h % 100u;
            return k < FoodShare ? UcShop.Food : k < FoodShare + RepairShare ? UcShop.Repair : k < FoodShare + RepairShare + BarShare ? UcShop.Bar : UcShop.Crew;
        }
        /// State fabric (State notices go only here): Slate and Stone. Indigo is Infra and Stacks (city-planning s4), not State.
        public static bool StateFabric(byte b) => b == Hardlight.Gen.Ink.Slate || b == Hardlight.Gen.Ink.Stone;
        /// No commerce frame on a roof of State or Infra fabric.
        public static bool StateOrInfra(byte b) => StateFabric(b) || b == Hardlight.Gen.Ink.Indigo;
        /// Crew pink only in the blade and roof bands: a crew shop's stall sign is white (round 3).
        public static UcColour StallColour(UcColour c) => c == UcColour.Crew ? UcColour.BarWhite : c;

        public static UcColour ShopColour(UcShop s, uint h)
        {
            switch (s)
            {
                case UcShop.Food: return UcColour.Food;
                case UcShop.Repair: return (h & 1) == 0 ? UcColour.Repair : UcColour.Salvage;
                case UcShop.Bar: return (h & 1) == 0 ? UcColour.Bar : UcColour.BarWhite;
                default: return UcColour.Crew;
            }
        }

        public static UcFlicker FlickerOf(uint h)
        {
            uint k = h % 100u;
            return k < 70 ? UcFlicker.Steady : k < 85 ? UcFlicker.Hum : k < 95 ? UcFlicker.Stutter : UcFlicker.DeadSegment;
        }

        // ---- the words (ASSET-101 r2: real English and traditional Chinese words by shop kind, kr0's mark 2026-11-22)

        /// The word kind a shop's sign speaks: food signs say food or market words, repair (cyan) repair or clinic, salvage (lime) repair or pawn,
        /// bars bar or hotel, crew-friendly shops crew words.
        public const int FoodWords = 70, RepairWords = 65, SalvageWords = 50, BarWords = 70;
        public static UcWordKind WordKind(UcShop s, UcColour shopColour, uint h)
        {
            uint k = h % 100u;
            switch (s)
            {
                case UcShop.Food: return k < FoodWords ? UcWordKind.Food : UcWordKind.Market;
                case UcShop.Repair: return shopColour == UcColour.Salvage ? (k < SalvageWords ? UcWordKind.Repair : UcWordKind.Pawn) : (k < RepairWords ? UcWordKind.Repair : UcWordKind.Clinic);
                case UcShop.Bar: return k < BarWords ? UcWordKind.Bar : UcWordKind.Hotel;
                default: return UcWordKind.Crew;
            }
        }

        /// The longest English word a face sets on one line (characters); a longer word shows its Chinese line. 0: Chinese only.
        public static int MaxEn(UcShape s)
        {
            switch (s)
            {
                case UcShape.SignBox: return 8;
                case UcShape.SignPill: return 7;
                case UcShape.SignArrow: return 8;
                case UcShape.SignGrille: case UcShape.RoofFrame: return 10;
                default: return 0;   // the round plate and the blades: Chinese (a blade top to bottom)
            }
        }

        /// The common signs (stall plates and blades) take only the unflagged words (no pun or colloquial form a reader may misread);
        /// the arrows, grilles and roof frames may take any. kr0's sign is a grille's alone (its letters in the crew's pink, the 0 slashed).
        public static bool Common(UcShape s) => s == UcShape.SignBox || s == UcShape.SignPill || s == UcShape.SignRound || s == UcShape.SignBlade || s == UcShape.SignBladeStack;

        static readonly List<int> cand = new List<int>();

        /// Sets p.Words and p.Script by the piece's shop (State notices carry none). One word a face, three on a blade stack.
        static void PickWords(Ctx c, ref UcPiece p, UcColour shopColour, uint h)
        {
            p.Words = null; p.Script = UcScript.Zh;
            var f = c.Font;
            if (f.Count == 0 || p.Shape == UcShape.StateNotice) return;
            var kind = WordKind(p.Shop, shopColour, h);
            bool vertical = p.Shape == UcShape.SignBlade || p.Shape == UcShape.SignBladeStack, round = p.Shape == UcShape.SignRound, common = Common(p.Shape);
            for (int pass = 0; pass < 2 && cand.Count == 0; pass++)
                foreach (int i in f.Of(kind))
                {
                    var w = f.Words[i];
                    if ((vertical || round) && w.ZhLatin) continue;
                    if (w.Kr0 && p.Shape != UcShape.SignGrille) continue;
                    if (pass == 0 && ((common && w.Flagged && !w.Kr0) || (round && w.Zh.Length > 2))) continue;
                    cand.Add(i);
                }
            if (cand.Count == 0) return;
            int n = p.Shape == UcShape.SignBladeStack ? 3 : 1;
            p.Words = new int[n];
            uint x = (h >> 7) | 1u;
            int at = (int)(x % (uint)cand.Count);
            for (int k = 0; k < n; k++) p.Words[k] = cand[(at + k) % cand.Count];   // a blade stack: three neighbouring words of the kind
            var first = f.Words[p.Words[0]];
            int maxEn = MaxEn(p.Shape);
            if (first.Kr0) p.Script = UcScript.En;
            else if (p.Shape == UcShape.RoofFrame && p.Big) p.Script = UcScript.Both;
            else if (maxEn > 0 && first.En.Length <= maxEn && ((h >> 21) & 1) == 0) p.Script = UcScript.En;
            else p.Script = UcScript.Zh;
            cand.Clear();
        }

        static void Signs(Ctx c, in BayAt b, uint h, List<UcPiece> list)
        {
            if (!b.Neon)
            {
                // a State notice on a wall no shop owns: white on red, unlit, at stall height
                // round 3 (city-planner item 2): only on State fabric
                if (b.StateFabric && b.Wall >= 5 && !b.Mouth && ((h >> 13) % 100u) < NoticeShare * 2)
                {
                    // the kerb at the bay's middle cell too (the lane rule measures there): a bay whose cells span a narrower alley and a 16 m street keeps its notice flat
                    float proud = Mathf.Min(0.08f, b.Kerb, Kerb(HlDressing.FreeRun(c.G, b.X, b.Y, b.Z, b.Dir)));
                    if (proud < 0.02f) return;
                    var p = new UcPiece { Shape = UcShape.StateNotice, Band = UcBand.Stall, Size = new Vector3(1.2f, 1.6f, proud), Colour = UcColour.StateRed, Lit = false, Flicker = UcFlicker.Steady };
                    Hang(c, b, ref p, 2.2f + 0.8f, (((h >> 15) & 3) - 1.5f) * 0.4f);
                    PickWords(c, ref p, p.Colour, h >> 3);
                    list.Add(p);
                }
                return;
            }
            if (b.NearVault) return;   // the vault's door face stays State: no shop sign beside it
            c.ShopBays++;
            var colour = ShopColour(b.Shop, H(b.X / 8, b.Y, b.Z / 8, 300 + b.Dir, c.Seed));
            bool bladeFirst = ((h >> 17) & 1) == 0;
            bool extra = ((h >> 19) % 100u) < ExtraShare;
            bool blade = false, stall = false;
            if (bladeFirst) { blade = Blade(c, b, h, colour, -0.6f, list); if (!blade) stall = Stall(c, b, h, colour, 0f, list); }
            else { stall = Stall(c, b, h, colour, -0.6f, list); if (!stall) blade = Blade(c, b, h, colour, 0f, list); }
            if ((blade || stall) && extra)
            {
                uint h2 = H(b.X, b.Y, b.Z, 50 + b.Dir, c.Seed);
                if (!stall) Stall(c, b, h2, colour, 0.9f, list); else if (!blade) Blade(c, b, h2, colour, 1.2f, list);
            }
        }

        // Keeps a piece of width w inside its 4 m bay.
        static float InBay(float along, float w) { float m = Mathf.Max(0f, Bay * 0.5f - w * 0.5f); return Mathf.Clamp(along, -m, m); }

        // Sets a wall piece's position: centred at height y over the bay's floor, shifted along the wall, standing Size.z out.
        static void Hang(Ctx c, in BayAt b, ref UcPiece p, float y, float along)
        {
            var side = new Vector3(-b.N.z, 0f, b.N.x);
            p.Pos = b.Face + side * along + b.N * (p.Size.z * 0.5f) + Vector3.up * y;
            p.Dir = b.Dir; p.Proud = p.Size.z; p.Floor = b.Y; p.Cx = b.X; p.Cy = b.Y; p.Cz = b.Z; p.Shop = b.Shop;
            p.Chunk = ChunkAt(c, b.X, Mathf.Min(b.Y + Mathf.FloorToInt(y), b.Y + b.Wall - 1), b.Z);
        }

        static bool Stall(Ctx c, in BayAt b, uint h, UcColour colour, float along, List<UcPiece> list)
        {
            float cap = Mathf.Min(StallProud, b.Kerb, b.Free * 0.4f);
            if (cap < 0.1f || b.Wall < 5) return false;
            var shape = b.Mouth && ((h >> 21) & 1) == 0 ? UcShape.SignRound : (UcShape)((h >> 22) % 3u);
            Vector3 size;
            switch (shape)
            {
                case UcShape.SignRound: size = new Vector3(0.9f, 0.9f, 0.25f); break;
                case UcShape.SignPill: size = new Vector3(2.2f, 0.7f, 0.3f); break;
                default: size = new Vector3(2.6f, 0.8f, 0.35f); break;
            }
            if (b.Mouth) { float s = 0.6f / size.y; if (s < 1f) { size.x *= s; size.y = 0.6f; } }   // over a mouth: between the awning (3.3 m) and 4 m
            size.z = Mathf.Min(size.z, cap);
            float lo = b.Mouth ? 3.3f : StallLo + 0.2f, hi = StallHi;
            float y = lo + size.y * 0.5f + ((h >> 24) & 7) / 7f * Mathf.Max(0f, hi - lo - size.y);
            var p = new UcPiece { Shape = shape, Band = UcBand.Stall, Size = size, Colour = StallColour(colour), Lit = true, Flicker = FlickerOf(h >> 7) };
            Hang(c, b, ref p, y, b.Mouth && shape == UcShape.SignRound ? 0f : InBay(along, size.x));
            PickWords(c, ref p, colour, h >> 5);
            list.Add(p);
            Puddle(c, b, p, h >> 9, list);
            return true;
        }

        static bool Blade(Ctx c, in BayAt b, uint h, UcColour colour, float along, List<UcPiece> list)
        {
            var shape = (UcShape)((int)UcShape.SignBlade + (int)((h >> 25) % 4u));
            float cap = Mathf.Min(BladeProud, b.Kerb, b.Free * 0.4f);
            Vector3 size;
            switch (shape)
            {
                case UcShape.SignBlade: size = new Vector3(0.3f, 3f + ((h >> 27) & 3) * 0.8f, cap); break;       // a blade on an arm: tip at the cap
                case UcShape.SignBladeStack: size = new Vector3(1.3f, 3f + ((h >> 27) & 3) * 0.6f, cap); break;   // three blades on one arm
                case UcShape.SignArrow: size = new Vector3(2.4f, 1.0f, Mathf.Min(0.5f, cap)); break;
                default: size = new Vector3(3.2f, 2.0f, Mathf.Min(0.4f, cap)); break;                              // wire letters on a grille
            }
            bool jut = shape == UcShape.SignBlade || shape == UcShape.SignBladeStack;
            if (size.z < (jut ? 0.8f : 0.15f)) return false;
            float top = Mathf.Min(BladeHi, b.Wall), room = top - BladeLo - size.y;
            if (room < 0f) return false;
            float y = BladeLo + size.y * 0.5f + ((h >> 29) & 7) / 7f * room;
            var p = new UcPiece { Shape = shape, Band = UcBand.Blade, Size = size, Colour = colour, Lit = true, Flicker = FlickerOf(h >> 11) };
            Hang(c, b, ref p, y, InBay(along, size.x));
            PickWords(c, ref p, colour, h >> 6);
            list.Add(p);   // K2: no puddle under a blade (only a stall sign's lit puddle stays)
            return true;
        }
    }
}
