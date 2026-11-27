using Sortomaten.Art;
using UnityEngine;
using UnityEngine.UI;

namespace Sortomaten.Views
{
    /// <summary>
    /// Den lokale demo spilles på langs (iPad eller laptop). I højformat vises en telefon,
    /// der vender sig, i stedet for et ødelagt layout. Ingen tekst.
    /// </summary>
    public sealed class RotateOverlay : MonoBehaviour
    {
        RectTransform rt;
        Image dim, phone, arrow;

        public static RotateOverlay Create(RectTransform parent)
        {
            var rt = Ui.Rect("Drej skærmen", parent);
            var view = rt.gameObject.AddComponent<RotateOverlay>();
            view.rt = rt;
            view.dim = Ui.Image("dæmp", rt, Sprites.Pixel, (Color)Palette.Ink, true);
            view.phone = Ui.Image("telefon", rt, Sprites.Glyph("phone", Icons.Phone), (Color)Palette.Silver);
            view.arrow = Ui.Image("pil", rt, Sprites.Glyph("rotate", Icons.RotateArrow), (Color)Palette.Amber);
            view.gameObject.SetActive(false);
            return view;
        }

        public void Layout(Vector2 size)
        {
            rt.Place(0, 0, size.x, size.y);
            dim.rectTransform.Place(0, 0, size.x, size.y);
            phone.rectTransform.PlaceCenter(size.x / 2f, size.y / 2f, 40, 64);
            arrow.rectTransform.PlaceCenter(size.x / 2f + 36f, size.y / 2f + 36f, 26, 18);
            bool portrait = size.y > size.x * 1.05f;
            gameObject.SetActive(portrait);
            if (portrait)
                rt.SetAsLastSibling();
        }

        void Update()
        {
            // Altid øverst, også når titelskærmen eller fasebanneret lægger sig frem.
            if (transform.GetSiblingIndex() != transform.parent.childCount - 1)
                transform.SetAsLastSibling();

            // Telefonen vender sig fra højformat til bredformat og tilbage.
            float c = Mathf.Repeat(Time.unscaledTime, 2.4f);
            float angle = c < 0.8f ? 0f : c < 1.2f ? Mathf.Lerp(0f, 90f, Ease.InOutSine((c - 0.8f) / 0.4f)) : c < 2.0f ? 90f : Mathf.Lerp(90f, 0f, (c - 2.0f) / 0.4f);
            phone.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Round(angle / 15f) * 15f);
        }
    }
}
