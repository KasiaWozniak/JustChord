using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace JustChord
{
    /// <summary>
    /// Entry point of the Just Chord demo. Builds the whole UI from code, renders the backing track,
    /// runs the song clock, asks the judge for ratings and drives the menus.
    /// It is spawned automatically when any scene loads (see <see cref="Boot"/>).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        enum State { Title, Playing, Paused, Results }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<GameManager>() == null)
                new GameObject("JustChord").AddComponent<GameManager>();
        }

        State _state = State.Title;
        Song _song;
        AudioSource _audio;
        IChordJudge _judge;
        WorkshopPanel _workshop;

        RectTransform _canvas, _gameRoot, _overlay;
        UIParticles _bgFx, _fx, _uiFx;

        // per-run
        FretboardView _board;
        LyricsView _lyrics;
        ScoreBarView _scoreBar;
        TimelineView _timeline;
        CameraPanel _camera;
        RatingPopup _popup;
        Text _countdown, _keyboardHint;
        float _time, _ambientT, _zoneSparkT;
        int _nextJudge, _activeChord;
        int _score, _combo, _maxCombo, _perfect, _good, _miss;
        int MaxScore => _song.Chords.Count * Scoring.PerfectPoints;

        void Awake()
        {
            Application.targetFrameRate = 120;
            Time.timeScale = 1f;
            Feel.Defaults();
            Feel.KeyboardJudge = false;
            var cam = Camera.main;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = UIKit.Hex("#120A2A"); }

            _song = DemoSong.Create();
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.clip = GuitarSynth.Render(_song);

            BuildCanvas();
            ShowTitle();
        }

        // ------------------------------------------------------------------ setup

        void BuildCanvas()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var go = new GameObject("JustChordCanvas", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            go.AddComponent<GraphicRaycaster>();
            _canvas = (RectTransform)go.transform;

            var bg = UIKit.Img(_canvas, "Background", UIKit.Background, Color.white);
            bg.rectTransform.Stretch();
            _bgFx = Layer("BackgroundFx");
            _bgFx.Gated = false;
            _gameRoot = UIKit.Rect("Game", _canvas).Stretch();
            _fx = Layer("Fx");
            _overlay = UIKit.Rect("Overlay", _canvas).Stretch();
            _uiFx = Layer("UiFx");
            _workshop = new WorkshopPanel();
            _workshop.Build(UIKit.Rect("Workshop", _canvas).Stretch());
        }

        UIParticles Layer(string name)
        {
            var rt = UIKit.Rect(name, _canvas).Stretch();
            return rt.gameObject.AddComponent<UIParticles>();
        }

        void BuildGame()
        {
            foreach (Transform c in _gameRoot) Destroy(c.gameObject);

            _camera = new CameraPanel(); _camera.Build(_gameRoot, this);
            _scoreBar = new ScoreBarView(); _scoreBar.Build(_gameRoot);
            _scoreBar.StarEarned += OnStarEarned;
            _timeline = new TimelineView(); _timeline.Build(_gameRoot, _song);

            var pause = UIKit.Button(_gameRoot, "PauseButton", "", UIKit.Panel, Pause);
            pause.GetComponent<RectTransform>().Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -30), new Vector2(86, 86));
            for (int i = 0; i < 2; i++)
            {
                var bar = UIKit.Img(pause.transform, "Bar", UIKit.RoundedRect, Color.white, true, 6f);
                bar.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(i == 0 ? -11 : 11, 0), new Vector2(14, 40));
            }

            _board = new FretboardView(); _board.Build(_gameRoot, _song);
            _lyrics = new LyricsView(); _lyrics.Build(_gameRoot, _song);
            _popup = new RatingPopup(); _popup.Build(_board.RatingAnchor);

            _countdown = UIKit.Txt(_gameRoot, "Countdown", "", 120, Color.white);
            _countdown.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(90, 520), new Vector2(900, 160));
            _countdown.Outline(new Color(0.2f, 0, 0.3f, 0.9f), 5).Shadow(new Color(0, 0, 0, 0.5f), 6);

            var pill = UIKit.Img(_gameRoot, "KeyboardHint", UIKit.RoundedRect, UIKit.Accent.WithAlpha(0.9f), true, 1.2f);
            pill.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(60, -40), new Vector2(560, 50));
            _keyboardHint = UIKit.Txt(pill.transform, "T", "SPACJA — uderz w momencie zmiany chwytu", 24, Color.white);
            _keyboardHint.rectTransform.Stretch();
        }

        void EnsureJudge()
        {
            if (Feel.KeyboardJudge && !(_judge is KeyboardChordJudge)) _judge = new KeyboardChordJudge();
            else if (!Feel.KeyboardJudge && !(_judge is RandomChordJudge)) _judge = new RandomChordJudge();
        }

        // ------------------------------------------------------------------ flow

        void StartSong()
        {
            ClearOverlay();
            Time.timeScale = 1f;
            _time = 0f;
            _nextJudge = 0; _activeChord = -1;
            _score = _combo = _maxCombo = _perfect = _good = _miss = 0;
            _judge = null;
            EnsureJudge();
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

        void EndSong(bool completed)
        {
            _state = State.Results;
            _audio.Stop();
            Time.timeScale = 1f;
            _popup?.Hide();
            ShowResults(completed);
        }

        void BackToTitle()
        {
            _audio.Stop();
            _camera?.Stop();
            foreach (Transform c in _gameRoot) Destroy(c.gameObject);
            Time.timeScale = 1f;
            ShowTitle();
        }

        static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnDestroy()
        {
            _camera?.Stop();
            Time.timeScale = 1f;
        }

        // ------------------------------------------------------------------ loop

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame))
            {
                if (_state == State.Playing) Pause();
                else if (_state == State.Paused) Resume();
            }
            if (kb != null && kb.f1Key.wasPressedThisFrame) _workshop.Toggle();
            if (kb != null && _state == State.Title && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                StartSong();

            _audio.mute = !Feel.Music;
            EnsureJudge();
            Ambient();
            if (_state != State.Playing) return;

            // keep Space for strumming: a clicked button must not stay selected and "submit" on Space
            var es = EventSystem.current;
            if (es != null && es.currentSelectedGameObject != null) es.SetSelectedGameObject(null);
            if (kb != null && kb.spaceKey.wasPressedThisFrame) OnStrum();
            _keyboardHint.transform.parent.gameObject.SetActive(Feel.KeyboardJudge);

            // song clock: smooth frame clock, kept in sync with the audio playhead
            // (ClockDriftPct simulates a drifting clock; turn AudioSync off to see the desync)
            _time += Time.deltaTime * (1f + Feel.ClockDriftPct / 100f);
            if (Feel.AudioSync && _audio.isPlaying)
            {
                float at = _audio.timeSamples / (float)_audio.clip.frequency;
                _time = Mathf.Abs(at - _time) > 0.08f ? at : Mathf.Lerp(_time, at, 0.05f);
            }

            _board.Tick(_time);
            _lyrics.Tick(_time);
            _timeline.Tick(_time);
            _scoreBar.Tick();
            _popup.Tick();
            Countdown();
            ChordChanges();
            Judge();

            if (_time >= _song.Length - 0.05f || (!_audio.isPlaying && _time > _song.ChartEnd + 0.5f))
                EndSong(true);
        }

        void OnStrum()
        {
            _board.Strum();
            if (_judge is IStrumReceiver receiver) receiver.OnStrum(_time);
            if (!Feel.InputFeedback) return;
            var at = _fx.PointOf(_board.ZoneCenter, new Vector2(0.5f, 0.5f)) + new Vector2(-FretboardView.CardW / 2f, 0);
            _fx.Emit(at, 14, new UIParticles.Burst
            {
                sprite = UIKit.SoftCircle, colors = new[] { Color.white, UIKit.Good },
                speedMin = 120, speedMax = 380, angleMin = -30, angleMax = 30,
                lifeMin = 0.15f, lifeMax = 0.3f, sizeMin = 6, sizeMax = 14, sizeEnd = 0.2f,
                drag = 4f, spawnBox = new Vector2(3, 160)
            });
        }

        void Ambient()
        {
            if (!Feel.Ambient) return;
            _ambientT -= Time.deltaTime;
            if (_ambientT > 0) return;
            _ambientT = 0.2f;
            var size = _canvas.rect.size;
            var colors = new[] { UIKit.Accent.WithAlpha(0.12f), UIKit.Good.WithAlpha(0.1f), UIKit.Hex("#9B7BFF").WithAlpha(0.12f) };
            _bgFx.Emit(new Vector2(0, -size.y * 0.3f), 1, new UIParticles.Burst
            {
                sprite = UIKit.SoftCircle, colors = colors,
                speedMin = 15, speedMax = 45, angleMin = 70, angleMax = 110,
                lifeMin = 6, lifeMax = 10, sizeMin = 60, sizeMax = 200, sizeEnd = 1.3f,
                spawnBox = new Vector2(size.x * 0.5f, size.y * 0.25f)
            });
        }

        void Countdown()
        {
            float bar = _song.BarDur, beat = _song.BeatDur;
            float firstChord = _song.IntroBars * bar;
            string text = "";
            float phase = 0f;
            if (!Feel.Countdown) { }
            else if (_time < bar) { text = "Przygotuj się!"; phase = 0.5f; }
            else if (_time < firstChord)
            {
                int b = Mathf.FloorToInt((_time - bar) / beat);
                text = (4 - b).ToString();
                phase = ((_time - bar) % beat) / beat;
            }
            else if (_time < firstChord + 0.8f) { text = "GRAJ!"; phase = (_time - firstChord) / 0.8f; }

            _countdown.text = text;
            if (text.Length == 0) return;
            _countdown.fontSize = text.Length > 5 ? 72 : 130;
            float s = 1f + 0.35f * Mathf.Exp(-phase * 8f);
            _countdown.rectTransform.localScale = new Vector3(s, s, 1);
            _countdown.color = (text == "GRAJ!" ? UIKit.Perfect : Color.white).WithAlpha(text.Length > 5 ? 0.9f : 1f - phase * 0.6f);
        }

        void ChordChanges()
        {
            int active = -1;
            for (int i = 0; i < _song.Chords.Count; i++)
                if (_time >= _song.Chords[i].Start && _time < _song.Chords[i].End) { active = i; break; }

            if (active != _activeChord && active >= 0 && Feel.ChangeFlash)
            {
                _board.FlashZone();
                var col = _song.Chords[active].Chord.Color;
                var at = _fx.PointOf(_board.ZoneCenter, new Vector2(0.5f, 0.5f)) + new Vector2(-FretboardView.CardW / 2f, 0);
                _fx.Emit(at, 26, new UIParticles.Burst
                {
                    sprite = UIKit.SoftCircle, colors = new[] { col, Color.white, UIKit.Good },
                    speedMin = 60, speedMax = 260, angleMin = -40, angleMax = 40,
                    lifeMin = 0.3f, lifeMax = 0.6f, sizeMin = 8, sizeMax = 18, sizeEnd = 0.2f,
                    drag = 3f, spawnBox = new Vector2(4, 170)
                });
            }
            _activeChord = active;

            // gentle sparkles rising from the zone while a chord is held
            if (active >= 0)
            {
                _zoneSparkT -= Time.deltaTime;
                if (_zoneSparkT <= 0)
                {
                    _zoneSparkT = 0.06f;
                    var at = _fx.PointOf(_board.ZoneCenter, new Vector2(0.5f, 0.5f)) + new Vector2(0, -170);
                    _fx.Emit(at, 1, new UIParticles.Burst
                    {
                        sprite = UIKit.SoftCircle, colors = new[] { _song.Chords[active].Chord.Color.WithAlpha(0.8f) },
                        speedMin = 60, speedMax = 140, angleMin = 85, angleMax = 95,
                        lifeMin = 1f, lifeMax = 1.8f, sizeMin = 6, sizeMax = 14, sizeEnd = 0.1f,
                        spawnBox = new Vector2(FretboardView.CardW / 2f, 4)
                    });
                }
            }
        }

        void Judge()
        {
            while (_nextJudge < _song.Chords.Count && _time >= _song.Chords[_nextJudge].Start + _judge.EvaluationDelay)
            {
                var ev = _song.Chords[_nextJudge++];
                var r = _judge.Evaluate(ev, _time);

                _score += Scoring.Points(r);
                if (r == Rating.Miss) { _combo = 0; _miss++; }
                else { _combo++; _maxCombo = Mathf.Max(_maxCombo, _combo); if (r == Rating.Perfect) _perfect++; else _good++; }

                _scoreBar.SetScore(_score, MaxScore);
                _timeline.AddMarker(ev.Start, r);
                _board.OnRated(ev, r);
                string detail = null;
                if (Feel.TimingDetail && _judge is ITimingFeedback timing)
                    detail = timing.LastErrorMs is float e ? TimingText(e) : "BRAK UDERZENIA";
                _popup.Show(r, _combo, detail);
                RatingFx(r);
            }
        }

        static string TimingText(float errorMs)
        {
            if (Mathf.Abs(errorMs) < 15f) return "W PUNKT!";
            return $"{Mathf.Abs(errorMs):0} ms {(errorMs < 0 ? "ZA WCZEŚNIE" : "ZA PÓŹNO")}";
        }

        void RatingFx(Rating r)
        {
            var zone = _fx.PointOf(_board.ZoneCenter, new Vector2(0.5f, 0.5f));
            var label = _fx.PointOf(_board.RatingAnchor, new Vector2(0.5f, 0.5f));
            switch (r)
            {
                case Rating.Perfect:
                    _fx.Sparks(zone, 60, new[] { UIKit.Perfect, UIKit.Accent, UIKit.Good, Color.white }, 1.1f);
                    _fx.Stars(label, 14, new[] { UIKit.Perfect, Color.white });
                    _fx.Shockwave(zone, UIKit.Perfect.WithAlpha(0.9f), 520);
                    _fx.Shockwave(label, Color.white.WithAlpha(0.6f), 300);
                    break;
                case Rating.Good:
                    _fx.Sparks(zone, 30, new[] { UIKit.Good, Color.white }, 0.8f);
                    _fx.Shockwave(zone, UIKit.Good.WithAlpha(0.7f), 380);
                    break;
                default:
                    _fx.Debris(label, 22, UIKit.Miss);
                    break;
            }
        }

        void OnStarEarned(int count, RectTransform star)
        {
            var at = _fx.PointOf(star, new Vector2(0.5f, 0.5f));
            _fx.Stars(at, 16, new[] { UIKit.Perfect, Color.white }, 0.9f);
            _fx.Sparks(at, 24, new[] { UIKit.Perfect, Color.white }, 0.6f);
            _fx.Shockwave(at, UIKit.Perfect, 220);
        }

        // ------------------------------------------------------------------ menus

        void ClearOverlay()
        {
            foreach (Transform c in _overlay) Destroy(c.gameObject);
        }

        RectTransform Dialog(float w, float h, float dim)
        {
            ClearOverlay();
            var shade = UIKit.Img(_overlay, "Shade", UIKit.White, new Color(0.02f, 0, 0.06f, dim));
            shade.rectTransform.Stretch();
            shade.raycastTarget = true;
            var panel = UIKit.Img(_overlay, "Panel", UIKit.RoundedRect, new Color(0.08f, 0.05f, 0.2f, 0.96f), true, 0.5f);
            var rt = panel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
            var border = UIKit.Img(rt, "Border", UIKit.RoundedBorder, UIKit.Accent.WithAlpha(0.6f), true, 0.5f);
            border.rectTransform.Stretch();
            StartCoroutine(UIKit.Animate(0.3f, true, t =>
            {
                if (rt == null) return;
                float s = Mathf.LerpUnclamped(0.85f, 1f, UIKit.EaseOutBack(t));
                rt.localScale = new Vector3(s, s, 1);
            }));
            return rt;
        }

        static Text Title(RectTransform parent, string text, float y, int size, Color color)
        {
            var t = UIKit.Txt(parent, "Title", text, size, color);
            t.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(900, size + 20));
            t.Shadow(new Color(0, 0, 0, 0.5f), 4);
            return t;
        }

        static void MenuButton(RectTransform parent, string label, Color color, float y, System.Action action, float w = 420)
        {
            var b = UIKit.Button(parent, label, label, color, action);
            b.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(w, 80));
        }

        void ShowPauseMenu()
        {
            var p = Dialog(600, 560, 0.7f);
            Title(p, "PAUZA", -40, 72, Color.white);
            var info = UIKit.Txt(p, "Info", $"{_song.Title}  ·  {UIKit.FormatTime(_time)} / {UIKit.FormatTime(_song.ChartEnd)}", 26, UIKit.TextDim, TextAnchor.MiddleCenter, FontStyle.Normal);
            info.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -135), new Vector2(560, 40));
            MenuButton(p, "▶  Wznów", UIKit.Hex("#2BB673"), -200, Resume);
            MenuButton(p, "↻  Zagraj od nowa", UIKit.Hex("#4F6BFF"), -300, StartSong);
            MenuButton(p, "■  Zakończ grę", UIKit.Hex("#E0405E"), -400, () => EndSong(false));
            var hint = UIKit.Txt(p, "Hint", "Esc — wznów", 20, UIKit.TextDim, TextAnchor.MiddleCenter, FontStyle.Normal);
            hint.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 34), new Vector2(400, 30));
        }

        void ShowResults(bool completed)
        {
            var p = Dialog(820, 760, 0.75f);
            Title(p, completed ? "Piosenka ukończona!" : "Gra zakończona", -40, 60, Color.white);
            var sub = UIKit.Txt(p, "Song", _song.Title + " — " + _song.Artist, 26, UIKit.TextDim, TextAnchor.MiddleCenter, FontStyle.Normal);
            sub.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -120), new Vector2(760, 36));

            int stars = _scoreBar != null ? _scoreBar.StarsEarned : 0;
            // the bar animates; count stars from the real score so none are lost on an early finish
            int byScore = Mathf.FloorToInt(Mathf.Clamp01(_score / (MaxScore * Scoring.FullBarShare)) * Scoring.StarCount + 0.0001f);
            stars = Mathf.Max(stars, byScore);

            var starImgs = new Image[Scoring.StarCount];
            for (int i = 0; i < Scoring.StarCount; i++)
            {
                var s = UIKit.Img(p, "Star", UIKit.Star, new Color(1, 1, 1, 0.15f));
                s.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2((i - 2) * 120, -230), new Vector2(100, 100));
                starImgs[i] = s;
            }

            var score = UIKit.Txt(p, "Score", _score.ToString("N0").Replace(",", " "), 84, UIKit.Perfect);
            score.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -320), new Vector2(700, 100));
            score.Shadow(new Color(0, 0, 0, 0.5f), 5);

            int rated = _perfect + _good + _miss;
            float acc = rated > 0 ? (_perfect + _good * 0.6f) / rated * 100f : 0f;
            string[] names = { "PERFECT", "GOOD", "MISS", "MAX COMBO" };
            string[] values = { _perfect.ToString(), _good.ToString(), _miss.ToString(), _maxCombo.ToString() };
            Color[] cols = { UIKit.Perfect, UIKit.Good, UIKit.Miss, Color.white };
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * 180;
                var v = UIKit.Txt(p, "Val", values[i], 48, cols[i]);
                v.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(x, -430), new Vector2(170, 56));
                var n = UIKit.Txt(p, "Name", names[i], 20, UIKit.TextDim);
                n.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(x, -488), new Vector2(170, 28));
            }
            var accText = UIKit.Txt(p, "Acc", $"Celność: {acc:0}%   ·   Akordy: {rated}/{_song.Chords.Count}", 24, UIKit.TextDim, TextAnchor.MiddleCenter, FontStyle.Normal);
            accText.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -540), new Vector2(760, 34));

            var again = UIKit.Button(p, "Again", "↻  Zagraj ponownie", UIKit.Hex("#2BB673"), StartSong);
            again.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-190, 50), new Vector2(360, 80));
            var menu = UIKit.Button(p, "Menu", "Menu główne", UIKit.Hex("#4F6BFF"), BackToTitle);
            menu.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(190, 50), new Vector2(360, 80));

            StartCoroutine(RevealStars(starImgs, stars));
        }

        IEnumerator RevealStars(Image[] imgs, int count)
        {
            yield return new WaitForSecondsRealtime(0.35f);
            for (int i = 0; i < count; i++)
            {
                var img = imgs[i];
                if (img == null) yield break;
                img.color = UIKit.Perfect;
                var at = _uiFx.PointOf(img.rectTransform, new Vector2(0.5f, 0.5f));
                _uiFx.Stars(at, 12, new[] { UIKit.Perfect, Color.white }, 0.8f);
                _uiFx.Sparks(at, 20, new[] { UIKit.Perfect, UIKit.Accent, Color.white }, 0.6f);
                _uiFx.Shockwave(at, UIKit.Perfect, 260);
                yield return UIKit.Animate(0.3f, true, t =>
                {
                    if (img == null) return;
                    float s = Mathf.LerpUnclamped(1.8f, 1f, UIKit.EaseOutBack(t));
                    img.rectTransform.localScale = new Vector3(s, s, 1);
                });
                yield return new WaitForSecondsRealtime(0.15f);
            }
        }

        void ShowTitle()
        {
            _state = State.Title;
            ClearOverlay();
            var root = UIKit.Rect("Title", _overlay).Stretch();

            var logo1 = UIKit.Txt(root, "Logo", "JUST", 140, Color.white);
            logo1.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(1, 1), new Vector2(-10, -90), new Vector2(500, 170));
            logo1.alignment = TextAnchor.MiddleRight;
            logo1.Shadow(new Color(0, 0, 0, 0.5f), 8);
            var logo2 = UIKit.Txt(root, "Logo2", "CHORD", 140, UIKit.Accent);
            logo2.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, 1), new Vector2(10, -90), new Vector2(600, 170));
            logo2.alignment = TextAnchor.MiddleLeft;
            logo2.Outline(UIKit.Hex("#FFD23F"), 3).Shadow(new Color(0, 0, 0, 0.5f), 8);
            var tag = UIKit.Txt(root, "Tagline", "Ucz się gry na gitarze w rytmie muzyki  ·  WERSJA DEMO", 30, UIKit.TextDim, TextAnchor.MiddleCenter, FontStyle.Normal);
            tag.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -270), new Vector2(1400, 40));

            var card = UIKit.Img(root, "SongCard", UIKit.RoundedRect, UIKit.Panel, true, 0.5f);
            var c = card.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(900, 360));
            UIKit.Img(c, "Border", UIKit.RoundedBorder, UIKit.Accent.WithAlpha(0.5f), true, 0.5f).rectTransform.Stretch();
            var title = UIKit.Txt(c, "Song", _song.Title, 56, Color.white, TextAnchor.UpperLeft);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -30), new Vector2(820, 70));
            var meta = UIKit.Txt(c, "Meta", $"{_song.Artist}   ·   {_song.Bpm:0} BPM   ·   {UIKit.FormatTime(_song.ChartEnd)}   ·   {_song.Chords.Count} zmian akordów",
                24, UIKit.TextDim, TextAnchor.UpperLeft, FontStyle.Normal);
            meta.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(42, -105), new Vector2(820, 34));

            int k = 0;
            foreach (var chord in Chords.All.Values)
            {
                var pill = UIKit.Img(c, "Pill", UIKit.RoundedRect, chord.Color, true, 1.6f);
                pill.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(40 + k * 165, -160), new Vector2(150, 48));
                var t = UIKit.Txt(pill.transform, "T", chord.Name, 26, Color.white);
                t.rectTransform.Stretch();
                t.Shadow(new Color(0, 0, 0, 0.4f), 2);
                k++;
            }
            var how = UIKit.Txt(c, "How",
                "Gdy akord wjedzie do podświetlonej strefy — zmień chwyt!\nW wersji demo ocena jest losowa.  Esc — pauza,  F1 — panel warsztatowy.",
                24, Color.white.WithAlpha(0.8f), TextAnchor.UpperLeft, FontStyle.Normal);
            how.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(42, -240), new Vector2(820, 80));

            var play = UIKit.Button(root, "Play", "▶  GRAJ", UIKit.Accent, StartSong, 44);
            var prt = play.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(380, 100));
            StartCoroutine(Pulse(prt));
        }

        IEnumerator Pulse(RectTransform rt)
        {
            while (rt != null)
            {
                float s = 1f + 0.04f * Mathf.Sin(Time.unscaledTime * 4f);
                rt.localScale = new Vector3(s, s, 1);
                yield return null;
            }
        }
    }
}
