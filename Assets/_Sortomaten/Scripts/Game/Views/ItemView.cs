using System;
using Sortomaten.Art;
using Sortomaten.Audio;
using Sortomaten.Model;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Sortomaten.Views
{
    /// <summary>En ting på båndet. Kan trækkes med mus eller finger, uafhængigt af andre fingre.</summary>
    public sealed class ItemView : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerUpHandler
    {
        public const int Scale = 2;
        public const int Size = ItemArt.Size * Scale;

        Image image;
        Image sparkle;
        Vector2 glintOffset;
        float sparkleTimer;
        int pointerId = int.MinValue;
        Vector2 grabOffset;
        RectTransform space;

        public ItemDef Item { get; private set; }
        public RectTransform Rect { get; private set; }

        /// <summary>Tingens centrum i båndets koordinater.</summary>
        public Vector2 Pos { get; private set; }

        public bool Arrived { get; set; }
        public bool Draggable { get; set; }
        public bool IsDragging => pointerId != int.MinValue;
        public bool Busy { get; set; }

        public event Action<ItemView> Grabbed;
        public event Action<ItemView, Vector2> Moved;
        public event Action<ItemView, Vector2> Released;

        public static ItemView Create(ItemDef item, RectTransform parent, RectTransform dragSpace)
        {
            var rt = Ui.Rect(item.Id, parent);
            var view = rt.gameObject.AddComponent<ItemView>();
            view.Rect = rt;
            view.Item = item;
            view.space = dragSpace;

            // Usynligt, større greb, så små hænder rammer.
            var hit = rt.gameObject.AddComponent<Image>();
            hit.sprite = Sprites.Pixel;
            hit.color = new Color(1, 1, 1, 0);
            hit.raycastTarget = true;
            rt.sizeDelta = new Vector2(Size + 8, Size + 8);

            view.image = Ui.Image("sprite", rt, Sprites.Item(item));
            view.image.rectTransform.Place(4, 4, Size, Size);

            if (item.Surface.Shine == Shine.Blank && ItemArt.TryGetGlint(item.Id, out var glint))
            {
                view.sparkle = Ui.Image("sparkle", rt, Sprites.Star, Color.white);
                view.glintOffset = new Vector2(4 + glint.x * Scale + 1, 4 + (ItemArt.Size - 1 - glint.y) * Scale + 1);
                view.sparkle.rectTransform.PlaceCenter(view.glintOffset.x, view.glintOffset.y, 7, 7);
                view.sparkle.rectTransform.localScale = Vector3.zero;
                view.sparkleTimer = UnityEngine.Random.Range(0.2f, 1.2f);
            }

            return view;
        }

        public void SetPos(Vector2 center)
        {
            Pos = center;
            Rect.PlaceCenter(center.x, center.y, Size + 8, Size + 8);
        }

        public void SetTint(Color color) => image.color = color;

        public void Reparent(RectTransform parent)
        {
            Rect.SetParent(parent, false);
            SetPos(Pos);
        }

        void Update()
        {
            if (sparkle == null)
                return;

            // Glimmeranimation: et fast glimt plus et blink med jævne mellemrum.
            sparkleTimer -= Time.deltaTime;
            float t = Mathf.Clamp01(-sparkleTimer / 0.35f);
            float s = sparkleTimer < 0f ? Mathf.Sin(t * Mathf.PI) * 1.4f : 0f;
            sparkle.rectTransform.localScale = new Vector3(s, s, 1f);
            if (sparkleTimer < -0.35f)
                sparkleTimer = UnityEngine.Random.Range(1.2f, 2.4f);
        }

        Vector2 Local(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(space, e.position, e.pressEventCamera, out var local);
            return local - space.rect.min;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!Draggable || Busy || IsDragging)
                return;

            pointerId = e.pointerId;
            grabOffset = Pos - Local(e);
            Sfx.Play("pickup", 0.6f);
            Tween.Squash(image.transform, 0.18f, 0.18f);
            Grabbed?.Invoke(this);
        }

        public void OnBeginDrag(PointerEventData e)
        {
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != pointerId || Busy)
                return;

            var p = Local(e) + grabOffset;
            SetPos(p);
            Moved?.Invoke(this, e.position);
        }

        public void OnEndDrag(PointerEventData e) => Release(e);

        public void OnPointerUp(PointerEventData e) => Release(e);

        void Release(PointerEventData e)
        {
            if (e.pointerId != pointerId)
                return;

            pointerId = int.MinValue;
            Released?.Invoke(this, e.position);
        }

        /// <summary>Slipper et træk, fx når fasen skifter midt i det.</summary>
        public void CancelDrag() => pointerId = int.MinValue;
    }
}
