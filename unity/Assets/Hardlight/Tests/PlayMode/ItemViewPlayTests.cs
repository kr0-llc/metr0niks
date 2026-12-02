using System.Collections;
using System.IO;
using Hardlight.InkKit;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // The Pack A items on the mech in the real scene (kr0's board marks, 2026-11-02): the item sits on the slot it belongs to, the
    // cutter's cell and flame follow the beam, the mortar turret turns to the aim all the way round, the Nanite hands work while it repairs.
    // With a folder named in <temp>/hl-item-capture.txt, each test also writes its capture there (items2-{plasma,winch,rail,mortar,nanite}.png).
    public class ItemViewPlayTests
    {
        HlRunner run; HlGame game; Breaker rig;

        IEnumerator Load(string part)
        {
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));   // never kr0's save
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            yield return null; yield return null;
            run = Object.FindFirstObjectByType<HlRunner>(); game = HlGame.Instance;
            Assert.NotNull(game, "the scene runs the loop");
            game.NewCampaign();
            var p = Parts.Get(part);
            game.Campaign.Save.Owned.Add(new OwnedPart { Id = part }); game.Campaign.Save.Fitted[(int)p.Slot] = part;
            game.ShowGarage(); game.DropIn();
            yield return null;
            run.Raid.WavesOn = false; run.Raid.Enemies.Clear(); run.Raid.Queue.Clear(); run.Paused = true; run.CameraFree = true;
            rig = run.Actors.Mechs[0].Breaker;
            Aim(); run.StepTicks(40);
            for (int i = 0; i < 20; i++) yield return null;
        }

        [TearDown] public void After() { HlGame.SaveDirOverride = null; if (run != null) run.ScriptedInput = null; }

        PilotInput Input(byte buttons = 0, float yawOffset = 0f)
        {
            var m = run.Raid.Mechs[0]; float a = Mathf.PI / 2 + yawOffset;   // east by default
            return PilotInput.Make(0, 0, m.X + Mathf.Sin(a) * 40f, m.Y + HlTune.EyeHeight, m.Z + Mathf.Cos(a) * 40f, buttons);
        }
        void Aim(byte buttons = 0, float yawOffset = 0f) { run.ScriptedInput = Input(buttons, yawOffset); }

        // The camera in the torso's own frame, in the rig's units (the Breaker is 3.7 tall, scaled to the mech).
        void Look(Vector3 from, Vector3 at, float fov = 38f)
        {
            var t = rig.TorsoYaw; var cam = run.Cam;
            cam.transform.position = t.TransformPoint(from); cam.transform.rotation = Quaternion.LookRotation(t.TransformPoint(at) - cam.transform.position, Vector3.up);
            cam.fieldOfView = fov;
        }

        IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();
            var marker = Path.Combine(Path.GetTempPath(), "hl-item-capture.txt");   // the folder to write to, when a verifier wants the pictures
            if (!File.Exists(marker)) yield break;
            var dir = File.ReadAllText(marker).Trim();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        static bool Shown(Transform t) => t != null && t.gameObject.activeInHierarchy;

        [UnityTest]
        public IEnumerator Plasma_SitsOnTheHeavyArm_TheCellDrainsAndTheFlameBurnsWhileHeld()
        {
            yield return Load("plasma");
            var r = rig.GetComponent<ItemRig>(); Assert.NotNull(r, "the cutter has a rig");
            Assert.IsFalse(rig.Lance.GetChild(0).gameObject.activeSelf, "it replaces the pile-bunker's lance");
            Assert.IsTrue(rig.Barrels.GetChild(0).gameObject.activeSelf, "the Arm-R minigun keeps its barrels");
            var foreR = Deep(rig.transform, "ForearmR"); Assert.NotNull(foreR, "the heavy forearm exists");
            Assert.IsTrue(r.CellFill.IsChildOf(foreR), "the cell is on the heavy arm");   // r5/r6: the forearm rides the kept arm (TripoRig item anchors)
            Assert.AreEqual(1f, r.CellFill.localScale.z, 0.02f, "a full cell");
            Assert.IsFalse(Shown(r.Flame), "no flame until it is held");
            Aim(PilotInput.Heavy); run.StepTicks(120);   // 2 s of beam
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(Shown(r.Flame), "the flame burns while held");
            Assert.That(r.CellFill.localScale.z, Is.InRange(0.3f, 0.7f), "half the cell is gone after 2 s of 4");
            Look(new Vector3(5.2f, 1.4f, 8.5f), new Vector3(0.6f, -0.1f, 1.2f));
            yield return Capture("items2-plasma");
            Aim(); run.StepTicks(30);
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(Shown(r.Flame), "the flame goes out on release");
            Aim(PilotInput.Heavy); run.StepTicks(280);   // dry: locked out (4 s of beam, then 2.7 s of refill before it can burn again)
            yield return Frames(12);
            Assert.IsTrue(run.Raid.Mechs[0].BeamLock); Assert.IsFalse(Shown(r.Flame));
            Assert.Less(r.CellFill.localScale.z, 0.9f, "the cell refills while it is locked out");
        }

        [UnityTest]
        public IEnumerator Winch_ReplacesThePileBunkerOnTheHeavyArm_AndTheMinigunStays()
        {
            yield return Load("winch");
            Assert.IsFalse(rig.Lance.GetChild(0).gameObject.activeSelf, "the old lance is gone");
            Assert.IsTrue(rig.Barrels.GetChild(0).gameObject.activeSelf, "the Arm-R minigun keeps its barrels");
            int onLance = 0; foreach (Transform c in rig.Lance) if (c.gameObject.activeSelf) onLance++;
            Assert.Greater(onLance, 0, "the hook boom rides the lance's slide");
            Look(new Vector3(5.2f, 1.4f, 8.5f), new Vector3(0.6f, -0.1f, 1.2f));
            yield return Capture("items2-winch");
        }

        // GDD-D168 (the mag-winch reel): the launch latches a drone and the cable is drawn from the arm for as long as the latch holds; a
        // pulse plays its voice; after WinchRelease the held cable is gone (PolishFx animates it letting go).
        [UnityTest]
        public IEnumerator Winch_DrawsItsCableWhileLatched_AndItIsGoneAfterTheRelease()
        {
            yield return Load("winch");
            var feel = Object.FindFirstObjectByType<Hardlight.Runtime.Feel.HlFeel>(); Assert.NotNull(feel, "the feel layer runs");
            var raid = run.Raid; var m = raid.Mechs[0];
            Raid.Muzzle(m, out float tx, out float ty, out float tz, raid.Move);
            var dir = new Vector3(m.AimX - tx, m.AimY - ty, m.AimZ - tz).normalized;
            var at = new Vector3(tx, ty, tz) + dir * 20f;   // a drone 20 m out on the launch line, frozen so it waits there
            raid.Enemies.Add(new Enemy { Id = ++raid.EnemyIds, Kind = EnemyKind.Drone, X = at.x, Y = at.y, Z = at.z, Hp = 1000, MaxHp = 1000, R = HlTune.DroneRadius, H = 2, Cd = 999, Stag = 999f });
            m.Atb = RulesProfile.Default.AtbFill;
            Aim(PilotInput.Heavy); run.StepTicks(60); Aim(); run.StepTicks(1);   // a 1.0 s hold: the ring's Perfect
            Assert.AreNotEqual(0, m.WinchOn, "the launch latched");
            yield return Frames(6);
            Assert.IsTrue(feel.Items.CableShown(0), "the cable is drawn while latched");
            int plays = feel.Items.WinchPlays;
            Aim(PilotInput.Heavy); run.StepTicks(1); Aim(); run.StepTicks(1);     // one click: a reel pulse
            yield return Frames(3);
            Assert.Greater(feel.Items.WinchPlays, plays, "the clutch and the pulse play their voices");
            Assert.IsTrue(feel.Items.CableShown(0) || m.WinchOn == 0, "still drawn while the latch holds");
            run.StepTicks(240);                                                   // past the 3 s latch
            Assert.AreEqual(0, m.WinchOn, "the cable let go");
            yield return Frames(3);
            Assert.IsFalse(feel.Items.CableShown(0), "the held cable is gone after WinchRelease");
            Assert.AreEqual(0, feel.Items.CablesShown);
        }

        [UnityTest]
        public IEnumerator Rail_ReplacesTheMinigunOnTheLightArm_AndThePileBunkerStays()
        {
            yield return Load("rail");
            Assert.IsFalse(rig.Barrels.GetChild(0).gameObject.activeSelf, "the rotary barrels are replaced");
            Assert.IsTrue(rig.Lance.GetChild(0).gameObject.activeSelf, "the Arm-L pile-bunker keeps its lance");
            Look(new Vector3(-5.2f, 1.4f, 8.5f), new Vector3(-0.6f, -0.1f, 1.4f));
            yield return Capture("items2-rail");
        }

        [UnityTest]
        public IEnumerator Mortar_TurretTurnsToTheAimAllTheWayRound_AboveTheShoulder()
        {
            yield return Load("mortar");
            var r = rig.GetComponent<ItemRig>(); Assert.NotNull(r.TurretYaw);
            var body = rig.TorsoPitch.Find("ItemShoulder") ?? rig.TorsoPitch.Find("Body");   // r5/r6: seated on the light-gun pauldron
            Assert.IsTrue(r.TurretYaw.IsChildOf(body));
            Assert.Greater(body.InverseTransformPoint(r.TurretYaw.position).y, 1.1f, "it sits above the shoulder, off the cockpit");
            foreach (float off in new[] { 0f, Mathf.PI, -Mathf.PI / 2 })
            {
                Aim(0, off);   // the cursor moves; the turret follows without the sim stepping
                yield return new WaitForSeconds(0.9f); if (rig == null) Assert.Fail($"the rig vanished: phase {game.Phase}, raid {run.Raid.State}");
                var m = run.Raid.Mechs[0];
                float want = Mathf.Atan2(m.AimX - m.X, m.AimZ - m.Z) * Mathf.Rad2Deg;
                Assert.AreEqual(0f, Mathf.DeltaAngle(r.TurretYaw.eulerAngles.y, want), 2f, $"the turret points at the cursor {off} rad round");
            }
            Aim(0, 0); run.StepTicks(30); yield return new WaitForSeconds(0.9f);
            Look(new Vector3(-6.4f, 3.3f, 4.2f), new Vector3(-0.8f, 1.4f, 0f));
            yield return Capture("items2-mortar");
        }

        [UnityTest]
        public IEnumerator Nanite_HandsSwayAtIdle_AndWorkTheFieldWhileItRepairs()
        {
            yield return Load("nanite");
            var r = rig.GetComponent<ItemRig>(); Assert.NotNull(r.Field);
            var m = run.Raid.Mechs[0];
            var chest = rig.TorsoPitch.Find("ItemChest") ?? rig.TorsoPitch.Find("Body");   // r5/r6: on the torso's front
            Assert.IsTrue(r.Field.IsChildOf(chest), "the window is on the chest");
            Assert.That(Mathf.Abs(chest.InverseTransformPoint(r.Field.position).x), Is.LessThan(0.05f), "in the middle");
            Look(new Vector3(0.5f, 0.2f, 5.0f), new Vector3(0f, -0.1f, 0.8f), 30f);
            yield return Frames(10);
            float idleA = r.HandBase[0].localEulerAngles.z; yield return Frames(20); float idleB = r.HandBase[0].localEulerAngles.z;
            Assert.AreNotEqual(idleA, idleB, "the hands sway at idle");
            m.Armor = m.MaxArmor * 0.5f; m.UnhitT = 0;
            Aim(); run.StepTicks(230);   // 3 s unhit, then repairing
            Assert.Greater(m.Armor, m.MaxArmor * 0.5f, "it is repairing");
            yield return new WaitForSeconds(0.8f);
            Look(new Vector3(0.5f, 0.2f, 5.0f), new Vector3(0f, -0.1f, 0.8f), 30f);
            var fieldMat = r.FieldMat; Assert.NotNull(fieldMat);
            float glowWork = fieldMat.GetColor("_EmissionColor").g;
            yield return Capture("items2-nanite");
            // ItemRig: glow = 1.1 + 1.8 work + 0.3 sin(t 2.2), so full work swings 2.6 to 3.2 with the wall clock and idle never passes 1.4: test the gap, not the phase
            Assert.Greater(glowWork, 2.5f, "the field burns brighter while it works");
        }

        static Transform Deep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var f = Deep(c, name); if (f != null) return f; }
            return null;
        }
    }
}
