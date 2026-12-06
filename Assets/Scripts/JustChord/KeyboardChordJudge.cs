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

        // TODO 1: ocena powinna poczekać do końca okna GOOD (Feel.GoodWindowMs jest w milisekundach)
        public float EvaluationDelay => 0.25f;

        // TODO 2: zapisz czas uderzenia, uwzględniając kalibrację (Feel.InputOffsetMs)
        public void OnStrum(float songTime)
        {
        }

        // TODO 3: znajdź uderzenie najbliższe chord.Start, zapisz błąd w ms,
        // usuń wykorzystane uderzenia i zwróć Perfect, Good albo Miss według okien z Feel
        public Rating Evaluate(ChordEvent chord, float songTime)
        {
            LastErrorMs = null;
            return Rating.Miss;
        }
    }
}
