using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // Dao pays for propaganda (GDD-D135, Proposed; BOARD.md plan item 5). A State board torn down is one sim event, HlEv.PropagandaDown (A target index, B the pilot
    // credited or -1, X..Z the board's centre, V the scrap paid, 0 past the cap). On the frame of that event, views only (TDD-D16):
    //   the board     leaves the dressing mesh (HlDressing.TearBoard, by its Billboards.Place index), a pole or roof board hides
    //   the burst     paper chips in State red and pale paper, pink sparks; reduced effects halve them
    //   the rip       FeelCues: a quiet paper rip, rate-limited so a raked row of posters is a ripple, not a wall
    //   the chip      a pink "+1" over the board for the pilot who was paid (a partner's chip is theirs, not drawn here); once a raid, at the cap, a grey "DAO'S PAID OUT"
    //   the coin      the scrap tick, local pilot only
    // Pooled: at most MaxChips world chips (the oldest is reused), no allocation after the pool has been touched. Never strobes: one soft rise and fade, no flash.

    /// Pure numbers and the cue behind the tear; the EditMode tests read them.
    public static class PropagandaFeel
    {
        public const int MaxChips = 6, ChipSparks = 8, ChipPaper = 10, ChipPale = 6;
        public const float ChipLife = 1.1f, ChipRise = 2.2f, ChipHeight = 0.9f, ChipToward = 1.5f, RipGap = 0.04f, CoinVolume = 0.35f;
        public const string PaidText = "+", CapText = "DAO'S PAID OUT";

        /// The rip: quiet (a poster is not a kill), at the board, a hair of shake and nothing else; the burst is PropagandaFx's, so the cue carries none.
        public static Cue For(in HlEvent e) => new Cue { Sound = Sfx.PropRip, Volume = 0.55f, Pitch = 0.95f + (e.A % 5) * 0.025f, Trauma = 0.02f, World = true, Gap = RipGap };

        /// The text of the pay chip: "+1", or nothing when the board paid nothing (past the cap).
        public static string PayText(float v) => v >= 1f ? PaidText + Mathf.RoundToInt(v) : null;

        /// True once a pilot's paid scrap has reached the cap: the board that did it (or any after it) may show the PAID OUT chip, once.
        public static bool AtCap(int paid) => paid >= HlTune.PropCap;

        public static int Count(int n, bool reduced) => reduced ? Mathf.Max(1, n / 2) : n;

        /// A chip's alpha at age: full for the first 40 percent of its life, then fading out.
        public static float Alpha(float age) => age >= ChipLife ? 0f : 1f - Mathf.Clamp01((age - ChipLife * 0.4f) / (ChipLife * 0.6f));

        /// How far a chip has risen at age (ease out; steady and short with reduced effects).
        public static float Rise(float age, bool reduced) => (reduced ? 0.4f : 1f) * ChipRise * (1f - Mathf.Pow(1f - Mathf.Clamp01(age / ChipLife), 2f));
    }

    /// Draws the tear. Created by HlFeel after the dressing; cleared when the raid changes.
    public sealed class PropagandaFx : MonoBehaviour
    {
        sealed class Chip { public TextMesh Tm; public bool On; public float Age; public Vector3 At; public Color Col; }
        readonly Chip[] chips = new Chip[PropagandaFeel.MaxChips];
        HlRunner runner; HlFeel feel; Raid seen; bool capShown; int next; Font font; Material mat;
        static readonly Color Pink = HlPalette.Hex("ff4f9a"), Pale = HlPalette.Hex("f0d6da"), PaidOut = HlPalette.Hex("b9b4c8");
        public int Torn { get; private set; }
        public int ChipsShown { get; private set; }
        public int CapChips { get; private set; }
        public int ActiveChips { get { int n = 0; foreach (var c in chips) if (c != null && c.On) n++; return n; } }

        public void Init(HlRunner r, HlFeel f) { runner = r; feel = f; }

        void OnEnable() { if (runner != null) runner.SimEvent += OnSim; }
        void Start() { if (runner != null) { runner.SimEvent -= OnSim; runner.SimEvent += OnSim; } }
        void OnDisable() { if (runner != null) runner.SimEvent -= OnSim; }

        public void Clear() { for (int i = 0; i < chips.Length; i++) Off(chips[i]); capShown = false; next = 0; }

        static void Off(Chip c) { if (c == null) return; c.On = false; if (c.Tm != null) c.Tm.gameObject.SetActive(false); }

        void OnSim(HlEvent e)
        {
            if (e.Type != HlEv.PropagandaDown || runner == null || runner.Raid == null) return;
            var raid = runner.Raid;
            if (!ReferenceEquals(seen, raid)) { seen = raid; Clear(); }
            Torn++;
            var at = new Vector3(e.X, e.Y, e.Z);
            if (feel == null) return;
            // the board leaves the wall on the frame of its shot event (Place index of the target)
            if (e.A >= 0 && e.A < raid.Propaganda.Count) feel.Dressing.TearBoard(raid.Propaganda[e.A].Place);
            bool reduced = FeelSettings.Reduced;
            feel.Bursts.Floor(at.y - 3f);
            feel.Bursts.Emit(Burst.Chips, at, PropagandaFeel.Count(PropagandaFeel.ChipPaper, reduced), Vector3.down, 1.6f, HlPalette.GovRed);
            feel.Bursts.Emit(Burst.Chips, at, PropagandaFeel.Count(PropagandaFeel.ChipPale, reduced), Vector3.down, 1.6f, Pale);
            feel.Bursts.Emit(Burst.Sparks, at, PropagandaFeel.Count(PropagandaFeel.ChipSparks, reduced), Vector3.up, 1.2f, Pink);
            if (e.B != runner.LocalIdx) return;                       // the chip and the coin belong to the pilot who was paid
            string pay = PropagandaFeel.PayText(e.V);
            if (pay != null)
            {
                feel.Audio.Play(Sfx.Scrap, PropagandaFeel.CoinVolume, 1.15f, null);
                Show(at, pay, Pink);
            }
            if (!capShown && PropagandaFeel.AtCap(raid.PropagandaPaid(e.B)))
            {
                capShown = true; CapChips++;                          // once a raid, grey, a little higher than the +1 it follows
                Show(at + Vector3.up * 1.2f, PropagandaFeel.CapText, PaidOut);
            }
        }

        void Show(Vector3 at, string text, Color col)
        {
            if (runner.Cam != null) at += (runner.Cam.transform.position - at).normalized * PropagandaFeel.ChipToward;   // off the wall, toward the lens
            int slot = next; next = (next + 1) % chips.Length;                  // the oldest chip is reused when all are up
            var c = chips[slot] ?? (chips[slot] = Make());
            c.On = true; c.Age = 0f; c.At = at; c.Col = col; ChipsShown++;
            c.Tm.text = text; c.Tm.color = col; c.Tm.gameObject.SetActive(true);
            Place(c, 0f);
        }

        Chip Make()
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("propaganda chip"); go.transform.SetParent(transform, false);
            var tm = go.AddComponent<TextMesh>();
            tm.font = font; tm.fontStyle = FontStyle.Bold; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.fontSize = 64; tm.characterSize = 1f; tm.text = "Ag";
            var mr = go.GetComponent<MeshRenderer>();
            if (mat == null) { var sh = Shader.Find("GUI/Text Shader"); mat = sh != null ? new Material(sh) { name = "propaganda chip" } : font.material; if (sh != null) mat.mainTexture = font.material.mainTexture; }
            mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            float lineH = Mathf.Max(0.0001f, mr.bounds.size.y);       // size by measurement, as the garage tags do: one line is ChipHeight metres tall
            go.transform.localScale = Vector3.one * (PropagandaFeel.ChipHeight * 1.15f / lineH);
            return new Chip { Tm = tm };
        }

        void Place(Chip c, float age)
        {
            var t = c.Tm.transform; t.position = c.At + Vector3.up * PropagandaFeel.Rise(age, FeelSettings.Reduced);
            if (runner.Cam != null) t.rotation = runner.Cam.transform.rotation;
            var col = c.Col; col.a = PropagandaFeel.Alpha(age); c.Tm.color = col;
        }

        void Update()
        {
            if (runner != null && runner.Raid != null && !ReferenceEquals(seen, runner.Raid)) { seen = runner.Raid; Clear(); Torn = 0; }
            for (int i = 0; i < chips.Length; i++)
            {
                var c = chips[i]; if (c == null || !c.On) continue;
                c.Age += Time.unscaledDeltaTime;
                if (c.Age >= PropagandaFeel.ChipLife) { Off(c); continue; }
                Place(c, c.Age);
            }
        }

        void OnDestroy() { if (mat != null && mat != (font != null ? font.material : null)) { if (Application.isPlaying) Destroy(mat); else DestroyImmediate(mat); } }
    }
}
