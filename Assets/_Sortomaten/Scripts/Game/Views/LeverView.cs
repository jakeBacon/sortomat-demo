using System;
using Sortomaten.Art;
using Sortomaten.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Sortomaten.Views
{
    /// <summary>Det store grønne håndtag: godkend Sortomatens gæt. Træk ned eller tryk.</summary>
    public sealed class LeverView : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IBeginDragHandler
    {
        const float Travel = 34f;

        Image plate, knob, stick;
        RectTransform rt;
        bool active;
        int pointerId = int.MinValue;
        float pull;
        float downY;
        bool fired;

        public event Action Pulled;

        public static LeverView Create(RectTransform parent)
        {
            var rt = Ui.Rect("Lever", parent);
            var view = rt.gameObject.AddComponent<LeverView>();
            view.rt = rt;
            view.plate = Ui.Image("base", rt, Sprites.LeverBase);
            view.plate.rectTransform.Place(0, 0, 26, 56);
            view.stick = Ui.Image("stick", rt, Sprites.Pixel, (Color)Palette.Silver);
            view.knob = Ui.Image("knob", rt, Sprites.LeverKnob);

            var hit = rt.gameObject.AddComponent<Image>();
            hit.sprite = Sprites.Pixel;
            hit.color = new Color(1, 1, 1, 0);
            hit.raycastTarget = true;
            rt.sizeDelta = new Vector2(26, 76);
            view.SetPull(0f);
            view.SetActive(false);
            return view;
        }

        public void Place(float x, float y) => rt.Place(x, y, 26, 76);

        public bool Active => active;

        public RectTransform KnobRect => knob.rectTransform;

        public void SetActive(bool value)
        {
            active = value;
            fired = false;
            if (!value)
                SetPull(0f);
            knob.color = value ? Color.white : new Color(0.55f, 0.6f, 0.6f, 1f);
            plate.color = value ? Color.white : new Color(0.7f, 0.7f, 0.75f, 1f);
        }

        void SetPull(float value)
        {
            pull = Mathf.Clamp01(value);
            float top = 58f - pull * Travel;
            stick.rectTransform.Place(12, 20, 2, top - 20f);
            knob.rectTransform.PlaceCenter(13, top, 18, 18);
        }

        void Update()
        {
            if (active && pointerId == int.MinValue && !fired)
            {
                // Håndtaget pulserer, når der er et gæt at godkende.
                float s = 1f + Mathf.Sin(Time.time * 6f) * 0.08f;
                knob.rectTransform.localScale = new Vector3(s, s, 1f);
            }
            else
            {
                knob.rectTransform.localScale = Vector3.one;
            }

            if (pointerId == int.MinValue && pull > 0f && !fired)
                SetPull(pull - Time.deltaTime * 4f);
        }

        float LocalY(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var local);
            return local.y;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!active || fired || pointerId != int.MinValue)
                return;
            pointerId = e.pointerId;
            downY = LocalY(e);
            Sfx.Play("click", 0.5f, 0.8f);
        }

        public void OnBeginDrag(PointerEventData e)
        {
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != pointerId || fired)
                return;
            SetPull((downY - LocalY(e)) / Travel);
            if (pull > 0.8f)
                Fire();
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointerId)
                return;
            pointerId = int.MinValue;

            // Et tryk uden træk tæller også: håndtaget skal være tilgivende.
            if (!fired && active && Mathf.Abs(downY - LocalY(e)) < 6f)
                Fire();
        }

        void Fire()
        {
            if (fired)
                return;
            fired = true;
            pointerId = int.MinValue;
            Tween.Run(0.12f, t => SetPull(Mathf.Lerp(pull, 1f, t)), () =>
            {
                Sfx.Play("clunk", 0.9f);
                Sfx.Play("chaching", 0.7f);
                Fx.Stars(Fx.ToLayer(rt, new Vector2(13, 30)), (Color)Palette.Green, 6);
                Pulled?.Invoke();
                Tween.Delay(0.35f, () => Tween.Run(0.3f, t => SetPull(1f - t)));
            });
        }
    }
}
