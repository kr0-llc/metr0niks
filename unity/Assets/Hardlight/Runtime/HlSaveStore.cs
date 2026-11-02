using System;
using System.IO;
using Hardlight.Sim;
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
                File.WriteAllText(TempPath, JsonUtility.ToJson(s, true));
                if (File.Exists(Path)) File.Replace(TempPath, Path, null);
                else File.Move(TempPath, Path);
                LastError = null;
                return true;
            }
            catch (Exception e) { LastError = "the save can't be written: " + e.Message; return false; }
        }

        public string BackupPath => System.IO.Path.Combine(Dir, $"player-{Player}.bak.json");

        // Moves the current save to player-<n>.bak.json (replacing an older backup) so a new campaign never destroys it.
        public bool Backup()
        {
            try
            {
                if (!File.Exists(Path)) return true;
                if (File.Exists(BackupPath)) File.Delete(BackupPath);
                File.Move(Path, BackupPath);
                return true;
            }
            catch (Exception e) { LastError = "the old save can't be backed up: " + e.Message; return false; }
        }

        public void Delete()
        {
            if (File.Exists(Path)) File.Delete(Path);
            if (File.Exists(TempPath)) File.Delete(TempPath);
        }
    }
}
