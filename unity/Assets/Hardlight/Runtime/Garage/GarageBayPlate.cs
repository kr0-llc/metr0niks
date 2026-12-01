using UnityEngine;

namespace Hardlight.Runtime.Garage
{
    // The painted bay behind the frame (garage rework r3, kr0 2026-11-21: "the background also doesn't match"; ASSET-082 r3 bay plate):
    // a camera-locked quad far behind the frame that fills the view like the concept (envelope: cropped, never stretched, at 16:9, 16:10
    // and 21:9), the built 3D room hidden while it is up (the crew live in the webcam feeds now), and the 3D frame stood on the painted
    // turntable every frame: the ray through the painted pad's centre meets the bay floor, and the frame's root goes there. Rain falls in
    // the open shutter. Views only.
    public sealed class GarageBayPlate : MonoBehaviour
    {
        public const string PlatePath = "Ui/Garage/bay-plate";
        /// The painted turntable's top centre on the plate (from its left and its bottom, 0..1), measured on the 2752 x 1536 plate.
        public const float PadU = 0.5105f, PadV = 0.15f;   // kr0 2026-11-21: the frame a little further back, on the pad's centre
        /// The open shutter's opening on the plate (u from the left, v from the bottom), where the rain falls.
        public const float RainU0 = 0.112f, RainU1 = 0.335f, RainV0 = 0.33f, RainV1 = 0.645f;
        /// How far the plate stands behind the frame's turntable (close enough that the district below the bay never comes between).
        public const float Behind = 9f, RainSpeed = 1.4f;
        /// The frame's soles over its root on the turntable (GarageMech.PadLift less the 0.44 m the soles reach below the rig's origin).
        public const float SoleY = GarageMech.PadLift - 0.44f;
        /// The frame's size on the painted pad (P2: about two thirds of the screen's height, its arms clear of the data column).
        public const float MechScale = 1.0f;   // kr0 2026-11-23 (17921464): "i want to see more of the mech", 0.88 before

        static GarageBayPlate current;
        /// True while the painted bay is behind the frame.
        public static bool Up => current != null && current.up;
        public static GarageBayPlate Current => current;

        /// Feedback I2 (kr0 2026-11-22, "kr0 as graffiti somewhere in the garage background, an easter egg"): KR0 sprayed on the tagged wall
        /// beside the shutter (with the Krew's gear and triangle), its 0 brand pink with the slash behind it. It replaces the tag on the pad's front lip (2026-11-21). The decal's centre
        /// on the plate (u from the left, v from the foot), its width as a share of the plate's width, and how much of its paint shows.
        public const string GraffitiPath = "Ui/Garage/graffiti-kr0";
        /// kr0 2026-12-01 (68c5cafd, "kr0 can [be] smaller and hidden. it's an easter egg"): less than half the size, faded, lower on the same wall (was 0.385, 0.605, 0.08, 0.8).
        public const float GraffitiU = 0.372f, GraffitiV = 0.55f, GraffitiW = 0.034f, GraffitiAlpha = 0.5f;
        Transform graffiti;
        public Transform Graffiti => graffiti;
        Camera cam; GarageMech mech; GarageStage stage; Transform quad, rain; Material rainMat; Texture2D plate; float plateAspect = 2752f / 1536f; bool up;
        public Transform Quad => quad;

        /// The plate's size at distance d that covers a camera's view (vertical fov in degrees, width over height), never stretched:
        /// the plate keeps its own aspect and the side that overflows is cropped.
        public static Vector2 Cover(float fovDeg, float camAspect, float plateAspect, float d)
        {
            float h = 2f * d * Mathf.Tan(fovDeg * 0.5f * Mathf.Deg2Rad), w = h * camAspect;
            return w / h > plateAspect ? new Vector2(w, w / plateAspect) : new Vector2(h * plateAspect, h);
        }

        /// Where the painted pad's centre is, in the camera's frame (the plate's centre at `offset` on the view at distance d).
        public static Vector3 PadLocal(Vector2 size, Vector2 offset, float d) => new Vector3(offset.x + (PadU - 0.5f) * size.x, offset.y + (PadV - 0.5f) * size.y, d);

        /// r4 (kr0 2026-11-21: "the model should be moved a bit to the left" for the wider data column): the plate slides left by this
        /// share of the view's width, the pad and the frame with it.
        public const float ShiftX = -0.05f;

        /// The plate's size and its centre's offset on the view at distance d: slid by ShiftX, grown just enough to still cover the view
        /// (never stretched), and raised so the pad keeps its height on screen where the growth allows.
        public static void Layout(float fovDeg, float camAspect, float plateAspect, float d, out Vector2 size, out Vector2 offset)
        {
            float h = 2f * d * Mathf.Tan(fovDeg * 0.5f * Mathf.Deg2Rad), w = h * camAspect;
            size = Cover(fovDeg, camAspect, plateAspect, d);
            float dx = ShiftX * w, grow = Mathf.Max(1f, (w + 2f * Mathf.Abs(dx)) / size.x);
            var big = size * grow;
            float room = Mathf.Max(0f, (big.y - h) / 2f), dy = Mathf.Clamp(-(PadV - 0.5f) * (big.y - h), -room, room);   // sign-off pass (game-feel GF-2): measured from the view's height, so at 21:9 (plate fitted to the width) the pad keeps its 16:9 height and the frame its size, feet on screen
            size = big; offset = new Vector2(dx, dy);
        }

        /// Puts the painted bay up or down (the garage screen calls this when it shows or hides, and when the backdrop setting changes).
        /// False when the plate could not load: the built 3D bay stays as the fallback.
        public static bool Set(bool on, Camera cam, GarageMech mech, GarageStage stage)
        {
            if (on && cam == null) on = false;
            if (current == null)
            {
                if (!on) { if (stage != null) stage.ShowRoom(true); return false; }
                var tex = Resources.Load<Texture2D>(PlatePath);
                if (tex == null) return false;
                current = new GameObject("bay plate").AddComponent<GarageBayPlate>();
                current.plate = tex; current.plateAspect = tex.width / (float)Mathf.Max(1, tex.height);
            }
            current.Apply(on, cam, mech, stage);
            return on;
        }

        void Apply(bool on, Camera c, GarageMech m, GarageStage s)
        {
            if (on && (quad == null || cam != c)) Build(c);
            cam = c != null ? c : cam; mech = m != null ? m : mech; stage = s != null ? s : stage;
            up = on;
            if (quad != null) quad.gameObject.SetActive(on);
            if (stage != null) stage.ShowRoom(!on);
            if (!on && mech != null) mech.transform.localPosition = Vector3.zero;   // back on the built turntable
            if (mech != null) mech.transform.localScale = Vector3.one * (on ? MechScale : 1f);
            if (on) Place();
        }

        /// The shader the plate, its rain and the graffiti draw with. The built-in Unlit/Transparent Cutout they used was stripped from
        /// the player build, so the web garage had no background (feedback B2, 2026-11-22).
        public const string CardShader = "Hardlight/Card";

        static Material Unlit(Texture tex, string name)
        {
            var sh = HlShaderRefs.Find(CardShader);   // an unlit card, its own ink is the shading (in HlShaderRefs, so the web build has it: B2)
            if (sh == null) return null;
            var m = new Material(sh) { name = name, mainTexture = tex };
            if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0.5f);
            return m;
        }

        static Transform Card(Transform parent, string name, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            var col = go.GetComponent<Collider>(); if (col != null) { if (Application.isPlaying) Destroy(col); else DestroyImmediate(col); }
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go.transform;
        }

        void Build(Camera c)
        {
            if (quad != null) { if (Application.isPlaying) Destroy(quad.gameObject); else DestroyImmediate(quad.gameObject); }
            quad = Card(c.transform, "bay plate", Unlit(plate, "garage bay plate"));
            // the unlit card writes no depth, and the ink pass paints its sky wherever depth is empty: a plain ink card just behind the
            // plate fills the depth (its colour never shows; the plate draws over it), so the bay reads as a wall, and the frame's outline
            // still finds its silhouette against it
            var ink = HlShaderRefs.Find("Hardlight/InkLit");
            if (ink != null)
            {
                // feedback f112ddaa ("what is this bubble thing"): InkLit fades a blocker out round the district's hidden mech (_SeeThrough 1 by
                // default), so the depth card had a round hole there and the ink pass painted its sky through it: the disc by the frame's foot.
                // The card is an actor-style wall (_SeeThrough 0), so it never clips.
                var depthMat = new Material(ink) { name = "garage bay plate depth", color = new Color(0.08f, 0.07f, 0.12f) };
                if (depthMat.HasProperty("_SeeThrough")) depthMat.SetFloat("_SeeThrough", 0f);
                var back = Card(quad, "bay plate depth", depthMat);
                back.localPosition = new Vector3(0f, 0f, 0.6f); back.localScale = new Vector3(1.02f, 1.02f, 1f);
            }
            // I2: the kr0 graffiti, a soft decal on the plate (alpha blended, no depth write, so the ink outline never rings it)
            var gtex = Resources.Load<Texture2D>(GraffitiPath);
            var gm = gtex != null ? Unlit(gtex, "garage kr0 graffiti") : null;
            if (gm != null)
            {
                gm.SetFloat("_Cutoff", 0.01f); gm.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                gm.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); gm.SetFloat("_ZWrite", 0f);
                gm.color = new Color(1f, 1f, 1f, GraffitiAlpha); gm.renderQueue = 3000;
                graffiti = Card(quad, "kr0 graffiti", gm);
                float gw = GraffitiW, gh = GraffitiW * plateAspect * gtex.height / Mathf.Max(1f, gtex.width);   // a share of the plate's height
                graffiti.localPosition = new Vector3(GraffitiU - 0.5f, GraffitiV - 0.5f, -0.05f); graffiti.localScale = new Vector3(gw, gh, 1f);
            }
            rainMat = Unlit(RainTexture(), "garage bay rain");
            if (rainMat != null) rainMat.mainTextureScale = new Vector2(3f, 1.6f);
            rain = Card(quad, "shutter rain", rainMat);
            rain.localPosition = new Vector3((RainU0 + RainU1) / 2f - 0.5f, (RainV0 + RainV1) / 2f - 0.5f, -0.5f);
            rain.localScale = new Vector3(RainU1 - RainU0, RainV1 - RainV0, 1f);
            rain.gameObject.SetActive(false);   // disabled per feedback: no shutter rain scrolling behind garage menu
        }

        // a few thin pale streaks on a clear tile, tiled and scrolled down over the shutter
        static Texture2D rainTex;
        static Texture2D RainTexture()
        {
            if (rainTex != null) return rainTex;
            const int w = 64, h = 128;
            var px = new Color32[w * h]; var rng = new System.Random(11);
            for (int k = 0; k < 9; k++)
            {
                int x = rng.Next(w), y0 = rng.Next(h), len = 10 + rng.Next(14);
                for (int j = 0; j < len; j++) px[((y0 + j) % h) * w + x] = new Color32(200, 225, 255, 255);
            }
            rainTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "garage rain", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
            rainTex.SetPixels32(px); rainTex.Apply(false, false);
            return rainTex;
        }

        void LateUpdate()
        {
            if (!up) return;
            Place();
        }

        // the plate's distance, along the lens's view: where the ray through the painted pad meets the bay floor (the frame's depth),
        // plus Behind. The ray's direction does not depend on the distance, so it is taken at 1 m.
        float PlateDist(Camera c)
        {
            float floorY = (mech != null && mech.transform.parent != null ? mech.transform.parent.position.y : c.transform.position.y - 5f) + SoleY * MechScale;
            Layout(c.fieldOfView, c.aspect, plateAspect, 1f, out var sz1, out var off1);
            var dir = c.transform.TransformDirection(PadLocal(sz1, off1, 1f));
            float depth = dir.y < -1e-3f ? (floorY - c.transform.position.y) / dir.y : 15f;   // the ray's local z is 1, so this is the depth
            return Mathf.Clamp(depth, 4f, 40f) + Behind;
        }

        /// Sizes the plate to the view and stands the frame on the painted pad.
        void Place()
        {
            if (cam == null || quad == null) return;
            float d = Mathf.Min(PlateDist(cam), cam.farClipPlane * 0.9f);
            Layout(cam.fieldOfView, cam.aspect, plateAspect, d, out var size, out var off);
            quad.localPosition = new Vector3(off.x, off.y, d); quad.localRotation = Quaternion.identity; quad.localScale = new Vector3(size.x, size.y, 1f);
            if (mech == null) return;
            var at = cam.transform.TransformPoint(PadLocal(size, off, d)); var o = cam.transform.position; var dir = at - o;
            float floorY = (mech.transform.parent != null ? mech.transform.parent.position.y : 0f) + SoleY * MechScale;
            if (dir.y > -1e-3f) return;
            mech.transform.position = o + dir * ((floorY - o.y) / dir.y) - Vector3.up * (SoleY * MechScale);   // the soles (not the root) on the painted pad's top
        }

        void OnDestroy()
        {
            if (current == this) current = null;
            if (quad != null) Destroy(quad.gameObject);
        }
    }
}
