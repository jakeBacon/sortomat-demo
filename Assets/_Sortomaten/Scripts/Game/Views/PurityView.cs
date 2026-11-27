using Sortomaten.Art;
using UnityEngine;
using UnityEngine.UI;

namespace Sortomaten.Views
{
    /// <summary>Én renhedsmåler for hele anlægget, fx 87 % rent. Ingen individuel rangliste.</summary>
    public sealed class PurityView : MonoBehaviour
    {
        RectTransform rt;
        Image bg, barBg, bar, icon;
        PixelDigits digits;
        float shown = 1f, target = 1f;

        public static PurityView Create(RectTransform parent)
        {
            var rt = Ui.Rect("Renhed", parent);
            var view = rt.gameObject.AddComponent<PurityView>();
            view.rt = rt;
            view.bg = Ui.Image("bg", rt, Sprites.Inset);
            view.icon = Ui.Image("ikon", rt, Sprites.Star, (Color)Palette.Cyan);
            view.digits = PixelDigits.Create("procent", rt, 2, (Color)Palette.Green);
            view.barBg = Ui.Image("barBg", rt, Sprites.Pixel, (Color)Palette.Ink);
            view.bar = Ui.Image("bar", rt, Sprites.Pixel, (Color)Palette.Green);
            return view;
        }

        public void Layout(float x, float y, float w, float h)
        {
            rt.Place(x, y, w, h);
            bg.rectTransform.Place(0, 0, w, h);
            icon.rectTransform.PlaceCenter(10, h - 11f, 7, 7);
            barBg.rectTransform.Place(4, 4, w - 8, 4);
            Refresh();
        }

        public void Set(float value, bool instant = false)
        {
            target = value;
            if (instant)
                shown = value;
        }

        void Update()
        {
            if (Mathf.Abs(shown - target) > 0.0005f)
            {
                shown = Mathf.MoveTowards(shown, target, Time.deltaTime * 0.4f);
                Refresh();
            }
        }

        void Refresh()
        {
            int percent = Mathf.RoundToInt(shown * 100f);
            digits.SetText(percent + "%");
            float w = rt.sizeDelta.x;
            digits.PlaceCenter(w / 2f + 6f, rt.sizeDelta.y - 11f);
            var color = shown >= 0.9f ? Palette.Green : shown >= 0.75f ? Palette.Amber : Palette.Red;
            digits.Color = (Color)color;
            bar.color = (Color)color;
            bar.rectTransform.Place(4, 4, Mathf.Round((w - 8f) * Mathf.Clamp01(shown)), 4);
        }
    }
}
