using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Netplay
{
    // The build id both machines must share (TDD-D26, narrowed by TDD-D36: one build id on every supported platform). The
    // build script writes `date.commit` into Resources/HlBuild.txt; in the Editor there is no file, so the id is "dev" and
    // two dev runs match. MathTag is this machine's DetMath fingerprint: two machines on one build whose DetMath output,
    // fused multiply-add or flush-to-zero behaviour differs are refused at the door, never desynced. It does NOT detect a
    // runtime that keeps floats wider than float32 between casts (the probes are cast at every step); desktop players are
    // Mono, whose x64 and ARM64 JIT neither fuse nor widen (unverified until the verifier compares the logged tags).
    public static class HlBuild
    {
        public const int Protocol = 41;           // bump on any message change (41: GDD-D170 kr0's answers: the winch stun is no longer paused by a yank, a latch on a tick riding a partner throws every tick off that partner and reels only the latched one; sim change, no message change; 40: Uplink zone growth and walker hurl, GDD-D173 (ZoneGrowTime 8 s) and GDD-D174 (the Juggernaut grabs and throws plain walkers; a held unit's kill pays the normal half; no grabbing unalerted guards; a roof drop lands on the boss's floor), sim change, no message change; it held 39 on its branch and took 40 when main took 39; 39: GDD-D171 kill-count waves, fewer wave mobs, Crackdown tiers 300 then every 750, the mob spacing margin; sim change, no message change; 38: GDD-D161 the Convoy race, Slice A: the MissionTune race block (more wire fields, a new WireHash) and the race state in the Convoy hash, sim change; it held 32 on its branch and took 38 when main took 37; 37: the Salvage magnet dropped (ASSET-087 r2 marks), Parts.All indexes shift, so crate pools and salvage codes in a loadout mean other parts to a 36 peer; sim and message meaning change; 36: GDD-D170 (7), mech pulls reel home on the third pulse and drum-lock at their stop; a pull's yank ends at a moving enemy's stop; a mech pull's end zeroes the mech's speed; sim change, no message change; 35: GDD-D166 vaults, sim change, no message change; 34: the mag-winch reel, GDD-D168: the launch latches for 3 s and each RMB release while latched is a reel pulse, a Perfect stuns 1.5 s (never a boss); new Mech fields in the hash, sim change, no message change; 33: the furnace gate solo levers, GDD-D169 tuning: rung R1 shipped: SoloStopRespMul 0.5 halves a solo Convoy stop's response (one drone every 30 s, at most 2 alive), SoloGateRespEnd built off; two new MissionTune fields, sim change, no message change (the tune's wire field count grew, so a 32 peer would refuse a changed tune or desync a solo Convoy); 32: the conveyor bridge landing lip, fix round W: Foundry seeds whose far hall wall sat 4-7 m into its 8 m cell now build a bridge and a lip, a world change with no message change (a 31 guest would build another Foundry grid); 31: the Foundry structure pass, Foundry kit slice 4a: housing, fillers, roof cover and the conveyor bridge are voxels, a world change with no message change (a 30 or older guest would build another Foundry grid; the pass held 30 on its branch and took 31 when main took 30); 30: GDD-D156 a Convoy team wipe loses (no resumes), D157 camping 9 m and the kept Sabotage plant, the solo barricade and the walker camp gap, sim change, no message change; 29: GDD-D159 pile-bunker Perfect whiff is a Miss, PileStun 1.5 s, PileReach 1.8, sim change, no message change; 28: GDD-D153 Unknown stops, StepKind renumbers (Hold 6 to 4, Unknown 3) so the Lobby op kind byte means something else; 27: the megacorp ads join the propaganda target list, collection round 2, so the list and its FNV grew, sim change, no message change; 26: the Juggernaut shoulder bash and speed, GDD-D147 (6, 7), and the walker pack, GDD-D149, sim change, no message change; 25: the Uplink sniper refill, GDD-D143 answered, two MissionTune fields and a sim change, no message change; 24: snipers take distinct perches, sim change, no message change; 23: Uplink snipers, GDD-D143, a sim change, no message change; 22: the straggler's height rule (HlTune.StragNearDy 10) and StragStall 18, smarter mobs round 3, sim change, no message change; 21: the Juggernaut hurl, drone call and shorter windows, GDD-D147, sim change, no message change; 20: the walker's sprint and stomp, GDD-D146, sim change, no message change; 19: the drone squad and the camping window, GDD-D145, sim change, no message change; 18: the Riot Captain's kit, GDD-D142, sim change, no message change: a pre-kit peer would desync on any Elite; 17: the Pause message, GDD-D139, the co-op pause; 12: the propaganda board list in the sim, GDD-D135, so a peer without it would desync; 3: the Setup message carries a flag byte and the changed tune; 4: dev bytes in each input; 5: the loadout carries the crate pool; 6: the crew Flag in each input; 7: the Ext byte (Use, E) in each input; 8: Setup flag bit 2, GDD-D133's boss switch; 9: DetMath sim math, fingerprint in the payload; 10: the Warden fight under the switch, W1; 11: Setup flag bits 1 and 3, the MissionTune and the raid spec, TDD-D37 and D41); 13: the Juggernaut dread kit (sim change, no message change: pre-dread builds refuse dread builds; 14: Crackdown, GDD-D137, sim change, no message change, plus DevOp 5; 15: monsters harder, GDD-D138, sim change, no message change: the wave table, the drone cadence and burst, and the Enemy.Burst hash term, so a pre-D138 peer would desync; 16: the poster cut in the propaganda list hash, GDD-D140 and TDD-D45, sim change, no message change)
        static string id, mathTag;
        public static string MathTag => mathTag ??= DetMath.Fingerprint().ToString("x16");

        // Logged once at startup, so every player's log carries its build id and math tag (the cross-platform evidence).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void LogTag() => Debug.Log($"[Hardlight.Net] build {Id} protocol {Protocol} math {MathTag}");
        public static string Override;            // tests
        public static string Id
        {
            get
            {
                if (Override != null) return Override;
                if (id != null) return id;
                string s = null;
                try { var t = Resources.Load<TextAsset>("HlBuild"); if (t != null) s = t.text.Trim(); } catch (System.Exception) { }
                return id = string.IsNullOrEmpty(s) ? "dev" : s;
            }
        }
    }
}
