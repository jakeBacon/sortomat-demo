using System.Collections;
using Sortomaten.Art;
using Sortomaten.Audio;
using Sortomaten.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Sortomaten.Views
{
    /// <summary>
    /// Faseskift uden tekst: et bånd hen over skærmen med fasens sol eller måne og et ikon for det nye:
    /// et øje (Sortomaten kigger med), et grønt håndtag (godkend gæt) eller et nødstop (den sorterer selv).
    /// </summary>
    public sealed class PhaseBanner : MonoBehaviour
    {
        RectTransform rt, ribbon;
        Image ribbonBg, sky, hint, hintPlate;
        Vector2 size;

        public static PhaseBanner Create(RectTransform parent)
        {
            var rt = Ui.Rect("Fasebanner", parent);
            var view = rt.gameObject.AddComponent<PhaseBanner>();
            view.rt = rt;
            view.ribbon = Ui.Rect("bånd", rt);
            view.ribbonBg = Ui.Image("bg", view.ribbon, Sprites.Panel);
            view.sky = Ui.Image("himmel", view.ribbon, Sprites.Sun);
            view.hintPlate = Ui.Image("plade", view.ribbon, Sprites.Inset);
            view.hint = Ui.Image("ikon", view.ribbon, Sprites.Glyph("eye", Icons.Eye));
            view.gameObject.SetActive(false);
            return view;
        }

        public void Layout(Vector2 newSize)
        {
            size = newSize;
            rt.Place(0, 0, size.x, size.y);
        }

        public IEnumerator Show(Phase phase)
        {
            gameObject.SetActive(true);
            rt.SetAsLastSibling();
            float h = 64f, w = 200f;
            ribbon.sizeDelta = new Vector2(w, h);
            ribbonBg.rectTransform.Place(0, 0, w, h);
            sky.sprite = phase == Phase.Fyraften ? Sprites.Moon : Sprites.Sun;
            sky.color = phase == Phase.Middag ? (Color)Palette.Orange : Color.white;
            sky.rectTransform.PlaceCenter(56, h / 2f, 42, 42);
            hintPlate.rectTransform.PlaceCenter(140, h / 2f, 52, 48);
            switch (phase)
            {
                case Phase.Formiddag:
                    hint.sprite = Sprites.Glyph("eye", Icons.Eye);
                    hint.color = (Color)Palette.Cyan;
                    hint.rectTransform.PlaceCenter(140, h / 2f, 36, 36);
                    break;
                case Phase.Middag:
                    hint.sprite = Sprites.LeverKnob;
                    hint.color = Color.white;
                    hint.rectTransform.PlaceCenter(140, h / 2f, 36, 36);
                    break;
                default:
                    hint.sprite = Sprites.StopButton;
                    hint.color = Color.white;
                    hint.rectTransform.PlaceCenter(140, h / 2f, 30, 30);
                    break;
            }

            Sfx.Play("horn", 0.6f);
            float y = Mathf.Round(size.y / 2f - h / 2f + 20f);
            var from = new Vector2(-w - 10f, y);
            var mid = new Vector2(Mathf.Round(size.x / 2f - w / 2f), y);
            var to = new Vector2(size.x + 10f, y);
            ribbon.pivot = Vector2.zero;
            yield return Tween.Co(0.4f, t => ribbon.anchoredPosition = Vector2.LerpUnclamped(from, mid, t), null, Ease.OutBack);
            Tween.Squash(hint.transform, 0.3f, 0.4f);
            yield return new WaitForSeconds(1.1f);
            yield return Tween.Co(0.3f, t => ribbon.anchoredPosition = Vector2.LerpUnclamped(mid, to, t), null, Ease.InQuad);
            gameObject.SetActive(false);
        }
    }
}
