using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace JustChord
{
    // Chwyt gitarowy. Tablice idą od niskiej struny E (indeks 0) do wysokiej E (indeks 5).
    public class ChordShape
    {
        public string Id;        // oznaczenie w zapisie piosenki, np. "Em"
        public string Name;      // nazwa wyświetlana graczowi, np. "e-moll"
        public int[] Frets;      // -1 = wyciszona, 0 = pusta, n = numer progu
        public int[] Fingers;    // który palec, 0 = żaden
        public Color Color;
        public int BassMidi;     // dźwięk basu w podkładzie

        public static readonly int[] OpenMidi = { 40, 45, 50, 55, 59, 64 }; // E2 A2 D3 G3 B3 E4
        public static readonly string[] StringNames = { "E", "A", "D", "G", "H", "E" };
    }

    public static class Chords
    {
        public static readonly Dictionary<string, ChordShape> All = new Dictionary<string, ChordShape>
        {
            ["G"] = new ChordShape { Id = "G", Name = "G-dur", Frets = new[] { 3, 2, 0, 0, 0, 3 }, Fingers = new[] { 2, 1, 0, 0, 0, 3 }, Color = UIKit.Hex("#FF4FA3"), BassMidi = 43 },
            ["D"] = new ChordShape { Id = "D", Name = "D-dur", Frets = new[] { -1, -1, 0, 2, 3, 2 }, Fingers = new[] { 0, 0, 0, 1, 3, 2 }, Color = UIKit.Hex("#4FB8FF"), BassMidi = 38 },
            ["C"] = new ChordShape { Id = "C", Name = "C-dur", Frets = new[] { -1, 3, 2, 0, 1, 0 }, Fingers = new[] { 0, 3, 2, 0, 1, 0 }, Color = UIKit.Hex("#FFA53F"), BassMidi = 36 },
            ["Em"] = new ChordShape { Id = "Em", Name = "e-moll", Frets = new[] { 0, 2, 2, 0, 0, 0 }, Fingers = new[] { 0, 2, 3, 0, 0, 0 }, Color = UIKit.Hex("#9B7BFF"), BassMidi = 40 },
            ["Am"] = new ChordShape { Id = "Am", Name = "a-moll", Frets = new[] { -1, 0, 2, 2, 1, 0 }, Fingers = new[] { 0, 0, 2, 3, 1, 0 }, Color = UIKit.Hex("#3FE0A0"), BassMidi = 45 },
        };
    }

    // Jeden akord, na który gracz ma zmienić chwyt. To właśnie on jest oceniany.
    public class ChordEvent
    {
        public int Index;
        public ChordShape Chord;
        public float Start, End;
        public float Duration => End - Start;
    }

    public class LyricWord
    {
        public string Text;
        public float Time;
        public ChordShape ChordAbove; // akord zmieniany na tym słowie albo null
    }

    public class LyricLine
    {
        public readonly List<LyricWord> Words = new List<LyricWord>();
        public float Start, End;
    }

    public class Song
    {
        public string Title;
        public float Bpm;
        public int BeatsPerBar = 4;
        public int IntroBars = 2;          // takt 1: hi-hat, takt 2: odliczanie
        public readonly List<ChordEvent> Chords = new List<ChordEvent>();
        public readonly List<LyricLine> Lines = new List<LyricLine>();
        public readonly List<(float time, ChordShape chord, bool lastBar)> Bars = new List<(float, ChordShape, bool)>();
        public float Length;               // w sekundach, razem z wybrzmieniem
        public float ChartEnd;             // koniec ostatniego akordu

        public float BeatDur => 60f / Bpm;
        public float BarDur => BeatDur * BeatsPerBar;

        static readonly Regex Segment = new Regex(@"\[(\w+)(?::(\d+))?\]([^\[]*)");

        // Buduje piosenkę z linijek w formacie "[G]Wieczór, gitara [D]i ja,".
        // Każdy [akord] zaczyna nowy takt ([G:2] = dwa takty), a słowa rozkładają się po tym takcie.
        public static Song Parse(string title, float bpm, string[] lines)
        {
            var song = new Song { Title = title, Bpm = bpm };
            float t = song.IntroBars * song.BarDur;
            foreach (var raw in lines)
            {
                var line = new LyricLine { Start = t };
                foreach (Match m in Segment.Matches(raw))
                {
                    var chord = JustChord.Chords.All[m.Groups[1].Value];
                    int bars = m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : 1;
                    float dur = bars * song.BarDur;

                    for (int b = 0; b < bars; b++) song.Bars.Add((t + b * song.BarDur, chord, false));

                    var last = song.Chords.Count > 0 ? song.Chords[song.Chords.Count - 1] : null;
                    // ten sam akord dwa razy z rzędu to jedna zmiana chwytu, nie dwie
                    if (last != null && last.Chord == chord) last.End = t + dur;
                    else song.Chords.Add(new ChordEvent { Index = song.Chords.Count, Chord = chord, Start = t, End = t + dur });

                    var words = m.Groups[3].Value.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                    if (words.Length == 0) words = new[] { "♪" };
                    float step = Mathf.Min(song.BeatDur, dur * 0.85f / words.Length);
                    for (int i = 0; i < words.Length; i++)
                        line.Words.Add(new LyricWord { Text = words[i], Time = t + i * step, ChordAbove = i == 0 ? chord : null });
                    t += dur;
                }
                line.End = t;
                song.Lines.Add(line);
            }
            if (song.Bars.Count > 0)
            {
                var lb = song.Bars[song.Bars.Count - 1];
                song.Bars[song.Bars.Count - 1] = (lb.time, lb.chord, true);
            }
            song.ChartEnd = t;
            song.Length = t + 2.5f;
            return song;
        }
    }

    // Jedyna piosenka w demie (tekst napisany na potrzeby projektu).
    public static class DemoSong
    {
        public static Song Create() => Song.Parse("Pierwsze Akordy", 85f, new[]
        {
            // zwrotka 1
            "[G]Wieczór, gitara [D]i ja,",
            "[Em]struna pod palcem [C]gra,",
            "[G]jeden akord, [D]potem drugi,",
            "[C]i piosenka [D]już trwa.",
            // refren
            "[G]Graj, graj, [C]nie przestawaj,",
            "[Em]niech zmienia [D]się chwyt,",
            "[G]graj, graj, [C]nie poddawaj się,",
            "[Am]aż złapiesz [D]ten rytm!",
            // zwrotka 2
            "[G]Palce bolą, [D]ale co tam,",
            "[Em]jeszcze jeden [C]raz,",
            "[G]każdy błąd to [D]krok do przodu,",
            "[C]to jest właśnie [D]nasz czas.",
            // refren
            "[G]Graj, graj, [C]nie przestawaj,",
            "[Em]niech zmienia [D]się chwyt,",
            "[G]graj, graj, [C]nie poddawaj się,",
            "[Am]aż złapiesz [D]ten rytm!",
            // zakończenie
            "[C]Graj, graj... [G:2]to jest ten rytm!",
        });
    }
}
