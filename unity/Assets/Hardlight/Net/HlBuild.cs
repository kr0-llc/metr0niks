using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Netplay
{
    // The build id both machines must share (TDD-D26, narrowed by TDD-D36: one build id on every supported platform). The
    // build script writes `date.commit` into Resources/HlBuild.txt; in the Editor there is no file, so the id is "dev" and
    // two dev runs match. MathTag is this machine's DetMath fingerprint: two machines on one build whose float math
    // rounds differently (a fused multiply-add, wide registers, flush-to-zero) are refused at the door, never desynced.
    public static class HlBuild
    {
        public const int Protocol = 8;            // bump on any message change (3: the Setup message carries a flag byte and the changed tune; 4: dev bytes in each input; 5: the loadout carries the crate pool; 6: the crew Flag in each input; 7: the Ext byte (Use, E) in each input; 8: DetMath sim math, fingerprint in the payload)
        static string id, mathTag;
        public static string MathTag => mathTag ??= DetMath.Fingerprint().ToString("x16");
        public static string Override;            // tests
        public static string Id
        {
            get
            {
                if (Override != null) return Override;
                if (id != null) return id;
                string s = null;
                try { var t = Resources.Load<TextAsset>("HlBuild"); if (t != null) s = t.text.Trim(); } catch (System.Exception) { }
                return id = string.IsNullOrEmpty(s) ? "dev" : s;
            }
        }
    }
}
