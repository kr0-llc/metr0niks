using System.Text;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.Ui
{
    // The mission briefing, between the garage's DROP IN and the raid: the district, the contract, the condition and the twist for this
    // level, the loadout the frame goes in with, and the replay code. Reads public state only. DEPLOY runs HlGame.DropIn (which writes the
    // in-raid mark before the first tick, as before); Back and Esc return to the garage. Solo only: co-op goes garage -> lobby -> ready.
    public sealed class BriefingScreen : MonoBehaviour
    {
        // The five districts of the climb (lore bible): level 1 to 5.
        public static readonly string[] Districts = { "Underpass", "Freight Yard", "Smelter Row", "Glass Quarter", "Terminus Yard" };

        HlGame game; Text level, plan, loadout, rules, seed; Button deploy;
        public GameObject Default => deploy.gameObject;

        public static BriefingScreen Create(HlGame g)
        {
            var c = HlUi.Canvas("HlBriefing", 30); c.transform.SetParent(g.transform, false);
            var s = c.gameObject.AddComponent<BriefingScreen>(); s.game = g; s.Build(); return s;
        }

        void Build()
        {
            var root = HlUi.Node(transform, "Briefing");
            HlUi.Img(root, "Shade", null, new Color(0.06f, 0.05f, 0.13f, 0.45f), Vector2.zero, new Vector2(4000, 3000), new Vector2(0.5f, 0.5f));
            var card = HlUi.Img(root, "Card", HlUi.Panel, HlUi.Paper, new Vector2(0, 10), new Vector2(1500, 900), new Vector2(0.5f, 0.5f)).rectTransform;
            HlUi.Label(card, "MISSION BRIEFING", 96, HlUi.Better, new Vector2(0, 380), new Vector2(1400, 110), TextAnchor.MiddleCenter, true, 4f);
            level = HlUi.Label(card, "", 48, HlUi.Ink0, new Vector2(0, 295), new Vector2(1400, 64), TextAnchor.MiddleCenter, true);
            plan = HlUi.Label(card, "", 34, HlUi.Ink0, new Vector2(-370, 80), new Vector2(660, 360), TextAnchor.UpperLeft);
            loadout = HlUi.Label(card, "", 32, HlUi.Ink0, new Vector2(370, 80), new Vector2(660, 360), TextAnchor.UpperLeft);
            rules = HlUi.Label(card, "", 30, HlUi.Ink0, new Vector2(0, -190), new Vector2(1400, 90), TextAnchor.UpperCenter);
            seed = HlUi.Label(card, "", 30, HlUi.Ink0, new Vector2(-520, -370), new Vector2(380, 80), TextAnchor.MiddleLeft);
            deploy = HlUi.Button(card, "DEPLOY", new Vector2(120, -370), new Vector2(520, 92), HlUi.Worse, () => game.DropIn(), 52);
            HlUi.Button(card, "BACK TO THE GARAGE", new Vector2(560, -370), new Vector2(380, 80), HlUi.Dark, () => game.ShowGarage(), 30);
        }

        public void Show(bool on) { gameObject.SetActive(on); if (on) Refresh(); }

        public static string DistrictName(int level) => Districts[Mathf.Clamp(level, 1, Districts.Length) - 1];

        void Refresh()
        {
            var c = game.Campaign; if (c == null) return;
            int lvl = c.Save.Level; int s = game.ChosenSeed;
            var next = game.NextRaidPreview();   // Foundry 6a review M6: an op step plays its own seed at the op's alert
            if (next.HasValue) { s = next.Value.seed; lvl = next.Value.level; }
            var p = LevelPlan.For(s, lvl);
            level.text = $"LEVEL {lvl} OF {Districts.Length} · {DistrictName(lvl).ToUpperInvariant()}";
            plan.text = $"<b>Contract: {LevelPlan.Name(p.Contract)}</b>\n{LevelPlan.Desc(RulesProfile.Default, p.Contract)}\n\n<b>Condition: {LevelPlan.Name(p.Condition)}</b>\n{LevelPlan.Desc(p.Condition)}\n\n<b>Twist</b>\n{LevelPlan.Desc(p.Twist)}";
            var sb = new StringBuilder("<b>Your frame</b>\n");
            var l = c.ToLoadout();
            for (int i = 0; i < Parts.SlotCount; i++) { var def = Parts.Get(l.Fitted[i]); sb.Append(((Slot)i).ToString()).Append(": ").Append(def != null ? def.Name : "empty").Append('\n'); }
            loadout.text = sb.ToString();
            rules.text = $"{TipText.BriefingLine}\nDying drops the climb back to level 1; the garage and the bank stay.";
            seed.text = $"<b>REPLAY {SeedCode.Code(s, lvl)}</b>";
        }
    }
}
