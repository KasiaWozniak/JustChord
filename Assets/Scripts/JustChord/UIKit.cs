using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace JustChord
{
    // Pomocnicze funkcje do budowania UI z kodu oraz proste sprite'y generowane w locie,
    // dzięki czemu projekt nie potrzebuje żadnych grafik.
    public static class UIKit
    {
        public static readonly Color Perfect = Hex("#FFD23F");
        public static readonly Color Good = Hex("#4FE3FF");
        public static readonly Color Miss = Hex("#FF4D6D");
        public static readonly Color Accent = Hex("#FF4FA3");
        public static readonly Color Background = Hex("#140C2C");
        public static readonly Color Panel = new Color(0.05f, 0.04f, 0.13f, 0.85f);
        public static readonly Color TextDim = new Color(1f, 1f, 1f, 0.55f);

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        public static Color WithAlpha(this Color c, float a)
        {
            c.a = a;
            return c;
        }

        static Font _font;
        public static Font Font
        {
            get
            {
                if (_font == null) _font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, 64);
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        // sprite'y

        static Sprite _white, _circle, _softCircle, _star, _roundedRect;

        public static Sprite White => _white ??= MakeSprite(4, (x, y) => 1f);
        public static Sprite Circle => _circle ??= MakeSprite(128, (x, y) => Mathf.Clamp01(62.5f - DistToCenter(x, y, 128)));
        public static Sprite SoftCircle => _softCircle ??= MakeSprite(128, (x, y) =>
        {
            float a = Mathf.Clamp01(1f - DistToCenter(x, y, 128) / 64f);
            return a * a;
        });
        public static Sprite Star => _star ??= MakeStar(128);
        public static Sprite RoundedRect => _roundedRect ??= MakeRoundedRect(64, 24);

        static float DistToCenter(int x, int y, int size)
        {
            float c = (size - 1) * 0.5f;
            return Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
        }

        // Tworzy biały sprite, a funkcja alpha(x, y) mówi, jak bardzo widoczny jest dany piksel.
        static Sprite MakeSprite(int size, Func<int, int, float> alpha, Vector4 border = default)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = new Color(1, 1, 1, alpha(x, y));
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, border);
        }

        static Sprite MakeRoundedRect(int size, int radius)
        {
            return MakeSprite(size, (x, y) =>
            {
                // odległość od najbliższego punktu "wnętrza" bez zaokrągleń
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                return Mathf.Clamp01(radius - d + 0.5f);
            }, new Vector4(radius, radius, radius, radius));
        }

        static Sprite MakeStar(int size)
        {
            var points = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float angle = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float r = (i % 2 == 0 ? 0.48f : 0.2f) * size;
                points[i] = new Vector2(size / 2f + Mathf.Cos(angle) * r, size / 2f + Mathf.Sin(angle) * r - size * 0.03f);
            }
            return MakeSprite(size, (x, y) => InPolygon(new Vector2(x + 0.5f, y + 0.5f), points) ? 1f : 0f);
        }

        static bool InPolygon(Vector2 p, Vector2[] poly)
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

        // budowanie UI

        public static RectTransform Rect(string name, Transform parent)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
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
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        // sliced = obrazek rozciągany jak 9-slice, cornerScale zmniejsza zaokrąglenie rogów
        public static Image Img(Transform parent, string name, Sprite sprite, Color color, bool sliced = false, float cornerScale = 1f)
        {
            var img = Rect(name, parent).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sliced)
            {
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = cornerScale;
            }
            return img;
        }

        public static Text Txt(Transform parent, string name, string text, int size, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
        {
            var t = Rect(name, parent).gameObject.AddComponent<Text>();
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

        public static T Shadow<T>(this T graphic, float distance = 3f) where T : Graphic
        {
            var shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.5f);
            shadow.effectDistance = new Vector2(distance * 0.5f, -distance);
            return graphic;
        }

        public static Button Button(Transform parent, string label, Color color, Action onClick, int fontSize = 34)
        {
            var img = Img(parent, label, RoundedRect, color, true, 1.2f);
            img.raycastTarget = true;

            // Kolory przycisku mnożą się przez kolor obrazka: najechanie lekko przyciemnia, kliknięcie bardziej.
            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.selectedColor = Color.white;
            colors.highlightedColor = new Color(0.85f, 0.85f, 0.85f);
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(() => onClick());

            Txt(img.transform, "Label", label, fontSize, Color.white).rectTransform.Stretch();
            return button;
        }

        // animacje

        public static IEnumerator Animate(float duration, Action<float> step)
        {
            // czas niezależny od Time.timeScale, żeby działało też na pauzie
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                step(t / duration);
                yield return null;
            }
            step(1f);
        }

        // Dochodzi do 1 z lekkim przestrzeleniem, jak sprężynka.
        public static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3) + c1 * Mathf.Pow(t - 1f, 2);
        }

        public static string FormatTime(float seconds)
        {
            seconds = Mathf.Max(0, seconds);
            return $"{(int)(seconds / 60f)}:{(int)(seconds % 60f):00}";
        }
    }
}
