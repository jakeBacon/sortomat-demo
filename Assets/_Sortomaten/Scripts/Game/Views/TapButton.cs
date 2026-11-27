using System;
using Sortomaten.Art;
using Sortomaten.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Sortomaten.Views
{
    /// <summary>En knap med et ikon og ingen tekst.</summary>
    public sealed class TapButton : MonoBehaviour, IPointerClickHandler
    {
        Image back, glyph;

        public event Action Clicked;

        public RectTransform Rect => (RectTransform)transform;

        public static TapButton Create(string name, RectTransform parent, Sprite icon, Color color, int iconScale = 1)
        {
            var rt = Ui.Rect(name, parent);
            var b = rt.gameObject.AddComponent<TapButton>();
            b.back = Ui.Image("bg", rt, Sprites.Panel, color, true);
            b.glyph = Ui.Image("ikon", rt, icon);
            b.glyph.rectTransform.sizeDelta = icon.rect.size * iconScale;
            return b;
        }

        public void Place(float x, float y, float w, float h)
        {
            Rect.Place(x, y, w, h);
            back.rectTransform.Place(0, 0, w, h);
            var s = glyph.rectTransform.sizeDelta;
            glyph.rectTransform.PlaceCenter(w / 2f, h / 2f, s.x, s.y);
        }

        public void OnPointerClick(PointerEventData e)
        {
            Sfx.Play("click", 0.6f);
            Tween.Squash(transform, 0.2f, 0.2f);
            Clicked?.Invoke();
        }
    }
}
