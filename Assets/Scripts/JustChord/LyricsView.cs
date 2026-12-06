using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JustChord
{
    // Tekst piosenki na dole ekranu: bieżąca linijka z nazwami akordów nad słowami
    // i przyciemniona następna linijka pod spodem.
    public class LyricsView
    {
        static readonly Color Sung = UIKit.Hex("#FFD54A");
        static readonly Color Upcoming = new Color(1, 1, 1, 0.6f);

        class Word
        {
            public LyricWord Data;
            public Text Text, Chord;
        }

        RectTransform _panel, _currentRow;
        Text _nextLine;
        Song _song;
        int _shownLine = -1;
        readonly List<Word> _words = new List<Word>();

        public void Build(RectTransform parent, Song song)
        {
            _song = song;
            _panel = UIKit.Img(parent, "Lyrics", UIKit.RoundedRect, UIKit.Panel, true, 0.5f).rectTransform;
            _panel.anchorMin = Vector2.zero;
            _panel.anchorMax = new Vector2(1, 0);
            _panel.offsetMin = new Vector2(150, 28);
            _panel.offsetMax = new Vector2(-150, 233);

            _currentRow = Row("Current", 82, 116);
            var layout = _currentRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.LowerCenter;
            layout.spacing = 18;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            _nextLine = UIKit.Txt(Row("Next", 16, 50), "NextLine", "", 34, new Color(1, 1, 1, 0.35f), TextAnchor.MiddleCenter, FontStyle.Normal);
            _nextLine.rectTransform.Stretch();
        }

        RectTransform Row(string name, float y, float height)
        {
            var rt = UIKit.Rect(name, _panel);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(1, 0);
            rt.offsetMin = new Vector2(30, y);
            rt.offsetMax = new Vector2(-30, y + height);
            return rt;
        }

        void ShowLine(int index)
        {
            _shownLine = index;
            foreach (Transform child in _currentRow)
            {
                // wyłączamy od razu, bo Destroy działa dopiero na końcu klatki, a layout liczyłby stare słowa
                child.gameObject.SetActive(false);
                Object.Destroy(child.gameObject);
            }
            _words.Clear();

            foreach (var w in _song.Lines[index].Words)
            {
                var text = UIKit.Txt(_currentRow, "Word", w.Text, 56, Upcoming, TextAnchor.LowerLeft).Shadow(3);

                // nazwa akordu wisi nad słowem i nie wpływa na odstępy między słowami
                Text chord = null;
                if (w.ChordAbove != null)
                {
                    chord = UIKit.Txt(text.transform, "Chord", w.ChordAbove.Name, 28, w.ChordAbove.Color, TextAnchor.LowerLeft).Shadow(2);
                    chord.rectTransform.Place(new Vector2(0, 1), Vector2.zero, new Vector2(0, -6), new Vector2(200, 36));
                }
                _words.Add(new Word { Data = w, Text = text, Chord = chord });
            }

            bool hasNext = index + 1 < _song.Lines.Count;
            _nextLine.text = hasNext ? string.Join(" ", _song.Lines[index + 1].Words.ConvertAll(x => x.Text)) : "";
        }

        public void Tick(float time)
        {
            // linijka pojawia się chwilę wcześniej, żeby można ją było przeczytać
            int line = 0;
            for (int i = 0; i < _song.Lines.Count; i++)
                if (_song.Lines[i].Start - 0.6f <= time) line = i;
            if (line != _shownLine) ShowLine(line);

            for (int i = 0; i < _words.Count; i++)
            {
                var w = _words[i];
                float nextTime = i + 1 < _words.Count ? _words[i + 1].Data.Time : _song.Lines[_shownLine].End;
                bool sung = time >= w.Data.Time;
                bool current = sung && time < nextTime;

                if (!Feel.Karaoke) w.Text.color = Color.white;
                else w.Text.color = current ? Color.white : sung ? Sung : Upcoming;

                // bieżące słowo płynnie się powiększa
                float target = current && Feel.Karaoke && Feel.Easing ? 1.1f : 1f;
                float scale = Mathf.Lerp(w.Text.rectTransform.localScale.x, target, 1f - Mathf.Exp(-Time.deltaTime * 14f));
                w.Text.rectTransform.localScale = new Vector3(scale, scale, 1);

                if (w.Chord != null)
                    w.Chord.color = w.Data.ChordAbove.Color.WithAlpha(sung ? 1f : 0.75f);
            }
        }
    }
}
