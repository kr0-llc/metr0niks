using UnityEngine;

namespace Hardlight.Runtime
{
    // Authored maps (design/plans/2026-11-23-authored-maps.md): a player reads Resources/Maps/<map>.json; the Editor and the tests read the
    // same file from disk (AuthoredMap.FileSource), so both give one text.
    static class HlMapSource
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Hook()
        {
            Gen.Maps.AuthoredMap.Source = name =>
            {
                var t = Resources.Load<TextAsset>("Maps/" + name);
                return t != null ? t.text : Gen.Maps.AuthoredMap.FileSource(name);
            };
        }
    }
}
