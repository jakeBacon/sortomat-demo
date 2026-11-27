using System.Collections.Generic;
using Sortomaten.Art;
using UnityEngine;
using UnityEngine.UI;

namespace Sortomaten
{
    /// <summary>Juice: partikler, skærmryst og blink. Alt tegnes i ét lag øverst.</summary>
    public sealed class Fx : MonoBehaviour
    {
        sealed class Particle
        {
            public Image Image;
            public Vector2 Pos, Vel;
            public float Life, MaxLife, Gravity, Spin, StartScale, EndScale;
            public Color Color;
        }

        static Fx instance;

        readonly List<Particle> live = new List<Particle>();
        readonly Stack<Particle> pool = new Stack<Particle>();
        RectTransform layer;
        RectTransform shakeTarget;
        Image flash;
        float shakeTime, shakeDuration, shakeAmp;
        float flashTime, flashDuration;

        public static RectTransform Layer => instance.layer;

        public static Fx Create(RectTransform parent, RectTransform shakeTarget)
        {
            var rt = Ui.Rect("Fx", parent);
            instance = rt.gameObject.AddComponent<Fx>();
            instance.layer = rt;
            instance.shakeTarget = shakeTarget;
            instance.flash = Ui.Image("flash", rt, Sprites.Pixel, new Color(1, 1, 1, 0));
            return instance;
        }

        public void Layout(Vector2 size)
        {
            layer.Place(0, 0, size.x, size.y);
            flash.rectTransform.Place(0, 0, size.x, size.y);
        }

        /// <summary>Omregner et punkt fra et elements lokale rum (med (0,0) nederst til venstre) til Fx-laget.</summary>
        public static Vector2 ToLayer(RectTransform from, Vector2 local)
        {
            var world = from.TransformPoint(local + from.rect.min);
            return (Vector2)instance.layer.InverseTransformPoint(world) - instance.layer.rect.min;
        }

        public static Vector2 CenterOf(RectTransform rt) => ToLayer(rt, rt.rect.size / 2f);

        public static void Burst(Vector2 at, Sprite sprite, Color color, int count, float speed, float life,
            float gravity = -260f, float spread = 360f, float direction = 90f, float startScale = 1f, float endScale = 0.3f)
        {
            if (instance == null)
                return;

            for (int i = 0; i < count; i++)
            {
                var p = instance.Get(sprite);
                float angle = (direction + Random.Range(-spread / 2f, spread / 2f)) * Mathf.Deg2Rad;
                float s = speed * Random.Range(0.4f, 1f);
                p.Pos = at;
                p.Vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * s;
                p.Life = p.MaxLife = life * Random.Range(0.7f, 1.2f);
                p.Gravity = gravity;
                p.Spin = Random.Range(-360f, 360f);
                p.StartScale = startScale;
                p.EndScale = endScale;
                p.Color = color;
                p.Image.color = color;
                p.Image.rectTransform.localEulerAngles = Vector3.zero;
                instance.live.Add(p);
            }
        }

        public static void Smoke(Vector2 at, int count = 8, Color? color = null) =>
            Burst(at, Sprites.Puff, color ?? new Color(0.75f, 0.78f, 0.85f, 0.9f), count, 45f, 0.9f, 30f, 120f, 90f, 0.6f, 1.6f);

        public static void Sparks(Vector2 at, Color color, int count = 10) =>
            Burst(at, Sprites.Spark, color, count, 160f, 0.5f, -320f);

        public static void Stars(Vector2 at, Color color, int count = 6) =>
            Burst(at, Sprites.Star, color, count, 90f, 0.7f, -60f, 360f, 90f, 1f, 0.2f);

        public static void Shake(float amplitude, float duration)
        {
            if (instance == null)
                return;
            instance.shakeAmp = Mathf.Max(instance.shakeAmp * (instance.shakeTime > 0 ? 1f : 0f), amplitude);
            instance.shakeTime = duration;
            instance.shakeDuration = duration;
        }

        public static void Flash(Color color, float duration)
        {
            if (instance == null)
                return;
            instance.flash.color = color;
            instance.flashTime = duration;
            instance.flashDuration = duration;
            instance.flash.transform.SetAsLastSibling();
        }

        Particle Get(Sprite sprite)
        {
            var p = pool.Count > 0 ? pool.Pop() : new Particle { Image = Ui.Image("p", layer, sprite) };
            p.Image.sprite = sprite;
            p.Image.rectTransform.sizeDelta = sprite.rect.size;
            p.Image.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            p.Image.enabled = true;
            p.Image.transform.SetAsLastSibling();
            return p;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                p.Life -= dt;
                if (p.Life <= 0f)
                {
                    p.Image.enabled = false;
                    live.RemoveAt(i);
                    pool.Push(p);
                    continue;
                }

                p.Vel.y += p.Gravity * dt;
                p.Vel *= 1f - 1.2f * dt;
                p.Pos += p.Vel * dt;
                float t = 1f - p.Life / p.MaxLife;
                var rt = p.Image.rectTransform;
                rt.anchoredPosition = new Vector2(Mathf.Round(p.Pos.x), Mathf.Round(p.Pos.y));
                float s = Mathf.Lerp(p.StartScale, p.EndScale, t);
                rt.localScale = new Vector3(s, s, 1f);
                var c = p.Color;
                c.a *= 1f - t * t;
                p.Image.color = c;
            }

            if (shakeTime > 0f && shakeTarget != null)
            {
                shakeTime -= dt;
                float k = Mathf.Clamp01(shakeTime / shakeDuration);
                var offset = Random.insideUnitCircle * shakeAmp * k;
                shakeTarget.anchoredPosition = new Vector2(Mathf.Round(offset.x), Mathf.Round(offset.y));
                if (shakeTime <= 0f)
                    shakeTarget.anchoredPosition = Vector2.zero;
            }

            if (flashTime > 0f)
            {
                flashTime -= dt;
                var c = flash.color;
                c.a = Mathf.Clamp01(flashTime / flashDuration) * 0.6f;
                flash.color = c;
            }
        }
    }
}
