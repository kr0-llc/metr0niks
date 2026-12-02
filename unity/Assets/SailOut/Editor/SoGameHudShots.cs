// SailOut: captures every Game HUD state (U-3) into /tmp/claude-1000/gamehud/ by driving the Uplink scene in Play with test seams.
// Menu: Metr0niks/SailOut/Capture Game HUD. Status() reads the log. Needs the shared Editor free (flock /tmp/claude-1000/so-editor.lock).
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace SailOut.EditorTools
{
    [InitializeOnLoad]
    public static class SoGameHudShots
    {
        const string Dir = "/tmp/claude-1000/gamehud/", Log = "/tmp/claude-1000/gamehud/log.txt", On = "SoGameHudShots.On";
        static IEnumerator run; static object wait; static float waitUntil; static Func<bool> pred; static float predTimeout;

        static SoGameHudShots() { EditorApplication.update -= Tick; EditorApplication.update += Tick; }

        [MenuItem("Metr0niks/SailOut/Capture Game HUD")]
        public static void Start()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("Capture Game HUD: already in Play."); return; }
            Directory.CreateDirectory(Dir); File.WriteAllText(Log, "start\n");
            SessionState.SetBool(On, true); run = null;
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SoUplinkScene.ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }
        public static string Status() => File.Exists(Log) ? File.ReadAllText(Log) : "no log";
        static void L(string s) { File.AppendAllText(Log, s + "\n"); }

        static void Tick()
        {
            if (!SessionState.GetBool(On, false)) return;
            if (!EditorApplication.isPlaying) { if (run != null) { L("play ended early"); run = null; SessionState.SetBool(On, false); } return; }
            if (run == null)
            {
                var m = UnityEngine.Object.FindFirstObjectByType<SoUplinkMission>();
                if (!m || !m.Mech) return;
                run = Script(m);
            }
            if (pred != null) { if (pred() || Time.unscaledTime > predTimeout) { if (!pred()) L("timeout waiting"); pred = null; } else return; }
            if (Time.unscaledTime < waitUntil) return;
            try
            {
                if (!run.MoveNext()) { Finish(); return; }
                var y = run.Current;
                if (y is float f) waitUntil = Time.unscaledTime + f;
                else if (y is Func<bool> p) { pred = p; predTimeout = Time.unscaledTime + 40f; }
            }
            catch (Exception e) { L("EXCEPTION " + e); Finish(); }
        }

        static void Finish() { L("done"); run = null; SessionState.SetBool(On, false); EditorApplication.isPlaying = false; }

        static void Shot(string name) { ScreenCapture.CaptureScreenshot(Dir + name + ".png"); L("shot " + name); }
        static IEnumerable Shoot(string name) { Shot(name); yield return 0.35f; }

        static object Get(object o, string n) => o.GetType().GetField(n, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(o);
        static void Call(object o, string n, params object[] a) => o.GetType().GetMethod(n, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(o, a);

        static void Near(SoMech mech, Vector3 p, float back = 3.5f)
        {
            var cam = Camera.main; var dir = cam ? Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized : Vector3.forward;
            if (dir.sqrMagnitude < 0.1f) dir = Vector3.forward;
            mech.Warp(p - dir * back + Vector3.up * 0.2f, Quaternion.LookRotation(dir).eulerAngles.y, false);
        }

        static IEnumerator Script(SoUplinkMission m)
        {
            AudioListener.volume = 0f;
            yield return (Func<bool>)(() => m.PhaseName == "Relays" && !m.Hold && !SoInput.Intro);
            var hp = SoHealth.Player; hp.Max = hp.Hp = 9999f;
            yield return 1.5f; foreach (var s in Shoot("01-relays")) yield return s;

            // a relay: hold, then SPLICED
            Near(m.Mech, m.RelayBase(0)); m.TestE = true; yield return 1.2f;
            foreach (var s in Shoot("02-hold-relay")) yield return s;
            yield return (Func<bool>)(() => m.Spliced >= 1); yield return 0.2f;
            foreach (var s in Shoot("03-spliced")) yield return s;
            m.TestE = false; yield return 2.3f;
            foreach (var s in Shoot("04-toast")) yield return s;
            hp.Damage(1f, m.Mech.transform.position - Camera.main.transform.forward * 30f + Vector3.up * 3f); yield return 0.4f;
            foreach (var s in Shoot("05-shooter-arrow")) yield return s;

            // a vault: hold, then CRACKED and the squad
            var v = SoVault.Instance;
            if (v && v.Count > 0)
            {
                Near(m.Mech, v.Door(0) + Vector3.up * 0f, 3f); m.TestE = true; yield return 1.2f;
                foreach (var s in Shoot("06-hold-vault")) yield return s;
                yield return (Func<bool>)(() => v.Opened >= 1); yield return 0.25f;
                foreach (var s in Shoot("07-cracked")) yield return s;
                m.TestE = false; yield return 2.2f;
            }
            // the rest of the relays: READY, hold at the terminal
            foreach (var b in ((IEnumerable)Get(m, "beacons")).Cast<object>().ToList())
                if (!(bool)b.GetType().GetField("Done").GetValue(b) && m.PhaseName == "Relays") Call(m, "Splice", b);
            yield return 1.0f; foreach (var s in Shoot("08-ready")) yield return s;
            Near(m.Mech, m.TerminalBase); m.TestE = true; yield return 1.1f;
            foreach (var s in Shoot("09-hold-hack")) yield return s;
            yield return (Func<bool>)(() => m.PhaseName == "Charging"); yield return 0.25f; m.TestE = false;
            foreach (var s in Shoot("10-hacked")) yield return s;
            yield return 4f; foreach (var s in Shoot("11-charging")) yield return s;
            yield return 14f; foreach (var s in Shoot("12-boss-or-zone")) yield return s;
            m.DevCharge(1f); yield return 1.5f; foreach (var s in Shoot("13-extract")) yield return s;
            yield return 3.8f; foreach (var s in Shoot("14-extract-late")) yield return s;
            yield return (Func<bool>)(() => m.PhaseName == "Taken"); yield return 1.8f;
            foreach (var s in Shoot("15-receipt")) yield return s;

            // the Breaker: heat, the heavy ring
            Call(m, "Restart"); yield return 1.5f;
            hp = SoHealth.Player; hp.Max = hp.Hp = 9999f;
            SoFrames.Instance.Set(SoFrame.Breaker); yield return 1.0f;
            var arms = SoBreakerArms.Instance;
            if (arms)
            {
                arms.TestLight = true; yield return 1.6f; foreach (var s in Shoot("16-breaker-heat")) yield return s;
                arms.TestLight = false; yield return 0.5f;
                arms.TestPress = true; arms.TestHold = true; yield return 0.1f; arms.TestPress = false; yield return 0.7f;
                foreach (var s in Shoot("17-heavy-ring")) yield return s;
                arms.TestHold = false; yield return 0.2f; foreach (var s in Shoot("18-heavy-grade")) yield return s;
            }
            SoFrames.Instance.Set(SoFrame.BellE); yield return 0.8f; foreach (var s in Shoot("19-bell-e")) yield return s;
            SoOverdrive.Start(15f); yield return 0.5f; foreach (var s in Shoot("20-overclock")) yield return s;

            // destroyed
            hp.Damage(99999f, m.Mech.transform.position + Vector3.forward * 20f); yield return 1.3f;
            foreach (var s in Shoot("21-destroyed")) yield return s;
        }
    }
}
