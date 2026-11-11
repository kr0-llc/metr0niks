using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    // Title: Continue · Level N, New campaign, Settings, Quit, and the banked scrap. A save that fails its check shows
    // why and offers a reset; it is never silently swapped.
    public sealed class TitleScreen : MonoBehaviour
    {
        HlGame game; Button cont, coop; Text bank, error, toast, controls; Button reset; GameObject settingsPanel;
        bool settings; Button newGame;
        string resumeText = "", resumeError = "";
        public GameObject Default => cont != null && cont.gameObject.activeInHierarchy ? cont.gameObject : newGame.gameObject;

        public static TitleScreen Create(HlGame g)
        {
            var c = HlUi.Canvas("HlTitle", 30); c.transform.SetParent(g.transform, false);
            var s = c.gameObject.AddComponent<TitleScreen>(); s.game = g; s.Build(); return s;
        }

        void Build()
        {
            var root = HlUi.Node(transform, "Title");
            HlUi.Img(root, "Shade", null, new Color(0.06f, 0.05f, 0.13f, 0.55f), Vector2.zero, new Vector2(4000, 3000), new Vector2(0.5f, 0.5f));
            var card = HlUi.Img(root, "Card", HlUi.Panel, HlUi.Paper, new Vector2(0, 30), new Vector2(900, 760), new Vector2(0.5f, 0.5f)).rectTransform;
            HlUi.Label(card, "Metr<color=#ff4f9a>0</color>niks", 120, HlUi.Ink0, new Vector2(0, 280), new Vector2(860, 150), TextAnchor.MiddleCenter, true);
            HlUi.Label(card, "HARDLIGHT RAID", 80, PInk.Pink, new Vector2(0, 180), new Vector2(860, 100), TextAnchor.MiddleCenter, true, 3f);
            cont = HlUi.Button(card, "CONTINUE", new Vector2(0, 80), new Vector2(560, 96), PInk.Pink, () => game.ShowGarage());
            newGame = HlUi.Button(card, "NEW CAMPAIGN", new Vector2(0, -20), new Vector2(560, 90), HlUi.Dark, () => { game.NewCampaign(); game.ShowGarage(); }, 40);
            coop = HlUi.Button(card, "CO-OP · HOST OR JOIN", new Vector2(0, -120), new Vector2(560, 90), HlUi.Dark, () => game.OpenLobby(), 36);
            HlUi.Button(card, "SETTINGS", new Vector2(-145, -220), new Vector2(270, 80), HlUi.Dark, () => settings = !settings, 36);
            HlUi.Button(card, "QUIT", new Vector2(145, -220), new Vector2(270, 80), HlUi.Dark, Quit, 36);
            bank = HlUi.Label(card, "", 36, HlUi.Ink0, new Vector2(0, -290), new Vector2(860, 50));
            error = HlUi.Label(card, "", 30, PInk.Pink, new Vector2(0, -335), new Vector2(860, 60));
            reset = HlUi.Button(root, "RESET THE SAVE", new Vector2(0, -420), new Vector2(460, 80), PInk.Pink, () => game.ResetBrokenSave(), 36);
            toast = HlUi.Label(root, "", 32, HlUi.Paper, new Vector2(0, 470), new Vector2(1400, 60), TextAnchor.MiddleCenter, false, 2f);
            controls = HlUi.Label(root, "", 26, HlUi.Paper, new Vector2(0, -500), new Vector2(1800, 40), TextAnchor.MiddleCenter, false, 2f);   // the keys for the fitted parts (QA UX-3), from ControlsLine
        }

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            if (!on) return;
            var s = game.Campaign?.Save;
            cont.gameObject.SetActive(s != null);
            if (s != null) HlUi.SetText(cont, $"CONTINUE · LEVEL {s.Level}");
            bank.text = s != null ? $"Banked scrap: {s.Bank}" : "No campaign yet";
            error.text = game.LoadError != null ? "The save can't be loaded: " + game.LoadError : "";
            reset.gameObject.SetActive(game.LoadError != null);
            toast.text = game.Toast ?? "";
            controls.text = ControlsLine.For(s != null ? game.Campaign.ToLoadout() : Loadout.Starter());
        }

        void OnGUI()
        {
            float scale = Mathf.Max(1, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            if (!settings)
            {
                // Resume from code (kr0 2026-11-03): paste a code from the garage or report screen, check it, load it
                float w = Screen.width / scale, h = Screen.height / scale;
                GUILayout.BeginArea(new Rect(w - 480, h - 190, 460, 170), GUI.skin.box);
                GUILayout.Label("RESUME FROM CODE");
                resumeText = GUILayout.TextField(resumeText, 600);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Paste")) { resumeText = GUIUtility.systemCopyBuffer ?? ""; resumeError = ""; }
                if (GUILayout.Button("Load"))
                {
                    var err = game.ResumeFromCode(resumeText);
                    if (err == null) { resumeError = ""; resumeText = ""; game.ShowGarage(); }
                    else resumeError = err;
                }
                GUILayout.EndHorizontal();
                if (resumeError.Length > 0) { var c = GUI.color; GUI.color = new Color(1f, 0.31f, 0.6f); GUILayout.Label(resumeError); GUI.color = c; }
                GUILayout.EndArea();
                return;
            }
            GUILayout.BeginArea(new Rect(40, 40, 360, 430), GUI.skin.box);
            GUILayout.Label("SETTINGS");
            game.SettingsOpen = true;
            game.SettingsGui();
            if (!game.SettingsOpen) settings = false;
            GUILayout.EndArea();
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
