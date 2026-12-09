using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Dev
{
    // The dev and playtest command engine. One line is one command; "a; b" runs both. Every command works between ticks
    // (the console, the Unity CLI and a build flag all call it outside Raid.Step; timed script steps run in the runner's
    // BeforeStep hook), so it always lands on a tick boundary. In a networked session each command follows its co-op policy
    // (NetPolicy): the host's raid commands go into the frame through NetQueue, my own save is free in the lobby, the rest is off.
    // Solo is unchanged. Nothing here touches kr0's save: the first command that could write it moves the session to a temp folder (EnsureSandbox).
    public sealed partial class DevConsole
    {
        public readonly DevContext Ctx;
        public readonly DevSession Session;
        readonly List<Cmd> cmds = new List<Cmd>();
        public readonly List<string> History = new List<string>();

        sealed class Cmd { public string Name, Args, Help; public Func<string[], string> Run, NetRun; public bool Mutates = true; public NetPolicy Net; public Taint Taints; }

        /// TDD-D50 (Accepted, kr0 2026-11-19; exploit-hunter EX-1): what a command's successful run does to the campaign's dev mark.
        public enum Taint : byte
        {
            None,       // views, reads, loads (resume keeps the code's own mark) and a fresh campaign (freshsave starts clean)
            Campaign,   // edits the campaign (my own save): marks it, solo and in the co-op lobby (a)
            SoloRaid,   // changes what a solo raid banks: marks the campaign in solo only; in co-op a host op marks the raid Dev.Used instead (b)
            SoloRules,  // the next raid's numbers (`tune`, `bosses`): marks in solo only when they end up not the default; in co-op the host's Setup makes a dev room (round 2, EX-1)
        }

        /// Whether a command with this taint marks the campaign here (net: a networked session).
        public static bool MarksCampaign(Taint t, bool net) => t == Taint.Campaign || ((t == Taint.SoloRaid || t == Taint.SoloRules) && !net);

        /// The next raid's tune or rules are a dev console's (HlGame.DevRules on the runner).
        bool NextRaidIsDev() { var run = Ctx.Run; return run != null && HlGame.DevRules(run.Tune, run.Rules); }

        /// TDD-D50 round 2 (EX-2, review M1): the campaign was replaced (HlGame.CampaignReplaced, wired by HlDev): the session's switches stay with the old one.
        public void OnCampaignReplaced() { Session.Flags = default; }

        /// This console marked the campaign dev at least once (also with no running game, so a bare-raid test can see it).
        public bool MarkedDev { get; private set; }

        /// Marks the campaign dev (TDD-D50): the running game's campaign, when there is one. DevScenario calls it for the fields it applies directly.
        public void MarkDevCampaign() { MarkedDev = true; Ctx.Game?.MarkDevCampaign(); }

        /// The taint of a registered command (tests, the hand-off table), as PolicyOf gives its co-op policy.
        public Taint TaintOf(string name) { foreach (var c in cmds) if (c.Name == name) return c.Taints; throw new ArgumentException("no command " + name); }

        static bool IsError(string res) => res != null && res.StartsWith("error", StringComparison.Ordinal);
        string CampaignCodeNow() { var g = Ctx.Game; return g != null && g.Campaign != null ? g.ResumeCode() : null; }

        /// What a command may do in a networked session. Solo ignores it.
        public enum NetPolicy : byte
        {
            Any,        // view or local only, no network (camera, HUD, screenshot, log): runs on every machine
            Lobby,      // my own sandboxed save: in the co-op lobby or garage, refused while a co-op raid runs
            HostRaid,   // the sim: host only, during the co-op raid, and it rides the host's input to every machine (NetQueue)
            HostLobby,  // the host's raid setup (the tune): host only, in the lobby
            Off,        // off in co-op
        }

        /// The co-op host's dev state on its way into the frame (stamped by HlRunner.SampleLocal through DevHost).
        public readonly NetDevQueue NetQueue = new NetDevQueue();

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        public static readonly string[] CameraNames = { "chase", "far", "shoulder", "topdown" };

        // Loadout presets by Slot order: Core, Arm-R, Arm-L, Shoulder, Legs, Reactor (null = the starter part).
        public static readonly Dictionary<string, string[]> Presets = new Dictionary<string, string[]>
        {
            { "starter",    new string[] { null, "minigun", "pile", null, "jets", "mk1" } },
            { "tank",       new string[] { "slag", "shotgun", "buster", "cryo", "treads", "mk3" } },
            { "sniper",     new string[] { "composite", "rail", "winch", "uplink", "strider", "fusion" } },
            { "demolition", new string[] { "slag", "minigun", "plasma", "mortar", "treads", "mk3" } },
            { "runner",     new string[] { "composite", "minigun", "pile", "vent", "strider", "fusion" } },
            { "brawler",    new string[] { "nanite", "shotgun", "buster", "cryo", "strider", "mk2" } },
        };

        public DevConsole(DevContext ctx, DevSession session = null)
        {
            Ctx = ctx; Session = session ?? new DevSession();
            Register();
        }

        // ---- running

        public string Run(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            var sb = new StringBuilder();
            foreach (var part in text.Split(new[] { ';', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var line = part.Trim(); if (line.Length == 0) continue;
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(Exec(line));
            }
            return sb.ToString();
        }

        public string Exec(string line)
        {
            var a = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (a.Length == 0) return "";
            var name = a[0].ToLowerInvariant();
            foreach (var c in cmds)
            {
                if (c.Name != name) continue;
                bool net = Ctx.Net;
                if (net) { var no = Refuse(c); if (no != null) return no; }
                bool marks = MarksCampaign(c.Taints, net);
                string before = marks && c.Taints == Taint.Campaign ? CampaignCodeNow() : null;
                try
                {
                    var res = net && c.Net == NetPolicy.HostRaid ? c.NetRun(a) : c.Run(a);
                    if (marks && !IsError(res) && (c.Taints != Taint.SoloRules || NextRaidIsDev())) MarkDevCampaign();   // TDD-D50: before the room hears my new build
                    if (c.Mutates) Ctx.Game?.RefreshUi();                                        // the screen shows the change at once
                    if (net && (c.Net == NetPolicy.Lobby || c.Net == NetPolicy.HostLobby)) Ctx.Game?.PushPilot();   // the room sees my new build
                    return res;
                }
                catch (Exception e)
                {
                    // a bad argument marks nothing; a run that changed the campaign and then failed is still a dev edit
                    if (marks && c.Taints == Taint.Campaign && CampaignCodeNow() != before) { MarkDevCampaign(); if (net) Ctx.Game?.PushPilot(); }
                    return "error: " + e.Message;
                }
            }
            return "error: unknown command '" + name + "' (try: help)";
        }

        // A command's co-op refusal, or null when it may run here.
        string Refuse(Cmd c)
        {
            switch (c.Net)
            {
                case NetPolicy.Off: return "error: " + c.Name + " is off in co-op";
                case NetPolicy.HostRaid:
                    if (Ctx.Guest) return "error: " + c.Name + " is host only in co-op";
                    if (!Ctx.NetRaid) return "error: " + c.Name + " needs the co-op mission (drop in first)";
                    return null;
                case NetPolicy.HostLobby:
                    if (Ctx.Guest) return "error: " + c.Name + " is host only in co-op";
                    if (Ctx.NetRaid) return "error: " + c.Name + " works in the co-op lobby only";
                    return null;
                case NetPolicy.Lobby:
                    if (Ctx.NetRaid) return "error: " + c.Name + " works in the co-op lobby only (your own save)";
                    return null;
                default: return null;
            }
        }

        public IEnumerable<string> CommandNames() { foreach (var c in cmds) yield return c.Name; }

        /// The co-op policy of a registered command (tests, the hand-off table).
        public NetPolicy PolicyOf(string name) { foreach (var c in cmds) if (c.Name == name) return c.Net; throw new ArgumentException("no command " + name); }

        void Add(string name, string args, string help, NetPolicy net, Func<string[], string> run, bool mutates = true, Func<string[], string> netRun = null, Taint taints = Taint.None)
        {
            if (net == NetPolicy.HostRaid && netRun == null) throw new ArgumentException(name + ": a host mission command needs its co-op path");
            cmds.Add(new Cmd { Name = name, Args = args, Help = help, Run = run, Mutates = mutates, Net = net, NetRun = netRun, Taints = taints });
        }

        // ---- the commands

        void Register()
        {
            Add("help", "", "list the commands", NetPolicy.Any, a => Help(), false);
            Add("level", "N", "set the climb alert 1..5 (in a mission: and restart it)", NetPolicy.Lobby, a => SetLevel(Int(a, 1), Ctx.Game != null && Ctx.Game.Phase == Phase.Raid), taints: Taint.Campaign);
            Add("wave", "N", "jump the mission to step N (1 to 5), clearing the field: an Uplink's stage (1 the drop, 2 to 4 after the first, second and third splice, 5 the boss fight), a Liberation's N", NetPolicy.HostRaid, a => Wave(Int(a, 1)), true, a => NetWave(Int(a, 1)), taints: Taint.SoloRaid);
            Add("stop", "N [a|b]", "in a Convoy: jump the truck to stop N (1 to 9; one route since GDD-D183, a or b is ignored), every stop before it cleared", NetPolicy.Off, a => Stop(Int(a, 1), a.Length > 2 ? a[2] : ""), taints: Taint.SoloRaid);
            Add("race", "SECONDS", "in a Convoy: set the FIREWALL clock (0 or more seconds; 0 starts overtime at once); the clock runs from there", NetPolicy.Off, a => Race(Num(a, 1)), taints: Taint.SoloRaid);
            Add("seed", "S", "set the mission seed (a number, a word, or a code like 1234-L2); takes effect on restart", NetPolicy.Off, a => SetSeed(Rest(a, 1)));
            Add("restart", "", "drop in again on the current seed and level", NetPolicy.Off, a => Restart(), taints: Taint.Campaign);
            Add("scrap", "N", "set the banked scrap (the garage wallet)", NetPolicy.Lobby, a => SetBank(Int(a, 1)), taints: Taint.Campaign);
            Add("rscrap", "N", "set the scrap this mission carries", NetPolicy.Off, a => RaidScrap(Int(a, 1)), taints: Taint.SoloRaid);
            Add("bandwidth", "N", "set your own Netsight Bandwidth 0..100", NetPolicy.Off, a => Bandwidth(Num(a, 1)), taints: Taint.SoloRaid);
            Add("heat", "N", "set the mech's heat 0..100", NetPolicy.Off, a => Heat(Num(a, 1)), taints: Taint.SoloRaid);
            Add("armor", "N", "set the mech's armour (above the max raises the max)", NetPolicy.Off, a => Armor(Num(a, 1)), taints: Taint.SoloRaid);
            Add("atb", "full|empty", "fill or empty the heavy's ATB", NetPolicy.Off, a => Atb(Arg(a, 1)), taints: Taint.SoloRaid);
            Add("give", "PART", "own and fit a part (minigun shotgun rail pile buster winch plasma cryo vent mortar jets strider treads composite slag nanite mk1 mk2 mk3 fusion)", NetPolicy.Lobby, a => Give(Arg(a, 1)), taints: Taint.Campaign);
            Add("fit", "SLOT PART", "fit a part in core|armr|arml|shoulder|legs|reactor (owning it for free)", NetPolicy.Lobby, a => Fit(Arg(a, 1), Arg(a, 2)), taints: Taint.Campaign);
            Add("loadout", "PRESET", "fit a whole build: " + string.Join(" ", new List<string>(Presets.Keys).ToArray()), NetPolicy.Lobby, a => Preset(Arg(a, 1)), taints: Taint.Campaign);
            Add("hand", "P1 P2 [P3]", "set the Netsight powers in the slots: two or three of blackout decoy supply (ids 1, 4, 5); a third power opens slot 3 and Supply unlocks it", NetPolicy.Lobby, a => Hand(a), taints: Taint.Campaign);
            Add("unlock", "supply|slot3", "dev only: unlock Supply or the third hand slot (the real unlock rule is open)", NetPolicy.Lobby, a => Unlock(Arg(a, 1)), taints: Taint.Campaign);
            Add("cast", "POWER [ahead M]", "cast blackout, decoy or supply at a point ahead of the mech (default 30 m), spending Bandwidth", NetPolicy.Off, a => Cast(a), taints: Taint.SoloRaid);
            Add("god", "on|off", "no damage taken", NetPolicy.HostRaid, a => Flag("god", OnOff(a, 1)), true, a => NetFlag("god", OnOff(a, 1)), taints: Taint.SoloRaid);
            Add("truckgod", "on|off", "the Convoy truck takes no damage; clamps and the clock still run (playtest aid; the raid banks nothing)", NetPolicy.HostRaid, a => Flag("truckgod", OnOff(a, 1)), true, a => NetFlag("truckgod", OnOff(a, 1)), taints: Taint.SoloRaid);
            Add("noclip", "on|off", "move through chunks and fly (Space up, Ctrl down)", NetPolicy.Off, a => Flag("noclip", OnOff(a, 1)), taints: Taint.SoloRaid);
            Add("freeze", "on|off", "enemies do not act", NetPolicy.HostRaid, a => Flag("freeze", OnOff(a, 1)), true, a => NetFlag("freeze", OnOff(a, 1)), taints: Taint.SoloRaid);
            Add("infinite", "heat|bandwidth|ammo on|off", "heat stays 0 / Bandwidth stays full / cutter energy and shoulder cooldown never run out", NetPolicy.HostRaid, a => Flag("inf" + Arg(a, 1).ToLowerInvariant(), OnOff(a, 2)), true, a => NetFlag("inf" + Arg(a, 1).ToLowerInvariant(), OnOff(a, 2)), taints: Taint.SoloRaid);
            Add("timescale", "X", "step the sim faster or slower (0.05..8); the tick itself stays 60 Hz", NetPolicy.Off, a => TimeScale(Num(a, 1)), taints: Taint.SoloRaid);
            Add("tune", "[FIELD VALUE | reset | profile NAME|none]", "set a tune field (MechScale, GunRange, DroneSight, DroneRange, WalkerEngage, or any HlMoveTune number) for the next restart; `tune profile NAME` loads a Sandbox tuning profile; no args lists the changes", NetPolicy.HostLobby, a => Tune(a), taints: Taint.SoloRules);
            Add("bosses", "warden|juggernaut", "GDD-D133's switch for the next restart: warden = the Juggernaut on wave 3 (the overpass, GDD-D134) and the Warden at the Uplink; juggernaut = today's rules", NetPolicy.HostLobby, a => Bosses(a), taints: Taint.SoloRules);
            Add("spawn", "KIND [elite] [n] [at X Z | ahead M] [ring]", "drop enemies in: drone walker sniper tick bulwark boss (default 25 m ahead, in a row; ring spreads them round the point)", NetPolicy.HostRaid, a => Spawn(a), true, a => NetSpawn(a), taints: Taint.SoloRaid);
            Add("clear", "[queue]", "remove every living enemy (no credit); 'queue' also empties the rest of the wave", NetPolicy.HostRaid, a => Clear(a), true, a => NetClear(a), taints: Taint.SoloRaid);
            Add("win", "", "solo Liberation (First Light): win the mission now: skip to the last wave, break the cameras, fill the zone, kill the field as it lands; the usual extract follows", NetPolicy.Off, a => Win(), taints: Taint.SoloRaid);
            Add("killall", "", "kill every living enemy with credit (scrap, Bandwidth, stats)", NetPolicy.HostRaid, a => KillAll(), true, a => NetOp(DevOps.KillAll, 0, "killall"), taints: Taint.SoloRaid);
            Add("crackdown", "N", "set the Alert Level meter to N points (tier 1 at " + HlTune.CrackFirst + ", then one every " + HlTune.CrackStep + ", no top; co-op up to " + short.MaxValue + ")", NetPolicy.HostRaid, a => Crackdown(Int(a, 1)), true, a => NetOp(DevOps.Crackdown, (short)Math.Max(0, Math.Min(short.MaxValue, Int(a, 1))), "alert " + Int(a, 1)), taints: Taint.SoloRaid);
            Add("boss", "", "drop the boss 40 m ahead", NetPolicy.HostRaid, a => Spawn(new[] { "spawn", "boss", "ahead", "40" }), true, a => NetSpawn(new[] { "spawn", "boss" }), taints: Taint.SoloRaid);
            Add("tp", "X Z | pod | enemy", "teleport the mech to a point, the nearest pod or the nearest enemy", NetPolicy.Off, a => Tp(a), taints: Taint.SoloRaid);
            Add("relays", "[splice N|all|tp N]", "the Uplink's relays (GDD-D167): list each with its place, state and distance from you; splice N (or all) splices it as the sim does (host only in co-op); tp N stands you at it (solo)", NetPolicy.Any, a => Relays(a), false);
            Add("droids", "[list|fix|spawn repair|overclock [broken]]", "the field repair droids (GDD-D278): list each with its kind, state and distance from you; fix repairs every broken one at once; spawn puts a droid 10 m ahead of your aim (working, or broken); fix and spawn are host only in co-op", NetPolicy.Any, a => Droids(a), false);
            Add("libcams", "[break N|all]", "the Liberation's State cameras (GDD-D214): list each with its place, state and distance from you; break N (or all) breaks it as a hit does (solo)", NetPolicy.Off, a => LibCams(a));
            Add("cam", "chase|far|shoulder|topdown", "switch the camera view", NetPolicy.Any, a => Cam(Arg(a, 1)));
            Add("look", "old|new|<switch> on|off|night auto|on|off|0..1|statefleet 0|1|2|quality low|high|celband 0..1|celline <px>|celenemy <px>|lineweight 0..1|kitwalls warm|slate|shader plain|ink|cel|celall|flat|flatsteps|flatshadow|flatgrade", "A/B the district look: old (night off, the rest off) or new (night auto, the six on, rain off), or flip one of night decals signrule stateskin kinds neon rain boards props boardwords cel facade signwords roofs kit ground undercity uchousing heroes smoke smog; smog is the Foundry smog day (dark steel-teal sky over a sodium-brown horizon, no cumulus or sun, a dim key, distance haze, a dark fog; off by default, view only, off is the Foundry as before, other districts never change); uchousing is the Undercity housing kit over the voxel blocks (storefront bays, AC rows, crowns, the walled block's gate and the terrace's shacks; on by default, view only, off shows the voxel massing with the undercity dressing); undercity is the Undercity's signs at three heights, lit shop mouths, roof clutter and lines, puddles, rain and fog at night (on by default, view only, off is the district as before); kit is the Foundry Belt building kit on the halls and the shed (off by default, view only); heroes is the Foundry's cooling tower, stack and pipe run past the north edge (on by default, drawn with the kit, view only); smoke is the Foundry's stack smoke, cooling-tower vapour and furnace fumes over the heroes (on by default, drawn with the heroes, view only; quality low halves it, reduced effects slow it; off under look old); ground is the Foundry's industrial floor (slabs, joints, trenches, rails, bay numbers, stains; on by default, view only, off is the floor as before); cel is the flat two-band shading and thick mech outline (celband the light threshold, celline and celenemy the outline px at 1080p); lineweight is the world line hierarchy (0 = the even line, 1 = full, the default); kitwalls is the kit's hall walls (warm rust-brown, the default, kr0 2026-11-20, or slate); night is auto (the mission's day-to-night blend, a mission starts in day), on (1), off (0) or a fixed 0..1; statefleet is the State colour family (0 old one-red, 1 the red ramp, 2 red, gunmetal, white, grey and sodium orange); quality low drops spill lights, LUT, bloom and rain; no args shows them", NetPolicy.Any, a => Look(a), false);
            Add("viewdump", "[METRES]", "log every enemy within METRES (default 60) of the camera: distance, camera-relative bearing and height, and each renderer's enabled, forceRenderingOff, isVisible and bounds (kr0 report 905b9c98: type it while a mob is missing from view)", NetPolicy.Any, a => ViewDump(a.Length > 1 ? Num(a, 1) : 60f));
            Add("jug", "[v5|r12] | charge funny|gallop | block dome|plates", "the Juggernaut's body (GDD-D268, view only): v5 = the Robot V5 skinned model playing its clips, the weak point on its back skull (the default); r12 = the Tripo r12 parts and the procedural gait. charge: the funny run (default) or the gorilla gallop on the charge; block: the sumo block under the slogan dome (default) or the old block with the arm shield. No args shows all three", NetPolicy.Any, a => Jug(a), false);
            Add("cover", "on|off", "the cover rule (an enemy behind a block is not drawn, kr0 2026-11-29): off draws enemies through cover; use it when mobs vanish from an angle (report 905b9c98)", NetPolicy.Any, a => Cover(Arg(a, 1)));
            Add("netsight", "open|close", "open or close the Netsight map", NetPolicy.Any, a => Netsight(Arg(a, 1)));
            Add("hud", "on|off", "show or hide the HUD", NetPolicy.Any, a => Hud(OnOff(a, 1)));
            Add("photo", "on|off", "photo mode: the HUD off and every world guide hidden (Strike beacons and outlines, the Convoy route, the torso reticle and its line, the extract column, the build stamp); off restores them", NetPolicy.Any, a => Photo(a), false);
            Add("screenshot", "[name]", "save a PNG to the -hlshots folder (default Temp/shots)", NetPolicy.Any, a => Shot(a.Length > 1 ? a[1] : null), false);
            Add("log", "state", "one JSON line of the key mission state", NetPolicy.Any, a => Arg(a, 1).ToLowerInvariant() == "state" ? LogState() : "error: log state", false);
            Add("code", "", "print the save code for the current campaign (also the SAVE CODE button on the garage, pause and report screens)", NetPolicy.Any, a => Code(), false);
            Add("resume", "CODE", "load a campaign from a save code (not during a mission)", NetPolicy.Lobby, a => Resume(Rest(a, 1)));
            Add("persist", "on|off", "turn the opt-in disk save on or off (the save code is the default save, kr0 2026-11-18)", NetPolicy.Off, a => { var g = NeedGame(); if (a.Length < 2) return "disk saves are " + (HlGame.PersistCampaign ? "on" : "off"); bool on = OnOff(a, 1); EnsureSandbox(); return g.SetPersist(on); }, false);
            Add("freshsave", "", "start a brand-new campaign in this session's sandboxed save (the old file is kept as a timestamped backup; not during a mission)", NetPolicy.Off, a => { var g = NeedGame(); EnsureSandbox(); return g.FreshSave(); });
            Add("mtune", "[FIELD VALUE | reset]", "set a MissionTune value (e.g. SoloAct3Stagger 30) for the next convoy or strike start; sandboxed, banks nothing", NetPolicy.HostLobby, a => MTune(a), taints: Taint.SoloRules);
            Add("convoy", "[SEED]", "play a single Convoy mission on the Foundry Belt (op 2 is not startable yet); solo now, or set for the next hosted mission in the co-op lobby; sandboxed, banks nothing", NetPolicy.Lobby, a => DevSpecRaid(a, RaidKind.Convoy));
            Add("strike", "[SEED]", "play a single Sabotage mission on the Foundry Belt (three guarded sites, charges, the pickup) at the climb level; solo now, or set for the next hosted mission in the co-op lobby; sandboxed, banks nothing", NetPolicy.Lobby, a => DevSpecRaid(a, RaidKind.Strike));
            Add("tutorial", "on [SEED]|skip|beat N", "First Light's training (GDD-D213): on drops a training Liberation on the Undercity now (solo, sandboxed, banks nothing); skip ends the beats as SKIP TRAINING does; beat N (1 MOVE, 2 JET AND DASH, 3 SHOOT, 4 HEAVY, 5 HOLD E) jumps to that beat; no args shows the beat, its seconds and hint step", NetPolicy.Off, a => Tutorial(a));
            Add("liberation", "[SEED]", "play a single Liberation on the Undercity (hold the market square through five waves, Elites on 3 and 5) at the climb level; solo now, or set for the next hosted mission in the co-op lobby; sandboxed, banks nothing", NetPolicy.Lobby, a => DevSpecRaid(a, RaidKind.Liberation));
            Add("op", "N|next", "take every op before N, then start op N and open it (sandboxed save); `op next` moves the op in progress on one step with nothing banked, ending the mission first when inside one (a dev campaign banks no mission, TDD-D50)", NetPolicy.Off, a => Arg(a, 1).ToLowerInvariant() == "next" ? DevOpNext() : DevOp(Int(a, 1)), taints: Taint.Campaign);
            // kr0 2026-12-02 (f9901c72): `next` is `op next`; `uplinkboss` starts a solo Uplink and jumps to its boss fight (stage 5)
            Add("next", "", "shorthand for `op next`: move the op in progress on one step with nothing banked", NetPolicy.Off, a => DevOpNext(), taints: Taint.Campaign);
            Add("uplinkboss", "[juggernaut|warden] [SEED]", "play a single Uplink raid (sandboxed, banks nothing) and jump straight to its boss fight (`wave 5`): juggernaut (the default) on the Undercity, warden on the Foundry Belt", NetPolicy.Off, a => UplinkBoss(a), taints: Taint.Campaign);
            RegisterSetup();   // mk, item, setup, scenarios, scenario, check (DevConsole.Setup.cs)
            RegisterHazard();  // hazard: the Foundry's vats, chimney and pools (DevConsole.Hazard.cs)
            if (PublicOnly) cmds.RemoveAll(c => System.Array.IndexOf(PublicCommands, c.Name) < 0);
        }

        /// kr0 2026-12-01 (report 0bf967f1: "a devconsole for public release ... limited commands like for clearing map, going to specific op or
        /// mission"): a build made with -hlPublicConsole (the HL_PUBLICCONSOLE define) keeps only these commands. Every one runs in the sandboxed dev
        /// save and marks the campaign dev (TDD-D50), so a skip banks nothing and never touches a real save. Tests flip PublicOnly directly.
#if HL_PUBLICCONSOLE
        public static bool PublicOnly = true;
#else
        public static bool PublicOnly = false;
#endif
        public static readonly string[] PublicCommands = { "help", "clear", "killall", "wave", "stop", "op", "next", "uplinkboss", "win" };

        string Help()
        {
            var sb = new StringBuilder("Hardlight dev commands (a; b runs both):");
            foreach (var c in cmds) sb.Append("\n  ").Append(c.Name).Append(c.Args.Length > 0 ? " " + c.Args : "").Append(" - ").Append(c.Help);
            return sb.ToString();
        }

        // ---- argument helpers

        static string Arg(string[] a, int i) { if (i >= a.Length) throw new Exception("missing argument; try: help"); return a[i]; }
        static string Rest(string[] a, int i) { if (i >= a.Length) throw new Exception("missing argument; try: help"); return string.Join(" ", a, i, a.Length - i); }
        static float Num(string[] a, int i)
        {
            if (!float.TryParse(Arg(a, i), NumberStyles.Float, Inv, out float v) || float.IsNaN(v) || float.IsInfinity(v)) throw new Exception("'" + a[i] + "' is not a number");
            return v;
        }
        static int Int(string[] a, int i) => (int)Math.Round(Num(a, i));
        static bool OnOff(string[] a, int i)
        {
            switch (Arg(a, i).ToLowerInvariant())
            {
                case "on": case "1": case "true": return true;
                case "off": case "0": case "false": return false;
                default: throw new Exception("expected on or off");
            }
        }

        Raid NeedRaid()
        {
            var r = Ctx.Raid; if (r == null) throw new Exception("no mission is running");
            var g = Ctx.Game; if (g != null && g.Phase != Phase.Raid) throw new Exception("drop into a mission first (restart)");
            return r;
        }
        Raid LooseRaid() { var r = Ctx.Raid; if (r == null) throw new Exception("no mission is running"); return r; }

        string Code()
        {
            var g = NeedGame(); var c = g.ResumeCode(); if (c == null) throw new Exception("no campaign yet (start one)");
            Debug.Log("HLDEV code " + c); return c;
        }

        string Resume(string code)
        {
            var g = NeedGame();
            if (g.Phase == Phase.Raid) throw new Exception("leave the mission first");
            EnsureSandbox();
            var err = g.ResumeFromCode(code); if (err != null) throw new Exception(err);
            if (g.Phase == Phase.Title) g.ShowGarage();
            return "resumed: level " + g.Campaign.Save.Level + ", bank " + g.Campaign.Save.Bank;
        }
        // Foundry slice 6a: jump to op N for hand tests (its requirements taken as done), in the sandboxed save.
        /// The `convoy`, `strike` and `liberation` commands: the next raid is a Convoy or a Sabotage (on the Foundry Belt) or a Liberation (GDD-D208, on the Undercity) at the climb level. Solo it drops in at once; in a co-op lobby the host's next raid is one.
        string DevSpecRaid(string[] a, RaidKind kind, RaidSpec over = null)
        {
            string name = kind == RaidKind.Strike ? "strike" : kind == RaidKind.Liberation ? "liberation" : kind == RaidKind.Uplink ? "uplink" : "convoy";
            var g = NeedGame(); EnsureSandbox();
            if (g.Campaign == null) g.NewCampaign();
            if (a.Length > 1) SetSeed(Arg(a, 1));
            var run = Ctx.Run; if (run == null) throw new Exception("no runner");
            int lvl = g.Campaign.Save.Level;
            run.Spec = over != null ? over : kind == RaidKind.Strike ? RaidSpec.Strike(lvl) : kind == RaidKind.Liberation ? RaidSpec.Liberation(lvl) : kind == RaidKind.Uplink ? RaidSpec.Uplink(lvl) : RaidSpec.Convoy(lvl);
            if (DevMissionTune != null) { var mt = DevMissionTune; run.Spec = run.Spec.With(s => s.Tune = mt); }   // `mtune` (dev, sandboxed)
            if (Ctx.Net) { g.DevSpecPending = true; return name + ": the host's next mission is a " + (kind == RaidKind.Strike ? "Sabotage" : kind == RaidKind.Liberation ? "Liberation" : "Convoy") + " (start it from the lobby); banks nothing"; }
            string res;
            try { res = Restart(); } finally { run.Spec = null; }   // one shot, even when no raid started
            bool undercity = (over != null ? over.Profile : kind == RaidKind.Strike || kind == RaidKind.Convoy ? Hardlight.Gen.ProfileId.FoundryBelt : Hardlight.Gen.ProfileId.Undercity) == Hardlight.Gen.ProfileId.Undercity;
            return name + (undercity ? " (Undercity, banks nothing): " : " (Foundry Belt, banks nothing): ") + res;
        }

        // GDD-D213: First Light's training beats (RaidTutorial). Solo only: co-op never trains.
        string Tutorial(string[] a)
        {
            var sub = a.Length > 1 ? a[1].ToLowerInvariant() : "";
            if (sub == "on")
            {
                var g = NeedGame(); EnsureSandbox();
                if (g.Campaign == null) g.NewCampaign();
                if (a.Length > 2) SetSeed(Arg(a, 2));
                var run = Ctx.Run; if (run == null) throw new Exception("no runner");
                run.Spec = RaidSpec.FirstLightTraining(g.Campaign.Save.Level);
                string res;
                try { res = Restart(); } finally { run.Spec = null; }
                return "tutorial (Undercity, banks nothing): " + res;
            }
            var r = NeedRaid();
            if (!r.TutOn) return "this raid does not train (`tutorial on` drops one)";
            if (sub == "skip") { r.SkipTutorial(); MarkDevCampaign(); return "tutorial skipped: wave 1 on the zone entry or in 12 s"; }
            if (sub == "beat") { int n = Int(a, 2); if (n < 1 || n > 5) throw new Exception("tutorial beat 1..5"); r.DevTutorialBeat(n); MarkDevCampaign(); return "tutorial beat " + n + ": " + r.TutStage; }
            if (sub != "") throw new Exception("tutorial on [SEED]|skip|beat N");
            return "tutorial: " + r.TutStage + " " + F(r.TutT) + " s, hint " + r.TutHint + (r.TutEased ? " (eased)" : "") + (r.TutFinished ? (r.TutSkipped ? ", skipped" : ", done") : "");
        }

        /// The `op N` error, with a pointer to `convoy` for the op that waits on the Strike step.
        public static string OpError(int id, string err) => id == 2 && err != null && err.StartsWith("not built") ? err + ". To play the Convoy now, use `convoy [seed]`" : err;

        // kr0 2026-12-06: `uplinkboss warden` fights the Warden on the Foundry Belt's Uplink (the campaign's op 2 spec); juggernaut or no word, the Undercity's.
        string UplinkBoss(string[] a)
        {
            var w = a.Length > 1 ? a[1].ToLowerInvariant() : "";
            bool warden = w == "warden", named = warden || w == "juggernaut" || w == "jug";
            if (named) { var rest = new string[a.Length - 1]; rest[0] = a[0]; System.Array.Copy(a, 2, rest, 1, a.Length - 2); a = rest; }
            RaidSpec over = null;
            if (warden) { var g = NeedGame(); EnsureSandbox(); if (g.Campaign == null) g.NewCampaign(); over = OpFlow.FoundryUplink(System.Math.Max(2, g.Campaign.Save.Level)); }
            string res = DevSpecRaid(a, RaidKind.Uplink, over);
            if (Ctx.Raid == null) return res;
            return res + "\n" + Wave(5);
        }

        string DevOp(int id)
        {
            var g = NeedGame();
            if (g.Phase == Phase.Raid) throw new Exception("leave the mission first");
            if (Ops.Get(id) == null) throw new Exception("no op " + id + " (1 to " + Ops.Count + ")");
            EnsureSandbox();
            OpFlow.DevViewsBypass = true;   // release gate bypass: the Foundry thread still tests op 2's Convoy and Strike
            if (g.Campaign == null) g.NewCampaign();
            var p = g.Campaign.Progress;
            if (p.InOp && p.Op != id) g.Campaign.LeaveOp();
            for (int r = 1; r < id; r++) if (!Ops.Unlockable(id, p.Done) && Ops.Unlockable(r, p.Done)) p.Take(r);
            var err = g.PickOp(id); if (err != null) throw new Exception(OpError(id, err));
            return "op " + id + ": " + g.Phase;
        }
        /// `op next`: a dev campaign banks no mission, so its op step never advances by playing (TDD-D50); this moves the op in progress on one
        /// step by hand, banking nothing. A stop is left, a mission is skipped, the last step takes the op's node and ends it.
        public string DevOpNext()
        {
            var g = NeedGame();
            if (g.Campaign == null || g.Campaign.CurrentOp == null) throw new Exception("no op in progress (`op N` starts one)");
            EnsureSandbox();
            MarkDevCampaign();   // TDD-D50: a hand-moved op is a dev campaign
            if (g.Phase == Phase.Raid)
            {   // QA U9 (2026-12-06): from inside a raid, end it the dev way first (a dev campaign's raid banks nothing and loses no op: EndDevRaid), then move the step;
                // the report follows as usual and its Continue goes on to the next step
                if (Ctx.Net) throw new Exception("leave the mission first (co-op)");
                g.Abandon();
                string moved = AdvanceOpStep(g.Campaign, out bool _);
                g.Save(g.Campaign.Save);
                return "mission ended, banks nothing; " + moved;
            }
            string line = AdvanceOpStep(g.Campaign, out bool opDone);
            g.Save(g.Campaign.Save);
            if (opDone) g.ShowCityMap(); else if (g.Campaign.AtRestStop) g.ShowRestStop(); else g.ShowGarage();
            return line;
        }

        /// The campaign side of `op next` (no scene needed): a stop is left, a mission skipped, the last step takes the op's node and ends the op.
        /// Nothing is banked, so no scrap, wear or crate moves. A step that is a stop is checkpointed.
        public static string AdvanceOpStep(Campaign c, out bool opDone)
        {
            var p = c.Progress; var op = c.CurrentOp; opDone = false;
            if (op == null) throw new Exception("no op in progress (`op N` starts one)");
            if (c.AtRestStop) c.LeaveRestStop(); else p.Step++;
            if (p.Step >= op.Route.Length)
            {
                if (Ops.Unlockable(op.Id, p.Done) && p.IsUnlocked(op.Id)) p.Take(op.Id);
                p.Clear(); opDone = true;
                return "op " + op.Id + " done";
            }
            if (c.AtRestStop) c.ReachRestStop();
            return "op " + op.Id + ": step " + (p.Step + 1) + " " + OpFlow.Name(op.Route[p.Step]);
        }
        Mech NeedMech() { NeedRaid(); var m = Ctx.Mech; if (m == null) throw new Exception("no mech"); return m; }
        HlGame NeedGame() { var g = Ctx.Game; if (g == null) throw new Exception("needs the running game (not available here)"); return g; }

        // The first command that could write the save moves this session to a temp folder, so kr0's file is never touched.
        public void EnsureSandbox()
        {
            if (Session.Sandboxed) return;
            var g = Ctx.Game; if (g == null) return;
            Session.Sandboxed = true;
            if (HlGame.SaveDirOverride != null) return;     // a launch flag or a test already did it
            var dir = Path.Combine(Path.GetTempPath(), "hardlight-dev-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            HlGame.SaveDirOverride = dir;
            g.Store = new HlSaveStore(dir);
        }

        // ---- level, wave, seed, restart

        public string SetLevel(int n, bool restart)
        {
            var g = NeedGame(); EnsureSandbox();
            if (g.Campaign == null) g.NewCampaign();
            n = Math.Max(1, Math.Min(g.Campaign.Rules.MaxLevel, n));
            g.Campaign.Save.Level = n; g.Campaign.Save.Highest = Math.Max(g.Campaign.Save.Highest, n);
            g.DevClimb = true;                              // Foundry 6a review H2: dev raids play the climb at this level, outside the op flow
            return restart ? "level " + n + "; " + Restart() : "level " + n;
        }

        string Wave(int n)
        {
            var r = NeedRaid();
            if (r.State != RaidState.Playing) throw new Exception("the mission is over; restart first");
            n = Math.Max(1, Math.Min(r.Rules.Waves.Length, n));
            r.DevJumpWave(n);
            return r.Responses ? "stage " + n : "wave " + n;   // GDD-D228: an Uplink raid has stages, not waves
        }

        string Stop(int n, string branch)
        {
            var r = NeedRaid();
            if (r.Spec.Kind != RaidKind.Convoy || r.Truck == null) throw new Exception("stop needs a Convoy mission (try `convoy`)");
            if (r.State != RaidState.Playing) throw new Exception("the mission is over; restart first");
            if (n < 1 || n > 9) throw new Exception("stop N: N is 1 to 9");
            int b = string.Equals(branch, "b", StringComparison.OrdinalIgnoreCase) ? 2 : 1;
            r.DevConvoyTo(n, b);
            return "stop " + n + (n > 4 ? (b == 2 ? " (branch b)" : " (branch a)") : "");
        }

        string Race(float seconds)
        {
            var r = NeedRaid();
            if (r.Spec.Kind != RaidKind.Convoy || r.Truck == null) throw new Exception("race needs a Convoy mission (try `convoy`)");
            if (r.State != RaidState.Playing) throw new Exception("the mission is over; restart first");
            if (seconds < 0f) throw new Exception("race SECONDS: 0 or more");
            r.DevRace(seconds);
            return "FIREWALL clock " + seconds.ToString("0.#") + " s";
        }

        public string SetSeed(string text)
        {
            var g = NeedGame();
            // TDD-D50 round 2 (EX-3): a replay code with a level ("1234-L5") writes the campaign's level, as `level N` does: it marks the campaign
            if (SeedCode.TryParseCode(g.Campaign != null ? g.Campaign.Rules : RulesProfile.Default, text, out _, out int lvl) && lvl > 0) MarkDevCampaign();
            g.SetSeedText(text);
            return "seed " + text + " (restart to play it)";
        }

        public string Restart()
        {
            var g = Ctx.Game; var run = Ctx.Run;
            if (g != null)
            {
                EnsureSandbox();
                if (g.Campaign == null) g.NewCampaign();
                if (!g.SeedIsTyped && g.PendingSeed <= 0) g.RollSeed();
                g.DevClimb = true;                          // Foundry 6a review H2: a dev restart is the climb raid at Save.Level, as before ops
                var before = Ctx.Raid;
                g.DropIn();
                if (g.Phase != Phase.Raid || Ctx.Raid == null || Ctx.Raid == before) throw new Exception("no mission started (" + g.Phase + ")");
            }
            else if (run != null) run.Restart();
            else throw new Exception("needs the running game");
            ApplySession();
            var r = Ctx.Raid;
            if (r == null) throw new Exception("no mission started");
            return "restarted: level " + r.LevelNo + ", seed " + r.Seed;
        }

        // Puts the session's switches on the current raid (a restart builds a new one). Refused in a networked session.
        public void ApplySession()
        {
            var r = Ctx.Raid; if (r == null || Ctx.Net) return;
            r.Dev = Session.Flags; r.Dev.FlyY = 0; r.Dev.Used = false;   // Used is the co-op raid's own mark (ApplyDevInput), never a session switch
            if (Session.Flags.Any) MarkDevCampaign();   // TDD-D50 round 2 (EX-2): a solo raid that starts with a dev switch on marks the campaign it banks into
        }

        // ---- numbers

        public string SetBank(int n)
        {
            var g = NeedGame(); EnsureSandbox();
            if (g.Campaign == null) g.NewCampaign();
            g.Campaign.Save.Bank = Math.Max(0, Math.Min(g.Campaign.Rules.MaxBank, n));
            return "bank " + g.Campaign.Save.Bank;
        }

        public string RaidScrap(int n) { var m = NeedMech(); m.Scrap = Math.Max(0, n); return "mission scrap " + m.Scrap; }
        public string Bandwidth(float v) { NeedRaid(); var m = NeedMech(); m.Bw.Value = Mathf.Clamp(v, 0f, HlTune.BandwidthMax); return "bandwidth " + F(m.Bw.Value); }   // the local pilot's own meter (GDD-D79)
        string Heat(float v) { var m = NeedMech(); m.Heat = Mathf.Clamp(v, 0f, 100f); return "heat " + F(m.Heat); }
        string Armor(float v)
        {
            var m = NeedMech(); v = Math.Max(1f, v);
            if (v > m.MaxArmor) m.MaxArmor = v;
            m.Armor = v; if (m.Dead) m.Dead = false;
            return "armor " + F(m.Armor) + " / " + F(m.MaxArmor);
        }
        string Atb(string what)
        {
            var m = NeedMech(); var r = Ctx.Raid;
            if (what == "full") m.Atb = r.Rules.AtbFill; else if (what == "empty") m.Atb = 0; else throw new Exception("atb full or atb empty");
            return "atb " + what;
        }

        string TimeScale(float x)
        {
            var run = Ctx.Run; if (run == null) throw new Exception("needs the running game");
            run.StepRate = Mathf.Clamp(x, 0.05f, 8f);
            return "step rate x" + F(run.StepRate) + " (view only; the sim tick stays 60 Hz)";
        }

        // `tune`: the running game's HlMoveTune for the next Restart (the raid in play keeps its own; TDD-D28). Dev only, refused in a networked session
        // like every mutating command.
        /// `mtune FIELD VALUE`: a MissionTune value for the next `convoy`/`strike` start (playtests of Proposed, default-off rules such as SoloAct3Stagger); `mtune reset` clears.
        public static Hardlight.Sim.MissionTune DevMissionTune;
        string MTune(string[] a)
        {
            if (a.Length < 2) return DevMissionTune == null ? "mtune: no changes" : "mtune: set (`mtune reset` clears)";
            if (a[1] == "reset") { DevMissionTune = null; return "mtune: reset"; }
            if (a.Length < 3) return "usage: mtune FIELD VALUE";
            var fi = typeof(Hardlight.Sim.MissionTune).GetField(a[1]);
            if (fi == null) return "mtune: no field " + a[1];
            var t = DevMissionTune ?? Hardlight.Sim.MissionTune.Default.With(_ => { });
            object v = fi.FieldType == typeof(int) ? (object)int.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture) : float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture);
            fi.SetValue(t, v); DevMissionTune = t;
            return "mtune: " + a[1] + " = " + a[2] + " for the next convoy or strike";
        }

        string Tune(string[] a)
        {
            var run = Ctx.Run; if (run == null) throw new Exception("needs the running game");
            if (a.Length >= 2 && a[1].ToLowerInvariant() == "reset") { run.Tune = null; return "tune: default (applies at the next restart)"; }
            if (a.Length >= 2 && a[1].ToLowerInvariant() == "profile") return TuneProfile(run, a);
            if (a.Length >= 3)
            {
                float v = Num(a, 2);
                var t = (run.Tune ?? HlMoveTune.Default).With(_ => { });
                var bad = HlMoveTune.CheckValue(a[1], v); if (bad != null) throw new Exception("tune " + a[1] + ": " + bad);
                if (!t.TrySet(a[1], v)) throw new Exception("no tune field " + a[1]);
                run.Tune = t.IsDefault ? null : t;
                return "tune " + a[1] + " = " + F(v) + (run.Tune == null ? " (default)" : "") + "; applies at the next restart";
            }
            var cur = run.Tune ?? HlMoveTune.Default; var def = HlMoveTune.Default.ToArray(); var now = cur.ToArray(); var sb = new System.Text.StringBuilder();
            var names = HlMoveTune.WireNames;
            for (int i = 0; i < now.Length; i++) if (now[i] != def[i]) sb.Append(names[i]).Append('=').Append(F(now[i])).Append(' ');   // every float field, the 44 weapon numbers (Sandbox 8b) included
            if (cur.Parts != null) foreach (var (pi, pf, pv) in cur.Parts.Entries()) sb.Append(PartsTune.Key(Parts.All[pi].Id, pf)).Append('=').Append(F(pv)).Append(' ');   // the part overrides (Sandbox 8c; slice 9)
            return sb.Length == 0 ? "tune: default" : "tune: " + sb.ToString().TrimEnd();
        }

        // ---- `tune profile NAME`: a Sandbox tuning profile (Tune > Profiles) as the next raid's rules and tune. Dev only: the same SoloRules taint as `tune` marks the campaign.
        // The file is JSON {name, values: [{key, value}]} (LabPreset in the Lab assembly writes it; this side reads the same two fields, so no assembly reference is needed).
        [Serializable] sealed class ProfileValue { public string key; public float value; }
        [Serializable] sealed class ProfileFile { public string name; public List<ProfileValue> values = new List<ProfileValue>(); }

        /// The folders a profile name is looked up in: the Sandbox's scratch folder, the checked-in exports, then the old Lab presets (read only).
        public static string[] ProfileDirs()
        {
            string repo = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            return new[] { Path.Combine(Application.persistentDataPath, "sandbox", "tuning"), Path.Combine(repo, "tuning-runs", "profiles"), Path.Combine(repo, "feedback", "human", "lab", "presets") };
        }

        /// Applies a profile's values on top of rules (cloned, null = the default) and tune (cloned, null = the default). rulesTouched says whether any
        /// RulesProfile number or wave cell was set (the console then keeps the clone, else leaves Rules null so a tune-only profile is not "rules"). An unknown
        /// or refused key lands in skipped. Throws on JSON that is not a profile.
        public static void ApplyProfile(string json, RulesProfile rules, HlMoveTune tune, out RulesProfile rulesOut, out HlMoveTune tuneOut, out int applied, out bool rulesTouched, List<string> skipped)
        {
            ProfileFile f; try { f = JsonUtility.FromJson<ProfileFile>(json); } catch (Exception) { f = null; }
            if (f == null || f.values == null) throw new Exception("not a tuning profile");
            var r = (rules ?? RulesProfile.Default).With(_ => { }); var t = (tune ?? HlMoveTune.Default).With(_ => { });
            applied = 0; rulesTouched = false;
            foreach (var v in f.values)
            {
                if (v == null || string.IsNullOrEmpty(v.key) || float.IsNaN(v.value) || float.IsInfinity(v.value)) { skipped?.Add(v?.key ?? "?"); continue; }
                var m = System.Text.RegularExpressions.Regex.Match(v.key, @"^Wave([1-9])\.(Drones|Walkers|Elites)$");
                var fi = typeof(RulesProfile).GetField(v.key);
                if (v.key == "AirDash") { r.Features = v.value >= 0.5f ? r.Features | Features.AirDash : r.Features & ~Features.AirDash; rulesTouched = true; applied++; }
                else if (m.Success && int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) <= r.Waves.Length)
                {
                    r.Waves[int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) - 1][m.Groups[2].Value == "Drones" ? 0 : m.Groups[2].Value == "Walkers" ? 1 : 2] = Mathf.Max(0, Mathf.RoundToInt(v.value));
                    rulesTouched = true; applied++;
                }
                else if (fi != null && (fi.FieldType == typeof(float) || fi.FieldType == typeof(int)))
                {
                    fi.SetValue(r, fi.FieldType == typeof(int) ? (object)Mathf.RoundToInt(v.value) : v.value); rulesTouched = true; applied++;
                }
                else if (HlMoveTune.CheckValue(v.key, v.value) == null && t.TrySet(v.key, v.value)) applied++;
                else skipped?.Add(v.key);
            }
            rulesOut = rulesTouched ? r : rules; tuneOut = t.IsDefault ? null : t;
        }

        /// The rules a profile starts from: the defaults, keeping only the `bosses warden` switch if it is set (the Sandbox's LoadProfile also resets to the defaults first).
        public static RulesProfile ProfileBase(RulesProfile current) => current != null && WaveTable.WardenSwitch(current) ? RulesProfile.WardenUplink : null;

        /// A profile name from the console: spaces in the name were turned into dashes when it was saved (LabSession.SafeName), so a name typed with spaces is looked up the same way.
        public static string ProfileFileName(string[] a, int from)
        {
            string n = string.Join(" ", a, from, a.Length - from).Trim();
            foreach (char c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '_');
            return n.Replace(' ', '-');
        }

        string TuneProfile(HlRunner run, string[] a)
        {
            if (a.Length >= 3 && a[2].ToLowerInvariant() == "none")
            {
                run.Tune = null; run.Rules = ProfileBase(run.Rules);
                return "tune profile none: default rules and tune" + (run.Rules != null ? " (the `bosses warden` switch stays set; `bosses juggernaut` clears it)" : "") + " (applies at the next restart)";
            }
            if (a.Length < 3) return "usage: tune profile NAME|none (a Sandbox profile in persistentDataPath/sandbox/tuning, tuning-runs/profiles or the old Lab presets)";
            string name = ProfileFileName(a, 2);
            string file = null; foreach (var d in ProfileDirs()) { var p = Path.Combine(d, name + ".json"); if (File.Exists(p)) { file = p; break; } }
            if (file == null) throw new Exception("no tuning profile " + name);
            var skipped = new List<string>();
            var baseRules = ProfileBase(run.Rules);
            ApplyProfile(File.ReadAllText(file), baseRules, null, out var rules, out var tune, out int applied, out bool rulesTouched, skipped);
            run.Tune = tune;
            string tail = (skipped.Count > 0 ? ", skipped " + string.Join(" ", skipped) : "") + "; applies at the next restart (`tune profile none` clears)";
            if (Ctx.Net)
            {
                // a hosted raid sends only the Warden bit of the rules (RaidSetup.WireRules), so every RulesProfile number and wave cell in the profile would be dropped on the wire
                run.Rules = baseRules;
                int tuneN = 0; if (tune != null) { var d0 = HlMoveTune.Default.ToArray(); var n0 = tune.ToArray(); for (int i = 0; i < n0.Length; i++) if (n0[i] != d0[i]) tuneN++; }
                return "tune profile " + name + ": " + tuneN + " tune numbers set" + (rulesTouched ? "; its rules numbers (RulesProfile keys, waves, AirDash) are not carried in co-op, only the Warden switch is, so they were ignored" : "") + tail;
            }
            run.Rules = rules;
            return "tune profile " + name + ": " + applied + " numbers set" + tail;
        }

        // `bosses`: GDD-D133's switch, the rules the next Restart builds with (as `tune`, the raid in play keeps its own). In co-op the host's setup carries it
        // to every machine (Setup flag bit 2). No argument says which is set.
        string Bosses(string[] a)
        {
            var run = Ctx.Run; if (run == null) throw new Exception("needs the running game");
            if (a.Length < 2) return "bosses: " + (run.Rules != null && WaveTable.WardenSwitch(run.Rules) ? "warden" : "juggernaut");
            switch (a[1].ToLowerInvariant())
            {
                case "warden": run.Rules = RulesProfile.WardenUplink; return "bosses warden: the Juggernaut on wave 3 (the overpass), the Warden at the Uplink; applies at the next restart";
                case "juggernaut": run.Rules = null; return "bosses juggernaut: wave 3 holds the Elite, the Juggernaut is the Uplink boss; applies at the next restart";
                default: throw new Exception("bosses warden or bosses juggernaut");
            }
        }

        // ---- parts

        static Loadout Clone(Loadout o)
        {
            var l = new Loadout();
            for (int i = 0; i < l.Fitted.Length; i++) l.Fitted[i] = o.Fitted[i];
            l.Hand = (byte[])o.Hand.Clone(); System.Array.Copy(o.NetMk, l.NetMk, l.NetMk.Length); l.CratePool = o.CratePool;
            foreach (var kv in o.Wear) l.Wear[kv.Key] = kv.Value;
            foreach (var kv in o.Mk) l.Mk[kv.Key] = kv.Value;
            return l;
        }

        // The campaign when the game is running (made on first use), else null.
        Campaign Camp()
        {
            var g = Ctx.Game; if (g == null) return null;
            if (g.Campaign == null) { EnsureSandbox(); g.NewCampaign(); }
            return g.Campaign;
        }

        // Fits id (null = the slot's starter) in the slot: in the campaign when the game is running (the part is owned for free), else on the mech.
        Loadout FitPart(Slot slot, string id)
        {
            var camp = Camp();
            if (camp != null)
            {
                EnsureSandbox();
                if (id != null && !camp.Owns(id)) camp.Save.Owned.Add(new OwnedPart { Id = id });
                camp.Save.Fitted[(int)slot] = id ?? Parts.Starter[(int)slot];
                return camp.ToLoadout();
            }
            var l = Clone(NeedMech().Loadout); l.Fitted[(int)slot] = id ?? Parts.Starter[(int)slot];
            return l;
        }

        string Refit(Loadout l, string what)
        {
            var r = Ctx.Raid; var m = Ctx.Mech;
            if (r != null && m != null && !Ctx.Net) r.DevSetLoadout(m, l);   // co-op: the lobby's save only; the host builds the raid from it
            return what;
        }

        string Give(string id)
        {
            var p = Parts.Get(id); if (p == null) throw new Exception("no part '" + id + "'");
            return Refit(FitPart(p.Slot, id), "fitted " + p.Name + " in " + p.Slot);
        }

        static Slot ParseSlot(string s)
        {
            switch (s.ToLowerInvariant())
            {
                case "core": case "0": return Slot.Core;
                case "armr": case "arm-r": case "gun": case "1": return Slot.ArmR;
                case "arml": case "arm-l": case "heavy": case "2": return Slot.ArmL;
                case "shoulder": case "3": return Slot.Shoulder;
                case "legs": case "4": return Slot.Legs;
                case "reactor": case "5": return Slot.Reactor;
                default: throw new Exception("no slot '" + s + "' (core armr arml shoulder legs reactor)");
            }
        }

        string Fit(string slotName, string id)
        {
            var slot = ParseSlot(slotName);
            var p = Parts.Get(id); if (p == null) throw new Exception("no part '" + id + "'");
            if (p.Slot != slot) throw new Exception(p.Name + " goes in " + p.Slot + ", not " + slot);
            return Refit(FitPart(slot, id), "fitted " + p.Name + " in " + slot);
        }

        public string Preset(string name)
        {
            if (!Presets.TryGetValue(name.ToLowerInvariant(), out var ids)) throw new Exception("no preset '" + name + "' (" + string.Join(" ", new List<string>(Presets.Keys).ToArray()) + ")");
            Loadout l = null;
            if (Camp() != null) for (int i = 0; i < ids.Length; i++) l = FitPart((Slot)i, ids[i]);   // the campaign accumulates
            else { l = Clone(NeedMech().Loadout); for (int i = 0; i < ids.Length; i++) l.Fitted[i] = ids[i] ?? Parts.Starter[i]; }
            return Refit(l, "loadout " + name.ToLowerInvariant());
        }

        static int PowerId(string s)
        {
            switch (s.ToLowerInvariant())
            {
                case "blackout": case "1": return 1;
                case "trace": case "ping": case "3": return 3;
                case "decoy": case "4": return 4;
                case "supply": case "5": return 5;
                default: throw new Exception("no power '" + s + "' (blackout trace decoy supply)");
            }
        }

        string Hand(string[] a)
        {
            if (a.Length != 3 && a.Length != 4) throw new Exception("hand needs two or three different powers");
            return SetHand(new[] { (byte)PowerId(a[1]), (byte)PowerId(a[2]), (byte)(a.Length == 4 ? PowerId(a[3]) : 0) });
        }

        public string SetHand(byte[] hand)
        {
            if (!Loadout.HandValid(hand) || hand[0] == 0 || hand[1] == 0) throw new Exception("the hand must be different hand powers (blackout, decoy, supply), at least two");
            var camp = Camp();
            if (camp != null)
            {
                EnsureSandbox(); camp.Save.Hand = (byte[])hand.Clone();
                if (hand[2] != 0) camp.Save.HandOpen = CampaignSave.MaxHandOpen;                      // dev: a third power opens its slot
                if (Array.IndexOf(hand, (byte)NetsightRules.Supply) >= 0) camp.Save.NetUnlocked[NetsightRules.Supply] = true;   // and Supply unlocks
            }
            var m = Ctx.Mech; if (m != null && Ctx.Raid != null && !Ctx.Net) m.Loadout.Hand = (byte[])hand.Clone();
            return "hand " + hand[0] + " " + hand[1] + " " + hand[2];
        }

        // Dev only (GDD-D79 leaves the real unlock rule open): unlock Supply or the third hand slot in the sandbox campaign.
        public string Unlock(string what)
        {
            var g = NeedGame(); EnsureSandbox();
            if (g.Campaign == null) g.NewCampaign();
            var save = g.Campaign.Save;
            switch ((what ?? "").ToLowerInvariant())
            {
                case "supply": save.NetUnlocked[NetsightRules.Supply] = true; return "supply unlocked";
                case "slot3": save.HandOpen = CampaignSave.MaxHandOpen; return "hand slot 3 open";
                default: throw new Exception("unlock supply or slot3");
            }
        }

        // ---- switches

        public string Flag(string name, bool on)
        {
            var r = LooseRaid(); var m = Ctx.Mech;
            var f = r.Dev;
            switch (name)
            {
                case "god": f.God = on; break;
                case "noclip":
                    if (f.NoClip && !on && m != null) { r.DevTeleport(m, m.X, m.Z, r.FloorAt(m.X, m.Z, r.Move.MechRadius, m.Y)); }
                    f.NoClip = on; f.FlyY = 0; break;
                case "freeze": f.Freeze = on; break;
                case "infheat": f.InfHeat = on; break;
                case "infbandwidth": f.InfBandwidth = on; break;
                case "infammo": f.InfAmmo = on; break;
                case "truckgod": f.TruckGod = on; break;
                default: throw new Exception("infinite heat|bandwidth|ammo, or god, noclip, freeze");
            }
            r.Dev = f; Session.Flags = f; Session.Flags.Used = false;   // a raid's co-op dev mark stays with that raid
            return name.Replace("inf", "infinite ") + " " + (on ? "on" : "off");
        }

        // ---- co-op: the host's raid commands go into the frame (NetQueue), so every machine applies them on the same tick

        const string Rides = " (co-op: every pilot, on the next frame)";

        string NetOp(byte op, short arg, string what) { NetQueue.Op(NeedRaid(), op, arg); return what + Rides; }

        string NetWave(int n)
        {
            var r = NeedRaid();
            if (r.State != RaidState.Playing) throw new Exception("the mission is over");
            n = Math.Max(1, Math.Min(r.Rules.Waves.Length, n));
            return NetOp(DevOps.Wave, (short)n, "wave " + n);
        }

        string NetFlag(string name, bool on)
        {
            var r = NeedRaid(); byte bit;
            switch (name)
            {
                case "god": bit = DevOps.God; break;
                case "freeze": bit = DevOps.Freeze; break;
                case "infheat": bit = DevOps.InfHeat; break;
                case "infbandwidth": bit = DevOps.InfBandwidth; break;
                case "infammo": bit = DevOps.InfAmmo; break;
                case "truckgod": bit = DevOps.TruckGod; break;
                default: throw new Exception("infinite heat|bandwidth|ammo, or god, freeze");
            }
            NetQueue.SetFlag(r, bit, on);
            return name.Replace("inf", "infinite ") + " " + (on ? "on" : "off") + Rides;
        }

        /// The ring spawn's spacing: metres between neighbours, so walkers (Elites are wide) never stand on each other (release pass 2026-11-18).
        public const float RingSpacing = 7f, RingMinR = 6f;
        /// Point k of n spread evenly on a ring round the spawn point, its radius sized so neighbours are RingSpacing apart (at least RingMinR).
        public static void RingPoint(int k, int n, out float dx, out float dz)
        {
            float rad = Math.Max(RingMinR, RingSpacing * n / (2f * (float)Math.PI));
            double a = 2.0 * Math.PI * k / Math.Max(1, n);
            dx = (float)(Math.Cos(a) * rad); dz = (float)(Math.Sin(a) * rad);
        }

        string NetSpawn(string[] a)
        {
            NeedRaid();
            if (!KindOf(Arg(a, 1), out var kind)) throw new Exception("kind: drone walker sniper tick bulwark boss");
            bool elite = false; int n = 1;
            for (int i = 2; i < a.Length; i++)
            {
                var t = a[i].ToLowerInvariant();
                if (t == "elite") elite = true;
                else if (t == "at" || t == "ahead") throw new Exception("spawn " + t + " is off in co-op (25 m ahead of the host, a boss 40 m)");
                else if (t == "ring") { }   // co-op spawns stay a row (the sim's DevOps.Spawn); the ring is solo only
                else if (int.TryParse(t, NumberStyles.Integer, Inv, out int c)) n = Math.Max(1, Math.Min(DevOps.MaxSpawn, c));
                else throw new Exception("unexpected '" + a[i] + "'");
            }
            return NetOp(DevOps.Spawn, DevOps.PackSpawn(kind, elite, n), "spawn " + n + " " + (elite && kind == EnemyKind.Walker ? "elite " : "") + kind.ToString().ToLowerInvariant());
        }

        string NetClear(string[] a)
        {
            bool q = a.Length > 1 && a[1].ToLowerInvariant() == "queue";
            return NetOp(DevOps.Clear, (short)(q ? 1 : 0), "clear" + (q ? " and the wave queue" : ""));
        }

        // ---- enemies

        static bool KindOf(string s, out EnemyKind k) => Enum.TryParse(s, true, out k) && Enum.IsDefined(typeof(EnemyKind), k) && k != EnemyKind.Part && !char.IsDigit(s[0]);   // a Warden part (GDD-D133) never drops alone

        string Cast(string[] a)
        {
            var r = NeedRaid(); var m = NeedMech();
            var power = (Power)PowerId(Arg(a, 1)); float ahead = 30f;
            if (a.Length > 3 && a[2].ToLowerInvariant() == "ahead") ahead = Num(a, 3);
            Raid.Forward(m.Aim, out float fx, out float fz);
            r.DevCast(m, power, m.X + fx * ahead, m.Y, m.Z + fz * ahead);
            return "cast " + power + " " + F(ahead) + " m ahead; bandwidth " + F(m.Bw.Value);
        }

        public string Spawn(string[] a)
        {
            var r = NeedRaid(); var m = NeedMech();
            if (!KindOf(Arg(a, 1), out var kind)) throw new Exception("kind: drone walker sniper tick bulwark boss");
            bool elite = false, at = false, ring = false; int n = 1; float x = 0, z = 0, ahead = 25f;
            for (int i = 2; i < a.Length; i++)
            {
                var t = a[i].ToLowerInvariant();
                if (t == "elite") elite = true;
                else if (t == "at") { x = Num(a, i + 1); z = Num(a, i + 2); at = true; i += 2; }
                else if (t == "ahead") { ahead = Num(a, i + 1); i += 1; }
                else if (t == "ring") ring = true;
                else if (int.TryParse(t, NumberStyles.Integer, Inv, out int c)) n = Math.Max(1, Math.Min(40, c));
                else throw new Exception("unexpected '" + a[i] + "'");
            }
            Raid.Forward(m.Aim, out float fx, out float fz);
            if (!at) { x = m.X + fx * ahead; z = m.Z + fz * ahead; }
            for (int k = 0; k < n; k++)
            {
                if (ring && n > 1) { RingPoint(k, n, out float dx, out float dz); r.SpawnAt(kind, elite, x + dx, z + dz); continue; }   // spread round the point
                float off = (k - (n - 1) / 2f) * 3.5f;      // a row across the line of sight
                r.SpawnAt(kind, elite, x + fz * off, z - fx * off);
            }
            return "spawned " + n + " " + (elite && kind == EnemyKind.Walker ? "elite " : "") + kind.ToString().ToLowerInvariant() + " at " + F(x) + ", " + F(z);
        }

        string Clear(string[] a)
        {
            var r = NeedRaid(); int n = r.Enemies.FindAll(e => e.Alive).Count;
            r.ClearEnemies();
            bool q = a.Length > 1 && a[1].ToLowerInvariant() == "queue";
            if (q) r.Queue.Clear();
            return "cleared " + n + " enemies" + (q ? " and the wave queue" : "");
        }

        string Win()
        {
            var r = NeedRaid();
            if (r.State != RaidState.Playing) throw new Exception("the mission is over; restart first");
            if (r.Spec.Kind != RaidKind.Liberation) throw new Exception("win works in a Liberation (First Light); try `wave 5` in an Uplink");
            r.DevLibWin();
            return "winning: last wave, cameras down, zone full; stand in the zone and extract when it says LIBERATED";
        }

        string KillAll() { var r = NeedRaid(); return "killed " + r.DevKillAll() + " (credited)"; }
        string Crackdown(int pts) { var r = NeedRaid(); r.DevCrackdown(pts); return "alert " + r.CrackdownPts + " (level " + r.CrackdownTier + ")"; }

        string Tp(string[] a)
        {
            var r = NeedRaid(); var m = NeedMech();
            var w = Arg(a, 1).ToLowerInvariant();
            if (w == "pod")
            {
                Pod best = null; float bd = float.MaxValue;
                foreach (var p in r.Pods) { float d = (p.X - m.X) * (p.X - m.X) + (p.Z - m.Z) * (p.Z - m.Z); if (d < bd) { bd = d; best = p; } }
                if (best == null) throw new Exception("no pod on the floor");
                r.DevTeleport(m, best.X, best.Z); return "at pod " + best.Id + " (" + F(m.X) + ", " + F(m.Z) + ")";
            }
            if (w == "enemy")
            {
                Enemy best = null; float bd = float.MaxValue;
                foreach (var e in r.Enemies) { if (!e.Alive) continue; float d = (e.X - m.X) * (e.X - m.X) + (e.Z - m.Z) * (e.Z - m.Z); if (d < bd) { bd = d; best = e; } }
                if (best == null) throw new Exception("no enemy alive");
                float dx = m.X - best.X, dz = m.Z - best.Z, l = Mathf.Max(0.001f, Mathf.Sqrt(dx * dx + dz * dz));
                r.DevTeleport(m, best.X + dx / l * 14f, best.Z + dz / l * 14f); return "14 m from enemy " + best.Id + " (" + F(m.X) + ", " + F(m.Z) + ")";
            }
            float x = Num(a, 1), z = Num(a, 2);
            r.DevTeleport(m, x, z, a.Length > 3 ? Num(a, 3) : (float?)null);
            return "at " + F(m.X) + ", " + F(m.Y) + ", " + F(m.Z);
        }

        // GDD-D214: the Liberation's cameras by the zone; break N|all as a hit would (Raid.DevLibCamBreak: the noise and the event, LIBERATED on the next tick once all are down).
        string LibCams(string[] a)
        {
            var r = NeedRaid();
            var list = r.LibCameras;
            if (list.Count == 0) return "no State cameras here (a Liberation on the Undercity has them)";
            var sub = a.Length > 1 ? a[1].ToLowerInvariant() : "";
            if (sub == "")
            {
                var m = Ctx.Mech; var sb = new StringBuilder("cameras " + r.LibCamsLeft + "/" + list.Count + " standing");
                foreach (var c in list)
                {
                    sb.Append("\n  ").Append(c.Index).Append(": (").Append(F(c.X)).Append(", ").Append(F(c.Y)).Append(", ").Append(F(c.Z)).Append(") ").Append(c.Broken ? "broken" : "standing");
                    if (m != null) sb.Append(", ").Append(F(Mathf.Sqrt((m.X - c.X) * (m.X - c.X) + (m.Z - c.Z) * (m.Z - c.Z)))).Append(" m");
                }
                return sb.ToString();
            }
            if (sub != "break" || a.Length < 3) throw new Exception("libcams break N|all");
            int i = a[2].ToLowerInvariant() == "all" ? -1 : Int(a, 2);
            if (i >= list.Count) throw new Exception("no camera " + i + " (" + list.Count + " placed)");
            r.DevLibCamBreak(i, Ctx.Mech != null ? Ctx.Mech.Idx : 0); MarkDevCampaign();
            return "libcams break " + (i < 0 ? "all" : i.ToString(Inv)) + ": " + r.LibCamsLeft + " standing";
        }

        string Relays(string[] a)
        {
            var r = NeedRaid();
            var sub = a.Length > 1 ? a[1].ToLowerInvariant() : "";
            var list = r.Relays;
            if (sub == "")
            {
                if (list.Count == 0) return "no relays here (an Uplink raid on the Undercity has them)";
                var m = Ctx.Mech; var sb = new StringBuilder("relays " + r.RelaysSpliced + "/" + r.RelaysRequired + " spliced (" + list.Count + " placed, terminal " + (r.RelaysLocked ? "locked" : "open") + ")");
                foreach (var g in list)
                {
                    sb.Append("\n  ").Append(g.Index).Append(": ").Append(g.Kind.ToString().ToLowerInvariant()).Append(" (").Append(F(g.X)).Append(", ").Append(F(g.Floor)).Append(", ").Append(F(g.Z)).Append(") ").Append(RelayState(g));
                    if (m != null) sb.Append(", ").Append(F(Mathf.Sqrt((m.X - g.X) * (m.X - g.X) + (m.Z - g.Z) * (m.Z - g.Z)))).Append(" m");
                }
                return sb.ToString();
            }
            if (sub == "splice")
            {
                if (a.Length < 3) throw new Exception("relays splice N|all");
                int i = a[2].ToLowerInvariant() == "all" ? -1 : Int(a, 2);
                if (i >= list.Count) throw new Exception("no relay " + i + " (" + list.Count + " placed)");
                if (r.Phase != ExtractPhase.Waves && r.Phase != ExtractPhase.Approach) throw new Exception("the relays are spent: the terminal is active");
                string what = "splice " + (i < 0 ? "all" : i.ToString(Inv));
                if (Ctx.Net)
                {
                    if (Ctx.Guest) return "error: relays splice is host only in co-op";
                    if (!Ctx.NetRaid) return "error: relays splice needs the co-op mission (drop in first)";
                    return NetOp(DevOps.Splice, (short)i, what);
                }
                int n = r.DevSplice(i); MarkDevCampaign();
                return what + ": " + n + " spliced, " + r.RelaysSpliced + "/" + r.RelaysRequired + " needed" + (r.RelaysLocked ? "" : " (the terminal is open)");
            }
            if (sub == "tp")
            {
                if (Ctx.Net) return "error: relays tp is off in co-op";
                int i = Int(a, 2);
                if (i < 0 || i >= list.Count) throw new Exception("no relay " + i + " (" + list.Count + " placed)");
                var m = NeedMech(); var g = list[i];
                r.DevTeleport(m, g.X, g.Z, g.Floor); MarkDevCampaign();
                return "at relay " + i + " (" + F(m.X) + ", " + F(m.Y) + ", " + F(m.Z) + ")";
            }
            throw new Exception("relays [splice N|all|tp N]");
        }

        string Droids(string[] a)
        {
            var r = NeedRaid();
            var sub = a.Length > 1 ? a[1].ToLowerInvariant() : "list";
            var list = r.Droids;
            if (sub == "list")
            {
                if (list.Count == 0) return "no field repair droids here (the Undercity and the Foundry have them)";
                var m = Ctx.Mech; var sb = new StringBuilder("droids " + list.Count);
                foreach (var d in list)
                {
                    sb.Append("\n  ").Append(d.Index).Append(": ").Append(d.Type == PodType.Repair ? "repair" : "overclock").Append(" (").Append(F(d.X)).Append(", ").Append(F(d.Floor)).Append(", ").Append(F(d.Z)).Append(") ").Append(DroidLine(r, d));
                    if (m != null) sb.Append(", ").Append(F(Mathf.Sqrt((m.X - d.X) * (m.X - d.X) + (m.Z - d.Z) * (m.Z - d.Z)))).Append(" m");
                }
                return sb.ToString();
            }
            if (r.State != RaidState.Playing) throw new Exception("the mission is over");
            if (sub == "fix")
            {
                if (Ctx.Net)
                {
                    if (Ctx.Guest) return "error: droids fix is host only in co-op";
                    if (!Ctx.NetRaid) return "error: droids fix needs the co-op mission (drop in first)";
                    return NetOp(DevOps.Droids, DevOps.DroidsFix, "droids fix");
                }
                int n = r.DevFixDroids(); MarkDevCampaign();
                return "droids fix: " + n + " fixed";
            }
            if (sub == "spawn")
            {
                string kind = a.Length > 2 ? a[2].ToLowerInvariant() : "";
                if (kind != "repair" && kind != "overclock") throw new Exception("droids spawn repair|overclock [broken]");
                bool broken = a.Length > 3 && a[3].ToLowerInvariant() == "broken";
                short arg = (short)((kind == "overclock" ? 1 : 0) | (broken ? 2 : 0));
                string what = "droids spawn " + kind + (broken ? " broken" : "");
                if (Ctx.Net)
                {
                    if (Ctx.Guest) return "error: droids spawn is host only in co-op";
                    if (!Ctx.NetRaid) return "error: droids spawn needs the co-op mission (drop in first)";
                    return NetOp(DevOps.Droids, arg, what);
                }
                var m = NeedMech(); Raid.Forward(m.Aim, out float fx, out float fz);
                var d = r.DevSpawnDroid(kind == "overclock" ? PodType.Overclock : PodType.Repair, broken, m.X + fx * DevOps.DroidAhead, m.Z + fz * DevOps.DroidAhead, m.Y); MarkDevCampaign();
                return what + ": droid " + d.Index + " at (" + F(d.X) + ", " + F(d.Floor) + ", " + F(d.Z) + ")";
            }
            throw new Exception("droids [list|fix|spawn repair|overclock [broken]]");
        }

        static string DroidLine(Raid r, Droid d)
        {
            switch (d.State)
            {
                case DroidState.Broken: return d.HoldTicks > 0 ? "broken " + (int)(d.Hold * 100) + "% fixed" : "broken";
                case DroidState.Working: return r.DroidRising(d) ? "rising" : "working" + (d.HoldTicks > 0 ? " (use " + (int)(d.Hold * 100) + "%)" : "");
                case DroidState.Bound: return "bound to pilot " + d.BoundTo;
                default: return d.UsedBy >= 0 ? "spent (pilot " + d.UsedBy + ")" : d.StolenBy >= 0 ? "spent (stolen by enemy " + d.StolenBy + ")" : "spent";
            }
        }

        static string RelayState(Relay g)
        {
            var s = g.Spliced ? (g.Cut ? "spliced (chain cut)" : "spliced") : g.HoldTicks > 0 ? "unspliced " + (int)(g.Hold * 100) + "%" : "unspliced";
            if (!g.Spliced && g.Posted) s += ", guarded" + (g.SiteAlerted ? " (awake)" : "");
            if (g.Moves > 0) s += ", moved x" + g.Moves + " from " + g.HomeKind.ToString().ToLowerInvariant();
            return s;
        }

        // ---- view

        string Cam(string name)
        {
            int i = Array.IndexOf(CameraNames, name.ToLowerInvariant());
            if (i < 0) throw new Exception("cam chase|far|shoulder|topdown");
            if (Ctx.Game != null) Ctx.Game.CameraIndex = i;
            else if (Ctx.Run != null) Ctx.Run.Chase.View = (CameraView)i;
            else throw new Exception("needs the running game");
            return "camera " + CameraNames[i];
        }

        // look old|new, look <switch> on|off. The dressing rebuilds at once, so the same camera shows old against new (chunks that already fell stay bare).
        string Look(string[] a)
        {
            if (a.Length < 2) return Hardlight.Runtime.Dressing.LookProfile.Describe();
            string w = a[1].ToLowerInvariant();
            try
            {
                if (w == "old") Hardlight.Runtime.Dressing.LookProfile.SetAll(false);
                else if (w == "new") Hardlight.Runtime.Dressing.LookProfile.SetAll(true);
                else if (w == "night") Hardlight.Runtime.Dressing.LookProfile.SetNight(Arg(a, 2));
                else if (w == "statefleet") Hardlight.Runtime.Dressing.LookProfile.SetStateFleet(Arg(a, 2));
                else if (w == "celband" || w == "celline" || w == "celenemy") Hardlight.Runtime.Dressing.LookProfile.SetCelValue(w, Arg(a, 2));
                else if (w == "shader") Hardlight.Runtime.Dressing.LookProfile.SetShader(Arg(a, 2));
                else if (w == "flatsteps" || w == "flatshadow" || w == "flatgrade") Hardlight.Runtime.Dressing.LookProfile.SetFlatValue(w, Arg(a, 2));
                else if (w == "facadefade" || w == "sodium" || w == "roofvariety" || w == "grime") Hardlight.Runtime.Dressing.LookProfile.SetFacadeValue(w, Arg(a, 2));
                else if (w == "lineweight") Hardlight.Runtime.Dressing.LookProfile.SetLineWeight(Arg(a, 2));
                else if (w == "kitwalls") Hardlight.Runtime.Dressing.LookProfile.SetKitWalls(Arg(a, 2));
                else if (w == "quality")
                {
                    string q = Arg(a, 2).ToLowerInvariant();
                    if (q != "low" && q != "high") throw new ArgumentException("look quality low|high");
                    Hardlight.Runtime.Dressing.LookProfile.SetQuality(q == "low");
                }
                else Hardlight.Runtime.Dressing.LookProfile.Set(w, OnOff(a, 2));
            }
            catch (ArgumentException) { throw new Exception("look old|new|night auto|on|off|0..1|statefleet 0|1|2|quality low|high|celband 0..1|celline <px>|celenemy <px>|shader plain|ink|cel|celall|flat|flatsteps 1..4|flatshadow 0.2..0.9|flatgrade 0..1|" + string.Join("|", Hardlight.Runtime.Dressing.LookProfile.Names) + "|heroes on|off|smoke on|off|ground on|off"); }
            // the dressing reads decals, signrule and kinds at build; night and stateskin are HlLook's and TripoKit's (they re-apply on Changed)
            var wn = w.Replace("-", "").Replace("_", ""); if (w == "old" || w == "new" || wn == "decals" || wn == "signrule" || wn == "kinds" || wn == "boards" || wn == "props" || wn == "boardwords") Ctx.Run?.FeelLayer?.Dressing?.Rebuild();
            return Hardlight.Runtime.Dressing.LookProfile.Describe();
        }

        string ViewDump(float metres)
        {
            var cam = UnityEngine.Camera.main; if (cam == null) throw new Exception("no main camera");
            var sb = new System.Text.StringBuilder(); int n = 0;
            sb.Append("camera ").Append(cam.transform.position.ToString("F1")).Append(" fwd ").Append(cam.transform.forward.ToString("F2")).Append(" cullMask ").Append(cam.cullingMask).Append(" cover ").Append(Hardlight.Runtime.EnemyView.CoverOn).AppendLine();
            foreach (var v in UnityEngine.Object.FindObjectsByType<Hardlight.Runtime.EnemyView>(UnityEngine.FindObjectsSortMode.None))
            {
                var d = v.transform.position - cam.transform.position; if (d.magnitude > metres) continue;
                n++;
                int on = 0, off = 0, vis = 0, total = 0;
                var rs = v.GetComponentsInChildren<UnityEngine.Renderer>(false);
                foreach (var r in rs) { total++; if (r.enabled) on++; if (r.forceRenderingOff) off++; if (r.isVisible) vis++; }
                float ang = UnityEngine.Vector3.Angle(cam.transform.forward, d);
                sb.Append(v.Kind).Append(" #").Append(v.Id).Append(" dist ").Append(d.magnitude.ToString("F1")).Append(" dy ").Append(d.y.ToString("F1")).Append(" angleToView ").Append(ang.ToString("F0"))
                  .Append(" renderers ").Append(total).Append(" enabled ").Append(on).Append(" forcedOff ").Append(off).Append(" visible ").Append(vis).Append(" layer ").Append(v.gameObject.layer).Append(" lensHidden ").Append(v.LensHidden).AppendLine();
                if (on > 0 && vis == 0 && off == 0) foreach (var r in rs) if (r.enabled) { sb.Append("   not visible: ").Append(r.name).Append(" bounds ").Append(r.bounds.center.ToString("F1")).Append(" size ").Append(r.bounds.size.ToString("F1")).Append(" shadows ").Append(r.shadowCastingMode).AppendLine(); break; }
            }
            if (n == 0) sb.Append("no enemy within ").Append(metres).Append(" m");
            var text = sb.ToString(); UnityEngine.Debug.Log("[viewdump] " + text);
            return text;
        }

        string Jug(string[] a)
        {
            string State() => "juggernaut body: " + (BossView.V5 ? "v5" : "r12") + ", charge " + (JuggernautV5View.FunnyCharge ? "funny" : "gallop") + ", block " + (JuggernautV5View.DomeBlock ? "dome" : "plates");
            if (a.Length < 2) return State();
            var what = a[1].ToLowerInvariant();
            if (what == "charge")
            {
                var c = a.Length > 2 ? a[2].ToLowerInvariant() : "";
                if (c != "funny" && c != "gallop") throw new Exception("jug charge funny|gallop");
                JuggernautV5View.FunnyCharge = c == "funny"; return State();
            }
            if (what == "block")
            {
                var c = a.Length > 2 ? a[2].ToLowerInvariant() : "";
                if (c != "dome" && c != "plates") throw new Exception("jug block dome|plates");
                JuggernautV5View.DomeBlock = c == "dome"; return State();
            }
            if (what != "v5" && what != "r12") throw new Exception("jug v5|r12 | charge funny|gallop | block dome|plates");
            BossView.V5 = what == "v5";
            return "juggernaut body: " + what + (what == "v5" && BossView.Live != null && !BossView.Live.V5Showing ? " (the live boss shows no v5: F1 primitives, or the model did not load)" : "");
        }

        string Cover(string what)
        {
            if (what != "on" && what != "off") throw new Exception("cover on|off");
            Hardlight.Runtime.EnemyView.CoverOn = what == "on";
            return "cover rule " + what + (what == "off" ? ": enemies draw through cover" : "");
        }

        string Netsight(string what)
        {
            var run = Ctx.Run; if (run == null) throw new Exception("needs the running game");
            if (what == "open") run.Input.OpenNetsight(); else if (what == "close") run.Input.CloseNetsight(); else throw new Exception("netsight open|close");
            return "netsight " + what;
        }

        // photo on|off (fix round W, item c): the HUD state before `photo on` comes back with `photo off`; works with no running game (the guides only)
        static bool photoHud = true, photoLoop = true, photoFeel = true;
        static void PhotoRestore()
        {
            var run = UnityEngine.Object.FindFirstObjectByType<Hardlight.Runtime.HlRunner>(FindObjectsInactive.Include);
            var loop = UnityEngine.Object.FindFirstObjectByType<Hardlight.Runtime.Ui.LoopHud>(FindObjectsInactive.Include);
            var feel = UnityEngine.Object.FindFirstObjectByType<Hardlight.Runtime.Feel.HlFeelHud>(FindObjectsInactive.Include);
            if (run != null && run.Hud != null) run.Hud.gameObject.SetActive(photoHud);
            if (loop != null) loop.gameObject.SetActive(photoLoop);
            if (feel != null) feel.gameObject.SetActive(photoFeel);
        }
        string Photo(string[] a)
        {
            if (a.Length < 2) return "photo " + (HlPhoto.On ? "on" : "off");
            bool on = OnOff(a, 1);
            if (!HlPhoto.Set(on)) return "photo " + (on ? "on" : "off");
            var run = Ctx.Run;
            var loop = UnityEngine.Object.FindFirstObjectByType<Hardlight.Runtime.Ui.LoopHud>(FindObjectsInactive.Include);
            var feel = UnityEngine.Object.FindFirstObjectByType<Hardlight.Runtime.Feel.HlFeelHud>(FindObjectsInactive.Include);
            if (on)
            {
                photoHud = run != null && run.Hud != null && run.Hud.gameObject.activeSelf; photoLoop = loop != null && loop.gameObject.activeSelf; photoFeel = feel != null && feel.gameObject.activeSelf;
                if (run != null && run.Hud != null) run.Hud.gameObject.SetActive(false);
                if (loop != null) loop.gameObject.SetActive(false);
                if (feel != null) feel.gameObject.SetActive(false);   // the torso reticle (the pink diamond) and its tether
                HlPhoto.Cleared -= PhotoRestore; HlPhoto.Cleared += PhotoRestore;   // a raid restart ends photo mode and puts the HUD back
            }
            else PhotoRestore();
            return "photo " + (on ? "on" : "off");
        }

        string Hud(bool on)
        {
            var run = Ctx.Run; if (run == null) throw new Exception("needs the running game");
            run.Hud.gameObject.SetActive(on);
            var loop = UnityEngine.Object.FindFirstObjectByType<Hardlight.Runtime.Ui.LoopHud>(FindObjectsInactive.Include);
            if (loop != null) loop.gameObject.SetActive(on);
            return "hud " + (on ? "on" : "off");
        }

        public string ShotsDir()
        {
            if (!string.IsNullOrEmpty(Session.ShotsDir)) return Session.ShotsDir;
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "shots"));
        }

        string Shot(string name)
        {
            var dir = ShotsDir(); Directory.CreateDirectory(dir);
            if (string.IsNullOrEmpty(name)) name = "shot-" + DateTime.Now.ToString("HHmmss-fff", Inv);
            foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            if (!name.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) name += ".png";
            var path = Path.Combine(dir, name);
            ScreenCapture.CaptureScreenshot(path);     // written at the end of the frame
            return "screenshot " + path;
        }

        // ---- state

        static string F(float v) => v.ToString("0.##", Inv);
        static string B(bool v) => v ? "true" : "false";

        public string StateJson()
        {
            var r = Ctx.Raid; var m = Ctx.Mech; var g = Ctx.Game;
            if (r == null) return "{\"raid\":false}";
            var sb = new StringBuilder("{");
            sb.Append("\"tick\":").Append(r.Tick).Append(",\"clock\":").Append(F(r.Clock))
              .Append(",\"state\":\"").Append(r.State).Append("\",\"phase\":\"").Append(g != null ? g.Phase.ToString() : "none")
              .Append("\",\"level\":").Append(r.LevelNo).Append(",\"seed\":").Append(r.Seed).Append(",\"wave\":").Append(r.Row)
              .Append(",\"choosing\":").Append(B(r.Choosing))
              .Append(",\"queue\":").Append(r.Queue.Count);
            int alive = 0; var kinds = (EnemyKind[])Enum.GetValues(typeof(EnemyKind)); var by = new int[kinds.Length];
            int off = 0; foreach (var e in r.Enemies) if (e.Alive && e.Off > 0) off++;
            foreach (var e in r.Enemies) if (e.Alive) { alive++; by[(int)e.Kind]++; }
            sb.Append(",\"enemies\":{\"alive\":").Append(alive).Append(",\"off\":").Append(off);
            foreach (var k in kinds) sb.Append(",\"").Append(k.ToString().ToLowerInvariant()).Append("\":").Append(by[(int)k]);
            sb.Append("},\"pods\":").Append(r.Pods.Count).Append(",\"bandwidth\":").Append(F(m != null ? m.Bw.Value : 0f));
            if (m != null)
                sb.Append(",\"mech\":{\"x\":").Append(F(m.X)).Append(",\"y\":").Append(F(m.Y)).Append(",\"z\":").Append(F(m.Z))
                  .Append(",\"armor\":").Append(F(m.Armor)).Append(",\"maxArmor\":").Append(F(m.MaxArmor)).Append(",\"heat\":").Append(F(m.Heat))
                  .Append(",\"overheated\":").Append(B(m.Over > 0)).Append(",\"atb\":").Append(F(m.Atb)).Append(",\"scrap\":").Append(m.Scrap)
                  .Append(",\"kills\":").Append(m.Kills).Append(",\"dead\":").Append(B(m.Dead)).Append('}');
            if (g != null && g.Campaign != null) sb.Append(",\"bank\":").Append(g.Campaign.Save.Bank);
            var d = r.Dev;
            sb.Append(",\"flags\":{\"god\":").Append(B(d.God)).Append(",\"noclip\":").Append(B(d.NoClip)).Append(",\"freeze\":").Append(B(d.Freeze))
              .Append(",\"infHeat\":").Append(B(d.InfHeat)).Append(",\"infBandwidth\":").Append(B(d.InfBandwidth)).Append(",\"infAmmo\":").Append(B(d.InfAmmo)).Append(",\"truckGod\":").Append(B(d.TruckGod)).Append('}');
            sb.Append(DevChecks.RaceJson(r));   // Convoy fun round 1 (audit F6): the race's fields; nothing for another mission
            sb.Append(",\"hash\":\"").Append(r.StateHash().ToString("x16", Inv)).Append("\"}");
            return sb.ToString();
        }

        string LogState() { var j = StateJson(); Debug.Log("HLDEV state " + j); return j; }

        // ---- scenarios

        // Where a scenario is looked for: the path as given, then the Dev/Scenarios folder in the project (Editor).
        public static string ResolveScenario(string name)
        {
            if (File.Exists(name)) return Path.GetFullPath(name);
            var n = name.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? name : name + ".json";
            var inProject = Path.Combine(Application.dataPath, "Hardlight", "Dev", "Scenarios", n);
            if (File.Exists(inProject)) return inProject;
            if (File.Exists(n)) return Path.GetFullPath(n);
            return null;
        }

        public string RunScenarioFile(string name) => RunScenario(name);

        string RunScenario(string name)
        {
            var path = ResolveScenario(name); if (path == null) throw new Exception("no scenario file '" + name + "'");
            var s = DevScenario.Parse(File.ReadAllText(path));
            return "scenario " + (string.IsNullOrEmpty(s.name) ? Path.GetFileNameWithoutExtension(path) : s.name) + ":\n" + s.Apply(this);
        }

        // ---- timed script steps (a scenario's "script"): run by the host in the runner's BeforeStep hook, i.e. on a tick boundary

        readonly List<DevScenario.Step> pending = new List<DevScenario.Step>();
        float scriptStart;
        public int PendingSteps => pending.Count;

        /// Drops steps still waiting from a script an earlier Play never finished (domain reload is off, so the console outlives Play).
        public void ClearScript() => pending.Clear();

        public void StartScript(List<DevScenario.Step> steps)
        {
            pending.Clear(); if (steps == null) return;
            pending.AddRange(steps); pending.Sort((x, y) => x.t.CompareTo(y.t));
            var r = Ctx.Raid; scriptStart = r != null ? r.Clock : 0f;
        }

        public void RunScript(Raid raid)
        {
            if (pending.Count == 0 || raid == null) return;
            float now = raid.Clock - scriptStart;
            while (pending.Count > 0 && pending[0].t <= now)
            {
                var step = pending[0]; pending.RemoveAt(0);
                var res = Run(step.cmd);
                Debug.Log("HLDEV script t=" + F(step.t) + " '" + step.cmd + "' -> " + res);
            }
        }
    }
}
