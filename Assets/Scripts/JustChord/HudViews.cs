using System;
using UnityEngine;
using UnityEngine.UI;

namespace JustChord
{
    // Słupek punktów w lewym górnym rogu. Co 1/5 wysokości zapala się kolejna gwiazdka.
    public class ScoreBarView
    {
        const float BarW = 46f, BarH = 200f;
        Image _fill;
        Text _scoreText;
        readonly Image[] _stars = new Image[Scoring.StarCount];
        readonly float[] _starPop = new float[Scoring.StarCount];
        float _shownFill, _targetFill, _shownScore;
        int _score;

        public int StarsEarned { get; private set; }
        public event Action<RectTransform> StarEarned;

        public void Build(RectTransform parent)
        {
            var frame = UIKit.Img(parent, "ScoreBar", UIKit.RoundedRect, UIKit.Panel, true, 2f);
            var bar = frame.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(300, -30), new Vector2(BarW, BarH));

            _fill = UIKit.Img(bar, "Fill", UIKit.White, UIKit.Good);
            _fill.rectTransform.Stretch(6, 6, 6, 6);
            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Vertical;
            _fill.fillAmount = 0f;

            for (int i = 0; i < Scoring.StarCount; i++)
            {
                float y = 22 + (BarH - 44) * i / (Scoring.StarCount - 1f);
                _stars[i] = UIKit.Img(bar, "Star", UIKit.Star, Color.white);
                _stars[i].rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(BarW + 30, y), new Vector2(38, 38));
            }

            _scoreText = UIKit.Txt(parent, "Score", "0", 50, Color.white, TextAnchor.UpperLeft).Shadow();
            _scoreText.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(440, -40), new Vector2(300, 60));
        }

        public void SetScore(int score, int maxScore)
        {
            _score = score;
            _targetFill = Scoring.Progress(score, maxScore);
        }

        public void Tick()
        {
            float dt = Time.deltaTime;
            if (Feel.SmoothBar)
            {
                // słupek i licznik dochodzą do nowej wartości stopniowo, żeby gracz zauważył przyrost
                _shownFill = Mathf.MoveTowards(_shownFill, _targetFill, dt * 0.35f);
                _shownScore = Mathf.MoveTowards(_shownScore, _score, dt * 4000f);
            }
            else
            {
                _shownFill = _targetFill;
                _shownScore = _score;
            }

            _fill.fillAmount = _shownFill;
            _fill.color = Color.Lerp(UIKit.Good, UIKit.Accent, _shownFill);
            _scoreText.text = Mathf.RoundToInt(_shownScore).ToString();

            for (int i = 0; i < _stars.Length; i++)
            {
                bool reached = _shownFill >= (i + 1f) / Scoring.StarCount - 0.0001f;
                if (reached && i >= StarsEarned)
                {
                    StarsEarned = i + 1;
                    _starPop[i] = Feel.Easing ? 1f : 0f;
                    StarEarned?.Invoke(_stars[i].rectTransform);
                }

                _starPop[i] = Mathf.Max(0f, _starPop[i] - dt * 2f);
                float pop = _starPop[i];
                bool on = i < StarsEarned;
                float scale = on ? 1f + 0.8f * pop * pop : 0.85f;
                _stars[i].color = on ? Color.Lerp(UIKit.Perfect, Color.white, pop * 0.6f) : new Color(1, 1, 1, 0.18f);
                _stars[i].rectTransform.localScale = new Vector3(scale, scale, 1);
                _stars[i].rectTransform.localRotation = Quaternion.Euler(0, 0, pop * 180f);
            }
        }
    }

    // Postęp piosenki w prawym górnym rogu.
    public class TimelineView
    {
        const float W = 480f;
        Image _fill;
        Text _time;
        Song _song;

        public void Build(RectTransform parent, Song song)
        {
            _song = song;
            var root = UIKit.Rect("Timeline", parent).Place(Vector2.one, Vector2.one, new Vector2(-150, -40), new Vector2(W, 60));

            _time = UIKit.Txt(root, "Time", "", 26, UIKit.TextDim, TextAnchor.UpperRight);
            _time.rectTransform.Place(Vector2.one, Vector2.one, Vector2.zero, new Vector2(W, 34));

            var bar = UIKit.Img(root, "Bar", UIKit.White, new Color(1, 1, 1, 0.15f));
            bar.rectTransform.Place(Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(W, 8));
            _fill = UIKit.Img(bar.transform, "Fill", UIKit.White, UIKit.Accent);
            _fill.rectTransform.Stretch();
            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Horizontal;
        }

        public void Tick(float time)
        {
            _fill.fillAmount = time / _song.ChartEnd;
            _time.text = UIKit.FormatTime(time) + " / " + UIKit.FormatTime(_song.ChartEnd);
        }
    }

    // Podgląd z kamery obok słupka. Docelowo model oceniający będzie patrzył przez kamerę,
    // w demie włącza się ją ręcznie.
    public class CameraPanel
    {
        RawImage _image;
        Text _buttonText;
        WebCamTexture _cam;

        public void Build(RectTransform parent)
        {
            var panel = UIKit.Img(parent, "Camera", UIKit.RoundedRect, UIKit.Panel, true);
            var rt = panel.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(250, 180));

            _image = UIKit.Rect("Image", rt).Stretch(5, 5, 5, 5).gameObject.AddComponent<RawImage>();
            _image.raycastTarget = false;
            _image.enabled = false;

            var button = UIKit.Button(rt, "Włącz kamerę", new Color(1, 1, 1, 0.15f), Toggle, 20);
            button.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(190, 36));
            _buttonText = button.GetComponentInChildren<Text>();
        }

        void Toggle()
        {
            if (_cam != null)
            {
                Stop();
                return;
            }
            if (WebCamTexture.devices.Length == 0)
            {
                _buttonText.text = "Brak kamery";
                return;
            }
            _cam = new WebCamTexture(WebCamTexture.devices[0].name, 640, 480, 30);
            _cam.Play();
            _image.texture = _cam;
            _image.uvRect = new Rect(1, 0, -1, 1); // odbicie lustrzane
            _image.enabled = true;
            _buttonText.text = "Wyłącz";
        }

        public void Stop()
        {
            if (_cam == null) return;
            _cam.Stop();
            UnityEngine.Object.Destroy(_cam);
            _cam = null;
            _image.enabled = false;
            _buttonText.text = "Włącz kamerę";
        }
    }

    // Napis PERFECT / GOOD / MISS nad strefą chwytu.
    public class RatingPopup
    {
        const float Life = 1.1f;
        RectTransform _rt;
        Text _label, _points, _info;
        Color _color;
        float _age;

        public void Build(RectTransform anchor)
        {
            _rt = UIKit.Rect("Rating", anchor).Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(500, 90));

            _label = UIKit.Txt(_rt, "Label", "", 78, Color.white).Shadow(6);
            _label.rectTransform.Stretch();
            _points = UIKit.Txt(_rt, "Points", "", 28, Color.white).Shadow(2);
            _points.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 0), Vector2.zero, new Vector2(200, 36));
            _info = UIKit.Txt(_rt, "Info", "", 26, UIKit.Perfect).Shadow(2);
            _info.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 1), Vector2.zero, new Vector2(600, 34));

            Hide();
        }

        // timing to np. "40 ms za późno", może być null
        public void Show(Rating rating, int combo, string timing)
        {
            if (!Feel.RatingText) return;
            _age = 0f;
            _color = Scoring.Color(rating);
            _label.text = Scoring.Label(rating);
            _points.text = rating == Rating.Miss ? "" : "+" + Scoring.Points(rating);
            string comboText = Feel.Combo && combo >= 2 ? "COMBO x" + combo : "";
            _info.text = (timing + "   " + comboText).Trim();
            _rt.gameObject.SetActive(true);
        }

        public void Hide() => _rt.gameObject.SetActive(false);

        public void Tick()
        {
            if (!_rt.gameObject.activeSelf) return;
            _age += Time.deltaTime;
            if (_age >= Life)
            {
                Hide();
                return;
            }

            // Z easingiem napis wskakuje powiększony i sprężynuje do normalnego rozmiaru,
            // a na końcu odpływa do góry. Bez easingu po prostu stoi i znika.
            float pop = Feel.Easing ? Mathf.Clamp01(_age / 0.25f) : 1f;
            float scale = Mathf.LerpUnclamped(1.7f, 1f, UIKit.EaseOutBack(pop));
            float rise = Feel.Easing && _age > 0.7f ? (_age - 0.7f) * 120f : 0f;
            float alpha = _age > 0.75f ? 1f - (_age - 0.75f) / (Life - 0.75f) : 1f;

            _rt.localScale = new Vector3(scale, scale, 1);
            _rt.anchoredPosition = new Vector2(0, rise);
            _label.color = Color.Lerp(_color, Color.white, (1f - pop) * 0.7f).WithAlpha(alpha);
            _points.color = Color.white.WithAlpha(alpha);
            _info.color = UIKit.Perfect.WithAlpha(alpha);
        }
    }
}
