using Sortomaten.Art;
using Sortomaten.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Sortomaten.Views
{
    /// <summary>Fabriksuret: tre felter for formiddag, middag og fyraften og en sol, der vandrer hen over dem.</summary>
    public sealed class PhaseClockView : MonoBehaviour
    {
        RectTransform rt;
        Image bg;
        readonly Image[] segments = new Image[3];
        Image marker;
        float shown, target;

        public RectTransform Rect => rt;

        public static PhaseClockView Create(RectTransform parent)
        {
            var rt = Ui.Rect("Fabriksur", parent);
            var view = rt.gameObject.AddComponent<PhaseClockView>();
            view.rt = rt;
            view.bg = Ui.Image("bg", rt, Sprites.Inset);
            Color[] colors = { (Color)Palette.Yellow, (Color)Palette.Orange, (Color)Palette.Magenta };
            for (int i = 0; i < 3; i++)
                view.segments[i] = Ui.Image("fase" + i, rt, Sprites.Pixel, colors[i] * new Color(1, 1, 1, 0.35f));
            view.marker = Ui.Image("sol", rt, Sprites.Sun);
            return view;
        }

        public void Layout(float x, float y, float w, float h)
        {
            rt.Place(x, y, w, h);
            bg.rectTransform.Place(0, 0, w, h);
            float sw = Mathf.Floor((w - 8f) / 3f);
            for (int i = 0; i < 3; i++)
                segments[i].rectTransform.Place(4 + i * sw, h / 2f - 2f, sw - 1f, 4);
            PlaceMarker();
        }

        /// <summary>Hvor langt vagten er nået: fase og andel af fasens ting, der er sorteret.</summary>
        public void Set(Phase phase, float progress)
        {
            int index = phase == Phase.Formiddag ? 0 : phase == Phase.Middag ? 1 : phase == Phase.Fyraften ? 2 : phase == Phase.Slut ? 3 : 0;
            target = index >= 3 ? 1f : (index + Mathf.Clamp01(progress)) / 3f;
            if (phase == Phase.StempelInd)
                target = shown = 0f;
            marker.sprite = phase == Phase.Fyraften || phase == Phase.Slut ? Sprites.Moon : Sprites.Sun;
            for (int i = 0; i < 3; i++)
            {
                var c = segments[i].color;
                c.a = i == index ? 1f : i < index ? 0.6f : 0.25f;
                segments[i].color = c;
            }
        }

        void Update()
        {
            if (Mathf.Abs(shown - target) > 0.001f)
            {
                shown = Mathf.MoveTowards(shown, target, Time.deltaTime * 0.3f);
                PlaceMarker();
            }
        }

        void PlaceMarker()
        {
            float w = rt.sizeDelta.x - 16f;
            marker.rectTransform.PlaceCenter(8f + w * shown, rt.sizeDelta.y / 2f, 14, 14);
        }
    }
}
