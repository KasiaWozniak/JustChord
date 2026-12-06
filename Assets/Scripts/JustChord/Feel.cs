namespace JustChord
{
    // Ustawienia informacji zwrotnej, zmieniane na żywo w panelu F1.
    // Widoki czytają je w każdej klatce, więc zmiana jest widoczna od razu.
    public static class Feel
    {
        // efekty
        public static bool Particles, RatingText, Easing, Combo, CardReaction, BeatPulse, BeatLines,
            ChangeFlash, SmoothBar, Karaoke, Countdown, InputFeedback, TimingDetail;

        // dźwięk
        public static bool Music, AudioSync;

        // parametry
        public static float Speed;            // prędkość chwytów w px/s
        public static float FxAmount;         // mnożnik liczby cząsteczek
        public static float RandomDelay;      // po ilu sekundach losowy sędzia wystawia ocenę
        public static float PerfectWindowMs;  // dopuszczalny błąd dla PERFECT
        public static float GoodWindowMs;     // dopuszczalny błąd dla GOOD
        public static float InputOffsetMs;    // kalibracja opóźnienia klawiatury
        public static float ClockDriftPct;    // sztuczne rozjechanie zegara (do pokazania synchronizacji z audio)

        public static bool KeyboardJudge;

        static Feel() => Defaults();

        public static void Defaults()
        {
            SetEffects(true);
            Music = AudioSync = true;
            Speed = 260f;
            FxAmount = 1f;
            RandomDelay = 0.45f;
            PerfectWindowMs = 80f;
            GoodWindowMs = 200f;
            InputOffsetMs = 0f;
            ClockDriftPct = 0f;
            KeyboardJudge = false;
        }

        public static void SetEffects(bool on)
        {
            Particles = RatingText = Easing = Combo = CardReaction = BeatPulse = BeatLines = ChangeFlash =
                SmoothBar = Karaoke = Countdown = InputFeedback = TimingDetail = on;
        }
    }
}
