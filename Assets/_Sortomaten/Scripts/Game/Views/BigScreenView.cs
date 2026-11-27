using Sortomaten.Art;
using UnityEngine;
using UnityEngine.UI;

namespace Sortomaten.Views
{
    /// <summary>Storskærmen: de andre holds bånd, Sortomaten i midten og fabriksur, renhed og hukommelsesvæg.</summary>
    public sealed class BigScreenView : MonoBehaviour
    {
        RectTransform rt;
        Image bg, floorBand, pipeA, pipeB, divider;

        public NpcBeltsView Npc { get; private set; }
        public SortomatView Robot { get; private set; }
        public PhaseClockView Clock { get; private set; }
        public PurityView Purity { get; private set; }
        public MemoryWallView Wall { get; private set; }
        public RectTransform Rect => rt;

        public static BigScreenView Create(RectTransform parent)
        {
            var rt = Ui.Rect("Storskærm", parent);
            var view = rt.gameObject.AddComponent<BigScreenView>();
            view.rt = rt;
            view.bg = Ui.Image("væg", rt, Sprites.Pixel, (Color)Palette.Navy);
            view.pipeA = Ui.Image("rør", rt, Sprites.Pixel, (Color)Palette.Slate);
            view.pipeB = Ui.Image("rør", rt, Sprites.Pixel, (Color)Palette.Slate);
            view.floorBand = Ui.Image("gulv", rt, Sprites.Pixel, (Color)Palette.NavyDark);
            view.divider = Ui.Image("kant", rt, Sprites.Pixel, (Color)Palette.Ink);
            view.Npc = NpcBeltsView.Create(rt);
            view.Robot = SortomatView.Create(rt);
            view.Clock = PhaseClockView.Create(rt);
            view.Purity = PurityView.Create(rt);
            view.Wall = MemoryWallView.Create(rt);
            return view;
        }

        public void Layout(float x, float y, float w, float h)
        {
            rt.Place(x, y, w, h);
            bg.rectTransform.Place(0, 0, w, h);
            floorBand.rectTransform.Place(0, 0, w, 8);
            divider.rectTransform.Place(0, 0, w, 2);

            float npcW = Mathf.Round(w * 0.29f);
            float infoW = Mathf.Round(w * 0.29f);
            float robotW = w - npcW - infoW;
            pipeA.rectTransform.Place(npcW + 6f, 8, 3, h - 8);
            pipeB.rectTransform.Place(npcW + robotW - 9f, 8, 3, h - 8);

            Npc.Layout(4, 6, npcW - 6f, h - 10f);
            Robot.Layout(npcW, 2, robotW, h - 2f);
            float ix = npcW + robotW + 2f, iw = infoW - 6f;
            Clock.Layout(ix, h - 20f, iw, 16);
            Purity.Layout(ix, h - 48f, iw, 26);
            Wall.Layout(ix, 6, iw, h - 56f);
        }
    }
}
