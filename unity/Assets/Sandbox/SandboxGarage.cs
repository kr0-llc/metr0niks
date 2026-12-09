using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Hardlight.Lab;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;

namespace Metr0niks.Sandbox
{
    // Tune > Garage (plan 2026-12-09-sandbox-redesign, slice 9, goal G6): the item editor on the Sandbox mech.
    // - Fit any part (Parts.All by slot) at Mk I to III: a loadout copy through Raid.DevSetLoadout, as PushLive does, so armour keeps its fraction. "Fit starter"
    //   puts the starter parts back (the hand and the power levels stay).
    // - Derived numbers before and after (MechStats.Of under the raid's rules and part overrides), so a pick shows what it would do before it is fitted.
    // - The selected part's nine stat sliders (LabKnobs.PartsGroup, part.<id>.<Field>, seam 8c; no Cost or Rarity, EX-3) and, for the fitted items, the
    //   weapon sliders (LabKnobs group "Weapons": the 44 HlMoveTune.WeaponFields of seam 8b, plus the minigun's Gun* and the pile-bunker's Pile* knobs), grouped
    //   by item with a sub-heading each. All LIVE: SandboxApp pushes them on Rev (PushLive re-derives every mech).
    // - The item text (name, description, verb) with word counts against lore/style.md (an item description is at most 30 words). "Propose text" (Editor only)
    //   writes a draft to content/text/_proposed/<date>-sandbox-item-<id>.candidates.yaml with grounded_in empty for the lore-writer to ground: a .candidates
    //   file is a batch before the critic, so lore:check does not fail on the empty ids. Never under feedback/ (kr0's verdicts).
    public sealed class SandboxGarage
    {
        public const string NameField = "sb.garage.name", DescField = "sb.garage.desc", VerbField = "sb.garage.verb";
        public const int DescMaxWords = 30;   // lore/style.md: item description
        public const string WeaponsGroup = "Weapons";

        // ---- pure (the tests call these)

        public static List<PartDef> InSlot(Slot s)
        {
            var l = new List<PartDef>();
            foreach (var p in Parts.All) if (p.Slot == s) l.Add(p);
            return l;
        }

        /// A deep copy (fitted parts, wear, Mk, hand, power levels, crate pool), as the console's Clone.
        public static Loadout Copy(Loadout o)
        {
            var l = new Loadout();
            for (int i = 0; i < l.Fitted.Length; i++) l.Fitted[i] = o.Fitted[i];
            l.Hand = o.Hand != null ? (byte[])o.Hand.Clone() : Loadout.DefaultHand();
            Array.Copy(o.NetMk, l.NetMk, l.NetMk.Length); l.CratePool = o.CratePool;
            foreach (var kv in o.Wear) l.Wear[kv.Key] = kv.Value;
            foreach (var kv in o.Mk) l.Mk[kv.Key] = kv.Value;
            return l;
        }

        /// A copy with `id` in its slot at `mk` (1 to 3; Mk only changes a weapon's damage). id null puts the slot's starter back (none for Core and Shoulder).
        public static Loadout WithPart(Loadout o, Slot slot, string id, int mk)
        {
            var l = Copy(o);
            if (id == null) { l.Fitted[(int)slot] = Parts.Starter[(int)slot]; return l; }
            var p = Parts.Get(id);
            if (p == null || p.Slot != slot) throw new ArgumentException("no part " + id + " for the " + slot + " slot");
            l.Fitted[(int)slot] = id;
            mk = Math.Max(1, Math.Min(3, mk));
            if (mk > 1) l.Mk[id] = mk; else l.Mk.Remove(id);
            return l;
        }

        /// Every slot back to the starter part; the hand, the power levels and the crate pool stay.
        public static Loadout StarterOf(Loadout o)
        {
            var l = Copy(o);
            for (int i = 0; i < l.Fitted.Length; i++) l.Fitted[i] = Parts.Starter[i];
            l.Mk.Clear(); l.Wear.Clear();
            return l;
        }

        /// Fits l on the mech through the game's own swap (Raid.DevSetLoadout: armour keeps its fraction, stats derive under the raid's part overrides).
        /// keepAbility keeps a held beam and the shoulder cooldown (a power level change, as PushLive); a part swap resets them, as the game's swap does.
        public static void Fit(Raid raid, Mech m, Loadout l, bool keepAbility = false)
        {
            float be = m.BeamE, cd = m.AbilCd; bool lk = m.BeamLock, bm = m.Beaming;
            raid.DevSetLoadout(m, l);
            if (keepAbility) { m.BeamE = be; m.AbilCd = cd; m.BeamLock = lk; m.Beaming = bm; }
        }

        /// The shoulder active's cooldown under a tune (the siege mortar's MortarCd, the flash-vent's VentCd), 0 with no active.
        public static float ActiveCooldown(MechStats s, HlMoveTune t) =>
            s.Active == ActiveKind.Mortar ? t.MortarCd : s.Active == ActiveKind.FlashVent ? t.VentCd : 0f;

        public sealed class StatRow { public string Name; public float Before, After; public bool Differs => Math.Abs(After - Before) > 1e-4f; }

        /// The derived numbers a player feels, before and after, in one list.
        public static List<StatRow> Stats(MechStats a, MechStats b, HlMoveTune t)
        {
            var l = new List<StatRow>();
            void R(string n, float x, float y) => l.Add(new StatRow { Name = n, Before = x, After = y });
            R("Max armour", a.MaxArmor, b.MaxArmor); R("Armour bar", a.Armor, b.Armor); R("Power bar", a.Power, b.Power); R("Speed bar", a.Speed, b.Speed);
            R("Weight bar", a.Weight, b.Weight); R("Heat bar", a.Heat, b.Heat); R("Top speed x", a.TopSpeedMul, b.TopSpeedMul); R("Damage x", a.DmgMul, b.DmgMul);
            R("Heat drain /s", a.Drain, b.Drain); R("Dash cooldown s", a.DashCooldown, b.DashCooldown); R("Dash heat x", a.DashHeatMul, b.DashHeatMul);
            R("Leg turn x", a.LegTurnMul, b.LegTurnMul); R("Torso turn x", a.TorsoTurnMul, b.TorsoTurnMul);
            R("Gun Mk x", a.GunUp, b.GunUp); R("Heavy Mk x", a.HeavyUp, b.HeavyUp); R("Q Mk x", a.ActiveUp, b.ActiveUp);
            R("Q cooldown s", ActiveCooldown(a, t), ActiveCooldown(b, t));
            return l;
        }

        /// The weapon knob prefix of a part (its item's numbers in LabKnobs "Weapons"), or null for a part with none.
        public static string ItemPrefix(string partId)
        {
            switch (partId)
            {
                case "minigun": return "Gun";
                case "shotgun": return "Shotgun";
                case "rail": return "Rail";
                case "pile": return "Pile";
                case "buster": return "Buster";
                case "plasma": return "Plasma";
                case "winch": return "Winch";
                case "mortar": return "Mortar";
                case "vent": return "Vent";
                case "nanite": return "Nanite";
                default: return null;
            }
        }

        /// The item prefixes in garage order (gun arm, heavy arm, shoulder, core).
        public static string[] ItemPrefixes => new[] { "Gun", "Shotgun", "Rail", "Pile", "Buster", "Plasma", "Winch", "Mortar", "Vent", "Nanite" };

        /// The item a Weapons knob belongs to (its prefix), or null for the ring, ATB and combo knobs, which belong to no item.
        public static string ItemOf(string key)
        {
            foreach (var p in ItemPrefixes)
                if (key.StartsWith(p, StringComparison.Ordinal) && key.Length > p.Length && char.IsUpper(key[p.Length])) return p;
            return null;
        }

        /// The Weapons knobs grouped by item, in ItemPrefixes order, each group in slider order.
        public static List<KeyValuePair<string, List<Knob>>> WeaponGroups()
        {
            var l = new List<KeyValuePair<string, List<Knob>>>();
            foreach (var p in ItemPrefixes)
            {
                var ks = new List<Knob>();
                foreach (var k in LabKnobs.All) if (k.Group == WeaponsGroup && ItemOf(k.Key) == p) ks.Add(k);
                l.Add(new KeyValuePair<string, List<Knob>>(p, ks));
            }
            return l;
        }

        public static List<Knob> WeaponKnobs(string prefix)
        {
            foreach (var g in WeaponGroups()) if (g.Key == prefix) return g.Value;
            return new List<Knob>();
        }

        /// The part's nine stat knobs (part.<id>.<Field>), in field order.
        public static List<Knob> PartKnobs(string id)
        {
            var l = new List<Knob>();
            for (int f = 0; f < PartsTune.FieldCount; f++) { var k = LabKnobs.Find(PartsTune.Key(id, (PartField)f)); if (k != null) l.Add(k); }
            return l;
        }

        public static int Words(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return 0;
            return s.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).Length;
        }

        public static string ProposedDir => Path.Combine(LabPaths.Root, "content", "text", "_proposed");   // a getter: LabPaths.Root reads Application.dataPath

        public static string ProposalPath(string dir, string partId, DateTime now) =>
            Path.Combine(dir, now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "-sandbox-item-" + LabSession.SafeName(partId) + ".candidates.yaml");

        static string Q(string s) => "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", " ").Replace("\n", " ") + "\"";

        /// The draft batch: one line per non-empty text (description, verb, name), kind item, grounded_in empty for the lore-writer, status proposed.
        public static string ProposalYaml(PartDef p, string name, string desc, string verb, DateTime now)
        {
            string day = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var sb = new StringBuilder();
            sb.Append("# Sandbox Garage text proposal (Tune > Garage > Propose text), ").Append(day).Append(", part ").Append(p.Id).Append(" (").Append(p.Slot).Append(", ").Append(p.Rarity).Append(").\n");
            sb.Append("# A draft for the lore-writer: grounded_in is empty on purpose. Ground each line in lore ids (npm run lore:ask), run the critic, and kr0 accepts.\n");
            sb.Append("# The game reads the part text from Parts.All in unity/Assets/Core/Campaign/Parts.cs: an accepted line is copied there by hand.\n");
            void Line(string what, string text, string today, string context)
            {
                if (string.IsNullOrWhiteSpace(text)) return;
                sb.Append("- id: item.sandbox-").Append(p.Id).Append('.').Append(what).Append('\n');
                sb.Append("  kind: item\n  speaker: \"\"\n");
                sb.Append("  context: ").Append(Q(context + (string.IsNullOrEmpty(today) ? "" : "; today: " + today))).Append('\n');
                sb.Append("  text: ").Append(Q(text.Trim())).Append('\n');
                sb.Append("  grounded_in: []\n  status: proposed\n");
                sb.Append("  source: ").Append(Q("Sandbox Garage, " + day + ", propose text")).Append('\n');
            }
            Line("desc", desc, p.Desc, "Garage description of the " + p.Name + " (at most " + DescMaxWords + " words, " + Words(desc) + " now)");
            Line("verb", verb, p.Verb, "Garage one-line verb of the " + p.Name);
            Line("name", name, p.Name, "Garage name of the part " + p.Id);
            return sb.ToString();
        }

        /// Writes the draft under dir (content/text/_proposed in the repo; the tests pass a temp folder). Refuses a feedback/ folder and an empty text. A second
        /// proposal for the same part on the same day gets -2, -3 (a draft is never overwritten). Returns the path.
        public static string WriteProposal(string dir, PartDef p, string name, string desc, string verb, DateTime now)
        {
            if (LabPaths.IsFeedbackPath(dir)) throw new IOException("text proposals are never written under feedback/ (kr0's verdicts)");
            if (p == null) throw new ArgumentException("no part");
            if (string.IsNullOrWhiteSpace(desc) && string.IsNullOrWhiteSpace(verb) && string.IsNullOrWhiteSpace(name)) throw new InvalidOperationException("no text to propose");
            Directory.CreateDirectory(dir);
            const string Ext = ".candidates.yaml";
            string first = ProposalPath(dir, p.Id, now), stem = first.Substring(0, first.Length - Ext.Length), path = first;
            for (int n = 2; File.Exists(path); n++) path = stem + "-" + n + Ext;
            File.WriteAllText(path, ProposalYaml(p, name, desc, verb, now));
            return path;
        }

        // ---- the tab

        readonly LabSession session; readonly Func<Raid> raidOf; readonly Action<string> say;
        Slot slot = Slot.ArmR; string pick; int mk = 1;
        string textFor, editName = "", editDesc = "", editVerb = "";
        static readonly Color Orange = new Color(1f, 0.62f, 0.2f);

        public SandboxGarage(LabSession session, Func<Raid> raid, Action<string> say) { this.session = session; raidOf = raid; this.say = say; }

        public void Draw()
        {
            var raid = raidOf();
            if (raid == null || raid.Mechs.Count == 0) { GUILayout.Label("No raid running.", LabUi.Small, LabUi.Fit); return; }
            var m = raid.Mechs[0];
            GUILayout.Label("GARAGE (the Sandbox mech)", LabUi.Heading);
            GUILayout.Label("Fit any part at any Mk on this raid's mech (armour keeps its fraction). Part and weapon numbers push live and save in a tuning profile; the real garage and its prices are untouched.", LabUi.Small, LabUi.Fit);

            // the slots, three a row
            var slots = (Slot[])Enum.GetValues(typeof(Slot));
            for (int i = 0; i < slots.Length; i += 3)
            {
                GUILayout.BeginHorizontal();
                for (int j = i; j < i + 3 && j < slots.Length; j++) if (LabUi.Select(slot == slots[j], slots[j].ToString())) { slot = slots[j]; pick = null; }
                GUILayout.EndHorizontal();
            }
            string fitted = m.Loadout.Fitted[(int)slot];
            if (pick == null) { pick = fitted ?? (InSlot(slot).Count > 0 ? InSlot(slot)[0].Id : null); mk = m.Loadout.MkOf(pick); }
            GUILayout.Label("Fitted in " + slot + ": " + (fitted != null ? Parts.Get(fitted).Name + (Parts.Get(fitted).IsWeapon ? " Mk " + m.Loadout.MkOf(fitted) : "") : "nothing"), LabUi.Small, LabUi.Fit);
            foreach (var p in InSlot(slot))
                if (LabUi.Select(pick == p.Id, p.Name + (p.Id == fitted ? "   (fitted)" : "") + "   · " + p.Rarity)) { pick = p.Id; mk = m.Loadout.MkOf(p.Id); }
            var part = Parts.Get(pick);
            if (part == null) return;

            if (part.IsWeapon)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Mk", GUILayout.Width(36));
                for (int k = 1; k <= 3; k++) if (LabUi.Select(mk == k, "Mk " + k)) mk = k;
                GUILayout.EndHorizontal();
                GUILayout.Label("Each Mk above I adds " + Mathf.RoundToInt(raid.Rules.UpgradeDmg * 100f) + "% damage (RulesProfile.UpgradeDmg).", LabUi.Small, LabUi.Fit);
            }
            else mk = 1;
            GUILayout.BeginHorizontal();
            if (LabUi.Btn("Fit " + part.Name + (part.IsWeapon ? " Mk " + mk : ""), GUILayout.Height(30)))
            {
                Fit(raid, m, WithPart(m.Loadout, slot, part.Id, mk));
                say("Fitted " + part.Name + (part.IsWeapon ? " Mk " + mk : "") + ": armour " + Mathf.RoundToInt(m.Armor) + " / " + Mathf.RoundToInt(m.MaxArmor));
            }
            if (LabUi.Btn("Fit starter", GUILayout.Height(30), GUILayout.Width(110))) { Fit(raid, m, StarterOf(m.Loadout)); pick = null; say("Starter parts fitted"); }
            GUILayout.EndHorizontal();

            // derived numbers: now vs with the pick
            var now = m.Stats;
            var after = MechStats.Of(WithPart(m.Loadout, slot, part.Id, mk), raid.Rules, raid.Move.Parts);
            GUILayout.Label("DERIVED (now -> with " + part.Name + ")", LabUi.Heading);
            foreach (var r in Stats(now, after, raid.Move))
            {
                GUI.contentColor = r.Differs ? Orange : Color.white;
                GUILayout.Label(r.Name + ": " + SandboxEdit.Fmt(r.Before) + (r.Differs ? "  ->  " + SandboxEdit.Fmt(r.After) : ""), LabUi.Small, LabUi.Fit);
            }
            GUI.contentColor = Color.white;

            // the picked part's own numbers
            var pk = PartKnobs(part.Id);
            GUILayout.Label(part.Name.ToUpperInvariant() + " STATS", LabUi.Heading);
            GUILayout.Label("This part's numbers in every raid until reset (part." + part.Id + ".<Field>). Cost and rarity are economy: Apply to game only.", LabUi.Small, LabUi.Fit);
            foreach (var k in pk) SandboxEdit.Row(session, k, k.Key.Substring(PartsTune.KeyPrefix.Length + part.Id.Length + 1), "LIVE", say);
            int pc = SandboxEdit.CountChanged(session, pk);
            GUI.enabled = pc > 0;
            if (LabUi.Btn("Reset " + part.Name + " stats (" + pc + " changed)")) { SandboxEdit.ResetAll(session, pk); say(part.Name + " stats back to the defaults"); }
            GUI.enabled = true;

            // the fitted items' weapon numbers, a sub-heading per item
            GUILayout.Label("FITTED WEAPONS AND ITEMS", LabUi.Heading);
            var shown = new List<Knob>();
            foreach (var g in WeaponGroups())
            {
                bool on = false;
                foreach (var id in m.Loadout.Fitted) if (id != null && ItemPrefix(id) == g.Key) on = true;
                if (!on || g.Value.Count == 0) continue;
                string owner = null; foreach (var id in m.Loadout.Fitted) if (id != null && ItemPrefix(id) == g.Key) owner = Parts.Get(id).Name;
                GUILayout.Label(owner + " (" + g.Value.Count + ")", LabUi.Heading);
                foreach (var k in g.Value) { SandboxEdit.Row(session, k, k.Key, "LIVE", say); shown.Add(k); }
            }
            if (shown.Count == 0) GUILayout.Label("No fitted part has its own numbers.", LabUi.Small, LabUi.Fit);
            int wc = SandboxEdit.CountChanged(session, shown);
            GUI.enabled = wc > 0;
            if (LabUi.Btn("Reset the fitted items' numbers (" + wc + " changed)")) { SandboxEdit.ResetAll(session, shown); say("Fitted items' numbers back to the defaults"); }
            GUI.enabled = true;

            DrawText(part);
        }

        void DrawText(PartDef part)
        {
            if (textFor != part.Id) { textFor = part.Id; editName = part.Name ?? ""; editDesc = part.Desc ?? ""; editVerb = part.Verb ?? ""; }
            GUILayout.Label("TEXT", LabUi.Heading);
            GUILayout.Label("The game's text, editable here for a proposal only (the game keeps Parts.cs). Item description: at most " + DescMaxWords + " words (lore/style.md).", LabUi.Small, LabUi.Fit);
            GUILayout.Label("Name (" + Words(editName) + " words)", LabUi.Small, LabUi.Fit);
            GUI.SetNextControlName(NameField); editName = LabUi.Field(editName);
            int dw = Words(editDesc);
            GUI.contentColor = dw > DescMaxWords ? Orange : Color.white;
            GUILayout.Label("Description (" + dw + " / " + DescMaxWords + " words" + (dw > DescMaxWords ? ", too long" : "") + ")", LabUi.Small, LabUi.Fit);
            GUI.contentColor = Color.white;
            GUI.SetNextControlName(DescField); editDesc = GUILayout.TextArea(editDesc, LabUi.Fit);
            GUILayout.Label("Verb (" + Words(editVerb) + " words; one line, empty for none)", LabUi.Small, LabUi.Fit);
            GUI.SetNextControlName(VerbField); editVerb = LabUi.Field(editVerb);
            GUILayout.BeginHorizontal();
            if (LabUi.Btn("Undo edits")) { editName = part.Name ?? ""; editDesc = part.Desc ?? ""; editVerb = part.Verb ?? ""; }
            if (Application.isEditor)
            {
                if (LabUi.Btn("Propose text"))
                {
                    try { say("Proposed for the lore-writer (lore ids empty): " + WriteProposal(ProposedDir, part, editName, editDesc, editVerb, DateTime.Now)); }
                    catch (Exception e) { say("Not proposed: " + e.Message); }
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.Label(Application.isEditor ? "Propose text writes a draft to content/text/_proposed/ for the lore-writer and kr0; nothing in the game changes." : "Proposing text needs the Editor (a player build cannot reach the repo).", LabUi.Small, LabUi.Fit);
        }
    }
}
