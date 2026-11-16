using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.Ui
{
    // What sits behind the title's logo (ASSET-054 r1-a, kr0 2026-11-03: "the concept art animated like a diorama"). Swappable:
    // LiveGarage (default) frames the garage bay as a high three-quarter cutaway, where GarageCrew already moves, until the ASSET-052
    // diorama lands; CityOrbit is the old slow orbit over the district; Still shows one picture full-bleed. A view: it only moves the
    // camera and shows an image.
    public sealed class TitleBackdrop
    {
        public enum Mode { LiveGarage, CityOrbit, Still }

        public Mode Current { get; private set; } = Mode.LiveGarage;
        public RawImage Image { get; private set; }

        // the bay from the front right and above, the mech right of centre, the logo's corner on the open floor
        public static readonly Vector3 GarageCam = new Vector3(15f, 12.5f, -19f), GarageLook = new Vector3(-5.5f, 3.2f, 4.5f);
        public const float GarageFov = 50f, OrbitFov = 45f, OrbitRadius = 190f;
        public static readonly Vector3 OrbitCentre = new Vector3(96f, 10f, 96f);

        /// The garage must be shown while the title is up (LiveGarage only).
        public bool NeedsGarage => Current == Mode.LiveGarage;

        /// Builds the full-bleed picture (hidden unless Still) as the first child of the title's root, behind everything.
        public void Attach(RectTransform root)
        {
            var go = new GameObject("Backdrop", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(root, false); go.transform.SetAsFirstSibling();
            var rt = (RectTransform)go.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            Image = go.GetComponent<RawImage>(); Image.raycastTarget = false;
            go.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            Set(Current, null);
        }

        public void Set(Mode mode, Texture2D still)
        {
            Current = mode == Mode.Still && still == null ? Mode.LiveGarage : mode;   // a Still with no picture falls back to the live bay
            if (Image == null) return;
            Image.texture = Current == Mode.Still ? still : null;
            Image.gameObject.SetActive(Current == Mode.Still);
            var fit = Image.GetComponent<AspectRatioFitter>();
            if (fit != null && still != null) fit.aspectRatio = still.width / (float)Mathf.Max(1, still.height);
        }

        /// The camera for a mode. Pure: `orbit` is the orbit angle in degrees (CityOrbit and Still keep the city turning behind).
        public static void Pose(Mode mode, Vector3 garagePos, float orbit, out Vector3 pos, out Quaternion rot, out float fov)
        {
            if (mode == Mode.LiveGarage)
            {
                pos = garagePos + GarageCam;
                rot = Quaternion.LookRotation(garagePos + GarageLook - pos, Vector3.up);
                fov = GarageFov;
                return;
            }
            rot = Quaternion.Euler(28f, orbit, 0);
            pos = OrbitCentre - rot * Vector3.forward * OrbitRadius;
            fov = OrbitFov;
        }

        public void Place(Camera cam, Vector3 garagePos, float orbit)
        {
            Pose(Current, garagePos, orbit, out var p, out var r, out var f);
            cam.transform.SetPositionAndRotation(p, r); cam.fieldOfView = f;
        }
    }
}
