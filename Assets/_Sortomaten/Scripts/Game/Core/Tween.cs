using System;
using System.Collections;
using UnityEngine;

namespace Sortomaten
{
    public static class Ease
    {
        public static float Linear(float t) => t;
        public static float InQuad(float t) => t * t;
        public static float OutQuad(float t) => 1f - (1f - t) * (1f - t);
        public static float InOutSine(float t) => -(Mathf.Cos(Mathf.PI * t) - 1f) / 2f;
        public static float OutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

        public static float OutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        public static float OutBounce(float t)
        {
            const float n1 = 7.5625f, d1 = 2.75f;
            if (t < 1f / d1) return n1 * t * t;
            if (t < 2f / d1) return n1 * (t -= 1.5f / d1) * t + 0.75f;
            if (t < 2.5f / d1) return n1 * (t -= 2.25f / d1) * t + 0.9375f;
            return n1 * (t -= 2.625f / d1) * t + 0.984375f;
        }

        public static float OutElastic(float t)
        {
            const float c4 = 2f * Mathf.PI / 3f;
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
        }
    }

    /// <summary>Små tweens på coroutines. Ingen ekstern pakke nødvendig.</summary>
    public static class Tween
    {
        public static MonoBehaviour Host;

        public static Coroutine Run(float duration, Action<float> step, Action done = null, Func<float, float> ease = null) =>
            Host.StartCoroutine(Co(duration, step, done, ease));

        public static IEnumerator Co(float duration, Action<float> step, Action done = null, Func<float, float> ease = null)
        {
            ease = ease ?? Ease.OutQuad;
            float t = 0f;
            while (t < duration)
            {
                step(ease(Mathf.Clamp01(t / duration)));
                yield return null;
                t += Time.deltaTime;
            }

            step(ease(1f));
            done?.Invoke();
        }

        public static Coroutine Delay(float seconds, Action action) => Host.StartCoroutine(DelayCo(seconds, action));

        static IEnumerator DelayCo(float seconds, Action action)
        {
            yield return new WaitForSeconds(seconds);
            action();
        }

        public static Coroutine Move(RectTransform rt, Vector2 to, float duration, Func<float, float> ease = null, Action done = null)
        {
            var from = rt.anchoredPosition;
            return Run(duration, t => rt.anchoredPosition = Vector2.LerpUnclamped(from, to, t), done, ease);
        }

        public static Coroutine Scale(Transform tr, Vector3 to, float duration, Func<float, float> ease = null, Action done = null)
        {
            var from = tr.localScale;
            return Run(duration, t => tr.localScale = Vector3.LerpUnclamped(from, to, t), done, ease);
        }

        /// <summary>Klem og stræk: et hurtigt bump, der føles taktilt.</summary>
        public static Coroutine Squash(Transform tr, float amount = 0.25f, float duration = 0.25f)
        {
            return Run(duration, t =>
            {
                float s = Mathf.Sin(t * Mathf.PI) * amount * (1f - t * 0.5f);
                tr.localScale = new Vector3(1f + s, 1f - s, 1f);
            }, () => tr.localScale = Vector3.one, Ease.Linear);
        }

        public static void Stop(ref Coroutine co)
        {
            if (co != null && Host != null)
                Host.StopCoroutine(co);
            co = null;
        }
    }
}
