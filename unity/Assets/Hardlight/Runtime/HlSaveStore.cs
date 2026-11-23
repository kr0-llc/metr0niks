using System;
using System.IO;
using Hardlight.Sim;
using Hardlight.Web;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Runtime
{
    // One player's save file: persistentDataPath/hardlight/player-<n>.json (n = 0 locally; one file per player for
    // co-op later). Every write goes to a temp file first and is then renamed over the save (EX-1), so an interrupted
    // write never replaces the save. A file that fails Validate is reported, never silently swapped.
    public sealed class HlSaveStore
    {
        public readonly string Dir; public readonly int Player;
        public string Path => System.IO.Path.Combine(Dir, $"player-{Player}.json");
        public string TempPath => Path + ".tmp";
        public string LastError { get; private set; }

        public HlSaveStore(string dir = null, int player = 0)
        {
            Dir = dir ?? System.IO.Path.Combine(Application.persistentDataPath, "hardlight");
            Player = player;
            if (WantsCloud(dir, player)) Cloud = HlCloud.DefaultSink();   // TDD-D53: only the real save folder (null = persistentDataPath) on WebGL; never a test, sandbox or -hlsavedir folder
        }

        // ---- cloud save (TDD-D53). Cloud is null except in a WebGL player on the real folder. Pushes wait for CloudDecided, so an early write can never overwrite a newer cloud save.
        public IAccountSink Cloud;
        /// Only the real save folder (null = persistentDataPath) of player 0 can follow an account.
        public static bool WantsCloud(string dir, int player) => dir == null && player == 0;
        bool decidedSigned; string decidedUid;
        /// The last adoption replaced a different local file (backed up first).
        public bool AdoptedOverLocal { get; private set; }
        bool CanPush => Cloud != null && CloudDecided && decidedSigned && Cloud.State() == 2 && Cloud.Uid() == decidedUid;
        public bool CloudDecided { get; private set; }
        public string CloudBad { get; private set; }   // set when the cloud JSON failed Validate; the local save stays

        /// Once the page says who is signed in: takes the cloud save when it is newer (the old local file is backed up first), pushes the
        /// local one when there is no cloud save, and marks the decision. Returns the adopted save, else null. Call until CloudDecided.
        public CampaignSave TryAdoptCloud()
        {
            if (Cloud == null || CloudDecided) return null;
            int st = Cloud.State();
            if (st == 0) return null;
            CloudDecided = true;
            if (st != 2) return null;
            decidedSigned = true; decidedUid = Cloud.Uid();
            string cj = Cloud.PendingJson(); bool cloudPresent = !string.IsNullOrEmpty(cj);
            double cms = cloudPresent ? Cloud.PendingSavedAt() : 0;
            bool localFile = File.Exists(Path), local = localFile;
            string lj = null;
            if (local) { try { lj = File.ReadAllText(Path); } catch (Exception) { } }
            if (local && (lj == null || Parse(lj, out _) == null)) local = false;   // a local file that fails Parse and Validate counts as absent: never pushed, a valid cloud save replaces it (backed up)
            double lms = local ? HlCloud.ToUtcMs(File.GetLastWriteTimeUtc(Path)) : 0;
            bool same = local && cloudPresent && lj == cj;
            switch (HlCloud.Decide(local, lms, cloudPresent, cms, same))
            {
                case CloudChoice.PushLocal:
                    Cloud.Push(lj);
                    return null;
                case CloudChoice.UseCloud:
                    var s = Parse(cj, out var bad);
                    if (s == null) { CloudBad = LastError = "the cloud save is bad: " + bad; return null; }
                    if (localFile && !Backup()) return null;
                    try { Directory.CreateDirectory(Dir); File.WriteAllText(Path, cj); }
                    catch (Exception e) { LastError = "the save can't be written: " + e.Message; return null; }
                    AdoptedOverLocal = localFile;
                    return s;
                default: return null;
            }
        }

        static CampaignSave Parse(string json, out string error)
        {
            error = null;
            try
            {
                var s = JsonUtility.FromJson<CampaignSave>(json);
                if (s == null) { error = "the save is empty"; return null; }
                s.Migrate();
                error = s.Validate(RulesProfile.Default);
                return error == null ? s : null;
            }
            catch (Exception e) { error = "it can't be read: " + e.Message; return null; }
        }

        public bool Exists => File.Exists(Path);

        // Loads the save. Returns null when there is none, or when it fails Validate (LastError says why).
        public CampaignSave Load()
        {
            LastError = null;
            if (!File.Exists(Path)) return null;
            try
            {
                var s = JsonUtility.FromJson<CampaignSave>(File.ReadAllText(Path));
                if (s == null) { LastError = "the save file is empty"; return null; }
                s.Migrate();
                var bad = s.Validate(RulesProfile.Default);
                if (bad != null) { LastError = bad; return null; }
                return s;
            }
            catch (Exception e) { LastError = "the save file can't be read: " + e.Message; return null; }
        }

        // Never throws: an IO failure returns false and sets LastError; the caller keeps the state in memory and the next write point retries.
        public bool Write(CampaignSave s)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                string json = JsonUtility.ToJson(s, true);
                File.WriteAllText(TempPath, json);
                if (File.Exists(Path)) File.Replace(TempPath, Path, null);
                else File.Move(TempPath, Path);
                LastError = null;
                if (CanPush) Cloud.Push(json);
                return true;
            }
            catch (Exception e) { LastError = "the save can't be written: " + e.Message; return false; }
        }

        // The newest backup this store wrote, else the pre-6a name.
        public string BackupPath => lastBackup ?? System.IO.Path.Combine(Dir, $"player-{Player}.bak.json");
        string lastBackup;

        // Moves the current save to player-<n>.bak-<yyyyMMdd-HHmmss>[-k].json so a new campaign never destroys it. Backups are never
        // overwritten or deleted (6a review M7, exploit-hunter EX-9): a second new campaign keeps both older files.
        public bool Backup()
        {
            try
            {
                if (!File.Exists(Path)) return true;
                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss"), to = System.IO.Path.Combine(Dir, $"player-{Player}.bak-{stamp}.json");
                for (int k = 2; File.Exists(to); k++) to = System.IO.Path.Combine(Dir, $"player-{Player}.bak-{stamp}-{k}.json");
                File.Move(Path, to);
                lastBackup = to;
                return true;
            }
            catch (Exception e) { LastError = "the old save can't be backed up: " + e.Message; return false; }
        }

        // Every backup in the folder, oldest first by name.
        public string[] Backups()
        {
            if (!Directory.Exists(Dir)) return new string[0];
            var l = Directory.GetFiles(Dir, $"player-{Player}.bak*.json"); Array.Sort(l, StringComparer.Ordinal); return l;
        }

        // ---- where the save lives (6a review H1): kr0's real save is written only by a real play session that asked for it

        public const string ArgSaveDir = "-hlsavedir", ArgNoSave = "-hlnosave", EnvSaveDir = "HL_SAVE_DIR";
        public static readonly string EditorSandbox = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hardlight-editor-save");

        /// The Editor uses its own sandbox save (EditorSandbox) unless this is set: Hardlight > Save > Use Real Save In Editor (EditorPrefs).
        /// The Test Runner, batchmode, -hlnosave and the automated flags win over it.
        public static bool UseRealSaveInEditor
        {
#if UNITY_EDITOR
            get => UnityEditor.EditorPrefs.GetBool(RealSaveKey, false);
            set => UnityEditor.EditorPrefs.SetBool(RealSaveKey, value);
#else
            get => false; set { }
#endif
        }
        public const string RealSaveKey = "Hardlight.UseRealSaveInEditor";

        /// The folder a game's save goes to; null means kr0's real save (persistentDataPath/hardlight). In order: the code override;
        /// -hlsavedir PATH, then HL_SAVE_DIR; -hlnosave, or any automated run (Test Runner, batchmode, -hlpreflight, -autopilot), gets a
        /// fresh temp folder; the Editor gets EditorSandbox unless UseRealSaveInEditor; a built player gets the real save.
        public static string ResolveDir(string overrideDir, string[] args, string env, bool automated, bool editor, bool realInEditor)
        {
            if (!string.IsNullOrEmpty(overrideDir)) return overrideDir;
            if (args != null)
                for (int i = 0; i < args.Length; i++)
                    if (string.Equals(args[i], ArgSaveDir, StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length && args[i + 1].Length > 0) return args[i + 1];
            if (!string.IsNullOrWhiteSpace(env)) return env.Trim();
            bool noSave = false;
            if (args != null) foreach (var a in args) if (string.Equals(a, ArgNoSave, StringComparison.OrdinalIgnoreCase)) noSave = true;
            if (noSave || automated) return System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hardlight-auto-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            if (editor && !realInEditor) return EditorSandbox;
            return null;
        }

        public void Delete()
        {
            if (File.Exists(Path)) File.Delete(Path);
            if (File.Exists(TempPath)) File.Delete(TempPath);
        }
    }
}
