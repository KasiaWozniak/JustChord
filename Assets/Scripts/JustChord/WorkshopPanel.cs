using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JustChord
{
    /// <summary>
    /// Workshop panel (F1): switches every feedback layer on/off and tunes parameters live,
    /// so the audience can compare the "dry" game with the "juicy" one.
    /// </summary>
    public class WorkshopPanel
    {
        const float W = 620f, Pad = 24f, ColW = (W - 2 * Pad - 12f) / 2f;
        RectTransform _root, _content;
        float _y;
        readonly List<Action> _refresh = new List<Action>();

        public bool Visible => _root != null && _root.gameObject.activeSelf;
        public event Action Changed;

        public void Build(RectTransform parent)
        {
            var bg = UIKit.Img(parent, "WorkshopPanel", UIKit.RoundedRect, new Color(0.05f, 0.04f, 0.14f, 1f), true, 0.6f);
            bg.raycastTarget = true; // clicks on the panel must not fall through to the game
            _root = bg.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-16, 0), new Vector2(W, 1050));
            UIKit.Img(_root, "Border", UIKit.RoundedBorder, UIKit.Good.WithAlpha(0.6f), true, 0.6f).rectTransform.Stretch();
            _content = UIKit.Rect("Content", _root).Stretch(Pad, Pad, Pad, Pad);
            _y = 0;

            Label("PANEL WARSZTATOWY", 28, Color.white);
            var hint = UIKit.Txt(_content, "Hint", "F1 — ukryj", 18, UIKit.TextDim, TextAnchor.UpperRight, FontStyle.Normal);
            hint.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -8), new Vector2(160, 24));
            _y -= 44;

            // presets
            float bw = (W - 2 * Pad - 24) / 3f;
            PresetButton("Bez efektów", UIKit.Hex("#5A5A78"), 0, bw, () => Feel.SetLayers(false));
            PresetButton("Pełne efekty", UIKit.Hex("#2BB673"), 1, bw, () => Feel.SetLayers(true));
            PresetButton("Reset", UIKit.Hex("#4F6BFF"), 2, bw, () => { bool kb = Feel.KeyboardJudge; Feel.Defaults(); Feel.KeyboardJudge = kb; });
            _y -= 66;

            Section("Ocena chwytów");
            Segment("Losowa (demo)", 0, () => !Feel.KeyboardJudge, () => Feel.KeyboardJudge = false);
            Segment("Klawiatura — SPACJA", 1, () => Feel.KeyboardJudge, () => Feel.KeyboardJudge = true);
            _y -= 58;

            Section("Warstwy informacji zwrotnej");
            var toggles = new (string, Func<bool>, Action<bool>)[]
            {
                ("Cząsteczki", () => Feel.Particles, v => Feel.Particles = v),
                ("Napis oceny", () => Feel.RatingText, v => Feel.RatingText = v),
                ("Animacje (easing)", () => Feel.Easing, v => Feel.Easing = v),
                ("Combo", () => Feel.Combo, v => Feel.Combo = v),
                ("Reakcja karty", () => Feel.CardReaction, v => Feel.CardReaction = v),
                ("Puls w rytm", () => Feel.BeatPulse, v => Feel.BeatPulse = v),
                ("Linie taktów", () => Feel.BeatLines, v => Feel.BeatLines = v),
                ("Błysk przy zmianie", () => Feel.ChangeFlash, v => Feel.ChangeFlash = v),
                ("Pasek czasu akordu", () => Feel.DurationBracket, v => Feel.DurationBracket = v),
                ("Animowany słupek", () => Feel.SmoothBar, v => Feel.SmoothBar = v),
                ("Karaoke (tekst)", () => Feel.Karaoke, v => Feel.Karaoke = v),
                ("Odliczanie", () => Feel.Countdown, v => Feel.Countdown = v),
                ("Znaczniki na osi", () => Feel.TimelineMarkers, v => Feel.TimelineMarkers = v),
                ("Tło ambient", () => Feel.Ambient, v => Feel.Ambient = v),
                ("Reakcja na spację", () => Feel.InputFeedback, v => Feel.InputFeedback = v),
                ("Błąd czasu w ms", () => Feel.TimingDetail, v => Feel.TimingDetail = v),
                ("Muzyka", () => Feel.Music, v => Feel.Music = v),
                ("Synchronizacja z audio", () => Feel.AudioSync, v => Feel.AudioSync = v),
            };
            for (int i = 0; i < toggles.Length; i++)
            {
                var (label, get, set) = toggles[i];
                Toggle(label, get, set, i % 2, _y - (i / 2) * 38);
            }
            _y -= Mathf.Ceil(toggles.Length / 2f) * 38 + 10;

            Section("Parametry");
            var sliders = new (string, float, float, Func<float>, Action<float>, Func<float, string>)[]
            {
                ("Prędkość chwytów", 120, 520, () => Feel.Speed, v => Feel.Speed = v, v => $"{v:0} px/s"),
                ("Siła efektów", 0, 2, () => Feel.FxIntensity, v => Feel.FxIntensity = v, v => $"{v * 100:0}%"),
                ("Opóźnienie oceny (losowa)", 0, 1, () => Feel.RandomDelay, v => Feel.RandomDelay = v, v => $"{v * 1000:0} ms"),
                ("Dryft zegara klatek", 0, 10, () => Feel.ClockDriftPct, v => Feel.ClockDriftPct = v, v => $"{v:0.0}%"),
                ("Okno PERFECT", 20, 200, () => Feel.PerfectWindowMs, v => { Feel.PerfectWindowMs = v; Feel.GoodWindowMs = Mathf.Max(Feel.GoodWindowMs, v); }, v => $"±{v:0} ms"),
                ("Okno GOOD", 60, 400, () => Feel.GoodWindowMs, v => { Feel.GoodWindowMs = v; Feel.PerfectWindowMs = Mathf.Min(Feel.PerfectWindowMs, v); }, v => $"±{v:0} ms"),
                ("Kalibracja wejścia", -200, 200, () => Feel.InputOffsetMs, v => Feel.InputOffsetMs = v, v => $"{v:+0;-0;0} ms"),
            };
            for (int i = 0; i < sliders.Length; i++)
            {
                var (label, min, max, get, set, fmt) = sliders[i];
                Slider(label, min, max, get, set, fmt, i % 2, _y - (i / 2) * 64);
            }

            _root.gameObject.SetActive(false);
        }

        public void Toggle()
        {
            _root.gameObject.SetActive(!_root.gameObject.activeSelf);
            Refresh();
        }

        public void Refresh()
        {
            foreach (var r in _refresh) r();
        }

        void Notify()
        {
            Refresh();
            Changed?.Invoke();
        }

        // ---------------------------------------------------------------- widgets

        Text Label(string text, int size, Color color)
        {
            var t = UIKit.Txt(_content, "Label", text, size, color, TextAnchor.UpperLeft);
            t.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, _y), new Vector2(W - 2 * Pad, size + 10));
            return t;
        }

        void Section(string text)
        {
            Label(text.ToUpperInvariant(), 18, UIKit.Good);
            var line = UIKit.Img(_content, "Line", UIKit.White, UIKit.Good.WithAlpha(0.25f));
            line.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, _y - 26), new Vector2(W - 2 * Pad, 2));
            _y -= 36;
        }

        void PresetButton(string label, Color color, int index, float w, Action apply)
        {
            var b = UIKit.Button(_content, label, label, color, () => { apply(); Notify(); }, 22);
            b.GetComponent<RectTransform>().Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(index * (w + 12), _y), new Vector2(w, 52));
        }

        void Segment(string label, int index, Func<bool> isOn, Action select)
        {
            float w = (W - 2 * Pad - 12) / 2f;
            var b = UIKit.Button(_content, label, label, Color.white, () => { select(); Notify(); }, 22);
            var img = b.GetComponent<Image>();
            b.GetComponent<RectTransform>().Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(index * (w + 12), _y), new Vector2(w, 48));
            _refresh.Add(() => img.color = isOn() ? UIKit.Accent : new Color(1, 1, 1, 0.1f));
        }

        void Toggle(string label, Func<bool> get, Action<bool> set, int col, float y)
        {
            var hit = UIKit.Img(_content, "Toggle_" + label, UIKit.RoundedRect, new Color(1, 1, 1, 0.04f), true, 2f);
            hit.raycastTarget = true;
            var rt = hit.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(col * (ColW + 12), y), new Vector2(ColW, 32));
            var btn = hit.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => { set(!get()); Notify(); });

            var box = UIKit.Img(rt, "Box", UIKit.RoundedBorder, Color.white, true, 3f);
            box.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(24, 24));
            var check = UIKit.Img(box.rectTransform, "Check", UIKit.RoundedRect, UIKit.Good, true, 4f);
            check.rectTransform.Stretch(5, 5, 5, 5);
            var t = UIKit.Txt(rt, "Text", label, 19, Color.white, TextAnchor.MiddleLeft, FontStyle.Normal);
            t.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(ColW - 44, 30));

            _refresh.Add(() =>
            {
                bool on = get();
                check.enabled = on;
                box.color = on ? UIKit.Good : new Color(1, 1, 1, 0.4f);
                t.color = on ? Color.white : UIKit.TextDim;
            });
        }

        void Slider(string label, float min, float max, Func<float> get, Action<float> set, Func<float, string> fmt, int col, float y)
        {
            float x = col * (ColW + 12);
            var name = UIKit.Txt(_content, "SliderLabel", label, 18, Color.white, TextAnchor.UpperLeft, FontStyle.Normal);
            name.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y), new Vector2(ColW, 24));
            var value = UIKit.Txt(_content, "SliderValue", "", 18, UIKit.Perfect, TextAnchor.UpperRight);
            value.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y), new Vector2(ColW, 24));

            var sRt = UIKit.Rect("Slider_" + label, _content).Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y - 30), new Vector2(ColW, 22));
            var track = UIKit.Img(sRt, "Track", UIKit.RoundedRect, new Color(1, 1, 1, 0.14f), true, 4f);
            track.rectTransform.Stretch(0, 0, 5, 5);
            track.raycastTarget = true;
            var fillArea = UIKit.Rect("FillArea", sRt).Stretch(0, 0, 5, 5);
            var fill = UIKit.Img(fillArea, "Fill", UIKit.RoundedRect, UIKit.Accent, true, 4f);
            fill.rectTransform.sizeDelta = Vector2.zero;
            var handleArea = UIKit.Rect("HandleArea", sRt).Stretch(11, 11, 0, 0);
            var handle = UIKit.Img(handleArea, "Handle", UIKit.Circle, Color.white);
            handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = new Vector2(22, 0);

            var s = sRt.gameObject.AddComponent<UnityEngine.UI.Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            s.minValue = min; s.maxValue = max;
            s.SetValueWithoutNotify(get());
            bool updating = false;
            s.onValueChanged.AddListener(v =>
            {
                if (updating) return;
                set(v);
                Notify();
            });

            _refresh.Add(() =>
            {
                updating = true;
                s.SetValueWithoutNotify(get());
                updating = false;
                value.text = fmt(get());
            });
        }
    }
}
