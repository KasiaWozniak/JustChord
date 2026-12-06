using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JustChord
{
    // Panel pod klawiszem F1. Włącza i wyłącza poszczególne efekty oraz zmienia parametry
    // w trakcie gry, żeby można było porównać wersję "suchą" z pełną.
    public class WorkshopPanel
    {
        const float W = 620f, Pad = 24f, ColW = (W - 2 * Pad - 12f) / 2f;
        RectTransform _root, _content;
        float _y;
        // każda kontrolka dopisuje tu funkcję, która odświeża jej wygląd na podstawie Feel
        readonly List<Action> _refresh = new List<Action>();

        public void Build(RectTransform parent)
        {
            var bg = UIKit.Img(parent, "Panel", UIKit.RoundedRect, UIKit.Background, true, 0.6f);
            bg.raycastTarget = true; // kliknięcia nie przechodzą do gry pod spodem
            _root = bg.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-16, 0), new Vector2(W, 860));
            _content = UIKit.Rect("Content", _root).Stretch(Pad, Pad, Pad, Pad);

            Header("USTAWIENIA");
            float bw = (W - 2 * Pad - 24) / 3f;
            AddButton("Bez efektów", UIKit.Hex("#5A5A78"), 0, bw, () => Feel.SetEffects(false));
            AddButton("Wszystkie", UIKit.Hex("#2BB673"), 1, bw, () => Feel.SetEffects(true));
            AddButton("Reset", UIKit.Hex("#4F6BFF"), 2, bw, Feel.Defaults);
            _y -= 66;

            Header("Ocena");
            AddChoice("Losowa", 0, () => !Feel.KeyboardJudge, () => Feel.KeyboardJudge = false);
            AddChoice("Spacja", 1, () => Feel.KeyboardJudge, () => Feel.KeyboardJudge = true);
            _y -= 58;

            Header("Efekty");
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
                ("Płynny słupek", () => Feel.SmoothBar, v => Feel.SmoothBar = v),
                ("Karaoke", () => Feel.Karaoke, v => Feel.Karaoke = v),
                ("Odliczanie", () => Feel.Countdown, v => Feel.Countdown = v),
                ("Reakcja na spację", () => Feel.InputFeedback, v => Feel.InputFeedback = v),
                ("Błąd w ms", () => Feel.TimingDetail, v => Feel.TimingDetail = v),
                ("Muzyka", () => Feel.Music, v => Feel.Music = v),
                ("Synchronizacja z audio", () => Feel.AudioSync, v => Feel.AudioSync = v),
            };
            for (int i = 0; i < toggles.Length; i++)
            {
                var (label, get, set) = toggles[i];
                AddToggle(label, get, set, i % 2, _y - (i / 2) * 38);
            }
            _y -= Mathf.Ceil(toggles.Length / 2f) * 38 + 10;

            Header("Parametry");
            var sliders = new (string, float, float, Func<float>, Action<float>, Func<float, string>)[]
            {
                ("Prędkość", 120, 520, () => Feel.Speed, v => Feel.Speed = v, v => $"{v:0} px/s"),
                ("Ilość cząsteczek", 0, 2, () => Feel.FxAmount, v => Feel.FxAmount = v, v => $"{v * 100:0}%"),
                ("Opóźnienie oceny", 0, 1, () => Feel.RandomDelay, v => Feel.RandomDelay = v, v => $"{v * 1000:0} ms"),
                ("Dryft zegara", 0, 10, () => Feel.ClockDriftPct, v => Feel.ClockDriftPct = v, v => $"{v:0.0}%"),
                // okno PERFECT nie może być większe niż GOOD
                ("Okno PERFECT", 20, 200, () => Feel.PerfectWindowMs, v => { Feel.PerfectWindowMs = v; Feel.GoodWindowMs = Mathf.Max(Feel.GoodWindowMs, v); }, v => $"±{v:0} ms"),
                ("Okno GOOD", 60, 400, () => Feel.GoodWindowMs, v => { Feel.GoodWindowMs = v; Feel.PerfectWindowMs = Mathf.Min(Feel.PerfectWindowMs, v); }, v => $"±{v:0} ms"),
                ("Kalibracja", -200, 200, () => Feel.InputOffsetMs, v => Feel.InputOffsetMs = v, v => $"{v:+0;-0;0} ms"),
            };
            for (int i = 0; i < sliders.Length; i++)
            {
                var (label, min, max, get, set, format) = sliders[i];
                AddSlider(label, min, max, get, set, format, i % 2, _y - (i / 2) * 64);
            }

            _root.gameObject.SetActive(false);
        }

        public void Toggle()
        {
            _root.gameObject.SetActive(!_root.gameObject.activeSelf);
            Refresh();
        }

        void Refresh()
        {
            foreach (var refresh in _refresh) refresh();
        }

        RectTransform PlaceInContent(RectTransform rt, float x, float y, float w, float h)
        {
            return rt.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y), new Vector2(w, h));
        }

        void Header(string text)
        {
            var t = UIKit.Txt(_content, text, text.ToUpper(), 20, UIKit.Good, TextAnchor.UpperLeft);
            PlaceInContent(t.rectTransform, 0, _y, W - 2 * Pad, 30);
            _y -= 36;
        }

        void AddButton(string label, Color color, int index, float w, Action apply)
        {
            var button = UIKit.Button(_content, label, color, () => { apply(); Refresh(); }, 22);
            PlaceInContent((RectTransform)button.transform, index * (w + 12), _y, w, 52);
        }

        void AddChoice(string label, int index, Func<bool> isOn, Action select)
        {
            var button = UIKit.Button(_content, label, Color.white, () => { select(); Refresh(); }, 22);
            PlaceInContent((RectTransform)button.transform, index * (ColW + 12), _y, ColW, 48);
            var img = button.GetComponent<Image>();
            _refresh.Add(() => img.color = isOn() ? UIKit.Accent : new Color(1, 1, 1, 0.1f));
        }

        void AddToggle(string label, Func<bool> get, Action<bool> set, int column, float y)
        {
            var hit = UIKit.Img(_content, label, UIKit.White, Color.clear);
            hit.raycastTarget = true;
            var rt = PlaceInContent(hit.rectTransform, column * (ColW + 12), y, ColW, 32);
            var button = hit.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => { set(!get()); Refresh(); });

            var box = UIKit.Img(rt, "Box", UIKit.RoundedRect, Color.white, true, 3f);
            box.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(24, 24));
            var text = UIKit.Txt(rt, "Text", label, 19, Color.white, TextAnchor.MiddleLeft, FontStyle.Normal);
            text.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(ColW - 44, 30));

            _refresh.Add(() =>
            {
                bool on = get();
                box.color = on ? UIKit.Good : new Color(1, 1, 1, 0.2f);
                text.color = on ? Color.white : UIKit.TextDim;
            });
        }

        void AddSlider(string label, float min, float max, Func<float> get, Action<float> set, Func<float, string> format, int column, float y)
        {
            float x = column * (ColW + 12);
            var name = UIKit.Txt(_content, label, label, 18, Color.white, TextAnchor.UpperLeft, FontStyle.Normal);
            PlaceInContent(name.rectTransform, x, y, ColW, 24);
            var value = UIKit.Txt(_content, "Value", "", 18, UIKit.Perfect, TextAnchor.UpperRight);
            PlaceInContent(value.rectTransform, x, y, ColW, 24);

            // uGUI Slider potrzebuje tła, paska wypełnienia i uchwytu
            var rt = PlaceInContent(UIKit.Rect("Slider", _content), x, y - 30, ColW, 22);
            var track = UIKit.Img(rt, "Track", UIKit.RoundedRect, new Color(1, 1, 1, 0.14f), true, 4f);
            track.rectTransform.Stretch(0, 0, 5, 5);
            track.raycastTarget = true;
            var fill = UIKit.Img(UIKit.Rect("FillArea", rt).Stretch(0, 0, 5, 5), "Fill", UIKit.RoundedRect, UIKit.Accent, true, 4f);
            fill.rectTransform.sizeDelta = Vector2.zero;
            var handle = UIKit.Img(UIKit.Rect("HandleArea", rt).Stretch(11, 11, 0, 0), "Handle", UIKit.Circle, Color.white);
            handle.rectTransform.sizeDelta = new Vector2(22, 0);
            handle.raycastTarget = true;

            var slider = rt.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = min;
            slider.maxValue = max;
            slider.SetValueWithoutNotify(get());
            slider.onValueChanged.AddListener(v =>
            {
                set(v);
                Refresh();
            });

            _refresh.Add(() =>
            {
                slider.SetValueWithoutNotify(get());
                value.text = format(get());
            });
        }
    }
}
