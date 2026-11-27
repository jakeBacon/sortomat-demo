using System;
using Sortomaten.Art;
using Sortomaten.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace Sortomaten.Views
{
    /// <summary>
    /// Metaldetektoren: fej staven hen over tingen. Bip i stigende tempo og en viser, der slår ud.
    /// Den reagerer på alt metal, også aluminium, ligesom en rigtig detektor (ikke en magnet).
    /// </summary>
    public sealed class MetalDetectorView : MonoBehaviour
    {
        const float Reach = 40f;

        RectTransform panel;
        Image bg, gauge, needle, led, holster;
        RectTransform wand;
        Image wandImage;
        DragHandle handle;
        RectTransform space;
        Vector2 home;
        Vector2 grabOffset;
        Coroutine returning;

        float needleValue;
        float beepTimer;
        float tickTimer;
        float ledTimer;
        Vector2 lastWandPos;
        float wandSpeed;

        public Func<ItemView> CurrentItem;

        public bool InUse => handle.Held;

        /// <summary>Stavens spole. Stangens nulpunkt er spolen.</summary>
        public RectTransform Wand => wand;

        /// <summary>Hvor stærkt detektoren slår ud lige nu, 0–1.</summary>
        public float Signal { get; private set; }

        public static MetalDetectorView Create(RectTransform panelParent, RectTransform dragLayer)
        {
            var panel = Ui.Rect("Metaldetektor", panelParent);
            var view = panel.gameObject.AddComponent<MetalDetectorView>();
            view.panel = panel;
            view.space = dragLayer;
            view.bg = Ui.Image("bg", panel, Sprites.Panel);
            view.gauge = Ui.Image("gauge", panel, Sprites.GaugeFace(false));
            view.needle = Ui.Image("needle", view.gauge.transform, Sprites.Needle);
            view.led = Ui.Image("led", panel, Sprites.Circle(8), (Color)Palette.RedDark);
            view.holster = Ui.Image("holster", panel, Sprites.Inset);

            // Staven ligger i trækkelaget, så den kan fejes hen over båndet.
            view.wand = Ui.Rect("Stav", dragLayer);
            view.wandImage = Ui.Image("sprite", view.wand, Sprites.Wand);
            var hit = Ui.Image("greb", view.wand, Sprites.Pixel, new Color(1, 1, 1, 0), true);
            hit.rectTransform.Place(-24, -58, 48, 76);
            view.handle = hit.gameObject.AddComponent<DragHandle>();
            view.handle.Down += view.OnDown;
            view.handle.Dragged += view.OnDragged;
            view.handle.Up += view.OnUp;
            return view;
        }

        public void Layout(float x, float y, float w, float h)
        {
            panel.Place(x, y, w, h);
            bg.rectTransform.Place(0, 0, w, h);
            gauge.rectTransform.PlaceCenter(w / 2f, h - 26f, 56, 32);
            var nrt = needle.rectTransform;
            nrt.pivot = new Vector2(0.5f, 0f);
            nrt.sizeDelta = new Vector2(3, 24);
            nrt.anchoredPosition = new Vector2(28, 2);
            led.rectTransform.PlaceCenter(w / 2f + 34f, h - 14f, 8, 8);
            holster.rectTransform.PlaceCenter(w / 2f, Mathf.Min(h - 60f, 62f), 34, 74);

            // Hjemmeposition i trækkelagets koordinater (spolen er stavens omdrejningspunkt).
            home = new Vector2(x + w / 2f, y + Mathf.Min(h - 60f, 62f) + 26f);
            if (!handle.Held)
                SetWand(home);
        }

        void SetWand(Vector2 p)
        {
            wand.pivot = new Vector2(0.5f, 0.5f);
            wand.anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));
            wand.sizeDelta = Vector2.zero;
            var img = wandImage.rectTransform;
            img.pivot = new Vector2(0.5f, 1f - 9f / 60f);
            img.anchoredPosition = Vector2.zero;
            img.sizeDelta = new Vector2(26, 60);
        }

        Vector2 WandPos => wand.anchoredPosition;

        void OnDown(UnityEngine.EventSystems.PointerEventData e)
        {
            Tween.Stop(ref returning);
            grabOffset = WandPos - DragHandle.Local(e, space);
            lastWandPos = WandPos;
            Sfx.Play("pickup", 0.5f, 0.8f);
        }

        void OnDragged(UnityEngine.EventSystems.PointerEventData e) => SetWand(DragHandle.Local(e, space) + grabOffset);

        void OnUp(UnityEngine.EventSystems.PointerEventData e)
        {
            var from = WandPos;
            returning = Tween.Run(0.35f, t => SetWand(Vector2.LerpUnclamped(from, home, t)), null, Ease.OutBack);
            Sfx.Play("drop", 0.4f, 0.8f);
        }

        public void ForceHome()
        {
            handle.Cancel();
            Tween.Stop(ref returning);
            SetWand(home);
        }

        void Update()
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            wandSpeed = Mathf.Lerp(wandSpeed, (WandPos - lastWandPos).magnitude / dt, 0.3f);
            lastWandPos = WandPos;

            var item = CurrentItem?.Invoke();
            float target = 0f;
            bool overItem = false;
            if (handle.Held && item != null && item.Arrived && !item.Busy)
            {
                float d = Vector2.Distance(WandPos, item.Pos);
                overItem = d < Reach + 6f;
                float signal = Mathf.Clamp01(1f - (d - 6f) / Reach);
                if (item.Item.IsMetal)
                    target = signal;
                else if (overItem)
                    target = Mathf.PerlinNoise(Time.time * 8f, 0f) * 0.07f;
            }

            Signal = target;
            needleValue = Mathf.Lerp(needleValue, target, 1f - Mathf.Exp(-dt * 14f));
            needle.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Lerp(80f, -80f, needleValue));

            if (item != null && item.Item.IsMetal && target > 0.05f)
            {
                beepTimer -= dt;
                if (beepTimer <= 0f)
                {
                    beepTimer = Mathf.Lerp(0.45f, 0.06f, target * target);
                    Sfx.Play("beep", 0.55f, 1f + target * 0.35f);
                    ledTimer = 0.06f;
                }
            }
            else
            {
                beepTimer = 0f;
                if (overItem && wandSpeed > 25f)
                {
                    // Ingen bip: kun en svag knitren, så man kan høre, at detektoren virker.
                    tickTimer -= dt;
                    if (tickTimer <= 0f)
                    {
                        tickTimer = UnityEngine.Random.Range(0.08f, 0.2f);
                        Sfx.Play("tick", 0.35f, UnityEngine.Random.Range(0.8f, 1.2f));
                    }
                }
            }

            ledTimer -= dt;
            led.color = ledTimer > 0f ? (Color)Palette.Hot : (Color)Palette.RedDark;
            led.rectTransform.localScale = ledTimer > 0f ? new Vector3(1.3f, 1.3f, 1f) : Vector3.one;
        }
    }
}
