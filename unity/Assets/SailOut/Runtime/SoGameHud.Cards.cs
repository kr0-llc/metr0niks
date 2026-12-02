using UnityEngine;

namespace SailOut
{
    // SoGameHud, the end cards: the EXTRACTED receipt (lines, BANKED, PAID) and the MECH DESTROYED card with the stage reached.
    // SailOut has no garage or bank yet, so BANKED is the run's scrap and the button reads RUN IT AGAIN (R).
    public partial class SoGameHud
    {
        sealed class RecData { public string Time, Armour; public int Kills, Vaults, VaultsAll, Scrap, CubesLeft, Pods; public float T0; }
        RecData rec; float failT0 = -1f;

        void CaptureReceipt()
        {
            var v = SoVault.Instance; var dr = SoDrones.Instance; var hp = SoHealth.Player;
            float t = mis.RunTime; int m = (int)t / 60;
            rec = new RecData
            {
                T0 = Time.unscaledTime, Time = $"{m}:{t - m * 60f:00.0}", Kills = dr ? dr.Kills : 0, Vaults = v ? v.Opened : 0, VaultsAll = v ? v.Count : 0,
                Scrap = v ? v.Scrap : 0, CubesLeft = v ? v.CubesAlive : 0, Pods = podsTaken, Armour = hp ? Mathf.CeilToInt(hp.Hp) + " / " + Mathf.CeilToInt(hp.Max) : "-"
            };
        }

        void Dim(float a) => SoHudDraw.Fill(new Rect(0f, 0f, sw, 1080f), new Color(0.06f, 0.05f, 0.13f, a));

        void Receipt()
        {
            if (rec == null) CaptureReceipt();
            float t = Time.unscaledTime - rec.T0, k = Mathf.Clamp01(t / 0.35f), e = 1f - (1f - k) * (1f - k);
            Dim(0.55f * e);
            float w = 620f, h = 700f;
            var c = new Vector2(sw * 0.5f, 500f + (1f - e) * 50f);
            var m = GUI.matrix;
            SoHudDraw.RotateAround(-1.2f, c);
            var r = new Rect(c.x - w * 0.5f, c.y - h * 0.5f, w, h);
            // the zigzag edge: ink and paper triangles along the bottom
            for (float x = r.x; x < r.xMax - 1f; x += 40f) { Tri(new Vector2(x + 20f, r.yMax + 26f), 46f, SoHudDraw.Ink); }
            SoHudDraw.Fill(new Rect(r.x - 3f, r.y - 3f, w + 6f, h + 3f), SoHudDraw.Ink);
            SoHudDraw.Fill(r, SoHudDraw.Paper);
            for (float x = r.x; x < r.xMax - 1f; x += 40f) { Tri(new Vector2(x + 20f, r.yMax + 22f), 40f, SoHudDraw.Paper); }

            float y = r.y + 14f;
            SoHudDraw.InkText(new Rect(r.x, y, w, 76f), "EXTRACTED", 69);
            SoHudDraw.Letter(new Rect(r.x, y + 70f, w, 30f), "KREW CHOP SHOP · THE UNDERCITY", 24, SoHudDraw.Hex("8a84a8"), TextAnchor.MiddleCenter);
            y += 118f;
            SoHudDraw.Dashes(r.x + 24f, r.xMax - 24f, y, SoHudDraw.Ink); y += 20f;
            float shown = Mathf.Clamp01((t - 0.3f) / 0.9f);
            Line(r, ref y, $"Cubes grabbed ×{rec.Scrap}", rec.Scrap.ToString(), false);
            Line(r, ref y, $"Vaults cracked ×{rec.Vaults}", rec.Vaults + " of " + rec.VaultsAll, false);
            Line(r, ref y, $"Drones downed ×{rec.Kills}", rec.Kills.ToString(), false);
            Line(r, ref y, $"Pods ×{rec.Pods}", rec.Pods.ToString(), false);
            Line(r, ref y, "Time · armour left", rec.Time + " · " + rec.Armour, false);
            Line(r, ref y, "Left on the floor", rec.CubesLeft + " lost", true);
            SoHudDraw.Dashes(r.x + 24f, r.xMax - 24f, y + 2f, SoHudDraw.Ink); y += 18f;
            SoHudDraw.InkText(new Rect(r.x + 30f, y, 300f, 70f), "BANKED", 60, SoHudDraw.Ink, TextAnchor.MiddleLeft);
            string bank = Mathf.RoundToInt(rec.Scrap * shown).ToString();
            SoHudDraw.InkText(new Rect(r.xMax - 330f, y, 300f, 70f), bank, 60, SoHudDraw.Ink, TextAnchor.MiddleRight);
            SoHudDraw.Gear(new Rect(r.xMax - 30f - SoHudDraw.Width(bank, 60) - 56f, y + 14f, 44f, 44f));
            if (t > 1.2f)
            {
                float st = Mathf.Clamp01((t - 1.2f) / 0.15f);
                SoHudDraw.Stamp(new Vector2(c.x, r.yMax - 60f), "PAID", 54, SoHudDraw.Teal, -5f, Mathf.Lerp(1.8f, 1f, st), st, false);
            }
            GUI.matrix = m;

            // the one button: RUN IT AGAIN (R)
            var b = new Rect(sw * 0.5f - 300f, 930f, 600f, 84f);
            SoHudDraw.Fill(new Rect(b.x + 4f, b.y + 5f, b.width, b.height), SoHudDraw.Ink);
            SoHudDraw.Fill(new Rect(b.x - 4f, b.y - 4f, b.width + 8f, b.height + 8f), SoHudDraw.Ink);
            SoHudDraw.Fill(b, SoHudDraw.Pink);
            SoHudDraw.Shout(b, "RUN IT AGAIN", 54);
            SoHudDraw.KeyCap(new Vector2(b.xMax + 64f, b.center.y), "R", 0.9f);
        }

        static void Tri(Vector2 c, float w, Color col)
        {
            // a downward triangle from two rotated half-width bars is clumsy; use the arrow texture turned to point down
            var m = GUI.matrix;
            GUI.color = col; SoHudDraw.ArrowPlain(c, 90f, w * 0.7f); GUI.color = Color.white; GUI.matrix = m;
        }

        void Line(Rect r, ref float y, string left, string right, bool muted)
        {
            var col = muted ? SoHudDraw.Muted : SoHudDraw.Ink;
            float lw = SoHudDraw.Width(left, 30, false), rw = SoHudDraw.Width(right, 30, false);
            SoHudDraw.Letter(new Rect(r.x + 30f, y, lw + 4f, 40f), left, 30, col);
            SoHudDraw.Letter(new Rect(r.xMax - 30f - rw - 4f, y, rw + 8f, 40f), right, 30, col, TextAnchor.MiddleRight);
            SoHudDraw.Dots(r.x + 30f + lw + 12f, r.xMax - 30f - rw - 12f, y + 28f, SoHudDraw.Hex("9a93b5"));
            y += 56f;
        }

        void Destroyed()
        {
            float t = failT0 < 0f ? 1f : Time.unscaledTime - failT0, k = Mathf.Clamp01(t / 0.3f), e = 1f - (1f - k) * (1f - k);
            Dim(0.6f * e);
            float w = 760f, h = 520f;
            var r = new Rect(sw * 0.5f - w * 0.5f, 270f + (1f - e) * 40f, w, h);
            SoHudDraw.Paper_(r, 4f);
            SoHudDraw.Shout(new Rect(r.x, r.y + 24f, w, 90f), "MECH DESTROYED", 80, SoHudDraw.State, TextAnchor.MiddleCenter, 3f);
            SoHudDraw.Letter(new Rect(r.x, r.y + 120f, w, 40f), "REACHED: " + lastStage, 34, SoHudDraw.Dark, TextAnchor.MiddleCenter);
            SoHudDraw.Dashes(r.x + 30f, r.xMax - 30f, r.y + 176f, SoHudDraw.Ink);
            SoHudDraw.InkText(new Rect(r.x + 40f, r.y + 196f, 160f, 40f), "LOST", 34, SoHudDraw.Ink, TextAnchor.MiddleLeft);
            SoHudDraw.Letter(new Rect(r.x + 40f, r.y + 236f, w - 80f, 40f), "This run's scrap and its progress.", 28, SoHudDraw.Dark);
            SoHudDraw.InkText(new Rect(r.x + 40f, r.y + 290f, 160f, 40f), "KEPT", 34, SoHudDraw.Ink, TextAnchor.MiddleLeft);
            SoHudDraw.Letter(new Rect(r.x + 40f, r.y + 330f, w - 80f, 40f), "Your frame and the map: SailOut has no garage yet.", 28, SoHudDraw.Dark);
            var b = new Rect(r.center.x - 230f, r.yMax - 110f, 460f, 74f);
            SoHudDraw.Fill(new Rect(b.x + 4f, b.y + 5f, b.width, b.height), SoHudDraw.Ink);
            SoHudDraw.Fill(new Rect(b.x - 4f, b.y - 4f, b.width + 8f, b.height + 8f), SoHudDraw.Ink);
            SoHudDraw.Fill(b, SoHudDraw.Pink);
            SoHudDraw.Shout(b, "RUN IT AGAIN", 48);
            SoHudDraw.KeyCap(new Vector2(b.xMax + 60f, b.center.y), "R", 0.85f);
        }
    }
}
