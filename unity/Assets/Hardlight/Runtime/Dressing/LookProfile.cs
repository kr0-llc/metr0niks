using System;
using System.Collections.Generic;
using System.Globalization;

namespace Hardlight.Runtime.Dressing
{
    /// `look night`: Auto follows the sim's day-to-night blend (Raid.NightBlend; the default, so a raid starts in day), On is blend 1,
    /// Off is blend 0, Fixed holds LookProfile.FixedBlend (`look night 0.25`, for captures).
    public enum NightMode { Auto, On, Off, Fixed }

    /// The four Flat Kit building and outline looks (Settings, Display, "Flat Kit style"; kr0 2026-12-02): screen-space outline, actor outline and world shading recipe. A Clean ink, B Bold (the default since GDD-D276), C Two band, D Comic.
    public enum FlatKitStyle { CleanInk = 0, Bold = 1, TwoBand = 2, Comic = 3 }

    /// The shader look the player picks in Settings, Display (kr0 2026-11-20: "we should be able to set shader in the settings"). Plain: the old
    /// toon look (ink v2 off). Ink: ink v2, no cel. Cel: ink v2 with cel on mechs and enemies (the default, today's look). CelAll: cel on the
    /// world too. Flat: true model colours in flat steps with a coloured shadow on everything (a Flat Kit style look). View only.
    public enum ShaderLook { Plain = 0, Ink = 1, Cel = 2, CelAll = 3, Flat = 4, SoftCel = 5, FlatKit = 6 }

    // The look A/B (BOARD.md, District ambience and State skins; Cyberpunk lighting round 1 added neon; Juggernaut plan item 7 made night a
    // blend and item 8 added rain): seven switches. A dev command (`look old|new`, `look <switch> on|off`, `look night auto|on|off|<0..1>`,
    // `look quality low|high`) flips them at runtime so old and new can be compared at the same camera. View only; nothing here is a rule.
    // Dressing reads Decals, SignRule, Kinds, Boards, Props and BoardWords at Build; HlLook (tech-artist) reads Night, StateSkin, Neon, Rain and Quality.
    public static partial class LookProfile
    {
        public static readonly string[] Names = { "night", "decals", "signrule", "stateskin", "kinds", "neon", "rain", "boards", "props", "boardwords", "cel", "facade", "signwords", "roofs", "kit", "fog" };

        public static NightMode NightSwitch = NightMode.Auto;   // the day-to-night blend (HlLook, HlDayNight): auto = the sim's blend, a raid starts in day
        public static float FixedBlend;                          // the blend NightMode.Fixed holds
        /// True unless `look night off`: the night look may show (the blend decides how much).
        public static bool Night => NightSwitch != NightMode.Off;
        public static bool Decals = true;       // the quieter ground decals (HlDressing.Ground)
        public static bool SignRule = true;     // signs only over shutters and at corners (HlDressing)
        public static bool StateSkin = true;    // the State red grade on issued bodies (TripoKit)
        public static bool Kinds = true;        // five building kinds: one colour block, trim and roof prop each (HlDressing, BoardPalette)
        public static bool Neon = true;         // the cyberpunk lighting (HlLook): ink-pass grade, window runs, sign spill, haze, LUT, as the blend brings them in
        public static bool Rain = false;        // ambient rain at night (HlWeather); off by default (kr0 2026-11-14), `look rain on` for it
        public static bool RainSet;             // `look rain on|off` was typed since the last look old|new: it overrides op 2's night rain (HlFogRules.RainShown)
        public static bool Fog = true;          // op 2's street fog and sodium lamp glow (HlLookFog, Foundry kit step C); `look fog off` is the district as before
        public static bool Boards = true;       // propaganda and billboards (Billboards, HlDressing): paste-ups, wall, rooftop and pole boards, the plaza screen, the ad tower
        public static bool Props = true;        // the ASSET-032 street props (StreetProps): bollards, stencil plates, vending machines, kiosks, newspaper boxes, barrels
        public static bool BoardWords = false;  // off: boards crop the drawn lettering (text slots hold glyph blocks); on: the ASSET-042 cuts as kr0 kept them, words drawn
        public static int StateFleet = 2;       // the State colour family (TripoKit, tech-artist K): 0 old one-red grade, 1 the red ramp, 2 the family (red, gunmetal, white, grey, sodium orange). `look statefleet 0|1|2`
        public static bool LowQuality = false;  // `look quality low`: no spill lights, 4 pool lights, no LUT, no bloom, no rain (a look value, not an asset)
        // Cel look (JSR paper option 1, kr0 2026-11-18; tech-artist): flat two-band cel shading on mechs and enemies and a thick, even
        // jump-flood outline (mechs heavy, enemies lighter). Needs ink v2 (HlLook.InkV2); off is the v2 look exactly. `look cel on|off`.
        public static bool Cel = true;
        // Buildings pass (tech-artist, kr0 2026-11-18 "improve the buildings"; feedback/synthetic/tech-artist/2026-11-18-buildings-review.md items 1 to 3).
        // facade: the kind-aware facade in HlInkLit (window rhythm per building kind, lit and unlit window variety, sodium spill on the first
        // metres at night, a longer ink fade); DistrictView sets it per material. signwords: the Chinglish sign words (SignWords, SignAtlas)
        // on shop neon, State tickers and megacorp faces. roofs: a second roof prop and a crown per roof, by kind (HlDressing.Props).
        public static bool Facade = true, SignWords = true, Roofs = true;
        // The Foundry Belt building kit (TDD-D52 proposed, kit plan slice 1; DistrictView.Kit): skins on the halls and the flank shed. On by
        // default (tech-artist s2c verdict 2026-11-20: kit on beats kit off; it mounts only on the Foundry Belt, other districts are unchanged); off is
        // today's district exactly. `look kit on|off`; `look new` turns it on, `look old` off.
        public static bool Kit = true;
        // The Foundry heroes past the north edge (industrial scale slice A, DistrictView.Heroes): `look heroes on|off`, on by default. They mount
        // with the kit, so `look kit off` drops them too. Not in Names (the switch list the look tests pin); Get and Set take it by name.
        public static bool Heroes = true;
        // The Foundry's smoke and plumes (smoke slice, tech-artist 2026-11-23; HlSmoke, FoundrySmoke): stack smoke, cooling-tower vapour and
        // furnace fumes over the heroes, drawn while the heroes draw. `look smoke on|off`, on by default; `look old` turns it off, `look new` on.
        // Like heroes, not in Names (the pinned switch list); Get and Set take it by name.
        public static bool Smoke = true;
        // The Foundry industrial floor (slice F1, DistrictView.Ground, GroundPlan): atlas G slabs, joints, trenches, rails, paint and stains on
        // the street materials and the ground pieces in the kit's chunks, the Undercity road marks off on the Foundry. `look ground on|off`, on
        // by default; off is the floor as before exactly (the A/B). Like heroes, not in Names (the pinned switch list); Get and Set take it by name.
        public static bool Ground = true;
        // The Undercity visible pass (sub-slice A, UndercityPlan; kr0 2026-11-22 "yes to all 7"): signs at three heights, lit shop mouths, roof
        // clutter and lines, sign-lit puddles, rain and the low warm fog at Undercity night. `look undercity on|off`, on by default; off is the
        // district as before exactly (the A/B); `look old` turns it off, `look new` on. Like heroes and ground, not in Names; Get and Set take it by name.
        public static bool Undercity = true;
        // ASSET-102: kr0's district kitbash in the Undercity swap table (UndercityKitbash: water tanks, roof shacks, antennas, dishes, the stall
        // goods). `look uckit on|off`, on by default; off draws the placeholder boxes (the A/B). Not in Names, like undercity.
        public static bool UcKit = true;
        // Undercity pass B: the housing kit over the voxel blocks (UndercityHousing plan, the tech-artist's UndercityHousingView). `look uchousing on|off`,
        // on by default; off shows the new voxel massing with pass A's dressing (the A/B). Not in Names, like undercity.
        // Undercity pass C (BOARD "Undercity pass C: plan"): off by default and on reset; the whole kit buildings replace it.
        public static bool UcHousing = false;
        // Undercity pass C: the whole kit buildings (UndercityKitView, DistrictView.UcKit) over the kit lots' voxels. `look ucbldg on|off`, on by
        // default; off shows the baked voxels (the A/B). Not in Names, like undercity.
        public static bool UcBldg = true;
        // The occlusion fade (Undercity pass C, deep playtest 2026-11-23): the see-through cone opens wider at the lens, never cuts the street
        // under the mech, and a second cone opens to the nearest enemy (HlLook, HlInk.hlsl). `look fade on|off`, on by default; off is the
        // see-through as before exactly (the A/B). Not in Names, like undercity.
        public static bool Fade = true;
        /// The wet-street reflection term of the Undercity night (HlInkLit, from the nearest lit sources; HlNightPools): on by default, off for A/B. Night only.
        public static bool Wet = true;
        /// Puddle extras (S3 close): the hologram's red as a thin broken streak inside puddles (default 1; 0 leaves only the smear on the road) and a thin irregular rim on one puddle in four (default 0, off).
        public static float WetHolo = 1f, WetRim = 0f;
        // Shader pass 2026-12-02 (tech-artist, kr0 desk reply on cae6afa0 and 13cc2d90; feedback/synthetic/tech-artist/2026-12-02-shader-critique.md). View only; each its own A/B
        // (`look wetsheen|indigo|rimcyan on|off`; not in Names; `look new` restores these defaults, `look old` turns them off).
        /// 1: the cold wet-street sheen (HlInkLit, _HlWetK.w): the road throws back the night sky at a grazing angle, puddles most, and puddles read darker. Night only.
        public static bool WetSheen = true;
        /// 2: the Undercity night's shadow tint leans indigo (bible night wash #5a5f8a) instead of teal (HlLook.UndercityNight.ShadowTint).
        public static bool Indigo = true;
        /// 3: crew mechs get a thin cyan outer rim at night (bible: crew rim cyan), over the pilot-colour rim (HlInkLit _HlRimCyan).
        public static bool RimCyan = true;
        // V3 floor (kr0's web playtest: "the floor is monotone and messy"): the Undercity band's street laid out by UndercityFloor (paver
        // sidewalks and kerb stones, centre-line paint, crossings, manhole covers, drains, squared patches) instead of the scattered marks.
        // `look ucfloor on|off`, on by default; off is the floor as before (the A/B). Not in Names, like undercity.
        public static bool UcFloor = true;
        // The Foundry smog day (S1/F1, tech-artist 2026-11-24; HlDayNight.SmogDay, HlFogRules.At): a dark steel-teal sky over a sodium-brown horizon, no
        // cumulus or sun, a dim key, distance haze and a dark fog. `look smog on|off`, OFF by default (kr0 decides later whether it becomes the base);
        // off is the Foundry exactly as before; the other districts never read it. `look old|new` turn it off. Not in Names, like heroes.
        public static bool Smog = false;
        /// Foundry 2 look (view only, tech-artist 2026-12-01): `Foundry2Look` is the A/B switch (false = Foundry 1's dressing on the new map). Foundry2 holds
        /// only when District.FoundryMapName is "foundry2" (the FoundryLab scene sets it); Foundry 1 and the Undercity never see it. When it holds:
        /// the industrial ink table (BoardPalette.Foundry2Role), no facade windows or ground decals, the smog look forced on, and a forced night.
        public static bool Foundry2Look = true;
        public static bool Foundry2 => Foundry2Look && Hardlight.Sim.District.FoundryMapName == "foundry2";
        /// The smog key shows: `look smog on`, or Foundry 2.
        public static bool SmogOn => Smog || Foundry2;
        // District 1 Undercity look pass (tech-artist build 2026-11-30, feedback/synthetic/tech-artist/2026-11-30-undercity-look.md). View only; each is
        // its own A/B, not in Names (the pinned switch list); Get and Set take them by name, `look new` restores these defaults, `look old` turns them off.
        /// Item 1: fewer string lights over the fight lanes (12 to 18 m) and the round 8 fight streets (24 to 40 m): a wire every 7 m, 60 in 100 kept, their bulbs at 0.7 of the string gain; the market keeps its strings. `look uclanewires`.
        public static bool UcLaneWires = true;
        /// Item 2: a soft cold-white ground pool under each crew mech at Undercity night (HlCrewPool). `look crewpool`.
        public static bool CrewPool = true;
        /// Item 4: the State podium paint keeps more of its value at night (red bands 0.72, white lines and chevrons 0.8, was 0.5). `look ucpodium`.
        public static bool UcPodium = true;
        /// Item 5: no State red light on the ground in the slum bands (x under UcSafeStreet.MaxX): red pools, puddles and wet lobes there go sodium. `look ucsafered`.
        public static bool UcSafeRed = true;
        /// Item 6: cover reads as cover (CoverTone): props over solid voxels lift their top faces a value step, clutter that never blocks steps toward the asphalt. `look covertone`.
        public static bool CoverTone = true;
        /// Item 3, OFF by default (kr0 decides; it reverses S5's "never stipple a lit pane"): kit windows dim near the lens and lit panes above the mech's
        /// chest fall to the see-through cone (HlInkLit, global _HlKitNearDim). `look ucwindim`.
        public static bool UcWinDim = false;
        // Holograms and ads pass (tech-artist build 2026-11-30, feedback/synthetic/tech-artist/2026-11-30-undercity-holograms-ads.md; kr0 2026-11-30 approved
        // changes 1 to 4 and 6 to 8, not 5). View only; each is its own A/B like the District 1 pass (not in Names; `look new` restores these defaults, `look old` turns them off).
        /// Change 1: four street-scale State holograms on projector pucks (UndercityLandmark.PlanHolos) that the TopDown camera sees; the skyline figure stays. `look ucholos`.
        public static bool UcHolos = true;
        /// Change 2: the canon hologram look (HlHolo _Canon): a see-through core, an edge ring, fine world-y scanlines, a base fade and a glitch every 4 to 8 s. `look holocanon`.
        public static bool HoloCanon = true;
        /// Change 3: the ad screens show the ASSET-042 megacorp pictures (Hardlight/Screen), and lit board faces glow with their picture instead of the grey flood. `look adpics`.
        public static bool AdPics = true;
        /// Change 4: each screen cycles its pictures every 6 to 10 s with a 0.2 s block-glitch cut, and its word band scrolls. `look admotion`.
        public static bool AdMotion = true;
        /// Dev preview of the Krew takeover (GDD-D269, KrewTakeoverView): on, with no real activation running, a fake activation leaves the focus mech and the screens, the plaza figure and the lamps play the front. OFF by default; it no longer rebuilds the screens. `look adpirate`.
        public static bool AdPirate = false;
        /// Change 6: screens cant toward the street, and low canted megacorp boards stand on low roofs along the crew routes (none in the Liberation ring or on the podium). `look adface`.
        public static bool AdFace = true;
        /// Change 7: the State red on the wet street comes from the street holograms' pucks (the camera-to-plaza smear with no source goes), and ad spill takes the picture's colour and pulses on each cut. `look washsrc`.
        public static bool WashSrc = true;
        /// Change 8: in the TopDown view, overhead wires and string bulbs (the Line flag) stipple out near the lens and in the top band of the frame (the HUD strip). `look linenear`.
        public static bool LineNear = true;
        // Undercity polish round P3 Look (tech-artist build 2026-11-30, BOARD.md "Undercity polish round", DP-15/16/19/20/21, TA-1/2/3/8). View only;
        // each its own A/B like the passes above (not in Names; `look new` restores these defaults, `look old` turns them off).
        /// DP-19: the drone orb reads State red at night: a dark red core, emission under the bloom knee (ActorViews.OrbEmissionFor). `look orbred`.
        public static bool OrbRed = true;
        /// DP-16: nothing big right in front of the lens: drones within LensNear metres draw only their shadow (EnemyView), and the chase lens's near
        /// plane moves out to clip pods, smoke and debris at the lens, never past the world or the mech (ChaseCamera.NearPlane). `look lensnear`.
        public static bool LensNear = true;
        /// DP-16: the lens never sits inside the Juggernaut (or another big body): it lifts over it, the mech kept in frame (ChaseCamera.LiftOver). `look bosslift`.
        public static bool BossLift = true;
        /// DP-15: pod arrows and their labels keep out of the HUD's panels (HudKeepOut). `look hudkeep`.
        public static bool HudKeep = true;
        /// TA-1: the street projectors at street scale, 18 to 30 m (UndercityLandmark.StreetScale). OFF by default (built on, turned off on the captures,
        /// art/hardlight/playtest/2026-11-30-polish-p3: in the default TopDown frame a 20 m figure 30 m ahead loses its head and sunburst over the
        /// frame's top edge, where the 12 m one keeps most of it; kr0 decides). `look holostreet`.
        public static bool HoloStreet = false;
        /// DP-20, TA-8: the hologram core stays under the bloom knee (only the edge ring and the bright lines bloom), and holograms and screens dim to
        /// 40% inside the objective strip's screen box (_HlStripBox, or a default box). `look holocap`.
        public static bool HoloCap = true;
        /// DP-21: the ad screens read as ads: the word band holds still and fits its word, the picture has more contrast and colour, a heavier ink frame. `look adread`.
        public static bool AdRead = true;
        /// The landmark's build stamp: a flip of one of these re-mounts the holograms and the screens (UndercityLandmark.LookWatch).
        public static int HoloAdStamp => (UcHolos ? 1 : 0) | (HoloCanon ? 2 : 0) | (AdPics ? 4 : 0) | (AdMotion ? 8 : 0)  | (AdFace ? 32 : 0) | (HoloStreet ? 64 : 0) | (HoloCap ? 128 : 0) | (AdRead ? 256 : 0);
        /// The build stamp of the switches the dressing reads at Build (a flip rebuilds it, HlDressing.UndercityStale).
        public static int UcBuildStamp => (UcLaneWires ? 1 : 0) | (UcSafeRed ? 2 : 0) | (CoverTone ? 4 : 0) | (AdFace ? 8 : 0) | (AdPics ? 16 : 0) | (WashSrc ? 32 : 0);   // AdFace: the low roof boards; AdPics, WashSrc: the lit board faces and their spill
        // The kit's hall walls (`look kitwalls warm|slate`, coordinator's interim while kr0 decides the hall palette; tech-artist slice 2b
        // change 2): warm (true, the stored default, kr0 2026-11-20: concept A's rust-brown greige mass and
        // its darker partner as trim, DistrictView.KitWarmMass/KitWarmTrim) or slate (false: section 13's Slate mass and Rust trim). Roofs stay the Rust texture either way. Flipping it re-merges the kit.
        public static bool KitWarm = true;
        public const float DefaultFacadeFade = 140f, DefaultSodium = 0.8f, DefaultRoofVariety = 0.7f, DefaultGrime = 1f;
        public static float FacadeFade = DefaultFacadeFade;     // metres where the facade ink is gone (was 80 under ink v2); `look facadefade 140`, 60..220
        public static float Sodium = DefaultSodium;             // sodium street-light spill on the first 6 m of walls at night; `look sodium 0.8`, 0..1.5
        public static float RoofVariety = DefaultRoofVariety;   // share of roofs that get a second prop; `look roofvariety 0.7`, 0..1
        public static float Grime = DefaultGrime;               // facade grime: soot streaks and a dirty plinth; `look grime 1`, 0..2
        // outline widths halved (kr0 web report 780fed51, 2026-11-28: "the outlines on the mech and units is too thick"): mech 9 to 4.5, enemies 4.5 to 2.5 px at 1080p
        public const float DefaultCelBand = 0.4f, DefaultCelLine = 4.5f, DefaultCelEnemyLine = 2.5f;
        public static float CelBand = DefaultCelBand;            // where light turns to shadow (N.L times shadow, 0..1); `look celband 0.4`
        public static float CelLine = DefaultCelLine;            // the mech outline in px at 1080p; `look celline 4.5`
        public static float CelEnemyLine = DefaultCelEnemyLine;  // enemies and bosses, px at 1080p, never wider than a mech; `look celenemy 2.5`

        // The shader look (Settings, Display; `look shader plain|ink|cel|celall|flat|softcel|flatkit`). FLAT is the default (kr0 2026-11-20); under CEL the Cel switch decides.
        public const string ShaderKey = "hl.shaderLook6";   // 6: Flat Kit Bold became the default (kr0 2026-12-07, GDD-D276); an older saved pick is dropped so everyone starts on it
        public const ShaderLook DefaultShader = ShaderLook.FlatKit;   // kr0 2026-12-07 (GDD-D276): "flat bold" is the default look (HlFlatKitSwap, soft cel without the pack); the others stay in Settings and on Y
        public static readonly string[] ShaderNames = { "PLAIN", "INK", "CEL", "CEL ALL", "FLAT", "SOFT CEL", "FLAT KIT" };
        public static ShaderLook Shader = DefaultShader;
        public const float DefaultFlatSteps = 2f, DefaultFlatShadow = 0.55f, DefaultFlatGrade = 0f;
        public static float FlatSteps = DefaultFlatSteps;       // light steps of the flat look, 1..4; `look flatsteps 2`
        public static float FlatShadow = DefaultFlatShadow;     // how dark the flat look's shadow step is, 0.2..0.9 of the lit colour; `look flatshadow 0.55`
        public static float FlatGrade = DefaultFlatGrade;       // share of the crew and State palette grade the flat look keeps (0 = the model's own colours); `look flatgrade 0`
        public static bool Flat => Shader == ShaderLook.Flat || Shader == ShaderLook.SoftCel || Shader == ShaderLook.FlatKit;   // soft cel is the flat look with its own band shading
        public static bool SoftCel => Shader == ShaderLook.SoftCel || (Shader == ShaderLook.FlatKit && !HlFlatKitSwap.Available);   // no Flat Kit in this build: the soft cel look
        /// The Flat Kit look is on and the pack is in this build: HlFlatKitSwap swaps the materials and our ink lines are off.
        public static bool FlatKit => Shader == ShaderLook.FlatKit && HlFlatKitSwap.Available;
        /// The Settings Display "Shader" row cycles these, in this order (plain English).
        public static readonly ShaderLook[] MenuLooks = { ShaderLook.Flat, ShaderLook.FlatKit, ShaderLook.SoftCel, ShaderLook.Ink, ShaderLook.Cel, ShaderLook.CelAll, ShaderLook.Plain };
        public static readonly string[] MenuNames = { "Flat", "Flat Kit", "Soft cel", "Ink", "Cel", "Cel all", "Plain" };
        /// The Settings Display "Shader" dropdown as code (kr0 2026-12-06: "choices like a drop down for multiple looks"): every look, the Flat Kit
        /// one once per style, worded by the Loc key "set.look" + i. Since Sandbox slice 5 the dropdown is the shipped list in
        /// Resources/Looks/shipped-looks.json (Menu); this table is its fallback (no file, or a bad one) and the test oracle. FLAT is first; the default is Flat Kit: Bold.
        public static readonly (ShaderLook Look, FlatKitStyle Style)[] CodeMenu =
        {
            (ShaderLook.Flat, FlatKitStyle.CleanInk), (ShaderLook.FlatKit, FlatKitStyle.CleanInk), (ShaderLook.FlatKit, FlatKitStyle.Bold),
            (ShaderLook.FlatKit, FlatKitStyle.TwoBand), (ShaderLook.FlatKit, FlatKitStyle.Comic), (ShaderLook.SoftCel, FlatKitStyle.CleanInk),
            (ShaderLook.Ink, FlatKitStyle.CleanInk), (ShaderLook.Cel, FlatKitStyle.CleanInk), (ShaderLook.CelAll, FlatKitStyle.CleanInk), (ShaderLook.Plain, FlatKitStyle.CleanInk),
        };
        /// The ids of CodeMenu's entries (the ids shipped-looks.json uses).
        public static readonly string[] CodeMenuIds = { "flat", "flatkit-cleanink", "flatkit-bold", "flatkit-twoband", "flatkit-comic", "softcel", "ink", "cel", "celall", "plain" };
        /// The dropdown now: the shipped list's entries that are not hidden, in its order, once LoadShipped (or UseShipped) took it; the code table until then
        /// or when the file is missing or bad. A property, not a field: nothing reads the data file from a static initialiser (player build, QA 2026-12-09).
        public static (ShaderLook Look, FlatKitStyle Style)[] Menu => shippedMenu ?? CodeMenu;
        /// The Loc key that words dropdown entry i (the code table's "set.look" + i, or the shipped entry's name).
        public static string MenuKey(int i)
        {
            if (shippedKeys != null) return i >= 0 && i < shippedKeys.Length ? shippedKeys[i] : "set.look0";
            return "set.look" + (i < 0 || i >= CodeMenu.Length ? 0 : i);
        }
        /// The id of dropdown entry i.
        public static string MenuId(int i)
        {
            var ids = shippedIds ?? CodeMenuIds;
            return i >= 0 && i < ids.Length ? ids[i] : "";
        }
        /// True when the dropdown holds the look (for Flat Kit, with that style; the other looks ignore the style).
        public static bool InMenu(ShaderLook look, FlatKitStyle style)
        {
            var m = Menu;
            for (int i = 0; i < m.Length; i++) if (m[i].Look == look && (look != ShaderLook.FlatKit || m[i].Style == style)) return true;
            return false;
        }
        /// The dropdown entry of the default look (Flat Kit: Bold).
        public static int DefaultMenuIndex { get { for (int i = 0; i < Menu.Length; i++) if (Menu[i].Look == DefaultShader && (DefaultShader != ShaderLook.FlatKit || Menu[i].Style == DefaultStyle)) return i; return 0; } }
        /// The dropdown entry of the look now on (the style counts only for Flat Kit); the default's entry when nothing matches.
        public static int MenuIndex
        {
            get { for (int i = 0; i < Menu.Length; i++) if (Menu[i].Look == Shader && (Shader != ShaderLook.FlatKit || Menu[i].Style == Style)) return i; return DefaultMenuIndex; }
        }
        /// Y in a raid (GDD-D279) (kr0 2026-12-07, GDD-D276): the next dropdown entry, round, saved like a Settings pick. Returns the new entry.
        public static int CycleMenu() { int i = (MenuIndex + 1) % Menu.Length; PickMenu(i); return i; }
        /// Picks dropdown entry i: saves the look (and the Flat Kit style) on this device and applies it at once.
        public static void PickMenu(int i)
        {
            if (i < 0 || i >= Menu.Length) i = 0;
            if (Menu[i].Look == ShaderLook.FlatKit) SavedStyle = Menu[i].Style;
            Saved = Menu[i].Look;
        }
        /// The saved pick (PlayerPrefs ShaderKey); the default when nothing or something odd is saved.
        public static ShaderLook Saved
        {
            get
            {
                var look = (ShaderLook)UnityEngine.PlayerPrefs.GetInt(ShaderKey, (int)DefaultShader);
                if (System.Array.IndexOf(MenuLooks, look) < 0) return DefaultShader;
                // a pick the shipped list now hides (Sandbox slice 5) is the default again
                return InMenu(look, look == ShaderLook.FlatKit ? RawSavedStyle : FlatKitStyle.CleanInk) ? look : DefaultShader;
            }
            set { UnityEngine.PlayerPrefs.SetInt(ShaderKey, (int)value); UnityEngine.PlayerPrefs.Save(); SetShader(value); }
        }
        /// The look after `look` in the menu order.
        public static ShaderLook NextMenuLook(ShaderLook look) { int i = System.Array.IndexOf(MenuLooks, look); return MenuLooks[(i + 1) % MenuLooks.Length]; }
        // The Flat Kit style (only read while the Shader is FlatKit and the pack is in the build): saved on this device, applies at once.
        public const string StyleKey = "hl.flatKitStyle2";   // 2: Bold became the default (GDD-D276)
        public const FlatKitStyle DefaultStyle = FlatKitStyle.Bold;
        public static readonly string[] StyleNames = { "Clean ink", "Bold", "Two band", "Comic" };
        public static FlatKitStyle Style = DefaultStyle;
        public static FlatKitStyle SavedStyle
        {
            get { var v = RawSavedStyle; return InMenu(ShaderLook.FlatKit, v) ? v : DefaultStyle; }   // a Flat Kit style the shipped list hides is the default again
            set { UnityEngine.PlayerPrefs.SetInt(StyleKey, (int)value); UnityEngine.PlayerPrefs.Save(); SetStyle(value); }
        }
        /// The saved style as stored (only an out-of-range value is the default), before the shipped list has its say.
        static FlatKitStyle RawSavedStyle { get { int v = UnityEngine.PlayerPrefs.GetInt(StyleKey, (int)DefaultStyle); return v < 0 || v >= StyleNames.Length ? DefaultStyle : (FlatKitStyle)v; } }
        public static void SetStyle(FlatKitStyle s)
        {
            if ((int)s < 0 || (int)s >= StyleNames.Length) s = DefaultStyle;
            if (Style == s) return;
            Style = s; Changed?.Invoke();
        }
        /// Sets the style without raising Changed (the saved pick, read once as the raid view starts).
        public static void LoadStyle(int saved) { Style = saved < 0 || saved >= StyleNames.Length ? DefaultStyle : (FlatKitStyle)saved; }
        /// The style after `s`, A to D and round.
        public static FlatKitStyle NextStyle(FlatKitStyle s) => (FlatKitStyle)(((int)s + 1) % StyleNames.Length);
        /// True when the look's cel bands may show (the Cel switch and ink v2 still decide): Cel and CelAll.
        public static bool CelLook => Shader == ShaderLook.Cel || Shader == ShaderLook.CelAll;

        public static void SetShader(ShaderLook look)
        {
            if ((int)look < 0 || (int)look > (int)ShaderLook.FlatKit) look = DefaultShader;
            if (Shader == look) return;
            Shader = look; Changed?.Invoke();
        }

        /// Sets the look without raising Changed (the saved pick, read once as the raid view starts).
        public static void LoadShader(int saved) { Shader = saved < 0 || saved > (int)ShaderLook.FlatKit ? DefaultShader : (ShaderLook)saved; }

        /// Parses the `look shader` word: plain, ink, cel, celall or flat.
        public static void SetShader(string word)
        {
            switch (Norm(word))
            {
                case "plain": case "toon": SetShader(ShaderLook.Plain); return;
                case "ink": SetShader(ShaderLook.Ink); return;
                case "cel": SetShader(ShaderLook.Cel); return;
                case "celall": case "celworld": SetShader(ShaderLook.CelAll); return;
                case "flat": SetShader(ShaderLook.Flat); return;
                case "softcel": case "soft": SetShader(ShaderLook.SoftCel); return;
                case "flatkit": case "fk": SetShader(ShaderLook.FlatKit); return;
            }
            throw new ArgumentException("look shader plain|ink|cel|celall|flat|softcel|flatkit");
        }

        /// Sets a flat tunable (`look flatsteps|flatshadow|flatgrade <n>`): steps 1..4, shadow 0.2..0.9, grade 0..1.
        public static void SetFlatValue(string name, string word)
        {
            if (!float.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) || float.IsNaN(v) || float.IsInfinity(v)) throw new ArgumentException("look " + name + " <number>");
            switch (Norm(name))
            {
                case "flatsteps": FlatSteps = (float)Math.Round(v < 1f ? 1f : v > 4f ? 4f : v); break;
                case "flatshadow": FlatShadow = v < 0.2f ? 0.2f : v > 0.9f ? 0.9f : v; break;
                case "flatgrade": FlatGrade = v < 0f ? 0f : v > 1f ? 1f : v; break;
                default: throw new ArgumentException("look flatsteps|flatshadow|flatgrade <number>");
            }
            Changed?.Invoke();
        }

        // Raised after any switch changes, so the owners can rebuild (the dressing) or re-apply (HlLook.ApplyProfile).
        public static event Action Changed;

        public static bool Get(string name)
        {
            switch (Norm(name))
            {
                case "night": return Night;
                case "decals": return Decals;
                case "signrule": return SignRule;
                case "stateskin": return StateSkin;
                case "kinds": return Kinds;
                case "neon": return Neon;
                case "rain": return Rain;
                case "boards": return Boards;
                case "props": return Props;
                case "boardwords": return BoardWords;
                case "cel": return Cel;
                case "facade": return Facade;
                case "signwords": return SignWords;
                case "roofs": return Roofs;
                case "kit": return Kit;
                case "heroes": return Heroes;
                case "smoke": return Smoke;
                case "ground": return Ground;
                case "undercity": return Undercity;
                case "uckit": return UcKit;
                case "uchousing": return UcHousing;
                case "ucbldg": return UcBldg;
                case "fade": return Fade;
                case "ucfloor": return UcFloor;
                case "fog": return Fog;
                case "smog": return Smog;
                case "uclanewires": return UcLaneWires;
                case "wetsheen": return WetSheen;
                case "indigo": return Indigo;
                case "rimcyan": return RimCyan;
                case "crewpool": return CrewPool;
                case "ucpodium": return UcPodium;
                case "ucsafered": return UcSafeRed;
                case "covertone": return CoverTone;
                case "ucwindim": return UcWinDim;
                case "ucholos": return UcHolos;
                case "holocanon": return HoloCanon;
                case "adpics": return AdPics;
                case "admotion": return AdMotion;
                case "adpirate": return AdPirate;
                case "adface": return AdFace;
                case "washsrc": return WashSrc;
                case "linenear": return LineNear;
                case "orbred": return OrbRed;
                case "lensnear": return LensNear;
                case "bosslift": return BossLift;
                case "hudkeep": return HudKeep;
                case "holostreet": return HoloStreet;
                case "holocap": return HoloCap;
                case "adread": return AdRead;
                default: throw new ArgumentException("no look switch " + name + " (" + string.Join(" ", Names) + ")");
            }
        }

        // Raises Changed only when the switch actually changes (a repeated `look decals on` rebuilds nothing). `night on` here means auto (the default).
        public static void Set(string name, bool on)
        {
            if (Norm(name) == "night") { SetNight(on ? NightMode.Auto : NightMode.Off); return; }
            if (Norm(name) == "rain" && !RainSet) { RainSet = true; Rain = on; Changed?.Invoke(); return; }   // the first typed rain is an override even when it matches
            if (Get(name) == on) return;
            switch (Norm(name))
            {
                case "decals": Decals = on; break;
                case "signrule": SignRule = on; break;
                case "stateskin": StateSkin = on; break;
                case "kinds": Kinds = on; break;
                case "neon": Neon = on; break;
                case "rain": Rain = on; break;
                case "boards": Boards = on; break;
                case "props": Props = on; break;
                case "boardwords": BoardWords = on; break;
                case "cel": Cel = on; break;
                case "facade": Facade = on; break;
                case "signwords": SignWords = on; break;
                case "roofs": Roofs = on; break;
                case "kit": Kit = on; break;
                case "heroes": Heroes = on; break;
                case "smoke": Smoke = on; break;
                case "ground": Ground = on; break;
                case "undercity": Undercity = on; break;
                case "uckit": UcKit = on; break;
                case "uchousing": UcHousing = on; break;
                case "ucbldg": UcBldg = on; break;
                case "fade": Fade = on; break;
                case "ucfloor": UcFloor = on; break;
                case "fog": Fog = on; break;
                case "smog": Smog = on; break;
                case "uclanewires": UcLaneWires = on; break;
                case "wetsheen": WetSheen = on; break;
                case "indigo": Indigo = on; break;
                case "rimcyan": RimCyan = on; break;
                case "crewpool": CrewPool = on; break;
                case "ucpodium": UcPodium = on; break;
                case "ucsafered": UcSafeRed = on; break;
                case "covertone": CoverTone = on; break;
                case "ucwindim": UcWinDim = on; break;
                case "ucholos": UcHolos = on; break;
                case "holocanon": HoloCanon = on; break;
                case "adpics": AdPics = on; break;
                case "admotion": AdMotion = on; break;
                case "adpirate": AdPirate = on; break;
                case "adface": AdFace = on; break;
                case "washsrc": WashSrc = on; break;
                case "linenear": LineNear = on; break;
                case "orbred": OrbRed = on; break;
                case "lensnear": LensNear = on; break;
                case "bosslift": BossLift = on; break;
                case "hudkeep": HudKeep = on; break;
                case "holostreet": HoloStreet = on; break;
                case "holocap": HoloCap = on; break;
                case "adread": AdRead = on; break;
            }
            Changed?.Invoke();
        }

        public static void SetNight(NightMode mode, float fixedBlend = 0f)
        {
            if (NightSwitch == mode && (mode != NightMode.Fixed || FixedBlend == fixedBlend)) return;
            NightSwitch = mode; FixedBlend = mode == NightMode.Fixed ? fixedBlend : 0f;
            Changed?.Invoke();
        }

        /// Parses the `look night` word: auto, on, off or a number 0..1 (a fixed blend).
        public static void SetNight(string word)
        {
            switch ((word ?? "").ToLowerInvariant())
            {
                case "auto": SetNight(NightMode.Auto); return;
                case "on": case "1": case "true": SetNight(NightMode.On); return;
                case "off": case "0": case "false": SetNight(NightMode.Off); return;
            }
            if (float.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out float t) && t >= 0f && t <= 1f) { SetNight(NightMode.Fixed, t); return; }
            throw new ArgumentException("look night auto|on|off|0..1");
        }

        /// The grade the State units draw: 0 when StateSkin is off (look old), else StateFleet (clamped 0..2).
        public static int Fleet => !StateSkin ? 0 : StateFleet < 0 ? 0 : StateFleet > 2 ? 2 : StateFleet;

        public static void SetStateFleet(int level)
        {
            level = level < 0 ? 0 : level > 2 ? 2 : level;
            if (StateFleet == level) return;
            StateFleet = level; Changed?.Invoke();
        }

        /// Parses the `look statefleet` word: 0, 1 or 2.
        public static void SetStateFleet(string word)
        {
            if (!int.TryParse(word, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) || n < 0 || n > 2) throw new ArgumentException("look statefleet 0|1|2");
            SetStateFleet(n);
        }

        public static void SetQuality(bool low)
        {
            if (LowQuality == low) return;
            LowQuality = low; Changed?.Invoke();
        }

        // look old: night off, the rest off; look new: the defaults (night auto, the eight on, rain and boardwords off: each is its own switch; kit on, and the kit walls warm either way)
        public static void SetAll(bool on)
        {
            var mode = on ? NightMode.Auto : NightMode.Off;
            // the world line weight: look new is its default (1), look old today's even line (0); the kit walls go back to warm either way
            float lw = on ? DefaultLineWeight : 0f;
            bool any = NightSwitch != mode || Decals != on || SignRule != on || StateSkin != on || Kinds != on || Neon != on || Boards != on || Props != on || Cel != on || Facade != on || SignWords != on || Roofs != on || Rain || RainSet || Fog != on || BoardWords || LowQuality || Kit != on || !KitWarm || !Heroes || Smoke != on || Ground != on || Undercity != on || UcKit != on || UcHousing || UcBldg != on || Fade != on || UcFloor != on || Smog || UcLaneWires != on || CrewPool != on || UcPodium != on || UcSafeRed != on || CoverTone != on || UcWinDim || UcHolos != on || HoloCanon != on || AdPics != on || AdMotion != on || AdPirate || AdFace != on || WashSrc != on || LineNear != on || OrbRed != on || LensNear != on || BossLift != on || HudKeep != on || HoloStreet || HoloCap != on || AdRead != on || Feel.HlLook.WorldLineWeight != lw;
            if (on && StateFleet != 2) { StateFleet = 2; any = true; }   // look new is the defaults, the family included
            NightSwitch = mode; FixedBlend = 0f; Decals = SignRule = StateSkin = Kinds = Neon = Boards = Props = Cel = Facade = SignWords = Roofs = on; Rain = false; RainSet = false; Fog = on; BoardWords = false; LowQuality = false; Kit = on; KitWarm = true; Heroes = true; Smoke = on; Ground = on; Undercity = on; UcKit = on; UcHousing = false; UcBldg = on; Fade = on; UcFloor = on; Wet = true; Smog = false;
            if (WetSheen != on || Indigo != on || RimCyan != on) any = true;
            WetSheen = Indigo = RimCyan = on;
            UcLaneWires = CrewPool = UcPodium = UcSafeRed = CoverTone = on; UcWinDim = false;   // the District 1 pass: look new is its defaults (ucwindim off), look old all off
            UcHolos = HoloCanon = AdPics = AdMotion = AdFace = WashSrc = LineNear = on; AdPirate = false;   // the holograms and ads pass: look new is its defaults (adpirate off), look old all off
            OrbRed = LensNear = BossLift = HudKeep = HoloCap = AdRead = on; HoloStreet = false;   // the polish round's P3 look: look new is its defaults (holostreet off), look old all off
            Feel.HlLook.WorldLineWeight = lw;
            if (any) Changed?.Invoke();
        }

        /// Sets a cel tunable (`look celband|celline|celenemy <n>`): band 0.05..0.95, lines 1..20 px at 1080p.
        public static void SetCelValue(string name, string word)
        {
            if (!float.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) || float.IsNaN(v) || float.IsInfinity(v)) throw new ArgumentException("look " + name + " <number>");
            switch (Norm(name))
            {
                case "celband": CelBand = v < 0.05f ? 0.05f : v > 0.95f ? 0.95f : v; break;
                case "celline": CelLine = v < 1f ? 1f : v > 20f ? 20f : v; break;
                case "celenemy": CelEnemyLine = v < 1f ? 1f : v > 20f ? 20f : v; break;
                default: throw new ArgumentException("look celband|celline|celenemy <number>");
            }
            Changed?.Invoke();
        }

        /// Sets a buildings tunable (`look facadefade|sodium|roofvariety|grime <n>`), clamped (FacadeValue).
        public static void SetFacadeValue(string name, string word)
        {
            if (!float.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) || float.IsNaN(v) || float.IsInfinity(v)) throw new ArgumentException("look " + name + " <number>");
            float c = FacadeValue(name, v);
            switch (Norm(name))
            {
                case "facadefade": FacadeFade = c; break;
                case "sodium": Sodium = c; break;
                case "roofvariety": RoofVariety = c; break;
                case "grime": Grime = c; break;
            }
            Changed?.Invoke();
        }

        /// The world line hierarchy (`look lineweight 0..1`, tech-artist slice 2b): writes HlLook.WorldLineWeight (the global
        /// _HlWorldLineWeight HlInkOutline reads), clamped 0..1; 0 is the even line of ink v2; DefaultLineWeight (1) since the slice 2b
        /// look review (tech-artist: "1 is better. Make it the default"). `look new` restores 1, `look old` 0.
        public static float LineWeight => Feel.HlLook.WorldLineWeightClamped;
        public const float DefaultLineWeight = 1f;

        /// Parses the `look kitwalls` word: warm or slate.
        public static void SetKitWalls(string word)
        {
            bool warm;
            switch ((word ?? "").ToLowerInvariant())
            {
                case "warm": warm = true; break;
                case "slate": warm = false; break;
                default: throw new ArgumentException("look kitwalls warm|slate");
            }
            if (KitWarm == warm) return;
            KitWarm = warm; Changed?.Invoke();
        }

        public static void SetLineWeight(string word)
        {
            if (!float.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) || float.IsNaN(v) || float.IsInfinity(v)) throw new ArgumentException("look lineweight <0..1>");
            Feel.HlLook.WorldLineWeight = v < 0f ? 0f : v > 1f ? 1f : v;
            Changed?.Invoke();
        }

        /// The clamp of each buildings tunable: facadefade 60..220 m, sodium 0..1.5, roofvariety 0..1, grime 0..2.
        public static float FacadeValue(string name, float v)
        {
            switch (Norm(name))
            {
                case "facadefade": return v < 60f ? 60f : v > 220f ? 220f : v;
                case "sodium": return v < 0f ? 0f : v > 1.5f ? 1.5f : v;
                case "roofvariety": return v < 0f ? 0f : v > 1f ? 1f : v;
                case "grime": return v < 0f ? 0f : v > 2f ? 2f : v;
                default: throw new ArgumentException("look facadefade|sodium|roofvariety|grime <number>");
            }
        }

        static string Norm(string s) => (s ?? "").ToLowerInvariant().Replace("-", "").Replace("_", "");

        public static string Describe()
        {
            var sb = new System.Text.StringBuilder("look");
            foreach (var n in Names)
            {
                sb.Append(' ').Append(n).Append(' ');
                if (n == "night") sb.Append(NightSwitch == NightMode.Fixed ? FixedBlend.ToString("0.##", CultureInfo.InvariantCulture) : NightSwitch.ToString().ToLowerInvariant());
                else if (n == "rain" && !RainSet) { var w = UnityEngine.Object.FindFirstObjectByType<Feel.HlWeather>(); sb.Append(w == null ? (Undercity ? "auto (op 2 and the Undercity at night)" : "auto (op 2 at night)") : w.RainShown ? "auto (on)" : "auto (off)"); }   // nothing typed: the district and the night decide (HlFogRules.RainShown); report what shows
                else sb.Append(Get(n) ? "on" : "off");
            }
            sb.Append(" heroes ").Append(Heroes ? "on" : "off");   // kept out of Names (the look-list tests pin it): listed by hand
            sb.Append(" smoke ").Append(Smoke ? "on" : "off");     // as heroes
            sb.Append(" ground ").Append(Ground ? "on" : "off");   // as heroes
            sb.Append(" undercity ").Append(Undercity ? "on" : "off");   // as heroes
            sb.Append(" uckit ").Append(UcKit ? "on" : "off");   // ASSET-102, as undercity
            sb.Append(" uchousing ").Append(UcHousing ? "on" : "off");   // Undercity pass B, as undercity
            sb.Append(" ucbldg ").Append(UcBldg ? "on" : "off");         // Undercity pass C, as undercity
            sb.Append(" fade ").Append(Fade ? "on" : "off");             // the occlusion fade, as undercity
            sb.Append(" ucfloor ").Append(UcFloor ? "on" : "off");   // V3 floor, as undercity
            sb.Append(" smog ").Append(Smog ? "on" : "off");         // the Foundry smog day, as undercity
            sb.Append(" uclanewires ").Append(UcLaneWires ? "on" : "off").Append(" crewpool ").Append(CrewPool ? "on" : "off").Append(" ucpodium ").Append(UcPodium ? "on" : "off")
              .Append(" ucsafered ").Append(UcSafeRed ? "on" : "off").Append(" covertone ").Append(CoverTone ? "on" : "off").Append(" ucwindim ").Append(UcWinDim ? "on" : "off");   // District 1 pass
            sb.Append(" ucholos ").Append(UcHolos ? "on" : "off").Append(" holocanon ").Append(HoloCanon ? "on" : "off").Append(" adpics ").Append(AdPics ? "on" : "off").Append(" admotion ").Append(AdMotion ? "on" : "off")
              .Append(" adpirate ").Append(AdPirate ? "on" : "off").Append(" adface ").Append(AdFace ? "on" : "off").Append(" washsrc ").Append(WashSrc ? "on" : "off").Append(" linenear ").Append(LineNear ? "on" : "off");   // holograms and ads pass
            sb.Append(" orbred ").Append(OrbRed ? "on" : "off").Append(" lensnear ").Append(LensNear ? "on" : "off").Append(" bosslift ").Append(BossLift ? "on" : "off").Append(" hudkeep ").Append(HudKeep ? "on" : "off")
              .Append(" holostreet ").Append(HoloStreet ? "on" : "off").Append(" holocap ").Append(HoloCap ? "on" : "off").Append(" adread ").Append(AdRead ? "on" : "off");   // polish round P3
            sb.Append(" statefleet ").Append(StateFleet);
            sb.Append(" celband ").Append(CelBand.ToString("0.##", CultureInfo.InvariantCulture))
              .Append(" celline ").Append(CelLine.ToString("0.#", CultureInfo.InvariantCulture))
              .Append(" celenemy ").Append(CelEnemyLine.ToString("0.#", CultureInfo.InvariantCulture));
            sb.Append(" facadefade ").Append(FacadeFade.ToString("0", CultureInfo.InvariantCulture))
              .Append(" sodium ").Append(Sodium.ToString("0.##", CultureInfo.InvariantCulture))
              .Append(" roofvariety ").Append(RoofVariety.ToString("0.##", CultureInfo.InvariantCulture))
              .Append(" grime ").Append(Grime.ToString("0.##", CultureInfo.InvariantCulture));
            sb.Append(" lineweight ").Append(LineWeight.ToString("0.##", CultureInfo.InvariantCulture));
            sb.Append(" kitwalls ").Append(KitWarm ? "warm" : "slate");
            sb.Append(" quality ").Append(LowQuality ? "low" : "high");
            sb.Append(" shader ").Append(Shader.ToString().ToLowerInvariant())
              .Append(" flatsteps ").Append(FlatSteps.ToString("0", CultureInfo.InvariantCulture))
              .Append(" flatshadow ").Append(FlatShadow.ToString("0.##", CultureInfo.InvariantCulture))
              .Append(" flatgrade ").Append(FlatGrade.ToString("0.##", CultureInfo.InvariantCulture));
            return sb.ToString();
        }
    }

    /// One entry of the shipped looks (Resources/Looks/shipped-looks.json; Sandbox plan 2026-12-09 slice 5, G4): its id, its Loc key (name), the
    /// ShaderLook and FlatKitStyle by enum name, and hidden (kept in the file for the Sandbox, left out of Settings). Plain fields for JsonUtility.
    [Serializable]
    public sealed class ShippedLook
    {
        public string id = "", name = "", look = "", style = "";
        public bool hidden;
    }

    /// The shipped looks file: the ordered entries and the default's id. The default is kr0's call (GDD-D276): it must be DefaultShader with
    /// DefaultStyle and shipped, or the whole file is refused and the code table stays. The Sandbox may add, hide and order; it never moves the default.
    [Serializable]
    public sealed class ShippedLooks
    {
        public int version = 1;
        public string note = "";
        public string defaultLook = "";
        public ShippedLook[] looks = new ShippedLook[0];
    }

    // The shipped looks as data (Sandbox slice 5). Load timing (QA 2026-12-09, a player build broke on a cross-file static initialiser): nothing here
    // has a static initialiser and nothing reads the file before the game runs. Menu is the code table until LoadShipped runs, from
    // BootShipped (RuntimeInitializeOnLoadMethod, BeforeSceneLoad) and from the screens that show the list (SettingsScreen.Build, the Sandbox Look tab).
    public static partial class LookProfile
    {
        /// The Resources path of the file (Resources.Load name) and its asset path (the Sandbox's Editor-only Save).
        public const string ShippedResource = "Looks/shipped-looks", ShippedAssetPath = "Assets/Hardlight/Resources/Looks/shipped-looks.json";
        static (ShaderLook Look, FlatKitStyle Style)[] shippedMenu;
        static string[] shippedKeys, shippedIds;
        static ShippedLooks shippedData;
        static bool shippedTried;
        /// Why the file was not used (empty when it was, or before LoadShipped).
        public static string ShippedProblem { get; private set; }
        /// True when Menu comes from the data file, false when it is the code table.
        public static bool ShippedFromFile => shippedMenu != null;

        /// Enter Play Mode Options with no domain reload keep every static: without this the first Play's list (or a Sandbox Apply) would stay on in the next
        /// one and a changed shipped-looks.json would not be read. SubsystemRegistration runs before BootShipped's BeforeSceneLoad.
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetShippedOnLoad() => ResetShipped();

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void BootShipped()
        {
            LoadShipped();
            // Required, not belt and braces: HlLook.Create may read the saved pick against the code table before this runs (a splash can build URP first),
            // so a look the list hides is put back to the default here (SetStyle and SetShader raise Changed for it).
            if (!InMenu(Shader, Style)) { SetStyle(DefaultStyle); SetShader(DefaultShader); }
        }

        /// Counts every change of the shipped list (UseShipped, a fall back to the code table, ResetShipped). A screen that built its dropdown from Menu
        /// (SettingsScreen) rebuilds it when this moves.
        public static int ShippedStamp { get; private set; }

        /// Reads Resources/Looks/shipped-looks.json once; Menu follows it. A missing or bad file logs a warning and keeps the code table. Runtime only:
        /// never call it from a static initialiser, a static constructor or a MonoBehaviour field initialiser or constructor.
        public static bool LoadShipped()
        {
            if (shippedTried) return shippedMenu != null;
            shippedTried = true;
            string json = null;
            try { var ta = UnityEngine.Resources.Load<UnityEngine.TextAsset>(ShippedResource); if (ta != null) json = ta.text; }
            catch (Exception e) { ShippedProblem = e.Message; }
            if (json == null)
            {
                UseCodeMenu(ShippedProblem ?? "no " + ShippedResource + ".json in Resources");
                UnityEngine.Debug.LogWarning("[Hardlight] Shipped looks: " + ShippedProblem + "; Settings shows the code table");
                return false;
            }
            if (UseShippedJson(json)) return true;
            UnityEngine.Debug.LogWarning("[Hardlight] Shipped looks: " + ShippedProblem + "; Settings shows the code table");
            return false;
        }

        /// Uses this text as the shipped list (the Sandbox after a Save, the tests). Bad text: the code table, ShippedProblem says why. Raises Changed once.
        public static bool UseShippedJson(string json)
        {
            shippedTried = true;
            if (!TryParseShipped(json, out var d, out var why)) { UseCodeMenu(why); Changed?.Invoke(); return false; }
            return UseShipped(d);
        }

        /// Uses a parsed list (the Sandbox's Apply). A list that fails ValidateShipped leaves the code table. Raises Changed once.
        public static bool UseShipped(ShippedLooks d)
        {
            shippedTried = true;
            if (!ValidateShipped(d, out var why)) { UseCodeMenu(why); Changed?.Invoke(); return false; }
            var menu = new List<(ShaderLook, FlatKitStyle)>(); var keys = new List<string>(); var ids = new List<string>();
            foreach (var e in d.looks)
            {
                if (e.hidden) continue;
                EntryPair(e, out var look, out var style);
                menu.Add((look, style)); keys.Add(e.name); ids.Add(e.id);
            }
            shippedMenu = menu.ToArray(); shippedKeys = keys.ToArray(); shippedIds = ids.ToArray();
            shippedData = CloneShipped(d); ShippedProblem = "";
            ShippedStamp++;
            if (!InMenu(Shader, Style)) { Style = DefaultStyle; Shader = DefaultShader; }   // the new list hides the look on: the default takes over (BootShipped does the same)
            Changed?.Invoke();
            return true;
        }

        static void UseCodeMenu(string why) { shippedMenu = null; shippedKeys = shippedIds = null; shippedData = null; ShippedProblem = why ?? ""; ShippedStamp++; }

        /// True when a built-in look profile (Standard, Bold comic, Noir rain) puts this look on, so the shipped list may not hide it: a profile pick
        /// must never put a look on that Settings does not list (reviewer 2026-12-09, must-fix 3).
        public static bool UsedByBuiltinProfile(ShaderLook look, FlatKitStyle style, out string profile)
        {
            profile = "";
            foreach (var b in Builtins)
                if (b.Look == look && (look != ShaderLook.FlatKit || b.Style == style)) { profile = b.Name; return true; }
            return false;
        }

        /// Back to before LoadShipped (tests): the code table, and the next LoadShipped reads the file again.
        public static void ResetShipped() { UseCodeMenu(null); shippedTried = false; ShippedProblem = null; }

        /// The whole list with its hidden entries, as a copy to edit (the Sandbox Ship list): the file's, or the code table's when there is none.
        public static ShippedLooks ShippedCopy() => shippedData != null ? CloneShipped(shippedData) : CodeShipped();

        /// The code table as a shipped list (today's file says exactly this).
        public static ShippedLooks CodeShipped()
        {
            var d = new ShippedLooks { looks = new ShippedLook[CodeMenu.Length] };
            for (int i = 0; i < CodeMenu.Length; i++)
            {
                d.looks[i] = new ShippedLook { id = CodeMenuIds[i], name = "set.look" + i, look = CodeMenu[i].Look.ToString(), style = CodeMenu[i].Style.ToString() };
                if (CodeMenu[i].Look == DefaultShader && (DefaultShader != ShaderLook.FlatKit || CodeMenu[i].Style == DefaultStyle)) d.defaultLook = CodeMenuIds[i];
            }
            return d;
        }

        /// The Sandbox Ship list's order buttons: moves entry i one place up (dir -1) or down (+1). False at an end or for a bad index.
        public static bool MoveShipped(ShippedLooks d, int i, int dir)
        {
            if (d?.looks == null || i < 0 || i >= d.looks.Length) return false;
            int j = i + (dir < 0 ? -1 : 1);
            if (j < 0 || j >= d.looks.Length) return false;
            (d.looks[i], d.looks[j]) = (d.looks[j], d.looks[i]);
            return true;
        }

        /// The Sandbox Ship checkbox: hides or ships entry i. The default can never be hidden (false): it is kr0's call (GDD-D276). Nor can a look
        /// a built-in look profile uses (UsedByBuiltinProfile).
        public static bool SetShippedHidden(ShippedLooks d, int i, bool hidden)
        {
            if (d?.looks == null || i < 0 || i >= d.looks.Length || d.looks[i] == null) return false;
            if (hidden && d.looks[i].id == d.defaultLook) return false;
            if (hidden && EntryPair(d.looks[i], out var look, out var style) && UsedByBuiltinProfile(look, style, out _)) return false;   // a built-in profile uses it
            d.looks[i].hidden = hidden;
            return true;
        }

        public static string ShippedToJson(ShippedLooks d, bool pretty = true) => UnityEngine.JsonUtility.ToJson(d ?? new ShippedLooks(), pretty);
        static ShippedLooks CloneShipped(ShippedLooks d) => UnityEngine.JsonUtility.FromJson<ShippedLooks>(UnityEngine.JsonUtility.ToJson(d));

        /// Reads the file's text; false (and why) for empty or broken text or a list ValidateShipped refuses.
        public static bool TryParseShipped(string json, out ShippedLooks d, out string why)
        {
            d = null; why = "";
            if (string.IsNullOrWhiteSpace(json)) { why = "empty file"; return false; }
            try { d = UnityEngine.JsonUtility.FromJson<ShippedLooks>(json); }
            catch (Exception e) { d = null; why = "not JSON: " + e.Message; return false; }
            if (!ValidateShipped(d, out why)) { d = null; return false; }
            return true;
        }

        /// The entry's look and style (the style counts only for Flat Kit; the other looks read CleanInk). False when a name is not a menu look or style.
        public static bool EntryPair(ShippedLook e, out ShaderLook look, out FlatKitStyle style)
        {
            look = DefaultShader; style = FlatKitStyle.CleanInk;
            if (e == null || !ParseName(e.look, out look) || Array.IndexOf(MenuLooks, look) < 0) { look = DefaultShader; return false; }
            if (look != ShaderLook.FlatKit) return string.IsNullOrEmpty(e.style) || ParseName(e.style, out FlatKitStyle any);
            if (!ParseName(e.style, out style)) { style = FlatKitStyle.CleanInk; return false; }
            return true;
        }

        /// An enum member by its name only (any case): a number ("6") or a flag list ("Flat, Ink") that Enum.TryParse would take is refused, as the node check does.
        public static bool ParseName<T>(string s, out T value) where T : struct
        {
            value = default;
            if (string.IsNullOrEmpty(s) || s.IndexOf(',') >= 0) return false;
            char c = s[0];
            if (char.IsDigit(c) || c == '-' || c == '+' || char.IsWhiteSpace(c)) return false;
            return Enum.TryParse(s, true, out value) && Enum.IsDefined(typeof(T), value);
        }

        /// The rules the file must keep (also tests/looks/shipped-looks-check.mjs): version 1, at least one entry, unique ids, a Loc key, a menu look and
        /// style each, no two shipped entries with the same look, and the default listed, shipped and equal to DefaultShader and DefaultStyle (GDD-D276).
        public static bool ValidateShipped(ShippedLooks d, out string why)
        {
            why = "";
            if (d == null) { why = "no list"; return false; }
            if (d.version != 1) { why = "version " + d.version + " (this build reads 1)"; return false; }
            if (d.looks == null || d.looks.Length == 0) { why = "no looks"; return false; }
            var seen = new HashSet<string>(); var pairs = new HashSet<(ShaderLook, FlatKitStyle)>();
            ShippedLook def = null;
            foreach (var e in d.looks)
            {
                if (e == null || string.IsNullOrEmpty(e.id)) { why = "an entry without an id"; return false; }
                if (!seen.Add(e.id)) { why = "id " + e.id + " twice"; return false; }
                if (string.IsNullOrEmpty(e.name)) { why = e.id + " has no Loc name"; return false; }
                if (!EntryPair(e, out var look, out var style)) { why = e.id + ": look " + e.look + " style " + e.style + " is not a menu look"; return false; }
                if (!e.hidden && !pairs.Add((look, style))) { why = e.id + " ships a look another entry already ships"; return false; }
                if (e.hidden && UsedByBuiltinProfile(look, style, out var prof)) { why = e.id + " is hidden but the profile " + prof + " uses it"; return false; }
                if (e.id == d.defaultLook) def = e;
            }
            if (def == null) { why = "the default " + d.defaultLook + " is not in the list"; return false; }
            if (def.hidden) { why = "the default " + def.id + " is hidden"; return false; }
            EntryPair(def, out var dl, out var ds);
            if (dl != DefaultShader || (dl == ShaderLook.FlatKit && ds != DefaultStyle)) { why = "the default " + def.id + " is not the game's default look (kr0's call, GDD-D276)"; return false; }
            return true;
        }
    }
}
