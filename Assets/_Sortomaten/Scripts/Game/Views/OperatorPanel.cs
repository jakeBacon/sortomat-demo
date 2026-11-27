using System;
using Sortomaten.Art;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Sortomaten.Views
{
    /// <summary>
    /// Skjult operatørpanel til demoen: hold fingeren i øverste venstre hjørne i et sekund
    /// (eller tryk O). Nulstil vagten eller spring til næste fase, hvis noget går skævt.
    /// </summary>
    public sealed class OperatorPanel : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        RectTransform rt, panel;
        Image hotspot;
        TapButton restart, next, close;
        float holdTimer = -1f;

        public event Action Restart;
        public event Action Next;

        public static OperatorPanel Create(RectTransform parent)
        {
            var rt = Ui.Rect("Operatør", parent);
            var view = rt.gameObject.AddComponent<OperatorPanel>();
            view.rt = rt;
            view.hotspot = Ui.Image("hjørne", rt, Sprites.Pixel, new Color(1, 1, 1, 0), true);
            view.panel = Ui.Rect("panel", rt);
            var bg = Ui.Image("bg", view.panel, Sprites.Panel);
            bg.rectTransform.Place(0, 0, 112, 44);
            view.restart = TapButton.Create("nulstil", view.panel, Sprites.Glyph("replay", Icons.Replay), (Color)Palette.Red);
            view.restart.Place(6, 6, 32, 32);
            view.next = TapButton.Create("næste", view.panel, Sprites.Glyph("next", Icons.Next), (Color)Palette.Blue);
            view.next.Place(40, 6, 32, 32);
            view.close = TapButton.Create("luk", view.panel, Sprites.Glyph("eye", Icons.Eye), (Color)Palette.Slate);
            view.close.Place(74, 6, 32, 32);
            view.restart.Clicked += () => { view.Toggle(false); view.Restart?.Invoke(); };
            view.next.Clicked += () => { view.Toggle(false); view.Next?.Invoke(); };
            view.close.Clicked += () => view.Toggle(false);
            view.Toggle(false);
            return view;
        }

        public void Layout(Vector2 size)
        {
            rt.Place(0, 0, size.x, size.y);
            rt.sizeDelta = size;
            hotspot.rectTransform.Place(0, size.y - 24f, 24, 24);
            panel.Place(4, size.y - 48f, 112, 44);
        }

        public void Toggle(bool show)
        {
            panel.gameObject.SetActive(show);
            if (show)
                rt.SetAsLastSibling();
        }

        public bool Visible => panel.gameObject.activeSelf;

        public void OnPointerDown(PointerEventData e) => holdTimer = 0f;

        public void OnPointerUp(PointerEventData e) => holdTimer = -1f;

        void Update()
        {
            if (holdTimer < 0f)
                return;
            holdTimer += Time.unscaledDeltaTime;
            if (holdTimer > 1f)
            {
                holdTimer = -1f;
                Toggle(true);
            }
        }
    }
}
