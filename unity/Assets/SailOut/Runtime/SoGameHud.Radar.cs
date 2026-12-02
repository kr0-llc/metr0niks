using System.Collections.Generic;
using UnityEngine;

namespace SailOut
{
    // SoGameHud, Krew Ears: a round scope, camera up, 60 m. State units the mech can see are solid blips; relays, the terminal, the zone and the boss are pips.
    // (Heard-but-hidden hollow rings need a noise event the drones do not publish yet.)
    public partial class SoGameHud
    {
        const float RadarRange = 60f, RadarR = 127f;
        readonly List<Vector3> seen = new List<Vector3>();
        float radarT;

        void RadarUpdate()
        {
            radarT -= Time.unscaledDeltaTime; if (radarT > 0f) return; radarT = 0.1f;
            seen.Clear();
            var mech = mis ? mis.Mech : null; if (!mech) return;
            var chest = mech.transform.position + Vector3.up * 2.6f;
            foreach (var d in SoDrone.All)
            {
                if (!d || d.Dead) continue;
                var p = d.LockPoint;
                if ((p - chest).sqrMagnitude > RadarRange * RadarRange * 1.1f) continue;
                if (Physics.Linecast(chest, p, SoDrones.LevelMask, QueryTriggerInteraction.Ignore)) continue;
                seen.Add(p);
            }
        }

        void Radar()
        {
            var mech = mis ? mis.Mech : null; var cam = Camera.main;
            if (!mech || !cam) return;
            var c = new Vector2(sw - 36f - RadarR - 4f, 1080f - 36f - RadarR - 4f);
            SoHudDraw.Circle(c, RadarR + 6f, SoHudDraw.Ink);
            SoHudDraw.Circle(c, RadarR, new Color(0.082f, 0.071f, 0.118f, 0.78f));
            SoHudDraw.Ring(c, RadarR - 3f, 2f, new Color(SoHudDraw.Paper.r, SoHudDraw.Paper.g, SoHudDraw.Paper.b, 0.9f));
            SoHudDraw.Ring(c, RadarR * 0.6f, 2f, new Color(SoHudDraw.Cyan.r, SoHudDraw.Cyan.g, SoHudDraw.Cyan.b, 0.3f));
            float k = (Time.time % 2.4f) / 2.4f;
            SoHudDraw.Ring(c, RadarR * k, 2f, new Color(SoHudDraw.Cyan.r, SoHudDraw.Cyan.g, SoHudDraw.Cyan.b, 0.35f * (1f - k)));

            float yaw = cam.transform.eulerAngles.y, scale = RadarR / RadarRange;
            var mp = mech.transform.position;
            Vector2 At(Vector3 p, float margin, out bool clamped)
            {
                var d = p - mp; var l = Quaternion.Euler(0f, -yaw, 0f) * new Vector3(d.x, 0f, d.z);
                var v = new Vector2(l.x, -l.z) * scale; float m = v.magnitude, lim = RadarR - margin;
                clamped = m > lim; if (clamped) v *= lim / m;
                return c + v;
            }

            if (mis.PhaseName == "Charging" && mis.ZoneRadiusNow > 0.5f)
            {
                var zc = At(mis.TerminalBase, 0f, out _);
                float zr = mis.ZoneRadiusNow * scale;
                if (zr < RadarR * 3f) SoHudDraw.Ring(zc, zr, 3f, new Color(SoHudDraw.Pink.r, SoHudDraw.Pink.g, SoHudDraw.Pink.b, 0.75f));
            }
            foreach (var p in seen) { var q = At(p, 8f, out _); SoHudDraw.Circle(q, 5.5f, SoHudDraw.State); }
            string ph = mis.PhaseName;
            if (ph == "Relays") for (int i = 0; i < mis.RelayCount; i++) if (!mis.RelayDone(i)) Pip(At(mis.RelayBase(i), 12f, out _), 13f, SoHudDraw.Cyan);
            if (ph == "Relays" || ph == "Ready" || ph == "Charging") Pip(At(mis.TerminalBase, 12f, out _), 16f, SoHudDraw.Pink);
            if (BossAlive) { var bp = boss.Position(); if (bp.HasValue) { var q = At(bp.Value, 12f, out _); SoHudDraw.Circle(q, 11f, SoHudDraw.Ink); SoHudDraw.Circle(q, 8f, SoHudDraw.State); } }

            // the mech: a pink chevron, turned by its heading against the camera's
            float rel = mech.transform.eulerAngles.y - yaw;
            SoHudDraw.Arrow(c, -90f + rel, 22f, SoHudDraw.Pink);
        }

        static void Pip(Vector2 at, float size, Color col) => SoHudDraw.Diamond(at, size, col);
    }
}
