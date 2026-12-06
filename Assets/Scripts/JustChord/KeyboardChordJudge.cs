using System.Collections.Generic;
using UnityEngine;

namespace JustChord
{
    /// <summary>
    /// WARSZTAT — wersja końcowa (tag git „warsztat-koniec”).
    /// Sędzia, który ocenia gracza na podstawie tego, KIEDY wcisnął spację względem momentu zmiany chwytu.
    /// Włączasz go w panelu F1 („Ocena: Klawiatura”). Okna czasowe i kalibrację ustawiasz suwakami.
    /// </summary>
    public class KeyboardChordJudge : IChordJudge, IStrumReceiver, ITimingFeedback
    {
        // Czasy (w sekundach utworu) wszystkich wciśnięć spacji, które jeszcze nie zostały „zużyte”.
        readonly List<float> _strums = new List<float>();

        public float? LastErrorMs { get; private set; }

        // 1. Ocena czeka, aż minie okno GOOD — spóźnione uderzenie też ma szansę się zaliczyć.
        public float EvaluationDelay => Feel.GoodWindowMs / 1000f + 0.02f;

        // 2. Zapamiętujemy czas uderzenia, odejmując opóźnienie sprzętu (kalibracja wejścia).
        public void OnStrum(float songTime)
        {
            _strums.Add(songTime - Feel.InputOffsetMs / 1000f);
        }

        // 3. Szukamy uderzenia najbliższego chwili zmiany chwytu i porównujemy błąd z oknami.
        public Rating Evaluate(ChordEvent chord, float songTime)
        {
            float window = Feel.GoodWindowMs / 1000f;
            float? best = null;
            foreach (float t in _strums)
            {
                float error = t - chord.Start;                  // < 0 = za wcześnie, > 0 = za późno
                if (Mathf.Abs(error) > window) continue;
                if (best == null || Mathf.Abs(error) < Mathf.Abs(best.Value)) best = error;
            }

            // Uderzenia sprzed końca okna są „zużyte” — nie mogą zaliczyć kolejnego akordu.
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
