using System.Collections;
using Sortomaten.Art;
using Sortomaten.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Sortomaten.Views
{
    /// <summary>Stempel ind: ét tryk starter vagten og låser lyden op i browseren.</summary>
    public sealed class TitleOverlay : MonoBehaviour, IPointerDownHandler
    {
        RectTransform rt;
        Image dim, clock, card, pointer, head, glasses, logo;
        bool tapped;
        Vector2 size;
        float cardRestY;

        public static TitleOverlay Create(RectTransform parent)
        {
            var rt = Ui.Rect("Stempel ind", parent);
            var view = rt.gameObject.AddComponent<TitleOverlay>();
            view.rt = rt;
            view.dim = Ui.Image("dæmp", rt, Sprites.Pixel, new Color(0.09f, 0.08f, 0.15f, 0.88f), true);
            view.head = Ui.Image("hoved", rt, Sprites.RobotHead);
            view.glasses = Ui.Image("briller", rt, Sprites.Sunglasses);
            view.logo = Ui.Image("logo", rt, Sprites.RobotBody);
            view.clock = Ui.Image("stempelur", rt, Sprites.PunchClock);
            view.card = Ui.Image("stempelkort", rt, Sprites.TimeCard);
            view.pointer = Ui.Image("tryk", rt, Sprites.Glyph("pointer", Icons.Pointer), (Color)Palette.Yellow);
            view.gameObject.SetActive(false);
            return view;
        }

        public void Layout(Vector2 newSize)
        {
            size = newSize;
            rt.Place(0, 0, size.x, size.y);
            dim.rectTransform.Place(0, 0, size.x, size.y);
            float cx = size.x / 2f;
            head.rectTransform.PlaceCenter(cx - 70f, size.y / 2f + 20f, 128, 104);
            glasses.rectTransform.PlaceCenter(cx - 70f, size.y / 2f + 48f, 72, 16);
            logo.rectTransform.PlaceCenter(cx - 70f, size.y / 2f - 52f, 60, 40);
            clock.rectTransform.PlaceCenter(cx + 80f, size.y / 2f - 30f, 112, 96);
            cardRestY = size.y / 2f + 110f;
            card.rectTransform.PlaceCenter(cx + 80f, cardRestY, 60, 80);
            pointer.rectTransform.PlaceCenter(cx + 130f, size.y / 2f + 30f, 24, 24);
        }

        public IEnumerator Run()
        {
            gameObject.SetActive(true);
            rt.SetAsLastSibling();
            tapped = false;
            dim.SetAlpha(0.88f);
            foreach (var img in new[] { head, glasses, logo, clock, card, pointer })
                img.enabled = true;
            Layout(size);

            while (!tapped)
            {
                float bob = Mathf.Sin(Time.time * 3f) * 4f;
                card.rectTransform.anchoredPosition = new Vector2(card.rectTransform.anchoredPosition.x, Mathf.Round(cardRestY - 40f + bob));
                pointer.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 6f) * 0.12f);
                yield return null;
            }

            pointer.enabled = false;
            Sfx.StartLoops();
            var from = card.rectTransform.anchoredPosition;
            var to = new Vector2(from.x, from.y - 40f);
            yield return Tween.Co(0.18f, t => card.rectTransform.anchoredPosition = Vector2.LerpUnclamped(from, to, t), null, Ease.InQuad);
            Sfx.Play("stamp", 0.9f);
            Fx.Shake(4f, 0.3f);
            Fx.Flash(Color.white, 0.25f);
            Tween.Squash(clock.transform, 0.25f, 0.3f);
            yield return new WaitForSeconds(0.45f);
            yield return Tween.Co(0.35f, t =>
            {
                dim.SetAlpha(Mathf.Lerp(0.88f, 0f, t));
                foreach (var img in new[] { head, glasses, logo, clock, card })
                    img.SetAlpha(1f - t);
            });

            foreach (var img in new[] { head, glasses, logo, clock, card })
                img.SetAlpha(1f);
            gameObject.SetActive(false);
        }

        public void OnPointerDown(PointerEventData e) => tapped = true;

        public void Tap() => tapped = true;
    }
}
