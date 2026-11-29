using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Hardlight.Runtime.Ui
{
    // What sits behind the title's logo. Swappable: Loop (the default since UI S4, kr0's 11-16 canon ASSET-052 r6) plays the Krew garage
    // loop (or the rooftop one) full-bleed; LiveGarage frames the 3D garage bay as a high three-quarter cutaway, where GarageCrew moves;
    // CityOrbit is the old slow orbit over the district; Still shows one picture full-bleed. A view: it only moves the camera and shows a
    // picture or a video.
    //
    // The loop (TDD: VideoPlayer, VP8): the canon MP4s are transcoded once to VP8 WebM without audio (Unity's Linux player does not decode
    // H.264) and live in Art/Title as VideoClips, referenced by Resources/Ui/Title/TitleLoops (the posters sit beside it). A VideoPlayer renders into a RenderTexture shown on the full-bleed RawImage. The
    // canon poster shows first, and stays when reduced effects are on, in batch mode, when the clip errors or is not prepared within
    // PrepareTimeout. Hiding the title stops the player and releases the RenderTexture; the 3D garage is off while the loop shows.
    public sealed class TitleBackdrop
    {
        public enum Mode { Loop, LiveGarage, CityOrbit, Still }
        public enum Clip { Garage, Rooftop }

        public Mode Current { get; private set; } = Mode.Loop;
        public Clip LoopClip { get; private set; } = Clip.Garage;
        public RawImage Image { get; private set; }
        public VideoPlayer Player { get; private set; }
        public RenderTexture Target { get; private set; }
        /// True from Begin until the clip has started (the poster shows meanwhile).
        public bool Preparing { get; private set; }
        /// True while the video, not the poster, is on screen.
        public bool Playing { get; private set; }
        /// Why the poster stayed (null while the video plays or prepares): reduced, batch, error, timeout, missing.
        public string FallbackReason { get; private set; }
        /// Tests set this to run the player in batch mode (where the poster otherwise stays).
        public bool ForceVideo;
        public System.Action FirstFrame;                   // the juicer's hook: the poster crossfades to the first video frame
        Texture2D poster; float waited;

        public const string GaragePoster = "Ui/Title/garage-poster", RooftopPoster = "Ui/Title/rooftop-poster";
        public const float PrepareTimeout = 2f;
        public const int Width = 1920, Height = 1080;

        // the bay from the front right and above, the mech right of centre, the logo's corner on the open floor
        public static readonly Vector3 GarageCam = new Vector3(15f, 12.5f, -19f), GarageLook = new Vector3(-5.5f, 3.2f, 4.5f);
        public const float GarageFov = 50f, OrbitFov = 45f, OrbitRadius = 190f;
        public static readonly Vector3 OrbitCentre = new Vector3(96f, 10f, 96f);

        /// The garage must be shown while the title is up (LiveGarage only).
        public bool NeedsGarage => Current == Mode.LiveGarage;
        /// The 3D district is visible behind the title (CityOrbit only).
        public bool NeedsWorld => Current == Mode.CityOrbit;
        /// The picture covers the whole screen (a loop or its poster, a still): the 3D camera can be off.
        public bool CoversScreen => Image != null && Image.gameObject.activeSelf && Image.texture != null && (Current == Mode.Loop || Current == Mode.Still);

        /// The poster stays (pure): reduced effects, batch mode, a player error, or not prepared within PrepareTimeout.
        public static bool KeepPoster(bool reduced, bool batch, bool error, float waited, bool prepared)
            => reduced || batch || error || (!prepared && waited >= PrepareTimeout);

        /// The clip for a loop, from TitleLoops (null when the asset or the clip is missing: the poster stays).
        public static VideoClip ClipFor(Clip c) { var refs = TitleLoops.Get(); return refs != null ? refs.For(c) : null; }
        public static string PosterPath(Clip c) => c == Clip.Rooftop ? RooftopPoster : GaragePoster;

        /// Builds the full-bleed picture (and the video player on it) as the first child of the title's root, behind everything.
        public void Attach(RectTransform root)
        {
            var go = new GameObject("Backdrop", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(root, false); go.transform.SetAsFirstSibling();
            var rt = (RectTransform)go.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            Image = go.GetComponent<RawImage>(); Image.raycastTarget = false;
            go.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            Player = go.AddComponent<VideoPlayer>();
            Player.playOnAwake = false; Player.isLooping = true; Player.skipOnDrop = true; Player.waitForFirstFrame = true;
            Player.renderMode = VideoRenderMode.RenderTexture; Player.audioOutputMode = VideoAudioOutputMode.None; Player.source = VideoSource.VideoClip;
            Player.errorReceived += (p, msg) => { Debug.LogWarning("[Hardlight] title loop: " + msg); Fallback("error"); };
            Player.prepareCompleted += p => { if (Preparing) p.Play(); };
            Player.started += p =>
            {
                if (!Preparing) return;
                if (Feel.FeelSettings.Reduced) { Fallback("reduced"); return; }   // reduced effects came on while it prepared: the poster stays
                Preparing = false; Playing = true; FallbackReason = null; Image.texture = Target; FirstFrame?.Invoke();   // late or not, the clip crossfades in
            };
            Set(Current, null);
        }

        public void Set(Mode mode, Texture2D still) => Set(mode, still, LoopClip);

        public void Set(Mode mode, Texture2D still, Clip clip)
        {
            End();
            LoopClip = clip;
            Current = mode == Mode.Still && still == null ? Mode.LiveGarage : mode;   // a Still with no picture falls back to the live bay
            if (Image == null) return;
            if (Current == Mode.Loop) { poster = Resources.Load<Texture2D>(PosterPath(clip)); Show(poster); }
            else Show(Current == Mode.Still ? still : null);
        }

        void Show(Texture tex)
        {
            Image.texture = tex;
            Image.gameObject.SetActive(tex != null);
            var fit = Image.GetComponent<AspectRatioFitter>();
            if (fit != null && tex != null) fit.aspectRatio = tex.width / (float)Mathf.Max(1, tex.height);
        }

        /// The title shows: in Loop mode the poster goes up and the clip prepares (unless the poster must stay).
        public void Begin()
        {
            if (Image == null || Current != Mode.Loop) return;
            End();
            if (poster == null) poster = Resources.Load<Texture2D>(PosterPath(LoopClip));
            Show(poster);
            FallbackReason = null; waited = 0f;
            bool reduced = Feel.FeelSettings.Reduced, batch = Application.isBatchMode && !ForceVideo;
            if (KeepPoster(reduced, batch, false, 0f, false)) { Fallback(reduced ? "reduced" : "batch"); return; }
            var clip = ClipFor(LoopClip);
            if (clip == null) { Fallback("missing"); return; }
            Target = new RenderTexture(Width, Height, 0, RenderTextureFormat.ARGB32) { name = "TitleLoop" };
            Target.Create();
            Player.clip = clip; Player.targetTexture = Target;
            if (!Image.gameObject.activeSelf) Image.gameObject.SetActive(true);   // a VideoPlayer on an inactive object does not prepare (a missing poster)
            Preparing = true;
            Player.Prepare();
        }

        /// Per frame (the title's Update, unscaled): the prepare timeout. Verifier F3 (a cold launch never played the loop): a slow prepare keeps the
        /// poster up past PrepareTimeout but no longer stops the player, so the clip still crossfades in when it is ready (while the title is up);
        /// a load hitch counts as at most MaxTickDt.
        public const float MaxTickDt = 0.1f;
        public bool LateClip => Preparing && FallbackReason == "timeout";
        public void Tick(float dt)
        {
            if (!Preparing) return;
            waited += Mathf.Min(dt, MaxTickDt);
            if (FallbackReason == null && KeepPoster(false, false, false, waited, Player != null && Player.isPrepared)) FallbackReason = "timeout";   // the poster stays; the player keeps preparing
        }

        void Fallback(string why)
        {
            FallbackReason = why;
            StopPlayer();
            if (Image != null && Current == Mode.Loop) Show(poster);
        }

        /// The title hides: the player stops and the RenderTexture is released.
        public void End() { StopPlayer(); }

        void StopPlayer()
        {
            Preparing = false; Playing = false;
            if (Player != null) { Player.Stop(); Player.targetTexture = null; }
            if (Target != null)
            {
                if (Image != null && Image.texture == Target) Image.texture = poster;
                Target.Release();
                if (Application.isPlaying) Object.Destroy(Target); else Object.DestroyImmediate(Target);
                Target = null;
            }
        }

        /// The camera for a mode. Pure: `orbit` is the orbit angle in degrees (CityOrbit, Still and Loop keep the city turning behind).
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
