using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace JustChord
{
    /// <summary>
    /// Helpers for building uGUI from code plus procedurally generated sprites,
    /// so the demo needs no imported art.
    /// </summary>
    public static class UIKit
    {
        // ---------- palette ----------
        public static readonly Color Perfect = Hex("#FFD23F");
        public static readonly Color Good = Hex("#4FE3FF");
        public static readonly Color Miss = Hex("#FF4D6D");
        public static readonly Color Panel = new Color(0.05f, 0.04f, 0.13f, 0.82f);
        public static readonly Color TextDim = new Color(1f, 1f, 1f, 0.55f);
        public static readonly Color Accent = Hex("#FF4FA3");

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        public static Color WithAlpha(this Color c, float a) { c.a = a; return c; }

        // ---------- font ----------
        static Font _font;
        public static Font Font
        {
            get
            {
                if (_font != null) return _font;
                try { _font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial", "Helvetica" }, 64); }
                catch { _font = null; }
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        // ---------- sprites ----------
        static Sprite _white, _circle, _soft, _ring, _round, _roundBorder, _star, _gradient, _bg;
        public static Sprite White => _white ??= MakeSprite(4, (x, y) => Color.white);
        public static Sprite Circle => _circle ??= MakeSprite(128, (x, y) =>
        {
            float d = Dist(x, y, 128); return new Color(1, 1, 1, Mathf.Clamp01(62.5f - d));
        });
        public static Sprite SoftCircle => _soft ??= MakeSprite(128, (x, y) =>
        {
            float d = Dist(x, y, 128) / 64f; float a = Mathf.Clamp01(1f - d); return new Color(1, 1, 1, a * a);
        });
        public static Sprite Ring => _ring ??= MakeSprite(128, (x, y) =>
        {
            float d = Dist(x, y, 128); return new Color(1, 1, 1, Mathf.Clamp01(4f - Mathf.Abs(d - 58f)));
        });
        public static Sprite Star => _star ??= MakeStar(128);
        public static Sprite RoundedRect => _round ??= MakeRounded(64, 24, -1);
        public static Sprite RoundedBorder => _roundBorder ??= MakeRounded(64, 24, 4);
        public static Sprite VGradient => _gradient ??= MakeGradient();
        public static Sprite Background => _bg ??= MakeBackground();

        static float Dist(int x, int y, int size)
        {
            float c = (size - 1) * 0.5f; float dx = x - c, dy = y - c; return Mathf.Sqrt(dx * dx + dy * dy);
        }

        static Sprite MakeSprite(int size, Func<int, int, Color> f)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++) px[y * size + x] = f(x, y);
            tex.SetPixels(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
        }

        static Sprite MakeRounded(int size, int radius, float border)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float outer = Mathf.Clamp01(radius - d + 0.5f);
                    float a = outer;
                    if (border > 0) a = outer * Mathf.Clamp01(d - (radius - border) + 0.5f);
                    px[y * size + x] = new Color(1, 1, 1, a);
                }
            tex.SetPixels(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        static Sprite MakeStar(int size)
        {
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float ang = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float r = (i % 2 == 0 ? 0.48f : 0.2f) * size;
                pts[i] = new Vector2(size / 2f + Mathf.Cos(ang) * r, size / 2f + Mathf.Sin(ang) * r - size * 0.03f);
            }
            return MakeSprite(size, (x, y) =>
            {
                int hits = 0;
                for (int sy = 0; sy < 4; sy++)
                    for (int sx = 0; sx < 4; sx++)
                        if (InPoly(new Vector2(x + (sx + 0.5f) / 4f, y + (sy + 0.5f) / 4f), pts)) hits++;
                return new Color(1, 1, 1, hits / 16f);
            });
        }

        static bool InPoly(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            }
            return inside;
        }

        static Sprite MakeGradient()
        {
            var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false)
            { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            Color a = Hex("#4FE3FF"), b = Hex("#B45CFF"), c = Hex("#FF4FA3");
            for (int y = 0; y < 64; y++)
            {
                float t = y / 63f;
                tex.SetPixel(0, y, t < 0.5f ? Color.Lerp(a, b, t * 2f) : Color.Lerp(b, c, (t - 0.5f) * 2f));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 1, 64), new Vector2(0.5f, 0.5f), 100);
        }

        static Sprite MakeBackground()
        {
            const int w = 64, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            Color top = Hex("#1B0B3A"), mid = Hex("#120A2A"), bottom = Hex("#2A0A2E");
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float t = y / (h - 1f);
                    Color c = t > 0.5f ? Color.Lerp(mid, top, (t - 0.5f) * 2f) : Color.Lerp(bottom, mid, t * 2f);
                    float vx = (x / (w - 1f) - 0.5f) * 2f, vy = (t - 0.5f) * 2f;
                    float vignette = 1f - 0.35f * Mathf.Clamp01((vx * vx + vy * vy) * 0.6f);
                    tex.SetPixel(x, y, c * vignette + new Color(0, 0, 0, 1));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100);
        }

        // ---------- builders ----------
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float left = 0, float right = 0, float bottom = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static Image Img(Transform parent, string name, Sprite sprite, Color color, bool sliced = false, float ppuMul = 1f)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sliced) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = ppuMul; }
            return img;
        }

        public static Text Txt(Transform parent, string name, string text, int size, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static T Outline<T>(this T g, Color c, float dist = 2f) where T : Graphic
        {
            var o = g.gameObject.AddComponent<Outline>();
            o.effectColor = c; o.effectDistance = new Vector2(dist, -dist);
            return g;
        }

        public static T Shadow<T>(this T g, Color c, float dist = 3f) where T : Graphic
        {
            var s = g.gameObject.AddComponent<Shadow>();
            s.effectColor = c; s.effectDistance = new Vector2(dist * 0.5f, -dist);
            return g;
        }

        public static Button Button(Transform parent, string name, string label, Color color, Action onClick, int fontSize = 34)
        {
            var img = Img(parent, name, RoundedRect, Color.white, true, 1.2f);
            img.raycastTarget = true;
            var btn = img.gameObject.AddComponent<Button>();
            var cb = btn.colors;
            cb.normalColor = color;
            cb.highlightedColor = Color.Lerp(color, Color.white, 0.25f);
            cb.pressedColor = Color.Lerp(color, Color.black, 0.2f);
            cb.selectedColor = color;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            var t = Txt(img.transform, "Label", label, fontSize, Color.white);
            t.rectTransform.Stretch();
            t.Shadow(new Color(0, 0, 0, 0.35f), 2f);
            return btn;
        }

        // ---------- tweening ----------
        public static IEnumerator Animate(float duration, bool unscaled, Action<float> step)
        {
            float t = 0f;
            while (t < duration)
            {
                step(Mathf.Clamp01(t / duration));
                yield return null;
                t += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            }
            step(1f);
        }

        public static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3) + c1 * Mathf.Pow(t - 1f, 2);
        }

        public static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3);

        public static string FormatTime(float seconds)
        {
            seconds = Mathf.Max(0, seconds);
            int m = (int)(seconds / 60f), s = (int)(seconds % 60f);
            return $"{m}:{s:00}";
        }
    }
}
