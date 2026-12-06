using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JustChord
{
    /// <summary>
    /// The main element of the screen: a horizontal fretboard on which chord diagrams travel
    /// from right to left. When a diagram reaches the highlighted zone the player must switch to that chord.
    /// Each chord occupies a block whose length equals its duration; the diagram "sticks" in the zone
    /// while its block passes and is pushed out by the next one.
    /// </summary>
    public class FretboardView
    {
        public const float Height = 440f;      // strings area + label row
        const float LabelRow = 60f;
        const float StringTop = 45f, StringGap = 58f;
        public const float CardW = 300f;
        const float Margin = 36f;              // space for open / muted markers
        const float FretW = (CardW - Margin - 8f) / 4f;
        public const float ZoneX = 40f;
        static float Speed => Feel.Speed;      // px per second (tunable in the workshop panel)
        const float Gap = 18f;

        public RectTransform Root { get; private set; }
        public RectTransform ZoneCenter { get; private set; }
        public RectTransform RatingAnchor { get; private set; }

        RectTransform _lane;
        Image _zoneFill, _zoneBorder, _strike, _strikeGlow, _zoneFlash;
        readonly List<Card> _cards = new List<Card>();
        readonly List<Image> _beatLines = new List<Image>();
        readonly Image[] _strings = new Image[6];
        Song _song;
        float _flash, _strum;

        static float StringY(int row) => Height - StringTop - StringGap * row;      // row 0 = high E (top)
        static float RowOf(int stringIndex) => 5 - stringIndex;                       // string 0 = low E

        class Card
        {
            public ChordEvent Ev;
            public RectTransform Rt;
            public CanvasGroup Group;
            public Image Bg, Border, Bracket, BracketEnd;
            public readonly List<RectTransform> Dots = new List<RectTransform>();
            public Color Tint;
            public float FlashT, ShakeT;
        }

        public void Build(RectTransform parent, Song song)
        {
            _song = song;
            Root = UIKit.Rect("Fretboard", parent);
            Root.anchorMin = new Vector2(0, 0); Root.anchorMax = new Vector2(1, 0);
            Root.pivot = Vector2.zero;
            Root.offsetMin = new Vector2(140, 262);
            Root.offsetMax = new Vector2(-40, 262 + Height);

            float stringsBottom = LabelRow;

            // background
            var bg = UIKit.Img(Root, "Board", UIKit.RoundedRect, new Color(0.04f, 0.03f, 0.1f, 0.78f), true, 0.6f);
            bg.rectTransform.anchorMin = Vector2.zero; bg.rectTransform.anchorMax = Vector2.one;
            bg.rectTransform.offsetMin = new Vector2(-110, stringsBottom - 6);
            bg.rectTransform.offsetMax = new Vector2(10, 6);
            var wood = UIKit.Img(Root, "Wood", UIKit.White, UIKit.Hex("#3A2418").WithAlpha(0.35f));
            Pin(wood.rectTransform, 0, stringsBottom + 8, 0, Height - stringsBottom - 16, true);

            // zone fill (under strings)
            _zoneFill = UIKit.Img(Root, "ZoneFill", UIKit.White, UIKit.Good.WithAlpha(0.07f));
            Pin(_zoneFill.rectTransform, ZoneX, stringsBottom, CardW, Height - stringsBottom);
            _zoneFlash = UIKit.Img(Root, "ZoneFlash", UIKit.White, new Color(1, 1, 1, 0));
            Pin(_zoneFlash.rectTransform, ZoneX, stringsBottom, CardW, Height - stringsBottom);

            // strings + labels
            for (int row = 0; row < 6; row++)
            {
                int s = 5 - row;
                float thick = 2f + s * 0.9f;
                var str = UIKit.Img(Root, "String" + row, UIKit.White, new Color(0.86f, 0.82f, 0.74f, 0.85f));
                Pin(str.rectTransform, 0, StringY(row) - thick / 2f, 0, thick, true);
                _strings[row] = str;

                var badge = UIKit.Img(Root, "Label" + row, UIKit.Circle, new Color(1, 1, 1, 0.1f));
                badge.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(-55, StringY(row)), new Vector2(40, 40));
                var t = UIKit.Txt(badge.transform, "T", ChordShape.StringNames[s], 22, Color.white);
                t.rectTransform.Stretch();
            }
            var nut = UIKit.Img(Root, "Nut", UIKit.White, new Color(0.95f, 0.93f, 0.85f, 0.9f));
            Pin(nut.rectTransform, ZoneX - 14, StringY(5) - 14, 6, StringY(0) - StringY(5) + 28);

            // lane with moving content
            _lane = UIKit.Rect("Lane", Root);
            _lane.Stretch();
            _lane.gameObject.AddComponent<RectMask2D>();

            for (int i = 0; i < 64; i++)
            {
                var line = UIKit.Img(_lane, "Beat", UIKit.White, Color.white);
                Pin(line.rectTransform, 0, stringsBottom + 4, 2, Height - stringsBottom - 8);
                line.gameObject.SetActive(false);
                _beatLines.Add(line);
            }

            foreach (var ev in song.Chords) _cards.Add(BuildCard(ev));

            // zone border + strike line on top of the cards
            _zoneBorder = UIKit.Img(Root, "ZoneBorder", UIKit.RoundedBorder, UIKit.Good.WithAlpha(0.55f), true, 1.4f);
            Pin(_zoneBorder.rectTransform, ZoneX - 6, stringsBottom - 4, CardW + 12, Height - stringsBottom + 8);
            _strikeGlow = UIKit.Img(Root, "StrikeGlow", UIKit.SoftCircle, UIKit.Good.WithAlpha(0.5f));
            Pin(_strikeGlow.rectTransform, ZoneX - 40, stringsBottom - 30, 80, Height - stringsBottom + 60);
            _strike = UIKit.Img(Root, "Strike", UIKit.White, Color.white);
            Pin(_strike.rectTransform, ZoneX - 3, stringsBottom - 4, 6, Height - stringsBottom + 8);

            ZoneCenter = UIKit.Rect("ZoneCenter", Root);
            Pin(ZoneCenter, ZoneX + CardW / 2f, (Height + stringsBottom) / 2f, 1, 1);
            RatingAnchor = UIKit.Rect("RatingAnchor", Root);
            Pin(RatingAnchor, ZoneX + CardW / 2f, Height + 55, 1, 1);
        }

        static void Pin(RectTransform rt, float x, float y, float w, float h, bool stretchX = false)
        {
            rt.pivot = Vector2.zero;
            if (stretchX)
            {
                rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 0);
                rt.offsetMin = new Vector2(x, y); rt.offsetMax = new Vector2(-x, y + h);
            }
            else
            {
                rt.anchorMin = rt.anchorMax = Vector2.zero;
                rt.anchoredPosition = new Vector2(x, y);
                rt.sizeDelta = new Vector2(w, h);
            }
        }

        Card BuildCard(ChordEvent ev)
        {
            var c = new Card { Ev = ev, Tint = ev.Chord.Color };
            var col = ev.Chord.Color;

            c.Bracket = UIKit.Img(_lane, "Bracket", UIKit.White, col.WithAlpha(0.55f));
            Pin(c.Bracket.rectTransform, 0, 4, 10, 5);
            c.BracketEnd = UIKit.Img(_lane, "BracketEnd", UIKit.White, col.WithAlpha(0.8f));
            Pin(c.BracketEnd.rectTransform, 0, 0, 4, 22);

            c.Rt = UIKit.Rect("Chord_" + ev.Index + "_" + ev.Chord.Id, _lane);
            Pin(c.Rt, 0, 0, CardW, Height);
            c.Group = c.Rt.gameObject.AddComponent<CanvasGroup>();
            c.Group.blocksRaycasts = false;

            float top = Height - StringTop + 22, bottom = LabelRow + 4;
            c.Bg = UIKit.Img(c.Rt, "Bg", UIKit.RoundedRect, col.WithAlpha(0.16f), true, 1.2f);
            Pin(c.Bg.rectTransform, 0, bottom, CardW, top - bottom);
            c.Border = UIKit.Img(c.Rt, "Border", UIKit.RoundedBorder, col.WithAlpha(0.85f), true, 1.2f);
            Pin(c.Border.rectTransform, 0, bottom, CardW, top - bottom);

            // fret grid
            for (int k = 1; k <= 4; k++)
            {
                var f = UIKit.Img(c.Rt, "Fret" + k, UIKit.White, new Color(1, 1, 1, 0.35f));
                Pin(f.rectTransform, Margin + FretW * k - 1, StringY(5) - 10, 2, StringY(0) - StringY(5) + 20);
                var num = UIKit.Txt(c.Rt, "FretNo", k.ToString(), 18, new Color(1, 1, 1, 0.45f));
                Pin(num.rectTransform, Margin + FretW * (k - 0.5f) - 15, top + 1, 30, 20);
            }
            var nut = UIKit.Img(c.Rt, "CardNut", UIKit.White, new Color(1, 1, 1, 0.9f));
            Pin(nut.rectTransform, Margin - 3, StringY(5) - 10, 6, StringY(0) - StringY(5) + 20);

            for (int s = 0; s < 6; s++)
            {
                float y = StringY((int)RowOf(s));
                int fret = ev.Chord.Frets[s];
                if (fret < 0)
                {
                    var x = UIKit.Txt(c.Rt, "Mute", "×", 34, UIKit.Miss.WithAlpha(0.9f));
                    x.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(Margin / 2f, y + 2), new Vector2(30, 30));
                }
                else if (fret == 0)
                {
                    var o = UIKit.Img(c.Rt, "Open", UIKit.Ring, Color.white.WithAlpha(0.9f));
                    o.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(Margin / 2f, y), new Vector2(22, 22));
                }
                else
                {
                    var glow = UIKit.Img(c.Rt, "DotGlow", UIKit.SoftCircle, col.WithAlpha(0.7f));
                    glow.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(Margin + FretW * (fret - 0.5f), y), new Vector2(84, 84));
                    var dot = UIKit.Img(c.Rt, "Dot", UIKit.Circle, Color.Lerp(col, Color.white, 0.15f));
                    dot.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(Margin + FretW * (fret - 0.5f), y), new Vector2(46, 46));
                    dot.Shadow(new Color(0, 0, 0, 0.4f), 3);
                    var n = UIKit.Txt(dot.transform, "Finger", ev.Chord.Fingers[s].ToString(), 24, Color.white);
                    n.rectTransform.Stretch();
                    n.Outline(new Color(0, 0, 0, 0.35f), 1);
                    c.Dots.Add(dot.rectTransform);
                    c.Dots.Add(glow.rectTransform);
                }
            }

            var pill = UIKit.Img(c.Rt, "NamePill", UIKit.RoundedRect, col, true, 1.6f);
            Pin(pill.rectTransform, 30, 14, CardW - 60, 40);
            var name = UIKit.Txt(pill.transform, "Name", ev.Chord.Name, 28, Color.white);
            name.rectTransform.Stretch();
            name.Shadow(new Color(0, 0, 0, 0.4f), 2);

            return c;
        }

        /// <summary>Update positions for the given song time.</summary>
        public void Tick(float t)
        {
            float laneW = _lane.rect.width;
            float beatPhase = Mathf.Repeat(t, _song.BeatDur) / _song.BeatDur;
            float pulse = Feel.BeatPulse ? Mathf.Exp(-beatPhase * 6f) : 0f;

            // beat / bar lines
            int firstBeat = Mathf.FloorToInt(t / _song.BeatDur);
            int used = 0;
            for (int b = firstBeat; Feel.BeatLines && used < _beatLines.Count; b++)
            {
                float bt = b * _song.BeatDur;
                if (bt > _song.ChartEnd + 0.01f) break;
                float x = ZoneX + (bt - t) * Speed;
                if (x > laneW) break;
                if (x < ZoneX) continue;
                var line = _beatLines[used++];
                bool bar = b % _song.BeatsPerBar == 0;
                line.gameObject.SetActive(true);
                line.rectTransform.anchoredPosition = new Vector2(x - (bar ? 2 : 1), line.rectTransform.anchoredPosition.y);
                line.rectTransform.sizeDelta = new Vector2(bar ? 4 : 2, line.rectTransform.sizeDelta.y);
                line.color = new Color(1, 1, 1, bar ? 0.16f : 0.06f);
            }
            for (int i = used; i < _beatLines.Count; i++) _beatLines[i].gameObject.SetActive(false);

            // chord cards
            float dt = Time.deltaTime;
            foreach (var c in _cards)
            {
                float blockX = ZoneX + (c.Ev.Start - t) * Speed;
                float blockW = c.Ev.Duration * Speed - Gap;
                float x = Mathf.Clamp(ZoneX, blockX, blockX + blockW - CardW);
                bool visible = x < laneW + 10 && x + CardW > -10;
                c.Rt.gameObject.SetActive(visible);

                float bStart = Mathf.Max(blockX, ZoneX);
                float bEnd = blockX + blockW;
                bool bracketVisible = Feel.DurationBracket && (visible || (bEnd > ZoneX && blockX < laneW));
                c.Bracket.gameObject.SetActive(bracketVisible && bEnd > bStart);
                c.BracketEnd.gameObject.SetActive(bracketVisible && bEnd > bStart);
                if (bracketVisible)
                {
                    c.Bracket.rectTransform.anchoredPosition = new Vector2(bStart, 4);
                    c.Bracket.rectTransform.sizeDelta = new Vector2(Mathf.Max(0, bEnd - bStart), 5);
                    c.BracketEnd.rectTransform.anchoredPosition = new Vector2(bEnd - 4, 0);
                }
                if (!visible) continue;

                bool active = t >= c.Ev.Start && t < c.Ev.End;
                c.FlashT = Mathf.Max(0, c.FlashT - dt * 1.6f);
                c.ShakeT = Mathf.Max(0, c.ShakeT - dt);
                float shake = c.ShakeT > 0 ? Mathf.Sin(c.ShakeT * 70f) * 14f * c.ShakeT / 0.35f : 0f;
                c.Rt.anchoredPosition = new Vector2(x + shake, 0);

                float fade = x < ZoneX ? Mathf.Clamp01(1f - (ZoneX - x) / (CardW * 0.7f)) : 1f;
                c.Group.alpha = fade;

                var col = c.Ev.Chord.Color;
                c.Bg.color = col.WithAlpha(active ? 0.26f + 0.1f * pulse : 0.14f);
                c.Border.color = Color.Lerp(col.WithAlpha(active ? 0.95f : 0.7f), c.Tint, c.FlashT);
                float s = active ? 1f + 0.08f * pulse : 1f;
                foreach (var d in c.Dots) d.localScale = new Vector3(s, s, 1);
            }

            // zone
            _flash = Mathf.Max(0, _flash - dt * 2.5f);
            _strum = Mathf.Max(0, _strum - dt * 5f);
            _zoneFlash.color = new Color(1, 1, 1, 0.3f * _flash + 0.12f * _strum);
            _strike.color = new Color(1, 1, 1, 0.65f + 0.35f * Mathf.Max(pulse, _strum));
            _strikeGlow.color = Color.Lerp(UIKit.Good, Color.white, _strum).WithAlpha(0.3f + 0.4f * pulse + 0.4f * _flash + 0.5f * _strum);
            _strikeGlow.rectTransform.localScale = new Vector3(1f + 1.5f * _strum, 1f, 1f);
            _zoneBorder.color = UIKit.Good.WithAlpha(0.35f + 0.25f * pulse);
            for (int r = 0; r < 6; r++)
                _strings[r].color = new Color(0.86f, 0.82f, 0.74f, 0.7f + 0.2f * pulse);
        }

        public void FlashZone() { if (Feel.ChangeFlash) _flash = 1f; }

        /// <summary>Immediate acknowledgement of the player's input (Space).</summary>
        public void Strum() { if (Feel.InputFeedback) _strum = 1f; }

        public void OnRated(ChordEvent ev, Rating r)
        {
            if (!Feel.CardReaction) return;
            var c = _cards[ev.Index];
            c.Tint = Scoring.Color(r);
            c.FlashT = 1f;
            if (r == Rating.Miss) c.ShakeT = 0.35f;
        }
    }
}
