using UnityEngine;

namespace JustChord
{
    public enum Rating { Miss, Good, Perfect }

    // Sędzia ocenia zmianę chwytu. W demie ocena jest losowa,
    // docelowo w tym miejscu podepniemy model, który patrzy na kamerę.
    public interface IChordJudge
    {
        // Ile sekund po zmianie chwytu gra prosi o ocenę.
        float EvaluationDelay { get; }
        Rating Evaluate(ChordEvent chord, float songTime);
    }

    // Sędzia, który dostaje informację o uderzeniu (w demie spacja).
    public interface IStrumReceiver
    {
        void OnStrum(float songTime);
    }

    // Sędzia, który wie, o ile gracz się pomylił.
    public interface ITimingFeedback
    {
        // Błąd ostatniej oceny w ms (ujemny = za wcześnie) albo null, gdy nie było uderzenia.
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
        // Jaka część maksymalnego wyniku wypełnia cały słupek (5 gwiazdek).
        public const float FullBarShare = 0.85f;

        public static int Points(Rating r) => r == Rating.Perfect ? PerfectPoints : r == Rating.Good ? GoodPoints : 0;
        public static string Label(Rating r) => r == Rating.Perfect ? "PERFECT" : r == Rating.Good ? "GOOD" : "MISS";
        public static Color Color(Rating r) => r == Rating.Perfect ? UIKit.Perfect : r == Rating.Good ? UIKit.Good : UIKit.Miss;

        public static float Progress(int score, int maxScore) => Mathf.Clamp01(score / (maxScore * FullBarShare));
        public static int Stars(int score, int maxScore) => Mathf.FloorToInt(Progress(score, maxScore) * StarCount + 0.0001f);
    }
}
