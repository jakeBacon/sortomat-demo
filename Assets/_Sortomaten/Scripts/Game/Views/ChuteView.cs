using Sortomaten.Art;
using Sortomaten.Audio;
using Sortomaten.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Sortomaten.Views
{
    /// <summary>En skaktlem med farve og ikon. Gumler, når det er rigtigt, og hoster, når det er forkert.</summary>
    public sealed class ChuteView : MonoBehaviour
    {
        Image hole, lip, plate, icon, glow;
        bool hover;
        float glowTimer;
        Color glowColor;

        public Category Category { get; private set; }
        public RectTransform Rect { get; private set; }

        public static ChuteView Create(Category category, RectTransform parent)
        {
            var rt = Ui.Rect("Chute_" + category, parent);
            var view = rt.gameObject.AddComponent<ChuteView>();
            view.Rect = rt;
            view.Category = category;
            view.hole = Ui.Image("hole", rt, Sprites.ChuteHole);
            view.glow = Ui.Image("glow", rt, Sprites.Pixel, new Color(1, 1, 1, 0));
            view.lip = Ui.Image("lip", rt, Sprites.ChuteLip, (Color)Palette.For(category));
            view.plate = Ui.Image("plate", rt, Sprites.Pixel, (Color)Palette.DarkFor(category));
            view.icon = Ui.Image("icon", rt, Sprites.Icon(category));
            return view;
        }

        public void Layout(float x, float y, float w, float h)
        {
            Rect.Place(x, y, w, h);
            hole.rectTransform.Place(2, 0, w - 4, h - 8);
            glow.rectTransform.Place(4, 2, w - 8, h - 12);
            lip.rectTransform.Place(0, h - 10, w, 10);
            plate.rectTransform.PlaceCenter(w / 2f, (h - 10) / 2f, 18, 18);
            icon.rectTransform.PlaceCenter(w / 2f, (h - 10) / 2f, Icons.Size, Icons.Size);
        }

        /// <summary>Hvor en ting forsvinder ned, i forælderens koordinater.</summary>
        public Vector2 Mouth => Rect.anchoredPosition + new Vector2(Rect.sizeDelta.x / 2f, Rect.sizeDelta.y - 14f);

        public bool Hover
        {
            get => hover;
            set
            {
                if (hover == value)
                    return;
                hover = value;
                lip.color = value ? Color.Lerp(Palette.For(Category), Color.white, 0.45f) : (Color)Palette.For(Category);
                lip.rectTransform.localScale = value ? new Vector3(1.06f, 1.1f, 1f) : Vector3.one;
                if (value)
                    Sfx.Play("click", 0.4f, 1.3f);
            }
        }

        public void Gulp()
        {
            Tween.Squash(lip.transform, 0.3f, 0.3f);
            Glow(new Color(0.55f, 1f, 0.5f, 0.75f), 0.4f);
            Sfx.Play("thunk", 0.9f);
            Sfx.Play("dingLow", 0.5f, 1.2f);
            Fx.Stars(Fx.ToLayer(Rect, new Vector2(Rect.sizeDelta.x / 2f, Rect.sizeDelta.y)), (Color)Palette.Yellow, 5);
        }

        public void Cough()
        {
            Tween.Squash(lip.transform, 0.35f, 0.4f);
            Glow(new Color(1f, 0.3f, 0.3f, 0.75f), 0.5f);
            Sfx.Play("thunk", 0.7f, 0.8f);
            Sfx.Play("cough", 0.8f);
            Tween.Delay(0.15f, () => Sfx.Play("honk", 0.7f));
            Fx.Smoke(Fx.ToLayer(Rect, new Vector2(Rect.sizeDelta.x / 2f, Rect.sizeDelta.y - 6f)), 10, new Color(0.55f, 0.5f, 0.45f, 0.9f));
            Fx.Shake(2f, 0.25f);
        }

        /// <summary>Finalen: Sortomaten har sorteret forkert, og skakten eksploderer komisk.</summary>
        public void Explode()
        {
            Glow(new Color(1f, 0.55f, 0.1f, 0.9f), 0.8f);
            Sfx.Play("boom", 0.9f);
            Tween.Delay(0.2f, () => Sfx.Play("alarm", 0.5f));
            var at = Fx.ToLayer(Rect, new Vector2(Rect.sizeDelta.x / 2f, Rect.sizeDelta.y - 6f));
            Fx.Smoke(at, 16, new Color(0.35f, 0.33f, 0.4f, 0.95f));
            Fx.Sparks(at, (Color)Palette.Amber, 18);
            Fx.Burst(at, Sprites.Spark, (Color)Palette.Red, 10, 220f, 0.6f, -400f, 120f);
            Fx.Shake(5f, 0.6f);
            Fx.Flash(new Color(1f, 0.8f, 0.5f, 1f), 0.25f);
            Tween.Run(0.7f, t =>
            {
                float bounce = Mathf.Sin(t * Mathf.PI) * 14f * (1f - t);
                lip.rectTransform.anchoredPosition = new Vector2(lip.rectTransform.anchoredPosition.x, Rect.sizeDelta.y - 10f + bounce);
                lip.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * 30f) * 8f * (1f - t));
            }, () => lip.rectTransform.localEulerAngles = Vector3.zero, Ease.Linear);
        }

        void Glow(Color color, float duration)
        {
            glowColor = color;
            glowTimer = duration;
        }

        void Update()
        {
            if (glowTimer <= 0f)
                return;
            glowTimer -= Time.deltaTime;
            var c = glowColor;
            c.a *= Mathf.Clamp01(glowTimer / 0.4f);
            glow.color = c;
        }
    }
}
