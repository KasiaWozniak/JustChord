using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JustChord
{
    // Główny element ekranu: gryf, po którym od prawej do lewej jadą karty z chwytami.
    // Gdy karta dojedzie do podświetlonej strefy, gracz zmienia chwyt.
    // Karta zatrzymuje się w strefie tak długo, jak trwa akord, a potem wypycha ją następna.
    public class FretboardView
    {
        public const float Height = 440f;
        public const float CardW = 300f;
        public const float ZoneX = 40f;      // lewa krawędź strefy
        const float LabelRow = 60f;          // miejsce na nazwę akordu pod strunami
        const float FirstStringY = 105f;     // niskie E
        const float StringGap = 58f;
        const float Margin = 36f;            // miejsce na znaczki x / o przed progiem zerowym
        const float FretW = (CardW - Margin - 8f) / 4f;
        const float Gap = 18f;               // odstęp między kartami

        public RectTransform ZoneCenter { get; private set; }
        public RectTransform StrikeLine { get; private set; }
        public RectTransform RatingAnchor { get; private set; }

        class Card
        {
            public ChordEvent Ev;
            public RectTransform Rt;
            public CanvasGroup Group;
            public Image Bg;
            public readonly List<RectTransform> Dots = new List<RectTransform>();
            public Color RatingColor;
            public float FlashT, ShakeT;
        }

        RectTransform _lane;
        Image _zone, _strike, _strikeGlow;
        readonly Image[] _strings = new Image[6];
        readonly List<Card> _cards = new List<Card>();
        readonly List<Image> _beatLines = new List<Image>();
        Song _song;
        float _flash, _strum;

        static float StringY(int s) => FirstStringY + StringGap * s; // s = 0 to niskie E (na dole)

        public void Build(RectTransform parent, Song song)
        {
            _song = song;
            var root = UIKit.Rect("Fretboard", parent);
            root.anchorMin = Vector2.zero;
            root.anchorMax = new Vector2(1, 0);
            root.pivot = Vector2.zero;
            root.offsetMin = new Vector2(140, 262);
            root.offsetMax = new Vector2(-40, 262 + Height);

            UIKit.Img(root, "Board", UIKit.RoundedRect, UIKit.Panel, true, 0.6f).rectTransform.Stretch(-110, -10, LabelRow - 6, -6);

            _zone = UIKit.Img(root, "Zone", UIKit.White, Color.clear);
            Pin(_zone.rectTransform, ZoneX, LabelRow, CardW, Height - LabelRow);

            for (int s = 0; s < 6; s++)
            {
                float thickness = 2f + (5 - s) * 0.9f;
                _strings[s] = UIKit.Img(root, "String", UIKit.White, Color.white);
                var rt = _strings[s].rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = new Vector2(1, 0);
                rt.offsetMin = new Vector2(0, StringY(s) - thickness / 2f);
                rt.offsetMax = new Vector2(0, StringY(s) + thickness / 2f);

                var name = UIKit.Txt(root, "StringName", ChordShape.StringNames[s], 22, UIKit.TextDim);
                name.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(-55, StringY(s)), new Vector2(40, 40));
            }

            // wszystko, co się przesuwa, jest w masce, żeby nie wychodziło poza gryf
            _lane = UIKit.Rect("Lane", root).Stretch();
            _lane.gameObject.AddComponent<RectMask2D>();

            for (int i = 0; i < 64; i++)
            {
                var line = UIKit.Img(_lane, "BeatLine", UIKit.White, Color.white);
                line.gameObject.SetActive(false);
                _beatLines.Add(line);
            }

            foreach (var ev in song.Chords) _cards.Add(BuildCard(ev));

            _strikeGlow = UIKit.Img(root, "StrikeGlow", UIKit.SoftCircle, Color.clear);
            Pin(_strikeGlow.rectTransform, ZoneX - 40, LabelRow - 30, 80, Height - LabelRow + 60);
            _strike = UIKit.Img(root, "Strike", UIKit.White, Color.white);
            Pin(_strike.rectTransform, ZoneX - 3, LabelRow - 4, 6, Height - LabelRow + 8);

            float middle = (Height + LabelRow) / 2f;
            ZoneCenter = UIKit.Rect("ZoneCenter", root);
            Pin(ZoneCenter, ZoneX + CardW / 2f, middle, 1, 1);
            StrikeLine = UIKit.Rect("StrikeLine", root);
            Pin(StrikeLine, ZoneX, middle, 1, 1);
            RatingAnchor = UIKit.Rect("RatingAnchor", root);
            Pin(RatingAnchor, ZoneX + CardW / 2f, Height + 55, 1, 1);
        }

        // Ustawia prostokąt w pikselach liczonych od lewego dolnego rogu rodzica.
        static void Pin(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        Card BuildCard(ChordEvent ev)
        {
            var color = ev.Chord.Color;
            var card = new Card { Ev = ev };
            card.Rt = UIKit.Rect("Chord " + ev.Chord.Id, _lane);
            Pin(card.Rt, 0, 0, CardW, Height);
            card.Group = card.Rt.gameObject.AddComponent<CanvasGroup>();

            const float bottom = LabelRow + 4, top = Height - 23;
            card.Bg = UIKit.Img(card.Rt, "Bg", UIKit.RoundedRect, color.WithAlpha(0.14f), true, 1.2f);
            Pin(card.Bg.rectTransform, 0, bottom, CardW, top - bottom);

            // progi, pierwszy (zerowy) jest grubszy
            float low = StringY(0) - 10, high = StringY(5) + 10;
            for (int k = 0; k <= 4; k++)
            {
                float w = k == 0 ? 6 : 2;
                var fret = UIKit.Img(card.Rt, "Fret", UIKit.White, new Color(1, 1, 1, k == 0 ? 0.9f : 0.35f));
                Pin(fret.rectTransform, Margin + FretW * k - w / 2f, low, w, high - low);
            }

            for (int s = 0; s < 6; s++)
            {
                int fret = ev.Chord.Frets[s];
                var pos = new Vector2(Margin + FretW * (fret - 0.5f), StringY(s));

                if (fret <= 0)
                {
                    // x = struna wyciszona, o = struna pusta
                    var mark = UIKit.Txt(card.Rt, "Mark", fret < 0 ? "x" : "o", 30, fret < 0 ? UIKit.Miss : Color.white);
                    mark.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(Margin / 2f, StringY(s) + 3), new Vector2(30, 30));
                    continue;
                }

                var dot = UIKit.Img(card.Rt, "Dot", UIKit.Circle, color);
                dot.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0.5f), pos, new Vector2(46, 46));
                UIKit.Txt(dot.transform, "Finger", ev.Chord.Fingers[s].ToString(), 24, Color.white).rectTransform.Stretch();
                card.Dots.Add(dot.rectTransform);
            }

            var label = UIKit.Img(card.Rt, "NameBg", UIKit.RoundedRect, color, true, 1.6f);
            Pin(label.rectTransform, 30, 14, CardW - 60, 40);
            UIKit.Txt(label.transform, "Name", ev.Chord.Name, 28, Color.white).rectTransform.Stretch();
            return card;
        }

        public void Tick(float time)
        {
            float dt = Time.deltaTime;
            float laneW = _lane.rect.width;
            float beatPhase = Mathf.Repeat(time, _song.BeatDur) / _song.BeatDur;
            float pulse = Feel.BeatPulse ? Mathf.Exp(-beatPhase * 6f) : 0f; // 1 na każde uderzenie metrum, potem szybko spada

            UpdateBeatLines(time, laneW);

            foreach (var c in _cards)
            {
                // blok akordu ma długość proporcjonalną do czasu trwania,
                // a karta stoi w strefie, dopóki blok przez nią przejeżdża
                float blockX = ZoneX + (c.Ev.Start - time) * Feel.Speed;
                float blockW = c.Ev.Duration * Feel.Speed - Gap;
                float x = Mathf.Clamp(ZoneX, blockX, blockX + blockW - CardW);

                bool visible = x < laneW + 10 && x + CardW > -10;
                c.Rt.gameObject.SetActive(visible);
                if (!visible) continue;

                c.FlashT = Mathf.Max(0, c.FlashT - dt * 1.6f);
                c.ShakeT = Mathf.Max(0, c.ShakeT - dt);
                float shake = Mathf.Sin(c.ShakeT * 70f) * 40f * c.ShakeT;
                c.Rt.anchoredPosition = new Vector2(x + shake, 0);

                // karta wypychana ze strefy powoli znika
                c.Group.alpha = x < ZoneX ? Mathf.Clamp01(1f - (ZoneX - x) / (CardW * 0.7f)) : 1f;

                bool active = time >= c.Ev.Start && time < c.Ev.End;
                var color = c.Ev.Chord.Color.WithAlpha(active ? 0.26f + 0.1f * pulse : 0.14f);
                c.Bg.color = Color.Lerp(color, c.RatingColor.WithAlpha(0.6f), c.FlashT);

                float scale = active ? 1f + 0.08f * pulse : 1f;
                foreach (var dot in c.Dots) dot.localScale = new Vector3(scale, scale, 1);
            }

            _flash = Mathf.Max(0, _flash - dt * 2.5f);
            _strum = Mathf.Max(0, _strum - dt * 5f);
            _zone.color = Color.Lerp(UIKit.Good, Color.white, _flash).WithAlpha(0.07f + 0.25f * _flash + 0.1f * _strum);
            _strike.color = new Color(1, 1, 1, 0.65f + 0.35f * Mathf.Max(pulse, _strum));
            _strikeGlow.color = Color.Lerp(UIKit.Good, Color.white, _strum).WithAlpha(0.3f + 0.4f * pulse + 0.4f * _flash + 0.5f * _strum);
            _strikeGlow.rectTransform.localScale = new Vector3(1f + 1.5f * _strum, 1f, 1f);
            foreach (var str in _strings) str.color = new Color(0.86f, 0.82f, 0.74f, 0.7f + 0.2f * pulse);
        }

        void UpdateBeatLines(float time, float laneW)
        {
            int used = 0;
            if (Feel.BeatLines)
            {
                for (int beat = Mathf.FloorToInt(time / _song.BeatDur); used < _beatLines.Count; beat++)
                {
                    float beatTime = beat * _song.BeatDur;
                    float x = ZoneX + (beatTime - time) * Feel.Speed;
                    if (x > laneW || beatTime > _song.ChartEnd + 0.01f) break;
                    if (x < ZoneX) continue;

                    bool barStart = beat % _song.BeatsPerBar == 0;
                    float w = barStart ? 4 : 2;
                    var line = _beatLines[used++];
                    line.gameObject.SetActive(true);
                    line.color = new Color(1, 1, 1, barStart ? 0.16f : 0.06f);
                    Pin(line.rectTransform, x - w / 2f, LabelRow + 4, w, Height - LabelRow - 8);
                }
            }
            for (int i = used; i < _beatLines.Count; i++) _beatLines[i].gameObject.SetActive(false);
        }

        public void FlashZone()
        {
            if (Feel.ChangeFlash) _flash = 1f;
        }

        // natychmiastowa reakcja na wciśnięcie spacji, zanim przyjdzie ocena
        public void Strum()
        {
            if (Feel.InputFeedback) _strum = 1f;
        }

        public void OnRated(ChordEvent ev, Rating rating)
        {
            if (!Feel.CardReaction) return;
            var card = _cards[ev.Index];
            card.RatingColor = Scoring.Color(rating);
            card.FlashT = 1f;
            if (rating == Rating.Miss) card.ShakeT = 0.35f;
        }
    }
}
