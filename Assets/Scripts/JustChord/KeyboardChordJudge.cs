using System.Collections.Generic;
using UnityEngine;

namespace JustChord
{
    // Ocenia, kiedy gracz wcisnął spację względem momentu zmiany chwytu.
    // Włącza się go w panelu F1, tam też są suwaki okien czasowych i kalibracji.
    public class KeyboardChordJudge : IChordJudge, IStrumReceiver, ITimingFeedback
    {
        // czasy uderzeń (w sekundach piosenki), które jeszcze nie zostały ocenione
        readonly List<float> _strums = new List<float>();

        public float? LastErrorMs { get; private set; }

        // Czekamy do końca okna GOOD, żeby spóźnione uderzenie też mogło się zaliczyć.
        public float EvaluationDelay => Feel.GoodWindowMs / 1000f + 0.02f;

        public void OnStrum(float songTime)
        {
            // odejmujemy opóźnienie sprzętu ustawione w kalibracji
            _strums.Add(songTime - Feel.InputOffsetMs / 1000f);
        }

        public Rating Evaluate(ChordEvent chord, float songTime)
        {
            float window = Feel.GoodWindowMs / 1000f;
            float? best = null;
            foreach (float t in _strums)
            {
                float error = t - chord.Start; // ujemny = za wcześnie
                if (Mathf.Abs(error) > window) continue;
                if (best == null || Mathf.Abs(error) < Mathf.Abs(best.Value)) best = error;
            }

            // te uderzenia już wykorzystaliśmy, nie mogą zaliczyć następnego akordu
            _strums.RemoveAll(t => t <= chord.Start + window);

            LastErrorMs = best * 1000f;
            if (best == null) return Rating.Miss;

            float ms = Mathf.Abs(best.Value) * 1000f;
            if (ms <= Feel.PerfectWindowMs) return Rating.Perfect;
            if (ms <= Feel.GoodWindowMs) return Rating.Good;
            return Rating.Miss;
        }
    }
}
