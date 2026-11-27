using System.Collections.Generic;
using Sortomaten.Art;
using UnityEngine;
using UnityEngine.UI;

namespace Sortomaten
{
    /// <summary>Tal i pixel-cifre, fx renhed i procent. Spillet har ingen bogstaver i spilfladen.</summary>
    public sealed class PixelDigits : MonoBehaviour
    {
        readonly List<Image> glyphs = new List<Image>();
        string text = "";
        Color color = Color.white;
        int scale = 1;

        public RectTransform RectTransform => (RectTransform)transform;

        public static PixelDigits Create(string name, Transform parent, int scale = 1, Color? color = null)
        {
            var rt = Ui.Rect(name, parent);
            var d = rt.gameObject.AddComponent<PixelDigits>();
            d.scale = scale;
            d.color = color ?? Color.white;
            return d;
        }

        public Color Color
        {
            get => color;
            set
            {
                color = value;
                foreach (var g in glyphs)
                    g.color = value;
            }
        }

        public Vector2 Size => new Vector2(Mathf.Max(0, text.Length * 6 - 1) * scale, 7 * scale);

        public void SetText(string value)
        {
            value = value ?? "";
            if (value == text)
                return;

            text = value;
            while (glyphs.Count < text.Length)
                glyphs.Add(Ui.Image("glyph", transform, null, color));

            for (int i = 0; i < glyphs.Count; i++)
            {
                var g = glyphs[i];
                if (i >= text.Length)
                {
                    g.enabled = false;
                    continue;
                }

                g.enabled = true;
                g.sprite = Sprites.Digit(text[i]);
                g.color = color;
                g.rectTransform.Place(i * 6 * scale, 0, 5 * scale, 7 * scale);
            }

            RectTransform.sizeDelta = Size;
        }

        /// <summary>Centrerer tallet omkring et punkt.</summary>
        public void PlaceCenter(float cx, float cy) => RectTransform.Place(Mathf.Round(cx - Size.x / 2f), Mathf.Round(cy - Size.y / 2f), Size.x, Size.y);
    }
}
