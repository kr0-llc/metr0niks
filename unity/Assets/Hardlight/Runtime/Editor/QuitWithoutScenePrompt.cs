using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hardlight.Runtime.Editor
{
    // Agent Editors quit without the "save changes to scene?" dialog (kr0 2026-11-23: a closing agent Editor sat on that
    // dialog). Agent checkouts are throwaway: a test run leaves a dirty Untitled scene, and an Editor closed by an agent,
    // `unity close` or the idle closer (tools/editors) must not wait for a click. On quit, every dirty scene is dropped by
    // opening an empty scene, which never prompts. kr0's own checkout (~/Developer/Metr0niks/unity) keeps the dialog, and
    // so does any project with Temp/hl-keep-scene-prompt.
    [InitializeOnLoad]
    static class QuitWithoutScenePrompt
    {
        static QuitWithoutScenePrompt() { EditorApplication.wantsToQuit -= OnWantsToQuit; EditorApplication.wantsToQuit += OnWantsToQuit; }

        internal static bool IsKr0Checkout(string projectDir, string home)
        {
            if (string.IsNullOrEmpty(projectDir) || string.IsNullOrEmpty(home)) return false;
            string a = Path.GetFullPath(projectDir).TrimEnd('/', '\\');
            string b = Path.GetFullPath(Path.Combine(home, "Developer", "Metr0niks", "unity")).TrimEnd('/', '\\');
            return string.Equals(a, b, StringComparison.Ordinal);
        }

        static bool OnWantsToQuit()
        {
            try
            {
                if (Application.isBatchMode) return true;
                string project = Path.GetDirectoryName(Application.dataPath);
                if (IsKr0Checkout(project, Environment.GetEnvironmentVariable("HOME"))) return true;
                if (File.Exists(Path.Combine(project, "Temp", "hl-keep-scene-prompt"))) return true;
                bool dirty = false;
                for (int i = 0; i < EditorSceneManager.sceneCount; i++) dirty |= EditorSceneManager.GetSceneAt(i).isDirty;
                if (dirty)
                {
                    Debug.Log("[QuitWithoutScenePrompt] agent Editor quitting: unsaved scene changes dropped, no dialog");
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                }
            }
            catch (Exception e) { Debug.LogWarning("[QuitWithoutScenePrompt] " + e.Message); }
            return true;
        }
    }
}
