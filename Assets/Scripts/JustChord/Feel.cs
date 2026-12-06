namespace JustChord
{
    /// <summary>
    /// Live-tweakable switches for every layer of player feedback, edited from the workshop panel (F1).
    /// Each view reads these values every frame, so changes are visible immediately.
    /// </summary>
    public static class Feel
    {
        // --- feedback layers ---
        public static bool Particles, RatingText, Easing, Combo, CardReaction, BeatPulse, BeatLines,
            ChangeFlash, SmoothBar, Karaoke, Countdown, Ambient, TimelineMarkers, InputFeedback,
            TimingDetail, DurationBracket, Music, AudioSync;

        // --- parameters ---
        public static float Speed;            // px/s of the chord lane
        public static float FxIntensity;      // particle amount multiplier
        public static float RandomDelay;      // s after the change when the random judge rates
        public static float PerfectWindowMs;  // keyboard judge: |error| for PERFECT
        public static float GoodWindowMs;     // keyboard judge: |error| for GOOD
        public static float InputOffsetMs;    // keyboard judge: latency calibration
        public static float ClockDriftPct;    // artificial drift of the frame clock (audio sync demo)

        // --- judge ---
        public static bool KeyboardJudge;

        static Feel() => Defaults();

        public static void Defaults()
        {
            SetLayers(true);
            Speed = 260f;
            FxIntensity = 1f;
            RandomDelay = 0.45f;
            PerfectWindowMs = 80f;
            GoodWindowMs = 200f;
            InputOffsetMs = 0f;
            ClockDriftPct = 0f;
        }

        /// <summary>Turns every purely presentational feedback layer on or off (music and audio sync stay on).</summary>
        public static void SetLayers(bool on)
        {
            Particles = RatingText = Easing = Combo = CardReaction = BeatPulse = BeatLines = ChangeFlash =
                SmoothBar = Karaoke = Countdown = Ambient = TimelineMarkers = InputFeedback = TimingDetail =
                    DurationBracket = on;
            Music = AudioSync = true;
        }
    }
}
