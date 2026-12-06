using UnityEngine;

namespace JustChord
{
    public enum Rating { Miss, Good, Perfect }

    /// <summary>
    /// Rates how well the player switched to a chord. The demo uses <see cref="RandomChordJudge"/>;
    /// the real game will plug in a model that looks at the camera / microphone here.
    /// </summary>
    public interface IChordJudge
    {
        /// <summary>Seconds after the chord change at which the rating is asked for.</summary>
        float EvaluationDelay { get; }
        Rating Evaluate(ChordEvent chord, float songTime);
    }

    /// <summary>A judge that listens to the player's strums (Space key in the demo).</summary>
    public interface IStrumReceiver
    {
        void OnStrum(float songTime);
    }

    /// <summary>A judge that can tell how far off the timing was (shown as "WCZEŚNIE / PÓŹNO").</summary>
    public interface ITimingFeedback
    {
        /// <summary>Signed error of the last rated chord in ms (negative = early), or null when there was no strum.</summary>
        float? LastErrorMs { get; }
    }

    public class RandomChordJudge : IChordJudge
    {
        public float EvaluationDelay => Feel.RandomDelay;

        public Rating Evaluate(ChordEvent chord, float songTime)
        {
            float r = Random.value;
            if (r < 0.5f) return Rating.Perfect;
            if (r < 0.83f) return Rating.Good;
            return Rating.Miss;
        }
    }

    public static class Scoring
    {
        public const int PerfectPoints = 1000;
        public const int GoodPoints = 600;
        public const int StarCount = 5;
        /// <summary>Share of the maximum score needed to fill the bar (and get all 5 stars).</summary>
        public const float FullBarShare = 0.85f;

        public static int Points(Rating r) => r == Rating.Perfect ? PerfectPoints : r == Rating.Good ? GoodPoints : 0;
        public static string Label(Rating r) => r == Rating.Perfect ? "PERFECT" : r == Rating.Good ? "GOOD" : "MISS";
        public static Color Color(Rating r) => r == Rating.Perfect ? UIKit.Perfect : r == Rating.Good ? UIKit.Good : UIKit.Miss;
    }
}
