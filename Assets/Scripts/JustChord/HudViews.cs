using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JustChord
{
    /// <summary>Top-left: vertical score bar that grows with points; 5 stars light up along it.</summary>
    public class ScoreBarView
    {
        const float BarH = 200f, BarW = 46f;
        RectTransform _bar;
        Image _fill, _fillGlow;
        Text _score;
        readonly Image[] _stars = new Image[Scoring.StarCount];
        readonly float[] _starPop = new float[Scoring.StarCount];
        float _shown, _target, _shownScore;
        int _score_i;
        public int StarsEarned { get; private set; }
        public event Action<int, RectTransform> StarEarned;

        public void Build(RectTransform parent)
        {
            var frame = UIKit.Img(parent, "ScoreBar", UIKit.RoundedRect, UIKit.Panel, true, 2f);
            _bar = frame.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(300, -30), new Vector2(BarW, BarH));
            var inner = UIKit.Rect("Inner", _bar).Stretch(6, 6, 6, 6);
            inner.gameObject.AddComponent<RectMask2D>();
            _fill = UIKit.Img(inner, "Fill", UIKit.VGradient, Color.white);
            _fill.rectTransform.Stretch();
            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Vertical;
            _fill.fillOrigin = (int)Image.OriginVertical.Bottom;
            _fill.fillAmount = 0;
            _fillGlow = UIKit.Img(inner, "Glow", UIKit.SoftCircle, new Color(1, 1, 1, 0.8f));
            _fillGlow.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70, 34));
            var border = UIKit.Img(_bar, "Border", UIKit.RoundedBorder, new Color(1, 1, 1, 0.35f), true, 2f);
            border.rectTransform.Stretch();

            for (int i = 0; i < Scoring.StarCount; i++)
            {
                float y = 6 + (BarH - 12) * (i + 1) / Scoring.StarCount;
                var tick = UIKit.Img(_bar, "Tick", UIKit.White, new Color(1, 1, 1, 0.35f));
                tick.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0.5f), new Vector2(BarW - 8, y), new Vector2(14, 2));
                var star = UIKit.Img(_bar, "Star" + (i + 1), UIKit.Star, new Color(1, 1, 1, 0.18f));
                star.rectTransform.Place(new Vector2(0, 0), new Vector2(0.5f, 0.5f), new Vector2(BarW + 30, 22 + (BarH - 44) * i / (Scoring.StarCount - 1f)), new Vector2(38, 38));
                _stars[i] = star;
            }

            var label = UIKit.Txt(parent, "ScoreLabel", "WYNIK", 22, UIKit.TextDim, TextAnchor.UpperLeft);
            label.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(440, -36), new Vector2(240, 30));
            _score = UIKit.Txt(parent, "Score", "0", 50, Color.white, TextAnchor.UpperLeft);
            _score.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(438, -62), new Vector2(300, 60));
            _score.Shadow(new Color(0, 0, 0, 0.5f), 3);
        }

        public void SetScore(int score, int maxScore)
        {
            _score_i = score;
            _target = Mathf.Clamp01(score / (maxScore * Scoring.FullBarShare));
        }

        public void Tick()
        {
            float dt = Time.deltaTime;
            _shown = Feel.SmoothBar ? Mathf.MoveTowards(_shown, _target, dt * 0.35f) : _target;
            _shownScore = Feel.SmoothBar ? Mathf.MoveTowards(_shownScore, _score_i, dt * 4000f) : _score_i;
            _fill.fillAmount = _shown;
            _fillGlow.rectTransform.anchoredPosition = new Vector2(0, (BarH - 12) * _shown);
            _fillGlow.color = new Color(1, 1, 1, _shown > 0.001f ? 0.6f + 0.3f * Mathf.Sin(Time.time * 6f) : 0f);
            _score.text = Mathf.RoundToInt(_shownScore).ToString("N0").Replace(",", " ");

            for (int i = 0; i < _stars.Length; i++)
            {
                bool earned = _shown >= (i + 1f) / Scoring.StarCount - 0.0001f;
                if (earned && i >= StarsEarned)
                {
                    StarsEarned = i + 1;
                    _starPop[i] = 1f;
                    StarEarned?.Invoke(StarsEarned, _stars[i].rectTransform);
                }
                _starPop[i] = Mathf.Max(0, _starPop[i] - dt * 2f);
                bool on = i < StarsEarned;
                _stars[i].color = on ? Color.Lerp(UIKit.Perfect, Color.white, _starPop[i] * 0.6f) : new Color(1, 1, 1, 0.18f);
                if (!Feel.Easing) _starPop[i] = 0f;
                float s = on ? 1f + 0.8f * UIKit.EaseOutBack(_starPop[i]) * _starPop[i] : 0.85f;
                _stars[i].rectTransform.localScale = new Vector3(s, s, 1);
                _stars[i].rectTransform.localRotation = Quaternion.Euler(0, 0, _starPop[i] * 180f);
            }
        }
    }

    /// <summary>Top-right progress bar with elapsed / total time and a marker for every rated chord.</summary>
    public class TimelineView
    {
        const float W = 520f;
        RectTransform _root, _barRt;
        Image _fill, _head;
        Text _time;
        Song _song;

        public void Build(RectTransform parent, Song song)
        {
            _song = song;
            _root = UIKit.Rect("Timeline", parent).Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -138), new Vector2(W, 70));

            var title = UIKit.Txt(_root, "Title", song.Title, 26, Color.white, TextAnchor.UpperLeft);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(W, 34));
            _time = UIKit.Txt(_root, "Time", "0:00 / 0:00", 26, UIKit.TextDim, TextAnchor.UpperRight);
            _time.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, new Vector2(240, 34));

            var bar = UIKit.Img(_root, "Bar", UIKit.RoundedRect, new Color(1, 1, 1, 0.15f), true, 6f);
            _barRt = bar.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0.5f), new Vector2(0, 14), new Vector2(W, 10));
            _fill = UIKit.Img(_barRt, "Fill", UIKit.White, UIKit.Accent);
            _fill.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(0, 6));
            _head = UIKit.Img(_barRt, "Head", UIKit.Circle, Color.white);
            _head.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22, 22));
            _head.Outline(UIKit.Accent, 2);
        }

        float X(float t) => Mathf.Clamp01(t / _song.ChartEnd) * W;

        public void AddMarker(float time, Rating r)
        {
            if (!Feel.TimelineMarkers) return;
            var m = UIKit.Img(_barRt, "Mark", r == Rating.Miss ? UIKit.White : UIKit.Circle, Scoring.Color(r));
            float y = r == Rating.Miss ? 16 : 18;
            m.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(X(time), y), r == Rating.Miss ? new Vector2(10, 10) : new Vector2(12, 12));
            if (r == Rating.Miss) m.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            _head.rectTransform.SetAsLastSibling();
        }

        public void Tick(float t)
        {
            float x = X(t);
            _fill.rectTransform.sizeDelta = new Vector2(x, 6);
            _head.rectTransform.anchoredPosition = new Vector2(x, 0);
            _time.text = UIKit.FormatTime(t) + " / " + UIKit.FormatTime(_song.ChartEnd);
        }
    }

    /// <summary>
    /// Camera preview next to the score bar (from the screen sketch). The future rating model will
    /// watch the player through it; in the demo it is optional and only starts when the player asks.
    /// </summary>
    public class CameraPanel
    {
        RawImage _raw;
        Text _status;
        GameObject _placeholder;
        Button _button;
        WebCamTexture _cam;

        public void Build(RectTransform parent, MonoBehaviour host)
        {
            var panel = UIKit.Img(parent, "Camera", UIKit.RoundedRect, UIKit.Panel, true, 1f);
            var rt = panel.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(250, 180));
            var mask = UIKit.Rect("Mask", rt).Stretch(5, 5, 5, 5);
            mask.gameObject.AddComponent<RectMask2D>();
            _raw = mask.gameObject.AddComponent<RawImage>();
            _raw.color = new Color(1, 1, 1, 0);
            _raw.raycastTarget = false;

            _placeholder = UIKit.Rect("Placeholder", rt).Stretch().gameObject;
            var head = UIKit.Img(_placeholder.transform, "Head", UIKit.Circle, new Color(1, 1, 1, 0.18f));
            head.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-40, 30), new Vector2(46, 46));
            var body = UIKit.Img(_placeholder.transform, "Body", UIKit.RoundedRect, new Color(1, 1, 1, 0.18f), true, 1.2f);
            body.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(-40, 2), new Vector2(84, 50));
            var guitar = UIKit.Img(_placeholder.transform, "Guitar", UIKit.Circle, UIKit.Accent.WithAlpha(0.45f));
            guitar.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-20, -30), new Vector2(40, 40));
            var neck = UIKit.Img(_placeholder.transform, "Neck", UIKit.White, UIKit.Accent.WithAlpha(0.45f));
            neck.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-10, -22), new Vector2(70, 8));
            neck.rectTransform.localRotation = Quaternion.Euler(0, 0, 35);

            var label = UIKit.Txt(rt, "Label", "KAMERA", 18, UIKit.TextDim, TextAnchor.UpperLeft);
            label.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -8), new Vector2(120, 24));

            _button = UIKit.Button(rt, "CamButton", "Włącz", new Color(1, 1, 1, 0.16f), Toggle, 18);
            _button.GetComponent<RectTransform>().Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-10, 10), new Vector2(90, 32));
            _status = UIKit.Txt(rt, "Status", "", 16, UIKit.TextDim, TextAnchor.LowerLeft, FontStyle.Normal);
            _status.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(12, 12), new Vector2(130, 24));
        }

        void Toggle()
        {
            if (_cam != null) { Stop(); return; }
            try
            {
                if (WebCamTexture.devices.Length == 0) { _status.text = "Brak kamery"; return; }
                _cam = new WebCamTexture(WebCamTexture.devices[0].name, 640, 480, 30);
                _cam.Play();
                _raw.texture = _cam;
                _raw.uvRect = new Rect(1, 0, -1, 1); // mirror like a selfie view
                _raw.color = Color.white;
                _placeholder.SetActive(false);
                _button.GetComponentInChildren<Text>().text = "Wyłącz";
                _status.text = "";
            }
            catch (Exception e)
            {
                Debug.LogWarning("Camera unavailable: " + e.Message);
                _status.text = "Brak kamery";
                _cam = null;
            }
        }

        public void Stop()
        {
            if (_cam == null) return;
            _cam.Stop();
            UnityEngine.Object.Destroy(_cam);
            _cam = null;
            _raw.texture = null;
            _raw.color = new Color(1, 1, 1, 0);
            _placeholder.SetActive(true);
            _button.GetComponentInChildren<Text>().text = "Włącz";
        }
    }

    /// <summary>"PERFECT / GOOD / MISS" call-out above the chord zone.</summary>
    public class RatingPopup
    {
        Text _text, _combo, _points;
        RectTransform _rt;
        float _age = 99f;
        Color _color;

        public void Build(RectTransform anchor)
        {
            _rt = UIKit.Rect("Rating", anchor).Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(500, 90));
            _text = UIKit.Txt(_rt, "Text", "", 78, Color.white);
            _text.rectTransform.Stretch();
            _text.Outline(new Color(0.1f, 0f, 0.2f, 0.9f), 4).Shadow(new Color(0, 0, 0, 0.5f), 6);
            _points = UIKit.Txt(_rt, "Points", "", 28, Color.white);
            _points.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0, -2), new Vector2(200, 36));
            _points.Outline(new Color(0, 0, 0, 0.6f), 2);
            _combo = UIKit.Txt(_rt, "Combo", "", 26, Color.white);
            _combo.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, 4), new Vector2(600, 34));
            _combo.Outline(new Color(0, 0, 0, 0.6f), 2);
            _rt.gameObject.SetActive(false);
        }

        public void Show(Rating r, int combo, string detail = null)
        {
            if (!Feel.RatingText) return;
            _age = 0f;
            _color = Scoring.Color(r);
            _text.text = Scoring.Label(r);
            _points.text = r == Rating.Miss ? "" : "+" + Scoring.Points(r);
            string comboText = Feel.Combo && combo >= 2 ? "COMBO x" + combo : "";
            _combo.text = string.IsNullOrEmpty(detail) ? comboText : comboText.Length > 0 ? detail + "  ·  " + comboText : detail;
            _rt.gameObject.SetActive(true);
        }

        public void Hide() => _rt.gameObject.SetActive(false);

        public void Tick()
        {
            if (!_rt.gameObject.activeSelf) return;
            _age += Time.deltaTime;
            const float life = 1.1f;
            if (_age >= life) { _rt.gameObject.SetActive(false); return; }
            float pop = Feel.Easing ? Mathf.Clamp01(_age / 0.25f) : 1f;
            float s = Mathf.Lerp(1.7f, 1f, UIKit.EaseOutBack(pop));
            float rise = Feel.Easing && _age > 0.7f ? (_age - 0.7f) * 120f : 0f;
            float alpha = _age > 0.75f ? 1f - (_age - 0.75f) / (life - 0.75f) : 1f;
            _rt.localScale = new Vector3(s, s, 1);
            _rt.anchoredPosition = new Vector2(0, rise);
            float shimmer = Feel.Easing ? 0.15f * Mathf.Sin(_age * 30f) : 0f;
            _text.color = Color.Lerp(_color, Color.white, Mathf.Max(0, (1f - pop) * 0.7f + shimmer)).WithAlpha(alpha);
            _points.color = Color.white.WithAlpha(alpha);
            _combo.color = UIKit.Perfect.WithAlpha(alpha);
        }
    }
}
