using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JustChord
{
    // Proste cząsteczki zrobione z obrazków UI. ParticleSystem nie rysuje się na kanwie
    // Screen Space Overlay, dlatego trzymamy pulę zwykłych Image i sami je przesuwamy.
    // Używamy Time.deltaTime, więc na pauzie cząsteczki zatrzymują się razem z grą.
    public class UIParticles : MonoBehaviour
    {
        public struct Burst
        {
            public Sprite Sprite;
            public Color[] Colors;
            public float SpeedMin, SpeedMax;
            public float AngleMin, AngleMax;  // w stopniach, 0 = w prawo, 90 = w górę
            public float LifeMin, LifeMax;
            public float SizeMin, SizeMax;
            public float Gravity, Drag;
            public Vector2 Spread;            // losowe przesunięcie punktu startu
        }

        class Particle
        {
            public Image Image;
            public Vector2 Pos, Vel;
            public float Life, MaxLife, Size, Gravity, Drag;
            public Color Color;
            public bool Alive => Image.gameObject.activeSelf;
        }

        const int MaxParticles = 600;
        readonly List<Particle> _pool = new List<Particle>();

        public Vector2 PointOf(RectTransform target)
        {
            var world = target.TransformPoint(target.rect.center);
            return transform.InverseTransformPoint(world);
        }

        public void Emit(Vector2 at, int count, Burst b)
        {
            if (!Feel.Particles) return;
            count = Mathf.CeilToInt(count * Feel.FxAmount);

            for (int i = 0; i < count; i++)
            {
                var p = GetFree();
                if (p == null) return;

                float angle = Random.Range(b.AngleMin, b.AngleMax) * Mathf.Deg2Rad;
                p.Pos = at + new Vector2(Random.Range(-b.Spread.x, b.Spread.x), Random.Range(-b.Spread.y, b.Spread.y));
                p.Vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(b.SpeedMin, b.SpeedMax);
                p.Life = p.MaxLife = Random.Range(b.LifeMin, b.LifeMax);
                p.Size = Random.Range(b.SizeMin, b.SizeMax);
                p.Gravity = b.Gravity;
                p.Drag = b.Drag;
                p.Color = b.Colors[Random.Range(0, b.Colors.Length)];
                p.Image.sprite = b.Sprite != null ? b.Sprite : UIKit.SoftCircle;
                p.Image.gameObject.SetActive(true);
                p.Image.transform.SetAsLastSibling();
                Draw(p);
            }
        }

        Particle GetFree()
        {
            foreach (var p in _pool)
                if (!p.Alive) return p;
            if (_pool.Count >= MaxParticles) return null;

            var particle = new Particle { Image = UIKit.Img(transform, "Particle", UIKit.SoftCircle, Color.white) };
            _pool.Add(particle);
            return particle;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            foreach (var p in _pool)
            {
                if (!p.Alive) continue;
                p.Life -= dt;
                if (p.Life <= 0f)
                {
                    p.Image.gameObject.SetActive(false);
                    continue;
                }
                p.Vel.y += p.Gravity * dt;
                p.Vel /= 1f + p.Drag * dt;
                p.Pos += p.Vel * dt;
                Draw(p);
            }
        }

        static void Draw(Particle p)
        {
            float age = 1f - p.Life / p.MaxLife; // 0 na początku, 1 na końcu życia
            float size = p.Size * Mathf.Lerp(1f, 0.2f, age);
            p.Image.rectTransform.sizeDelta = new Vector2(size, size);
            p.Image.rectTransform.localPosition = p.Pos;

            // szybkie pojawienie się i powolne znikanie
            float alpha = age < 0.1f ? age / 0.1f : 1f - Mathf.InverseLerp(0.45f, 1f, age);
            p.Image.color = p.Color.WithAlpha(p.Color.a * alpha);
        }

        // gotowe efekty

        public void Sparks(Vector2 at, int count, Color[] colors, float power = 1f)
        {
            Emit(at, count, new Burst
            {
                Colors = colors,
                SpeedMin = 250 * power, SpeedMax = 900 * power, AngleMin = 0, AngleMax = 360,
                LifeMin = 0.4f, LifeMax = 0.9f, SizeMin = 10, SizeMax = 26,
                Gravity = -900, Drag = 2.5f, Spread = new Vector2(20, 20)
            });
        }

        public void Stars(Vector2 at, int count, Color[] colors)
        {
            Emit(at, count, new Burst
            {
                Sprite = UIKit.Star, Colors = colors,
                SpeedMin = 200, SpeedMax = 650, AngleMin = 20, AngleMax = 160,
                LifeMin = 0.6f, LifeMax = 1.1f, SizeMin = 18, SizeMax = 40,
                Gravity = -700, Drag = 1.5f, Spread = new Vector2(30, 10)
            });
        }

        public void Debris(Vector2 at, int count, Color color)
        {
            Emit(at, count, new Burst
            {
                Sprite = UIKit.White, Colors = new[] { color, color * 0.7f },
                SpeedMin = 80, SpeedMax = 260, AngleMin = 200, AngleMax = 340,
                LifeMin = 0.5f, LifeMax = 0.9f, SizeMin = 6, SizeMax = 14,
                Gravity = -900, Drag = 1f, Spread = new Vector2(120, 20)
            });
        }
    }
}
