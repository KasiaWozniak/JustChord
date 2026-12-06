using System.Collections.Generic;

namespace JustChord
{
    /// <summary>
    /// WARSZTAT — punkt startowy live codingu.
    /// Sędzia, który ocenia gracza na podstawie tego, KIEDY wcisnął spację względem momentu zmiany chwytu.
    /// Włączasz go w panelu F1 („Ocena: Klawiatura”). Gotowa wersja jest na tagu git „warsztat-koniec”.
    /// </summary>
    public class KeyboardChordJudge : IChordJudge, IStrumReceiver, ITimingFeedback
    {
        // Czasy (w sekundach utworu) wszystkich wciśnięć spacji, które jeszcze nie zostały „zużyte”.
        readonly List<float> _strums = new List<float>();

        public float? LastErrorMs { get; private set; }

        // TODO 1: ocena musi poczekać, aż minie okno GOOD (spóźnione wciśnięcie też się liczy).
        //         Podpowiedź: Feel.GoodWindowMs jest w milisekundach.
        public float EvaluationDelay => 0.25f;

        // TODO 2: zapamiętaj czas wciśnięcia, uwzględniając kalibrację opóźnienia (Feel.InputOffsetMs).
        public void OnStrum(float songTime)
        {
        }

        // TODO 3: znajdź wciśnięcie najbliższe chord.Start, policz błąd w ms,
        //         usuń zużyte wciśnięcia i zwróć Perfect / Good / Miss według okien z Feel.
        public Rating Evaluate(ChordEvent chord, float songTime)
        {
            LastErrorMs = null;
            return Rating.Miss;
        }
    }
}
