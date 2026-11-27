using System;
using Sortomaten.Art;
using UnityEngine;
using UnityEngine.UI;

namespace Sortomaten.Views
{
    /// <summary>
    /// En spøgelseshånd, der viser bevægelsen, hvis en ny spiller står stille: fej staven, drej knappen,
    /// træk tingen ned, træk i håndtaget eller tryk nødstop. Ingen tekst.
    /// </summary>
    public sealed class HintView : MonoBehaviour
    {
        public enum Kind
        {
            None,
            Drag,
            Sweep,
            Circle,
            Tap,
        }

        RectTransform rt;
        Image hand;
        Kind kind;
        Func<Vector2> from, to;
        float radius;
        float t;

        public Kind Showing => kind;

        public static HintView Create(RectTransform parent)
        {
            var rt = Ui.Rect("Hjælpehånd", parent);
            var view = rt.gameObject.AddComponent<HintView>();
            view.rt = rt;
            view.hand = Ui.Image("hånd", rt, Sprites.Glyph("pointer", Icons.Pointer), new Color(1f, 0.95f, 0.6f, 0f));
            view.hand.rectTransform.sizeDelta = new Vector2(24, 24);
            view.hand.rectTransform.pivot = new Vector2(0.4f, 0.95f);
            return view;
        }

        public void Layout(Vector2 size) => rt.Place(0, 0, size.x, size.y);

        public void Drag(Func<Vector2> a, Func<Vector2> b) => Begin(Kind.Drag, a, b, 0f);

        public void Sweep(Func<Vector2> a, Func<Vector2> b) => Begin(Kind.Sweep, a, b, 0f);

        public void Circle(Func<Vector2> center, float r) => Begin(Kind.Circle, center, null, r);

        public void Tap(Func<Vector2> at) => Begin(Kind.Tap, at, null, 0f);

        void Begin(Kind k, Func<Vector2> a, Func<Vector2> b, float r)
        {
            // Samme slags hint: opdatér kun målene, så animationen ikke starter forfra hver frame.
            if (kind != k)
            {
                t = 0f;
                rt.SetAsLastSibling();
            }

            kind = k;
            from = a;
            to = b;
            radius = r;
        }

        public void Hide()
        {
            kind = Kind.None;
            hand.SetAlpha(0f);
        }

        void Update()
        {
            if (kind == Kind.None)
                return;

            t += Time.deltaTime;
            Vector2 p;
            float alpha = 1f, scale = 1f;
            switch (kind)
            {
                case Kind.Drag:
                {
                    // Tryk, træk, slip – og igen.
                    float c = Mathf.Repeat(t, 2f);
                    var a = from();
                    var b = to();
                    if (c < 0.35f) { p = a; scale = Mathf.Lerp(1.2f, 0.9f, c / 0.35f); alpha = c / 0.35f; }
                    else if (c < 1.35f) { p = Vector2.Lerp(a, b, Ease.InOutSine((c - 0.35f) / 1f)); scale = 0.9f; }
                    else { p = b; alpha = 1f - (c - 1.35f) / 0.65f; scale = 0.9f; }
                    break;
                }
                case Kind.Sweep:
                {
                    // Tag staven og fej frem og tilbage over tingen.
                    float c = Mathf.Repeat(t, 3f);
                    var a = from();
                    var b = to();
                    if (c < 0.3f) { p = a; alpha = c / 0.3f; scale = 1.1f; }
                    else if (c < 1.1f) { p = Vector2.Lerp(a, b, Ease.InOutSine((c - 0.3f) / 0.8f)); scale = 0.9f; }
                    else if (c < 2.5f) { p = b + new Vector2(Mathf.Sin((c - 1.1f) * 6f) * 14f, 0f); scale = 0.9f; }
                    else { p = b; alpha = 1f - (c - 2.5f) / 0.5f; scale = 0.9f; }
                    break;
                }
                case Kind.Circle:
                {
                    // Drej rundt om knappen.
                    float a = -t * 4f;
                    p = from() + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                    alpha = Mathf.Clamp01(t * 3f);
                    scale = 0.9f;
                    break;
                }
                default:
                {
                    // Tryk.
                    float c = Mathf.Repeat(t, 1.2f);
                    p = from() + new Vector2(0f, c < 0.3f ? 6f - c * 20f : 0f);
                    scale = c < 0.3f ? 1.1f : c < 0.5f ? 0.85f : 1f;
                    alpha = c > 0.9f ? 1f - (c - 0.9f) / 0.3f : 1f;
                    break;
                }
            }

            var hr = hand.rectTransform;
            hr.anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));
            hr.localScale = new Vector3(scale, scale, 1f);
            hand.SetAlpha(alpha * 0.95f);
        }
    }
}
