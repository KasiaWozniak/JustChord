using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace JustChord
{
    // Główna klasa gry. Buduje całe UI z kodu, odtwarza podkład, liczy czas piosenki,
    // prosi sędziego o oceny i obsługuje menu. Tworzy się sama po załadowaniu sceny.
    public class GameManager : MonoBehaviour
    {
        enum State { Title, Playing, Paused, Results }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<GameManager>() == null)
                new GameObject("JustChord").AddComponent<GameManager>();
        }

        State _state;
        Song _song;
        AudioSource _audio;
        IChordJudge _judge;
        WorkshopPanel _panel;

        RectTransform _canvas, _gameRoot, _overlay;
        UIParticles _fx, _menuFx;

        FretboardView _board;
        LyricsView _lyrics;
        ScoreBarView _scoreBar;
        TimelineView _timeline;
        CameraPanel _camera;
        RatingPopup _popup;
        Text _countdown;

        float _time;
        int _nextToJudge, _activeChord;
        int _score, _combo, _maxCombo, _perfect, _good, _miss;

        int MaxScore => _song.Chords.Count * Scoring.PerfectPoints;

        void Awake()
        {
            Application.targetFrameRate = 120;
            Feel.Defaults();

            _song = DemoSong.Create();
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.clip = GuitarSynth.Render(_song);

            BuildCanvas();
            ShowTitle();
        }

        void BuildCanvas()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            _canvas = (RectTransform)go.transform;

            // kolejność warstw = kolejność rysowania
            UIKit.Img(_canvas, "Background", UIKit.White, UIKit.Background).rectTransform.Stretch();
            _gameRoot = UIKit.Rect("Game", _canvas).Stretch();
            _fx = UIKit.Rect("Effects", _canvas).Stretch().gameObject.AddComponent<UIParticles>();
            _overlay = UIKit.Rect("Menus", _canvas).Stretch();
            _menuFx = UIKit.Rect("MenuEffects", _canvas).Stretch().gameObject.AddComponent<UIParticles>();
            _panel = new WorkshopPanel();
            _panel.Build(UIKit.Rect("Settings", _canvas).Stretch());
        }

        void BuildGame()
        {
            foreach (Transform child in _gameRoot) Destroy(child.gameObject);

            _camera = new CameraPanel();
            _camera.Build(_gameRoot);
            _scoreBar = new ScoreBarView();
            _scoreBar.Build(_gameRoot);
            _scoreBar.StarEarned += OnStarEarned;
            _timeline = new TimelineView();
            _timeline.Build(_gameRoot, _song);
            _board = new FretboardView();
            _board.Build(_gameRoot, _song);
            _lyrics = new LyricsView();
            _lyrics.Build(_gameRoot, _song);
            _popup = new RatingPopup();
            _popup.Build(_board.RatingAnchor);

            var pause = UIKit.Button(_gameRoot, "", UIKit.Panel, Pause);
            pause.name = "Pause";
            pause.GetComponent<RectTransform>().Place(Vector2.one, Vector2.one, new Vector2(-36, -30), new Vector2(86, 86));
            for (int i = 0; i < 2; i++)
            {
                var bar = UIKit.Img(pause.transform, "Bar", UIKit.White, Color.white);
                bar.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(i == 0 ? -11 : 11, 0), new Vector2(12, 38));
            }

            _countdown = UIKit.Txt(_gameRoot, "Countdown", "", 130, Color.white).Shadow(6);
            _countdown.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(90, 520), new Vector2(900, 160));
        }

        void StartSong()
        {
            ClearOverlay();
            Time.timeScale = 1f;
            _time = 0f;
            _nextToJudge = 0;
            _activeChord = -1;
            _score = _combo = _maxCombo = _perfect = _good = _miss = 0;
            _judge = null;
            UpdateJudge();
            BuildGame();
            _scoreBar.SetScore(0, MaxScore);
            _audio.Stop();
            _audio.time = 0f;
            _audio.Play();
            _state = State.Playing;
        }

        void Pause()
        {
            if (_state != State.Playing) return;
            _state = State.Paused;
            Time.timeScale = 0f;
            _audio.Pause();
            ShowPauseMenu();
        }

        void Resume()
        {
            if (_state != State.Paused) return;
            ClearOverlay();
            Time.timeScale = 1f;
            _audio.UnPause();
            _state = State.Playing;
        }

        void EndSong(bool finished)
        {
            _state = State.Results;
            _audio.Stop();
            Time.timeScale = 1f;
            _popup.Hide();
            ShowResults(finished);
        }

        void BackToTitle()
        {
            _camera?.Stop();
            foreach (Transform child in _gameRoot) Destroy(child.gameObject);
            ShowTitle();
        }

        void OnDestroy()
        {
            _camera?.Stop();
            Time.timeScale = 1f;
        }

        // Sędzia jest wybierany w panelu F1, więc sprawdzamy to co klatkę.
        void UpdateJudge()
        {
            if (Feel.KeyboardJudge && !(_judge is KeyboardChordJudge)) _judge = new KeyboardChordJudge();
            if (!Feel.KeyboardJudge && !(_judge is RandomChordJudge)) _judge = new RandomChordJudge();
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f1Key.wasPressedThisFrame) _panel.Toggle();
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    if (_state == State.Playing) Pause();
                    else if (_state == State.Paused) Resume();
                }
                if (_state == State.Title && kb.enterKey.wasPressedThisFrame) StartSong();
            }

            _audio.mute = !Feel.Music;
            UpdateJudge();
            if (_state != State.Playing) return;

            // Spacja służy do uderzania, więc żaden przycisk nie może zostać zaznaczony
            // (inaczej spacja by go "kliknęła").
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            if (kb != null && kb.spaceKey.wasPressedThisFrame) OnStrum();

            UpdateClock();
            _board.Tick(_time);
            _lyrics.Tick(_time);
            _timeline.Tick(_time);
            _scoreBar.Tick();
            _popup.Tick();
            UpdateCountdown();
            CheckChordChange();
            JudgeChords();

            if (_time >= _song.Length || (!_audio.isPlaying && _time > _song.ChartEnd))
                EndSong(true);
        }

        // Czas z klatek jest płynny, ale z czasem może się rozjechać z muzyką,
        // dlatego co klatkę dociągamy go do pozycji odtwarzania audio.
        void UpdateClock()
        {
            _time += Time.deltaTime * (1f + Feel.ClockDriftPct / 100f);
            if (!Feel.AudioSync || !_audio.isPlaying) return;

            float audioTime = _audio.timeSamples / (float)_audio.clip.frequency;
            if (Mathf.Abs(audioTime - _time) > 0.08f) _time = audioTime;
            else _time = Mathf.Lerp(_time, audioTime, 0.05f);
        }

        void OnStrum()
        {
            _board.Strum();
            if (_judge is IStrumReceiver receiver) receiver.OnStrum(_time);
            if (!Feel.InputFeedback) return;

            _fx.Emit(_fx.PointOf(_board.StrikeLine), 14, new UIParticles.Burst
            {
                Colors = new[] { Color.white, UIKit.Good },
                SpeedMin = 120, SpeedMax = 380, AngleMin = -30, AngleMax = 30,
                LifeMin = 0.15f, LifeMax = 0.3f, SizeMin = 6, SizeMax = 14,
                Drag = 4f, Spread = new Vector2(3, 160)
            });
        }

        void UpdateCountdown()
        {
            float firstChord = _song.IntroBars * _song.BarDur;
            float countStart = firstChord - _song.BarDur;
            string text = "";
            float phase = 0f; // 0..1 w obrębie jednej miary

            if (Feel.Countdown && _time >= countStart && _time < firstChord)
            {
                int beat = Mathf.FloorToInt((_time - countStart) / _song.BeatDur);
                text = (4 - beat).ToString();
                phase = (_time - countStart) % _song.BeatDur / _song.BeatDur;
            }
            else if (Feel.Countdown && _time >= firstChord && _time < firstChord + 0.8f)
            {
                text = "GRAJ!";
                phase = (_time - firstChord) / 0.8f;
            }

            _countdown.text = text;
            float scale = 1f + 0.35f * Mathf.Exp(-phase * 8f);
            _countdown.rectTransform.localScale = new Vector3(scale, scale, 1);
            _countdown.color = (text == "GRAJ!" ? UIKit.Perfect : Color.white).WithAlpha(1f - phase * 0.6f);
        }

        void CheckChordChange()
        {
            int active = _song.Chords.FindIndex(c => _time >= c.Start && _time < c.End);
            if (active >= 0 && active != _activeChord && Feel.ChangeFlash)
            {
                _board.FlashZone();
                _fx.Emit(_fx.PointOf(_board.StrikeLine), 26, new UIParticles.Burst
                {
                    Colors = new[] { _song.Chords[active].Chord.Color, Color.white },
                    SpeedMin = 60, SpeedMax = 260, AngleMin = -40, AngleMax = 40,
                    LifeMin = 0.3f, LifeMax = 0.6f, SizeMin = 8, SizeMax = 18,
                    Drag = 3f, Spread = new Vector2(4, 170)
                });
            }
            _activeChord = active;
        }

        void JudgeChords()
        {
            while (_nextToJudge < _song.Chords.Count && _time >= _song.Chords[_nextToJudge].Start + _judge.EvaluationDelay)
            {
                var chord = _song.Chords[_nextToJudge++];
                var rating = _judge.Evaluate(chord, _time);

                _score += Scoring.Points(rating);
                if (rating == Rating.Perfect) _perfect++;
                if (rating == Rating.Good) _good++;
                if (rating == Rating.Miss)
                {
                    _miss++;
                    _combo = 0;
                }
                else
                {
                    _combo++;
                    _maxCombo = Mathf.Max(_maxCombo, _combo);
                }

                string timing = null;
                if (Feel.TimingDetail && _judge is ITimingFeedback feedback)
                    timing = feedback.LastErrorMs is float ms ? TimingText(ms) : "brak uderzenia";

                _scoreBar.SetScore(_score, MaxScore);
                _board.OnRated(chord, rating);
                _popup.Show(rating, _combo, timing);
                RatingEffects(rating);
            }
        }

        static string TimingText(float errorMs)
        {
            if (Mathf.Abs(errorMs) < 15f) return "w punkt!";
            return $"{Mathf.Abs(errorMs):0} ms " + (errorMs < 0 ? "za wcześnie" : "za późno");
        }

        void RatingEffects(Rating rating)
        {
            var zone = _fx.PointOf(_board.ZoneCenter);
            var label = _fx.PointOf(_board.RatingAnchor);
            if (rating == Rating.Perfect)
            {
                _fx.Sparks(zone, 60, new[] { UIKit.Perfect, UIKit.Accent, UIKit.Good, Color.white }, 1.1f);
                _fx.Stars(label, 14, new[] { UIKit.Perfect, Color.white });
            }
            else if (rating == Rating.Good)
            {
                _fx.Sparks(zone, 30, new[] { UIKit.Good, Color.white }, 0.8f);
            }
            else
            {
                _fx.Debris(label, 22, UIKit.Miss);
            }
        }

        void OnStarEarned(RectTransform star)
        {
            var at = _fx.PointOf(star);
            _fx.Stars(at, 16, new[] { UIKit.Perfect, Color.white });
            _fx.Sparks(at, 24, new[] { UIKit.Perfect, Color.white }, 0.6f);
        }

        // menu

        void ClearOverlay()
        {
            foreach (Transform child in _overlay) Destroy(child.gameObject);
        }

        RectTransform Dialog(float w, float h)
        {
            ClearOverlay();
            var shade = UIKit.Img(_overlay, "Shade", UIKit.White, new Color(0, 0, 0, 0.6f));
            shade.rectTransform.Stretch();
            shade.raycastTarget = true; // blokuje klikanie w grę pod spodem
            var panel = UIKit.Img(_overlay, "Dialog", UIKit.RoundedRect, UIKit.Background, true, 0.5f);
            return panel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
        }

        static Text AddText(RectTransform parent, string text, int size, Color color, float y, float x = 0)
        {
            var t = UIKit.Txt(parent, text, text, size, color);
            t.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(x, y), new Vector2(760, size + 20));
            return t;
        }

        static void AddButton(RectTransform parent, string label, Color color, Vector2 pos, System.Action onClick)
        {
            var button = UIKit.Button(parent, label, color, onClick);
            button.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), pos, new Vector2(380, 80));
        }

        void ShowTitle()
        {
            _state = State.Title;
            ClearOverlay();

            AddText(_overlay, "JUST <color=#FF4FA3>CHORD</color>", 140, Color.white, -180).Shadow(8);
            AddText(_overlay, _song.Title, 48, Color.white, -420);
            AddText(_overlay, "Zmień chwyt, gdy akord dojedzie do podświetlonej strefy.", 30, UIKit.TextDim, -490);
            AddButton(_overlay, "GRAJ", UIKit.Accent, new Vector2(0, -620), StartSong);
        }

        void ShowPauseMenu()
        {
            var dialog = Dialog(560, 440);
            AddText(dialog, "PAUZA", 64, Color.white, -40);
            AddButton(dialog, "Wznów", UIKit.Hex("#2BB673"), new Vector2(0, -150), Resume);
            AddButton(dialog, "Od nowa", UIKit.Hex("#4F6BFF"), new Vector2(0, -245), StartSong);
            AddButton(dialog, "Zakończ", UIKit.Hex("#E0405E"), new Vector2(0, -340), () => EndSong(false));
        }

        void ShowResults(bool finished)
        {
            var dialog = Dialog(820, 640);
            AddText(dialog, finished ? "Piosenka ukończona!" : "Koniec gry", 56, Color.white, -40);

            var stars = new Image[Scoring.StarCount];
            for (int i = 0; i < stars.Length; i++)
            {
                stars[i] = UIKit.Img(dialog, "Star", UIKit.Star, new Color(1, 1, 1, 0.15f));
                stars[i].rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2((i - 2) * 120, -190), new Vector2(100, 100));
            }

            AddText(dialog, _score.ToString(), 84, UIKit.Perfect, -260).Shadow(5);

            string[] names = { "PERFECT", "GOOD", "MISS", "MAX COMBO" };
            int[] values = { _perfect, _good, _miss, _maxCombo };
            Color[] colors = { UIKit.Perfect, UIKit.Good, UIKit.Miss, Color.white };
            for (int i = 0; i < names.Length; i++)
            {
                float x = (i - 1.5f) * 180;
                AddText(dialog, values[i].ToString(), 48, colors[i], -380, x).rectTransform.sizeDelta = new Vector2(170, 56);
                AddText(dialog, names[i], 20, UIKit.TextDim, -440, x).rectTransform.sizeDelta = new Vector2(170, 28);
            }

            AddButton(dialog, "Zagraj ponownie", UIKit.Hex("#2BB673"), new Vector2(-200, -520), StartSong);
            AddButton(dialog, "Menu", UIKit.Hex("#4F6BFF"), new Vector2(200, -520), BackToTitle);

            StartCoroutine(RevealStars(stars, Scoring.Stars(_score, MaxScore)));
        }

        IEnumerator RevealStars(Image[] stars, int count)
        {
            yield return new WaitForSecondsRealtime(0.35f);
            for (int i = 0; i < count; i++)
            {
                var star = stars[i];
                if (star == null) yield break; // gracz zdążył zamknąć okno
                star.color = UIKit.Perfect;
                var at = _menuFx.PointOf(star.rectTransform);
                _menuFx.Stars(at, 12, new[] { UIKit.Perfect, Color.white });
                _menuFx.Sparks(at, 20, new[] { UIKit.Perfect, UIKit.Accent, Color.white }, 0.6f);
                yield return UIKit.Animate(0.3f, t =>
                {
                    if (star == null) return;
                    float s = Mathf.LerpUnclamped(1.8f, 1f, UIKit.EaseOutBack(t));
                    star.rectTransform.localScale = new Vector3(s, s, 1);
                });
                yield return new WaitForSecondsRealtime(0.15f);
            }
        }
    }
}
