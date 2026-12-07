using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.Feel
{
    // The vault feel pass after kr0's playtest (2026-11-22: "i'm not sure what is the point of opening vault. i didn't get any feedback. the
    // krew didn't call them out. it wasn't obvious i needed to use netsight."). Views only (TDD-D16): it polls Raid.Vaults, Raid.Cameras and
    // the breach counters, and speaks through the Krew card's queue; the sim never waits on it.
    //   the Krew     at every alert: VaultNearby when the first shut vault comes within 60 m (once a raid; at First Light only from
    //                wave 1's clear, when the nudge says it whatever the distance, so the mission still teaches in order), VaultCameras when the pilot stands within 30 m of a standing camera over a shut door (once a
    //                vault), VaultCracked on a breach, VaultSealed at the activation with a vault still shut. A line speaks only on a free card
    //                (nothing showing, nothing waiting: never over a more important beat) and never while a wave is dropping; a breach line
    //                that cannot speak in 4 s, or a seal line in 10 s, is dropped (stale)
    //   the key      the first call-out of a session: "TAB · NETSIGHT SHOWS THE VAULT" (the bound key) in the call slot, 4 s
    //   the marker   once the Krew has called a vault out: an amber diamond with "VAULT n M" over the nearest shut vault, at the screen's
    //                keep-in edge with an arrow when off screen, fading out inside 15 m, at 30% under a vault card; gone on a breach or the seal (a later call-out
    //                brings it back), and under Netsight
    //   the payoff   the breach: "+N CUBES" pops off the door (64 pt, rises 70 px over 1.6 s), the banner "VAULT CRACKED · +N CUBES + REPAIR POD
    //                · BANK THEM AT EXTRACT" (OVERCLOCK POD; + CRATE) at y +200, the squad card under it at y +132; for the breacher, the lens pulls back 2.5 m
    //                and lifts 1.5 m in 0.3 s, holds 0.4 s, settles in 0.6 s (half under reduced effects; no shake added)

    /// Which vault line the Krew says this frame, and when the marker and the key prompt are owed. Pure logic: the EditMode tests drive it.
    public sealed class VaultBeats
    {
        public const float NearbyR = 60f, WatchR = 30f, CrackedWait = 4f, SealedWait = 10f;
        static int Ticks(float s) => Mathf.RoundToInt(s * FixedClock.Hz);

        static bool tabSession;
        /// The key prompt has shown this session (it teaches once, not every raid).
        public static bool TabShownThisSession => tabSession;
        /// Tests (and a fresh boot) start a new session.
        public static void ResetSession() => tabSession = false;

        bool nearbySaid, nearbyForced, sealedSeen;

        /// kr0 report fa251ad2 (2026-12-07): Dz33's vault-camera line is onboarding, "don't have to tell the player every time": said the first
        /// time on this device only (the tips' seen set, so "Reset tips" brings it back). Tests swap in their own memory.
        public const string CamerasSeenId = "krew-vaultcameras";
        public System.Func<string, bool> SeenOnDevice = Hardlight.Runtime.TipSettings.Seen;
        public System.Action<string> MarkOnDevice = Hardlight.Runtime.TipSettings.MarkSeen;
        bool[] camSaid = new bool[0];
        int crackedAt = -1, sealedAt = -1;

        public bool NearbySaid => nearbySaid;
        /// The street marker is on: a vault was called out, and no breach or seal has come since.
        public bool MarkerOn { get; private set; }
        public int CallOuts { get; private set; }
        /// First Light (alert 1) teaches in order: no vault call-out until the wave-1 nudge (Force), a breach or a rejoin opens it.
        public bool WaitForNudge;
        /// The key prompt is owed (the first call-out of the session); TakeTab hands it over once.
        public bool TabDue { get; private set; }

        public void Clear(Raid raid)
        {
            nearbySaid = nearbyForced = sealedSeen = WaitForNudge = false; crackedAt = sealedAt = -1; MarkerOn = false; CallOuts = 0; TabDue = false;
            camSaid = new bool[raid != null ? raid.Vaults.Count : 0];
        }

        /// A rejoin's fast-forward: a breach or a seal that happened unseen is not said late.
        public void Skip(Raid raid)
        {
            crackedAt = -1; sealedAt = -1; WaitForNudge = false;
            if (raid != null && raid.VaultsSealed) { sealedSeen = true; MarkerOn = false; }
        }

        /// First Light's nudge (wave 1's clear): VaultNearby is due whatever the distance.
        public void Force() { WaitForNudge = false; if (!nearbySaid) nearbyForced = true; }

        /// A breach seen at sim tick `tick`: its line is due, the marker goes.
        public void OnBreach(int tick) { crackedAt = tick; MarkerOn = false; WaitForNudge = false; }

        public bool TakeTab() { bool t = TabDue; TabDue = false; return t; }

        /// A wave is landing: units still in the live queue, or a wave unit on its way down. A squad or patrol drop does not count.
        public static bool Dropping(Raid r)
        {
            if (r == null) return false;
            if (r.Queue.Count > 0) return true;
            var es = r.Enemies;
            for (int i = 0; i < es.Count; i++) if (es[i].Dropping && Raid.isWaveUnit(es[i])) return true;
            return false;
        }

        /// The beat to say this frame (None: nothing, or not now). free: the Krew card shows nothing and has nothing waiting. vaultLine: the
        /// card shows only a vault line, which the breach and the seal may follow (the queue cuts it after its MinShow), never another beat.
        public CommsBeat Step(Raid raid, Mech m, bool free, bool vaultLine = false)
        {
            if (raid == null) return CommsBeat.None;
            if (camSaid.Length != raid.Vaults.Count) System.Array.Resize(ref camSaid, raid.Vaults.Count);
            int tick = raid.Tick;
            if (raid.VaultsSealed && !sealedSeen)
            {
                sealedSeen = true; MarkerOn = false; nearbyForced = false;
                if (NetsightVaults.Left(raid) > 0) sealedAt = tick;
            }
            if (crackedAt >= 0 && tick - crackedAt > Ticks(CrackedWait)) crackedAt = -1;
            if (sealedAt >= 0 && tick - sealedAt > Ticks(SealedWait)) sealedAt = -1;
            if (m == null || m.Dead || raid.State != RaidState.Playing || Dropping(raid)) return CommsBeat.None;
            if (free || vaultLine)
            {
                if (crackedAt >= 0) { crackedAt = -1; return CommsBeat.VaultCracked; }
                if (sealedAt >= 0) { sealedAt = -1; return CommsBeat.VaultSealed; }
            }
            if (!free) return CommsBeat.None;
            if (sealedSeen || WaitForNudge) return CommsBeat.None;
            if (!nearbySaid && (nearbyForced || NearShut(raid, m))) { nearbySaid = true; nearbyForced = false; CallOut(); return CommsBeat.VaultNearby; }
            int w = nearbySaid ? Watched(raid, m) : -1;                              // the vault is named before its cameras
            if (w >= 0)
            {
                camSaid[w] = true;
                if (SeenOnDevice(CamerasSeenId)) return CommsBeat.None;            // kr0 report fa251ad2: onboarding, said once on this device
                MarkOnDevice(CamerasSeenId); CallOut(); return CommsBeat.VaultCameras;
            }
            return CommsBeat.None;
        }

        void CallOut()
        {
            MarkerOn = true; CallOuts++;
            if (!tabSession) { tabSession = true; TabDue = true; }
        }

        /// A shut vault within NearbyR of the mech in plan.
        public static bool NearShut(Raid raid, Mech m)
        {
            var vs = raid.Vaults;
            for (int i = 0; i < vs.Count; i++)
            {
                if (vs[i].Cracked) continue;
                float dx = vs[i].X - m.X, dz = vs[i].Z - m.Z;
                if (dx * dx + dz * dz <= NearbyR * NearbyR) return true;
            }
            return false;
        }

        /// A shut vault not yet called for its cameras with a standing camera within WatchR of the mech in plan; -1 none.
        int Watched(Raid raid, Mech m)
        {
            var vs = raid.Vaults; var cs = raid.Cameras;
            for (int i = 0; i < vs.Count; i++)
            {
                if (vs[i].Cracked || camSaid[i]) continue;
                var cams = vs[i].Cams;
                for (int k = 0; k < cams.Length; k++)
                {
                    int ci = cams[k]; if (ci < 0 || ci >= cs.Count || cs[ci].Broken) continue;
                    float dx = cs[ci].X - m.X, dz = cs[ci].Z - m.Z;
                    if (dx * dx + dz * dz <= WatchR * WatchR) return i;
                }
            }
            return -1;
        }
    }

    public sealed partial class VaultFx
    {
        readonly VaultBeats beats = new VaultBeats();
        public VaultBeats Beats => beats;
        bool tabPending;
        // the breach counter over the door, the street marker, the breacher's lens beat
        Text counter; Vector3 counterAt; float counterAge = -1f;
        RectTransform marker, markerArrow, markerChip; Image markerIcon; Text markerLabel; CanvasGroup markerGroup; int markerMetres = -1;
        float beatAge = -1f, beatGain = 1f, beatBack, beatLift;

        public string CounterShown => counter != null && counter.gameObject.activeSelf ? counter.text : null;
        public string MarkerShown => marker != null && marker.gameObject.activeSelf ? markerLabel.text : null;

        /// The Krew's vault lines, the key prompt and the marker (called each frame from Update).
        void SayBeats(Raid raid, Mech m, float dt)
        {
            var comms = runner.Hud != null ? runner.Hud.Comms : null;
            bool free = comms == null || comms.Queue.Free;
            bool vaultLine = comms != null && comms.Queue.Waiting == CommsBeat.None && IsVaultLine(comms.Queue.Current);
            var b = beats.Step(raid, m, free, vaultLine);
            if (b != CommsBeat.None)
            {
                bool huntVault = b == CommsBeat.VaultNearby && raid.FlOn && raid.FlPhase == FlPhase.Hunt;   // the hunt's own words: check the vault
                bool spoke = !huntVault && comms != null && comms.Queue.Lines(b) != null;
                if (spoke) comms.Queue.Push(b, FeelSettings.Reduced);
                else if (b == CommsBeat.VaultNearby) { Call(huntVault ? VaultFeel.HuntVaultText : VaultFeel.NudgeText(!UplinkStageFeel.WaveFree(raid)), Ui.Krew.Cyan, VaultFeel.NudgeLife); UiSfx.Play(Sfx.TipChime, 0.35f, 1f); }
                if (b == CommsBeat.VaultNearby) { NudgesShown++; nudge.Said(); }
            }
            beats.TakeTab();   // kr0 report 082e1a91 (2026-12-07): no "TAB · NETSIGHT SHOWS THE VAULT" card; Dz33's line or the nudge card says Netsight
            if (tabPending && callAge < 0f)
            {
                tabPending = false;
                Call(VaultFeel.TabPrompt(KeyMap.KeyLabel(KeyMap.Current.Get(Act.Netsight)).ToUpperInvariant()), Amber, VaultFeel.TabLife);
                UiSfx.Play(Sfx.TipChime, 0.35f, 1.1f);
            }
        }

        public static bool IsVaultLine(CommsBeat b) => b == CommsBeat.VaultNearby || b == CommsBeat.VaultCameras || b == CommsBeat.VaultCracked || b == CommsBeat.VaultSealed;

        /// The breach's payoff on screen: the counter off the door and the banner; the lens beat for its pilot.
        void Payoff(Vault v, Vector3 at, bool mine)
        {
            beats.OnBreach(seen != null ? seen.Tick : 0);
            Call(VaultFeel.Banner(v.Cubes, v.Pod ? v.PodType : (PodType?)null, v.Crate), HlUi.Ink0, VaultFeel.BannerLife, Amber);
            BuildHud();
            if (counter == null)
            {
                counter = HlUi.Label(canvas.transform, "", VaultFeel.CounterFont, Amber, Vector2.zero, new Vector2(520, 90), TextAnchor.MiddleCenter, true, 4f);
                counter.horizontalOverflow = HorizontalWrapMode.Overflow;
                var rt = counter.rectTransform; rt.anchorMin = rt.anchorMax = Vector2.zero;
            }
            counter.text = VaultFeel.CubesText(v.Cubes); counterAt = at + Vector3.up * 2f; counterAge = -VaultFeel.CounterDelay;
            counter.gameObject.SetActive(false);
            UiSfx.Play(Sfx.Scrap, 0.55f, 0.8f);
            if (mine) { beatAge = 0f; beatGain = VaultFeel.BeatScale(FeelSettings.Reduced); }
        }

        void TickPayoff(float dt, Raid raid, Mech m)
        {
            var cam = runner != null ? runner.Cam : null;
            bool mapOpen = runner != null && runner.Net != null && runner.Net.Open;
            if (counterAge > -1f && counter != null)   // -1 is off; from -CounterDelay it waits its stagger (GF-8)
            {
                counterAge += dt;
                if (counterAge < 0f) { }
                else if (counterAge >= VaultFeel.CounterLife || cam == null) { counterAge = -1f; counter.gameObject.SetActive(false); }
                else
                {
                    var sp = cam.WorldToScreenPoint(counterAt);
                    bool on = sp.z > 0f && !mapOpen;
                    if (counter.gameObject.activeSelf != on) counter.gameObject.SetActive(on);
                    if (on)
                    {
                        float sc = Mathf.Max(0.01f, canvas.scaleFactor), k = counterAge / VaultFeel.CounterLife;
                        var size = canvasRt.rect.size;   // the door is often under the mech's shoulder at the hold: the counter stays in the open view
                        var at = new Vector2(Mathf.Clamp(sp.x / sc, VaultFeel.CounterEdge, size.x - VaultFeel.CounterEdge), Mathf.Clamp(sp.y / sc, VaultFeel.CounterFloor, size.y - VaultFeel.CounterEdge - 200f));
                        counter.rectTransform.anchoredPosition = at + Vector2.up * (VaultFeel.CounterRise * Mathf.SmoothStep(0f, 1f, k));
                        counter.rectTransform.localScale = Vector3.one * VaultFeel.CounterScale(counterAge, FeelSettings.Reduced);
                        var c = Amber; c.a = 1f - Mathf.SmoothStep(0.65f, 1f, k); counter.color = c;
                    }
                }
            }
            LensBeat(dt);
            var hud = runner != null ? runner.Hud : null;
            bool street = (hud == null || hud.StreetShown) && !mapOpen && (runner == null || runner.Game == null || runner.Game.Phase == Phase.Raid);
            Marker(raid, m, cam, street && beats.MarkerOn && raid != null && !raid.VaultsSealed);
        }

        // The breacher's lens: pulls back and lifts, holds, settles. A delta on ChaseCamera's Distance and Height, taken off again after.
        void LensBeat(float dt)
        {
            var chase = runner != null ? runner.Chase : null;
            if (chase == null) return;
            float s = 0f;
            if (beatAge >= 0f) { beatAge += dt; s = VaultFeel.Beat(beatAge) * beatGain; if (beatAge > VaultFeel.BeatOut + VaultFeel.BeatHold + VaultFeel.BeatBackTime) beatAge = -1f; }
            float back = VaultFeel.BeatBack * s, lift = VaultFeel.BeatLift * s;
            chase.Distance += back - beatBack; chase.Height += lift - beatLift;
            beatBack = back; beatLift = lift;
        }

        void UnBeat()
        {
            var chase = runner != null ? runner.Chase : null;
            if (chase != null) { chase.Distance -= beatBack; chase.Height -= beatLift; }
            beatBack = beatLift = 0f; beatAge = -1f;
        }

        // The keep-in box, as the relay markers' (clear of the vitals, the Uplink strip and the cast bar).
        const float EdgeX = 110f, EdgeBottom = 200f, EdgeTop = VaultFeel.MarkerTop;   // the top kept under the call slot (GF-2)

        void Marker(Raid raid, Mech m, Camera cam, bool on)
        {
            int vi = on && m != null && cam != null ? VaultFeel.Nearest(raid, m.X, m.Z) : -1;
            float d = vi >= 0 ? Plan(m.X, m.Z, raid.Vaults[vi].X, raid.Vaults[vi].Z) : 0f;
            float a = vi >= 0 ? VaultFeel.MarkerAlpha(d) : 0f;
            if (a <= 0.01f) { if (marker != null && marker.gameObject.activeSelf) marker.gameObject.SetActive(false); return; }
            BuildHud();
            if (marker == null) MakeMarker();
            if (!marker.gameObject.activeSelf) marker.gameObject.SetActive(true);
            int metres = Mathf.RoundToInt(d);
            if (metres != markerMetres) { markerMetres = metres; markerLabel.text = VaultFeel.MarkerText(metres); }
            var v = raid.Vaults[vi];
            var size = canvasRt.rect.size; float sc = Mathf.Max(0.01f, canvas.scaleFactor);
            var sp = cam.WorldToScreenPoint(new Vector3(v.X, v.DoorY + 5f, v.Z));
            var p = new Vector2(sp.x, sp.y) / sc;
            if (sp.z < 0f) p = size - p;
            bool inside = sp.z > 0f && p.x >= EdgeX && p.x <= size.x - EdgeX && p.y >= EdgeBottom && p.y <= size.y - EdgeTop;
            if (inside)
            {
                marker.anchoredPosition = p;
                if (markerArrow.gameObject.activeSelf) markerArrow.gameObject.SetActive(false);
                DimMarker(a);
                return;
            }
            var c = size * 0.5f; var dir = p - c;
            if (dir.sqrMagnitude < 1e-4f) dir = Vector2.up;
            float hx = c.x - EdgeX, yLo = EdgeBottom - c.y, yHi = c.y - EdgeTop, s = float.MaxValue;
            if (dir.x > 0) s = Mathf.Min(s, hx / dir.x); else if (dir.x < 0) s = Mathf.Min(s, -hx / dir.x);
            if (dir.y > 0) s = Mathf.Min(s, yHi / dir.y); else if (dir.y < 0) s = Mathf.Min(s, yLo / dir.y);
            marker.anchoredPosition = c + dir * Mathf.Min(1f, s);
            if (!markerArrow.gameObject.activeSelf) markerArrow.gameObject.SetActive(true);
            markerArrow.anchoredPosition = dir.normalized * 40f;
            markerArrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f);   // the Down sprite points along -y
            DimMarker(a);
        }

        // Under a vault card (the key prompt, the banner, the squad) the marker drops to UnderCardAlpha, so the card's words stay readable.
        void DimMarker(float a)
        {
            bool under = false;
            if (CallShown != null || SquadShown != null)
            {
                var icon = ScreenRect(markerIcon.rectTransform); var chip = ScreenRect(markerChip);
                if (CallShown != null) { var c = ScreenRect(call); under = c.Overlaps(icon) || c.Overlaps(chip); }
                if (!under && SquadShown != null) { var q = ScreenRect(squad); under = q.Overlaps(icon) || q.Overlaps(chip); }
            }
            markerGroup.alpha = under ? a * VaultFeel.UnderCardAlpha : a;
        }

        void MakeMarker()
        {
            var go = new GameObject("VaultMarker", typeof(RectTransform), typeof(CanvasGroup)); go.transform.SetParent(canvas.transform, false);
            marker = (RectTransform)go.transform; marker.anchorMin = marker.anchorMax = Vector2.zero; marker.sizeDelta = Vector2.zero;
            markerGroup = go.GetComponent<CanvasGroup>(); markerGroup.blocksRaycasts = false; markerGroup.interactable = false;
            markerIcon = HlUi.Img(marker, "Diamond", FlagView.DiamondSprite(), Amber, Vector2.zero, new Vector2(44, 44), new Vector2(0.5f, 0.5f));
            markerIcon.gameObject.AddComponent<Outline>().effectColor = HlUi.Ink0;
            var arrow = HlUi.Img(marker, "Arrow", HlUi.Down, Amber, Vector2.zero, new Vector2(34, 26), new Vector2(0.5f, 0.5f));
            arrow.gameObject.AddComponent<Outline>().effectColor = HlUi.Ink0;
            markerArrow = arrow.rectTransform;
            var chip = HlUi.Img(marker, "Chip", HlUi.Panel, new Color(HlUi.Ink0.r, HlUi.Ink0.g, HlUi.Ink0.b, 0.85f), new Vector2(0, -42), new Vector2(150, 34), new Vector2(0.5f, 0.5f));
            markerChip = chip.rectTransform;
            markerLabel = HlUi.Label(chip.rectTransform, "", 24, Amber, Vector2.zero, new Vector2(146, 30), TextAnchor.MiddleCenter, true, 0f);
            markerLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            arrow.gameObject.SetActive(false); go.SetActive(false);
        }
    }
}
