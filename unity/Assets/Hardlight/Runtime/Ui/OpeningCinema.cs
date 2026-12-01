namespace Hardlight.Runtime.Ui
{
    public enum CinemaPhase { Off, Ease, Pulse, Zoom, Fade, Done }

    /// The opening's city map cinematic (kr0 2026-12-01, desk c486cf57): after Dz33's contact the camera eases in on the planet, the Krew's
    /// garage marker pulses amber, the camera zooms into it and the screen fades to the garage. The phases the camera drives (Ease, Zoom) wait for
    /// Advance (the camera's own callback); Pulse and Fade run on Tick. A press only hurries the beat (GDD-D249: nothing here is skipped).
    /// Pure state, no engine types: the map screen reads Phase and drives the world.
    public sealed class OpeningCinema
    {
        public const float PulseTime = 2.0f, FadeTime = 0.4f;
        public CinemaPhase Phase { get; private set; }
        float t;
        public bool Running => Phase != CinemaPhase.Off && Phase != CinemaPhase.Done;
        /// The fade's progress 0..1 (the black over the zoom's last frames).
        public float FadeShare => Phase == CinemaPhase.Fade ? UnityEngine.Mathf.Clamp01(t / FadeTime) : Phase == CinemaPhase.Done ? 1f : 0f;

        public void Start() { Phase = CinemaPhase.Ease; t = 0f; }
        public void Stop() { Phase = CinemaPhase.Off; t = 0f; }

        /// The camera finished its move: Ease goes on to Pulse, Zoom to Fade.
        public void Advance()
        {
            if (Phase == CinemaPhase.Ease) { Phase = CinemaPhase.Pulse; t = 0f; }
            else if (Phase == CinemaPhase.Zoom) { Phase = CinemaPhase.Fade; t = 0f; }
        }

        /// Time for the timed phases; true when the phase changed.
        public bool Tick(float dt)
        {
            var was = Phase;
            if (Phase == CinemaPhase.Pulse) { t += dt; if (t >= PulseTime) { Phase = CinemaPhase.Zoom; t = 0f; } }
            else if (Phase == CinemaPhase.Fade) { t += dt; if (t >= FadeTime) { Phase = CinemaPhase.Done; t = 0f; } }
            return Phase != was;
        }

        /// A press: the timed phase in progress ends now (the camera phases are snapped by the screen).
        public void Hurry()
        {
            if (Phase == CinemaPhase.Pulse) t = PulseTime;
            else if (Phase == CinemaPhase.Fade) t = FadeTime;
        }
    }
}
