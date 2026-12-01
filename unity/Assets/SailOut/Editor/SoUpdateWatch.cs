using System.IO;
using UnityEditor;
using UnityEngine;

namespace SailOut.EditorTools
{
    // Watches SailOut's code and level while a SailOut scene plays (kr0 2026-12-01: "Update available F6 to restart").
    // A saved .cs under Assets/SailOut, or a rebuilt level scene, shows the banner; F6 stops Play, refreshes (the deferred
    // recompile runs), and plays the same scene again. SoUpdate puts the mech back where it stood.
    [InitializeOnLoad]
    static class SoUpdateWatch
    {
        const string Restart = "so.update.restart";
        static FileSystemWatcher watcher;
        static volatile string changed;
        static double notBefore;

        static SoUpdateWatch()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
            EditorApplication.update += Tick;
            if (SessionState.GetBool(Restart, false)) EditorApplication.delayCall += PlayWhenReady;   // after the domain reload
            if (EditorApplication.isPlaying) Watch(true);
        }

        static void OnPlayMode(PlayModeStateChange st)
        {
            if (st == PlayModeStateChange.EnteredPlayMode) { changed = null; Watch(true); }
            else if (st == PlayModeStateChange.ExitingPlayMode) Watch(false);
            else if (st == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(Restart, false))
            {
                AssetDatabase.Refresh();
                notBefore = EditorApplication.timeSinceStartup + 2.0;   // give the deferred compile time to start
                EditorApplication.delayCall += PlayWhenReady;
            }
        }

        static void Watch(bool on)
        {
            watcher?.Dispose(); watcher = null;
            if (!on) return;
            var dir = Path.GetFullPath(SoSceneBuilder.Root);
            watcher = new FileSystemWatcher(dir) { IncludeSubdirectories = true, NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName };
            FileSystemEventHandler h = (s, e) =>
            {
                var p = e.FullPath.Replace('\\', '/');
                if (p.EndsWith(".cs")) changed = Path.GetFileNameWithoutExtension(p);
                else if (p.EndsWith(".unity") && p.Contains("/Levels/")) changed = "level " + Path.GetFileNameWithoutExtension(p);
            };
            watcher.Changed += h; watcher.Created += h; watcher.Renamed += (s, e) => h(s, e);
            watcher.EnableRaisingEvents = true;
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            if (changed != null && !SailOut.SoUpdate.Pending) { SailOut.SoUpdate.Pending = true; SailOut.SoUpdate.What = changed; }
            else if (changed != null) SailOut.SoUpdate.What = changed;
            if (SailOut.SoUpdate.Requested)
            {
                SailOut.SoUpdate.Requested = false;
                SessionState.SetBool(Restart, true);
                EditorApplication.isPlaying = false;
            }
        }

        // Plays again once nothing is compiling (a recompile reloads the domain and calls this again from the constructor).
        static void PlayWhenReady()
        {
            if (!SessionState.GetBool(Restart, false)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.timeSinceStartup < notBefore) { EditorApplication.delayCall += PlayWhenReady; return; }
            SessionState.SetBool(Restart, false);
            EditorApplication.isPlaying = true;
        }
    }
}
