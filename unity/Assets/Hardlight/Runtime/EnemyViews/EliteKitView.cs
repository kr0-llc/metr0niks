using System.Reflection;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime
{
    // GDD-D142, the plain view of the Riot Captain's kit (the juicer's feel layer is Feel/EliteKitFeel.cs): the held spear on the left
    // forearm (spun in front while it tells and charges a ram, hidden while its throw flies), the gun muzzle at the right forearm's tip,
    // the spear in flight, the red aim line of the wind-up (brighter once it locks), and while it surges the shrinking pull ring with the
    // fixed slam ring. Sockets: EliteRigData.GunMuzzle and EliteRigData.Spear (forearm frame, rig units) once the art defines them, else
    // the fallbacks here. Built by EliteView, ticked from EliteView.Animate. Reads the sim; changes no rule.
    public sealed class EliteKitView : MonoBehaviour
    {
        public static readonly Vector3 MuzzleFallback = new Vector3(0f, -0.44f, 0.04f);   // the right forearm's tip
        public static readonly Vector3 SpearFallback = new Vector3(0f, -0.40f, 0.02f);    // the left fist
        public static readonly Vector3 MuzzleSocket = Socket("GunMuzzle", MuzzleFallback), SpearSocket = Socket("Spear", SpearFallback);
        public const float SpearLenUnits = 0.95f, SpearThickUnits = 0.035f, SpinDegPerSec = 900f, AimWidth = 0.18f, RingWidth = 0.35f;
        public const int RingSeg = 48;
        public static readonly Color Red = Feel.HlPalette.GovGlow;

        public Transform Muzzle { get; private set; }      // the gun's muzzle (bolts, the juicer's flash)
        public Transform SpearHold { get; private set; }   // the held spear's pivot on the left forearm
        public Transform Flying { get; private set; }      // the thrown spear while it flies
        public LineRenderer Aim { get; private set; }
        public LineRenderer Pull { get; private set; }
        public LineRenderer Slam { get; private set; }
        Transform held; Quaternion holdRest = Quaternion.identity; float spin; Material lineMat;
        readonly Vector3[] ring = new Vector3[RingSeg];

        /// A socket the generated rig data may declare (a static Vector3 field of EliteRigData), else the fallback.
        static Vector3 Socket(string name, Vector3 fallback)
        {
            var f = typeof(EliteRigData).GetField(name, BindingFlags.Public | BindingFlags.Static);
            return f != null && f.FieldType == typeof(Vector3) ? (Vector3)f.GetValue(null) : fallback;
        }

        /// Builds the kit pieces for a rig; the component sits on its own object under `parent` (not under the rig, so a wreck copy has none of it).
        public static EliteKitView Build(Transform parent, EliteRig rig)
        {
            var kit = new GameObject("elite kit").AddComponent<EliteKitView>();
            kit.transform.SetParent(parent, false);
            float u = rig.Mpu;
            kit.Muzzle = rig.Muzzle != null ? rig.Muzzle : PInk.Pivot(rig.Pivots[EliteRigData.ForearmR], "gun muzzle", MuzzleSocket * u);   // kr0 2026-11-22: the minigun's barrel mouths
            var mat = PInk.Mat(Feel.HlPalette.GovRedDeep, PInk.Orange);
            int part = SpearPart();
            if (part >= 0)
            {   // the art's spear is a rig part (its own pivot on the left forearm): spin and hide that one
                kit.SpearHold = rig.Pivots[part]; kit.holdRest = rig.Rest[part];
                kit.held = kit.SpearHold.childCount > 0 ? kit.SpearHold.GetChild(0) : kit.SpearHold;
            }
            else
            {
                kit.SpearHold = PInk.Pivot(rig.Pivots[EliteRigData.ForearmL], "spear hold", SpearSocket * u);
                kit.held = Shaft(kit.SpearHold, "spear", u, mat);
            }
            if (part >= 0 && kit.held != kit.SpearHold)
            {   // ASSET-076: the thrown spear is a copy of the art's spear, its blade (+Y) turned to the flight direction (+Z)
                kit.Flying = new GameObject("spear in flight").transform; kit.Flying.SetParent(kit.transform, false);
                var copy = Instantiate(kit.held.gameObject, kit.Flying, false).transform;
                copy.localRotation = Quaternion.Euler(90f, 0f, 0f); copy.localPosition = Vector3.zero;
            }
            else kit.Flying = Shaft(kit.transform, "spear in flight", u, mat);
            kit.Flying.gameObject.SetActive(false);
            var lineMat = kit.lineMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "elite kit line" };
            kit.Aim = Line(kit.transform, "spear aim", lineMat, 2, false, AimWidth);
            kit.Pull = Line(kit.transform, "surge pull ring", lineMat, RingSeg, true, RingWidth);
            kit.Slam = Line(kit.transform, "surge slam ring", lineMat, RingSeg, true, RingWidth * 0.6f);
            kit.Show(kit.Aim, false); kit.Show(kit.Pull, false); kit.Show(kit.Slam, false);
            return kit;
        }

        /// The rig part that is the spear (named "spear"), or -1 while the art has none.
        public static int SpearPart()
        {
            var parts = EliteRigData.Parts;
            for (int i = 0; i < parts.Length; i++) if (string.Equals(parts[i].Name, "spear", System.StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        // A spear: a thin rod along the pivot's +Z, centred on it.
        static Transform Shaft(Transform parent, string name, float u, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var c = go.GetComponent<Collider>(); if (c != null) { if (Application.isPlaying) Destroy(c); else DestroyImmediate(c); }
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(SpearThickUnits * u, SpearLenUnits * u * 0.5f, SpearThickUnits * u);
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }

        static LineRenderer Line(Transform parent, string name, Material m, int n, bool loop, float w)
        {
            var lr = new GameObject(name).AddComponent<LineRenderer>(); lr.transform.SetParent(parent, false);
            lr.sharedMaterial = m; lr.useWorldSpace = true; lr.loop = loop; lr.positionCount = n; lr.widthMultiplier = w;
            lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false;
            return lr;
        }

        void OnDestroy() { if (lineMat != null) { if (Application.isPlaying) Destroy(lineMat); else DestroyImmediate(lineMat); } }

        void Show(LineRenderer lr, bool on) { if (lr.enabled != on) lr.enabled = on; }

        /// One frame from EliteView.Animate. raid may be null (tests, the garage): only the held spear and the spin then.
        public void Tick(Enemy e, Raid raid, float dt)
        {
            // the spear spin in front while it tells and charges a ram (GDD-D142: front light and impact hits do half)
            spin = e.SpearSpin ? spin + SpinDegPerSec * dt : Mathf.MoveTowards(spin % 360f, 0f, SpinDegPerSec * dt);
            SpearHold.localRotation = holdRest * Quaternion.AngleAxis(spin, Vector3.up);
            // the throw in flight: the held spear hides
            bool flying = false;
            if (raid != null)
                foreach (var s in raid.Spears)
                {
                    if (s.From != e.Id) continue;
                    flying = true;
                    Flying.SetPositionAndRotation(new Vector3(s.X, s.Y, s.Z), Quaternion.LookRotation(new Vector3(s.Vx, s.Vy, s.Vz)));
                    break;
                }
            if (Flying.gameObject.activeSelf != flying) Flying.gameObject.SetActive(flying);
            if (held.gameObject.activeSelf == flying) held.gameObject.SetActive(!flying);
            // the wind-up's aim line: dim while it tracks, full once it locks
            bool aiming = e.K != null && e.State == EState.Spear;
            Show(Aim, aiming);
            if (aiming)
            {
                Aim.SetPosition(0, SpearHold.position); Aim.SetPosition(1, new Vector3(e.K.AimX, e.K.AimY, e.K.AimZ));
                var c = Red; c.a = e.K.Locked ? 1f : 0.45f; Aim.startColor = Aim.endColor = c;
                Aim.widthMultiplier = e.K.Locked ? AimWidth * 1.8f : AimWidth;
            }
            // the surge: the pull ring shrinks from the pull radius to the stop over the pull; the slam ring stays at its radius
            bool surging = e.Surging;
            Show(Pull, surging); Show(Slam, surging);
            if (surging)
            {
                float k = Mathf.Clamp01(e.T / HlElite.SurgeTime);
                var c0 = new Vector3(e.X, e.Y + 0.25f, e.Z);
                Circle(Pull, c0, Mathf.Lerp(HlElite.SurgeStop, HlElite.SurgePullR, k));
                Circle(Slam, c0, HlElite.SurgeR);
                var c = Red; c.a = 0.5f + 0.5f * (1f - k); Pull.startColor = Pull.endColor = c; c.a = 0.7f; Slam.startColor = Slam.endColor = c;
            }
        }

        void Circle(LineRenderer lr, Vector3 c, float r)
        {
            for (int i = 0; i < RingSeg; i++) { float a = i * Mathf.PI * 2f / RingSeg; ring[i] = c + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r); }
            lr.SetPositions(ring);
        }
    }
}
