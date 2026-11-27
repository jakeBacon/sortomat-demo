using Sortomaten.Art;
using Sortomaten.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Sortomaten.Views
{
    /// <summary>Sortomatens gæt ved tingen på stationen: kategoriens ikon og hvor sikker den er.</summary>
    public sealed class GuessBadge : MonoBehaviour
    {
        const int W = 52, H = 28;

        RectTransform rt;
        Image bubble, tail, plate, icon, barBg, bar;
        PixelDigits pct;
        bool visible;

        public static GuessBadge Create(RectTransform parent)
        {
            var rt = Ui.Rect("Gæt", parent);
            var view = rt.gameObject.AddComponent<GuessBadge>();
            view.rt = rt;
            view.tail = Ui.Image("tail", rt, Sprites.BubbleTail);
            view.tail.rectTransform.Place(4, -5, 8, 6);
            view.bubble = Ui.Image("bubble", rt, Sprites.Bubble);
            view.bubble.rectTransform.Place(0, 0, W, H);
            view.plate = Ui.Image("plate", rt, Sprites.Pixel);
            view.plate.rectTransform.Place(4, 5, 18, 18);
            view.icon = Ui.Image("icon", rt, Sprites.Icon(Category.Metal));
            view.icon.rectTransform.PlaceCenter(13, 14, Icons.Size, Icons.Size);
            view.pct = PixelDigits.Create("pct", rt, 1, (Color)Palette.Ink);
            view.barBg = Ui.Image("barBg", rt, Sprites.Pixel, (Color)Palette.Silver);
            view.barBg.rectTransform.Place(4, -9, W - 8, 3);
            view.bar = Ui.Image("bar", rt, Sprites.Pixel, (Color)Palette.Red);
            view.bar.rectTransform.Place(4, -9, 0, 3);
            rt.sizeDelta = new Vector2(W, H);
            rt.localScale = Vector3.zero;
            view.SetCountdown(-1f);
            return view;
        }

        public void PlaceNear(Vector2 itemCenter)
        {
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(Mathf.Round(itemCenter.x + 14f), Mathf.Round(itemCenter.y + ItemView.Size / 2f - 2f));
        }

        public void Show(Guess guess)
        {
            if (!guess.HasGuess)
            {
                Hide();
                return;
            }

            plate.color = (Color)Palette.For(guess.Category);
            icon.sprite = Sprites.Icon(guess.Category);
            int percent = Mathf.RoundToInt(guess.Confidence * 100f);
            pct.SetText(percent + "%");
            pct.RectTransform.Place(25, 10, pct.Size.x, pct.Size.y);
            pct.Color = guess.Confidence >= 0.9f ? (Color)Palette.RedDark : (Color)Palette.Ink;
            visible = true;
            Tween.Scale(rt, Vector3.one, 0.3f, Ease.OutBack);
        }

        public void Hide()
        {
            if (!visible)
                return;
            visible = false;
            Tween.Scale(rt, Vector3.zero, 0.15f, Ease.InQuad);
            SetCountdown(-1f);
        }

        /// <summary>Nedtælling ved fyraften, før Sortomaten sorterer selv. Negativ skjuler den.</summary>
        public void SetCountdown(float remaining01)
        {
            bool show = remaining01 >= 0f;
            barBg.enabled = show;
            bar.enabled = show;
            if (show)
                bar.rectTransform.sizeDelta = new Vector2(Mathf.Round((W - 8) * Mathf.Clamp01(remaining01)), 3);
        }
    }
}
