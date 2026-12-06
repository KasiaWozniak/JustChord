using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JustChord
{
    /// <summary>Karaoke-style lyrics panel at the bottom: current line with chord names above words, next line dimmed below.</summary>
    public class LyricsView
    {
        RectTransform _panel, _currentRow, _nextRow;
        Song _song;
        int _shownLine = -1;
        readonly List<(LyricWord word, Text text, Text chord)> _words = new List<(LyricWord, Text, Text)>();
        Text _nextText;

        static readonly Color Sung = UIKit.Hex("#FFD54A");
        static readonly Color Upcoming = new Color(1, 1, 1, 0.6f);

        public void Build(RectTransform parent, Song song)
        {
            _song = song;
            var bg = UIKit.Img(parent, "LyricsPanel", UIKit.RoundedRect, UIKit.Panel, true, 0.5f);
            _panel = bg.rectTransform;
            _panel.anchorMin = new Vector2(0, 0); _panel.anchorMax = new Vector2(1, 0);
            _panel.pivot = new Vector2(0.5f, 0);
            _panel.offsetMin = new Vector2(150, 28);
            _panel.offsetMax = new Vector2(-150, 28 + 205);
            var border = UIKit.Img(_panel, "Border", UIKit.RoundedBorder, new Color(1, 1, 1, 0.12f), true, 0.5f);
            border.rectTransform.Stretch();

            _currentRow = Row("Current", 82, 116);
            _nextRow = Row("Next", 16, 50);
            _nextText = UIKit.Txt(_nextRow, "NextText", "", 34, new Color(1, 1, 1, 0.35f), TextAnchor.MiddleCenter, FontStyle.Normal);
            _nextText.rectTransform.Stretch();
        }

        RectTransform Row(string name, float y, float h)
        {
            var rt = UIKit.Rect(name, _panel);
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(0.5f, 0);
            rt.offsetMin = new Vector2(30, y); rt.offsetMax = new Vector2(-30, y + h);
            return rt;
        }

        void ShowLine(int index)
        {
            _shownLine = index;
            foreach (Transform child in _currentRow) { child.gameObject.SetActive(false); Object.Destroy(child.gameObject); }
            _words.Clear();

            var hl = _currentRow.gameObject.GetComponent<HorizontalLayoutGroup>();
            if (hl == null)
            {
                hl = _currentRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                hl.childAlignment = TextAnchor.LowerCenter;
                hl.spacing = 18;
                hl.childControlWidth = hl.childControlHeight = true;
                hl.childForceExpandWidth = hl.childForceExpandHeight = false;
            }

            var line = _song.Lines[index];
            foreach (var w in line.Words)
            {
                var cell = UIKit.Rect("Word", _currentRow);
                var vl = cell.gameObject.AddComponent<VerticalLayoutGroup>();
                vl.childAlignment = TextAnchor.LowerLeft;
                vl.childControlWidth = vl.childControlHeight = true;
                vl.childForceExpandWidth = vl.childForceExpandHeight = false;
                vl.spacing = -4;

                var chord = UIKit.Txt(cell, "Chord", w.ChordAbove != null ? w.ChordAbove.Name : " ", 28,
                    w.ChordAbove != null ? w.ChordAbove.Color : Color.clear, TextAnchor.LowerLeft);
                chord.Shadow(new Color(0, 0, 0, 0.5f), 2);
                var text = UIKit.Txt(cell, "Text", w.Text, 56, Upcoming, TextAnchor.LowerLeft);
                text.Shadow(new Color(0, 0, 0, 0.6f), 3);
                _words.Add((w, text, chord));
            }

            _nextText.text = index + 1 < _song.Lines.Count ? string.Join(" ", _song.Lines[index + 1].Words.ConvertAll(x => x.Text)) : "";

            // little pop-in
            _currentRow.localScale = new Vector3(0.96f, 0.96f, 1);
        }

        public void Tick(float t)
        {
            // show a line slightly before it starts so the player can read ahead
            int idx = 0;
            for (int i = 0; i < _song.Lines.Count; i++)
                if (_song.Lines[i].Start - 0.6f <= t) idx = i;
            if (idx != _shownLine) ShowLine(idx);

            _currentRow.localScale = Vector3.Lerp(_currentRow.localScale, Vector3.one, 1f - Mathf.Exp(-Time.deltaTime * 12f));

            for (int i = 0; i < _words.Count; i++)
            {
                var (w, text, chord) = _words[i];
                float next = i + 1 < _words.Count ? _words[i + 1].word.Time : _song.Lines[_shownLine].End;
                bool current = t >= w.Time && t < next;
                bool sung = t >= w.Time;
                text.color = !Feel.Karaoke ? Color.white : sung ? (current ? Color.white : Sung) : Upcoming;
                float target = current && Feel.Karaoke && Feel.Easing ? 1.1f : 1f;
                var s = text.rectTransform.localScale.x;
                s = Mathf.Lerp(s, target, 1f - Mathf.Exp(-Time.deltaTime * 14f));
                text.rectTransform.localScale = new Vector3(s, s, 1);
                if (w.ChordAbove != null)
                {
                    bool chordNow = t >= w.Time && t < w.Time + _song.BeatDur;
                    chord.color = w.ChordAbove.Color.WithAlpha(sung ? 1f : 0.75f);
                    chord.fontSize = chordNow && Feel.Karaoke ? 32 : 28;
                }
            }
        }
    }
}
