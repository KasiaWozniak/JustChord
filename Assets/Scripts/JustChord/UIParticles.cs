using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JustChord
{
    /// <summary>
    /// Lightweight particle system made of pooled UI Images, so effects render
    /// in the same overlay canvas as the rest of the game. Uses scaled time,
    /// which means particles freeze while the game is paused.
    /// </summary>
    public class UIParticles : MonoBehaviour
    {
        public struct Burst
        {
            public Sprite sprite;
            public Color[] colors;
            public float speedMin, speedMax;
            public float angleMin, angleMax;   // degrees, 0 = right, 90 = up
            public float lifeMin, lifeMax;
            public float sizeMin, sizeMax;
            public float sizeEnd;              // multiplier at end of life
            public float gravity;              // px/s^2, negative = down
            public float drag;
            public float spin;                 // max deg/s
            public Vector2 spawnBox;           // random offset half-extents
        }

        class P
        {
            public RectTransform rt; public Image img;
            public Vector2 pos, vel; public float life, maxLife, size, sizeEnd, rot, rotVel, gravity, drag;
            public Color color; public bool alive;
        }

        /// <summary>When true the layer obeys the workshop switches (Feel.Particles / Feel.FxIntensity).</summary>
        public bool Gated = true;

        readonly List<P> _pool = new List<P>();
        RectTransform _rt;

        void Awake() { _rt = (RectTransform)transform; }

        P Get()
        {
            foreach (var p in _pool) if (!p.alive) return p;
            if (_pool.Count >= 600) return null;
            var img = UIKit.Img(transform, "p", UIKit.SoftCircle, Color.white);
            var np = new P { rt = img.rectTransform, img = img };
            np.rt.anchorMin = np.rt.anchorMax = np.rt.pivot = new Vector2(0.5f, 0.5f);
            _pool.Add(np);
            return np;
        }

        /// <summary>Convert a point of any RectTransform (normalized 0..1 inside it) to this layer's local space.</summary>
        public Vector2 PointOf(RectTransform target, Vector2 normalized)
        {
            var r = target.rect;
            var local = new Vector3(r.xMin + r.width * normalized.x, r.yMin + r.height * normalized.y, 0);
            var world = target.TransformPoint(local);
            return _rt.InverseTransformPoint(world);
        }

        public void Emit(Vector2 at, int count, Burst b)
        {
            if (Gated)
            {
                if (!Feel.Particles) return;
                count = Mathf.CeilToInt(count * Feel.FxIntensity);
            }
            for (int i = 0; i < count; i++)
            {
                var p = Get();
                if (p == null) return;
                float ang = Random.Range(b.angleMin, b.angleMax) * Mathf.Deg2Rad;
                float spd = Random.Range(b.speedMin, b.speedMax);
                p.pos = at + new Vector2(Random.Range(-b.spawnBox.x, b.spawnBox.x), Random.Range(-b.spawnBox.y, b.spawnBox.y));
                p.vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * spd;
                p.maxLife = p.life = Random.Range(b.lifeMin, b.lifeMax);
                p.size = Random.Range(b.sizeMin, b.sizeMax);
                p.sizeEnd = b.sizeEnd <= 0 ? 0.2f : b.sizeEnd;
                p.rot = Random.Range(0f, 360f);
                p.rotVel = Random.Range(-b.spin, b.spin);
                p.gravity = b.gravity; p.drag = b.drag;
                p.color = b.colors[Random.Range(0, b.colors.Length)];
                p.img.sprite = b.sprite != null ? b.sprite : UIKit.SoftCircle;
                p.alive = true;
                p.img.gameObject.SetActive(true);
                p.rt.SetAsLastSibling();
                Apply(p);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            foreach (var p in _pool)
            {
                if (!p.alive) continue;
                p.life -= dt;
                if (p.life <= 0f) { p.alive = false; p.img.gameObject.SetActive(false); continue; }
                p.vel.y += p.gravity * dt;
                p.vel *= 1f / (1f + p.drag * dt);
                p.pos += p.vel * dt;
                p.rot += p.rotVel * dt;
                Apply(p);
            }
        }

        static void Apply(P p)
        {
            float k = 1f - p.life / p.maxLife; // 0 -> 1
            float s = p.size * Mathf.Lerp(1f, p.sizeEnd, k);
            p.rt.sizeDelta = new Vector2(s, s);
            p.rt.localPosition = p.pos;
            p.rt.localRotation = Quaternion.Euler(0, 0, p.rot);
            float a = k < 0.1f ? k / 0.1f : 1f - Mathf.InverseLerp(0.45f, 1f, k);
            p.img.color = p.color.WithAlpha(p.color.a * a);
        }

        // ---------- presets ----------
        public void Sparks(Vector2 at, int count, Color[] colors, float power = 1f)
        {
            Emit(at, count, new Burst
            {
                sprite = UIKit.SoftCircle, colors = colors,
                speedMin = 250 * power, speedMax = 900 * power, angleMin = 0, angleMax = 360,
                lifeMin = 0.4f, lifeMax = 0.9f, sizeMin = 10, sizeMax = 26, sizeEnd = 0.2f,
                gravity = -900, drag = 2.5f, spawnBox = new Vector2(20, 20)
            });
        }

        public void Stars(Vector2 at, int count, Color[] colors, float power = 1f)
        {
            Emit(at, count, new Burst
            {
                sprite = UIKit.Star, colors = colors,
                speedMin = 200 * power, speedMax = 650 * power, angleMin = 20, angleMax = 160,
                lifeMin = 0.6f, lifeMax = 1.1f, sizeMin = 18, sizeMax = 40, sizeEnd = 0.3f,
                gravity = -700, drag = 1.5f, spin = 400, spawnBox = new Vector2(30, 10)
            });
        }

        public void Shockwave(Vector2 at, Color color, float size = 380f)
        {
            Emit(at, 1, new Burst
            {
                sprite = UIKit.Ring, colors = new[] { color },
                lifeMin = 0.45f, lifeMax = 0.45f, sizeMin = 60, sizeMax = 60, sizeEnd = size / 60f
            });
        }

        public void Debris(Vector2 at, int count, Color color)
        {
            Emit(at, count, new Burst
            {
                sprite = UIKit.White, colors = new[] { color, color * 0.7f + new Color(0, 0, 0, 0.3f) },
                speedMin = 80, speedMax = 260, angleMin = 200, angleMax = 340,
                lifeMin = 0.5f, lifeMax = 0.9f, sizeMin = 6, sizeMax = 14, sizeEnd = 0.6f,
                gravity = -900, drag = 1f, spin = 500, spawnBox = new Vector2(120, 20)
            });
        }
    }
}
