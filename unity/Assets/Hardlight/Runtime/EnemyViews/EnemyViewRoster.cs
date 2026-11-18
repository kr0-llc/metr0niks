using Hardlight.Sim;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime
{
    // The hook that gives the rest of the roster (GDD-D66) a body: the rooftop sniper, tick drone, Bulwark and boss. EnemyView.Make
    // calls BuildRoster for any kind after the walker; each kind's look is its own component (SniperView, TickView, BulwarkView,
    // BossView) that animates in LateUpdate from the sim's Enemy, so the base Render keeps doing position, yaw, flash and the mark ring.
    public sealed partial class EnemyView
    {
        MonoBehaviour rosterView;

        // The cached InkLit material for a colour (shared by every enemy; flash and lights-out are in the view's property block, so nothing may change the material).
        internal Material RM(Color c, bool glow = false) => M(c, glow);
        // A Tripo material a kit view made (EnemyView.ShareTripoMaterials swaps it for the shared one).
        internal void Track(Material m) => mats.Add(m);
        // The walker primitives under a kit view (the boss's body): the view hides them while its Tripo mesh shows.
        internal Transform PrimRoot => primRoot;
        // The walker's tell ball (Render shows it in Tell and Charge): the boss hides it while its Tripo body shows (plan item 8, until
        // the ActorViews.cs change request lands).
        public Transform TellPivot => tell;

        void BuildRoster(Enemy e)
        {
            switch (e.Kind)
            {
                case EnemyKind.Sniper: rosterView = SniperView.Attach(this, e); break;
                case EnemyKind.Tick: rosterView = TickView.Attach(this, e); break;
                case EnemyKind.Bulwark: BuildWalker(e.H); rosterView = BulwarkView.Attach(this, e); break;
                case EnemyKind.Boss when e.W != null: rosterView = WardenView.Attach(this, e); break;   // GDD-D133: the Warden
                case EnemyKind.Part: mark = PInk.Pivot(transform, "mark", Vector3.zero); break;       // GDD-D133: a Warden's leg or platform has no body (the WardenView draws it); an empty mark
                default: BuildWalker(e.H); rosterView = BossView.Attach(this, e); break;
            }
            // the base Render poses these (walker lean, leg swing, tell ball): give a kind that built none a harmless set
            if (body == null) body = PInk.Pivot(transform, "Body", Vector3.zero);
            if (legL == null) legL = PInk.Pivot(transform, "LegL", Vector3.zero);
            if (legR == null) legR = PInk.Pivot(transform, "LegR", Vector3.zero);
            if (tell == null) { tell = PInk.Pivot(transform, "tell", Vector3.zero); tell.gameObject.SetActive(false); }
            if (mark == null) Mark(e.H + 2f);
        }
    }

    // Colours shared by the roster bodies: government red, the hazard band, the red laser.
    public static class RosterLook
    {
        public static readonly Color Hazard = PInk.Hex("ffc21a");
        public static readonly Color Gunmetal = PInk.Hex("3a3d4d");
        public static readonly Color Laser = new Color(1f, 0.16f, 0.2f);
        public const float LineGlow = 0.8f;        // 2.2 tonemapped to pink in captures; 0.8 stays government red
        public static readonly Color LineColour = new Color(1f, 0.1f, 0.14f);

        // A world-space line that glows red; used for the sniper's laser and the boss's slam line.
        public static LineRenderer Line(Transform parent, string name, float width, int points = 2, bool loop = false)
        {
            var lr = new GameObject(name).AddComponent<LineRenderer>();
            lr.transform.SetParent(parent, false);
            lr.useWorldSpace = true; lr.loop = loop; lr.positionCount = points; lr.widthMultiplier = width;
            lr.sharedMaterial = PInk.Glow(new Color(1f, 0.1f, 0.14f), LineGlow, Feel.HlPalette.GovGlow);   // a deep red, not a white-hot pink
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.gameObject.SetActive(false);
            return lr;
        }

        // A ring of points on the ground plane round (x, y, z).
        public static void Ring(LineRenderer lr, float x, float y, float z, float radius)
        {
            int n = lr.positionCount;
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; lr.SetPosition(i, new Vector3(x + Mathf.Cos(a) * radius, y, z + Mathf.Sin(a) * radius)); }
        }
    }
}
// 
