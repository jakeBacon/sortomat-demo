using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Sortomaten.Views
{
    /// <summary>Videresender ét pointer-træk ad gangen. Andre fingre ignoreres, så to spillere kan bruge hver sit greb.</summary>
    public sealed class DragHandle : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerUpHandler
    {
        int pointerId = int.MinValue;

        public bool Held => pointerId != int.MinValue;

        public event Action<PointerEventData> Down;
        public event Action<PointerEventData> Dragged;
        public event Action<PointerEventData> Up;

        public void OnPointerDown(PointerEventData e)
        {
            if (Held)
                return;
            pointerId = e.pointerId;
            Down?.Invoke(e);
        }

        public void OnBeginDrag(PointerEventData e)
        {
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId == pointerId)
                Dragged?.Invoke(e);
        }

        public void OnEndDrag(PointerEventData e) => Release(e);

        public void OnPointerUp(PointerEventData e) => Release(e);

        void Release(PointerEventData e)
        {
            if (e.pointerId != pointerId)
                return;
            pointerId = int.MinValue;
            Up?.Invoke(e);
        }

        public void Cancel() => pointerId = int.MinValue;

        /// <summary>Pointerens position i et elements rum med (0,0) nederst til venstre.</summary>
        public static Vector2 Local(PointerEventData e, RectTransform space)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(space, e.position, e.pressEventCamera, out var local);
            return local - space.rect.min;
        }
    }
}
