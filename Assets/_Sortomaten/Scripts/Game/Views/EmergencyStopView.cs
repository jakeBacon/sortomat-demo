using System;
using Sortomaten.Art;
using Sortomaten.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Sortomaten.Views
{
    /// <summary>Nødstop ved fyraften. Kun tre pr. hold, så de skal bruges, når holdet er sikre.</summary>
    public sealed class EmergencyStopView : MonoBehaviour, IPointerDownHandler
    {
        public const int MaxStops = 3;

        Image button;
        readonly Image[] lamps = new Image[MaxStops];
        RectTransform rt;
        bool armed;

        public int StopsLeft { get; private set; } = MaxStops;

        public bool Armed => armed && gameObject.activeInHierarchy;

        public RectTransform ButtonRect => button.rectTransform;

        public event Action Pressed;

        public static EmergencyStopView Create(RectTransform parent)
        {
            var rt = Ui.Rect("Nødstop", parent);
            var view = rt.gameObject.AddComponent<EmergencyStopView>();
            view.rt = rt;
            view.button = Ui.Image("button", rt, Sprites.StopButton, Color.white, true);
            view.button.rectTransform.Place(0, 8, 30, 30);
            for (int i = 0; i < MaxStops; i++)
            {
                view.lamps[i] = Ui.Image("lamp" + i, rt, Sprites.Circle(6), (Color)Palette.Red);
                view.lamps[i].rectTransform.Place(3 + i * 9, 0, 6, 6);
            }

            rt.sizeDelta = new Vector2(30, 38);
            view.gameObject.SetActive(false);
            return view;
        }

        public void Place(float x, float y) => rt.Place(x, y, 30, 38);

        public void ResetStops()
        {
            StopsLeft = MaxStops;
            for (int i = 0; i < MaxStops; i++)
                lamps[i].color = (Color)Palette.Red;
        }

        /// <summary>Knappen kan kun trykkes, mens Sortomaten er ved at sortere.</summary>
        public void SetArmed(bool value)
        {
            armed = value && StopsLeft > 0;
            button.color = armed ? Color.white : new Color(0.6f, 0.6f, 0.65f, 1f);
        }

        void Update()
        {
            if (!armed)
            {
                button.rectTransform.localScale = Vector3.one;
                return;
            }

            float s = 1f + Mathf.Sin(Time.time * 9f) * 0.06f;
            button.rectTransform.localScale = new Vector3(s, s, 1f);
        }

        public void OnPointerDown(PointerEventData e) => Press();

        /// <summary>Samme som et tryk på knappen. Bruges også af operatøren.</summary>
        public bool Press()
        {
            if (!armed || StopsLeft <= 0)
                return false;

            StopsLeft--;
            lamps[StopsLeft].color = (Color)Palette.NavyDark;
            armed = false;
            Sfx.Play("stopbuzz", 0.9f);
            Fx.Shake(3f, 0.3f);
            Fx.Flash(new Color(1f, 0.2f, 0.2f, 1f), 0.2f);
            Tween.Squash(button.transform, 0.3f, 0.25f);
            Pressed?.Invoke();
            return true;
        }
    }
}
