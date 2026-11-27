using UnityEngine;
using UnityEngine.UI;

namespace Sortomaten
{
    /// <summary>
    /// Små hjælpere til at bygge UI i kode. Alle elementer forankres i forælderens nederste venstre
    /// hjørne og placeres i hele logiske pixels, så pixelarten forbliver skarp.
    /// </summary>
    public static class Ui
    {
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            return rt;
        }

        public static Image Image(string name, Transform parent, Sprite sprite, Color? color = null, bool raycast = false)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color ?? Color.white;
            img.raycastTarget = raycast;
            if (sprite != null && sprite.border != Vector4.zero)
                img.type = UnityEngine.UI.Image.Type.Sliced;
            if (sprite != null)
                rt.sizeDelta = sprite.rect.size;
            return img;
        }

        public static RawImage Raw(string name, Transform parent, Texture texture, bool raycast = false)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<RawImage>();
            img.texture = texture;
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>Placerer med nederste venstre hjørne i (x, y).</summary>
        public static RectTransform Place(this RectTransform rt, float x, float y, float w, float h)
        {
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(y));
            rt.sizeDelta = new Vector2(Mathf.Round(w), Mathf.Round(h));
            return rt;
        }

        /// <summary>Placerer med centrum omkring (cx, cy), men runder hjørnet til hele pixels.</summary>
        public static RectTransform PlaceCenter(this RectTransform rt, float cx, float cy, float w, float h)
        {
            w = Mathf.Round(w);
            h = Mathf.Round(h);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(Mathf.Round(cx - w / 2f) + w / 2f, Mathf.Round(cy - h / 2f) + h / 2f);
            return rt;
        }

        /// <summary>Placerer i spritens egen størrelse, ganget med et heltal.</summary>
        public static RectTransform PlaceNative(this Image img, float cx, float cy, int scale = 1)
        {
            var size = img.sprite.rect.size * scale;
            return img.rectTransform.PlaceCenter(cx, cy, size.x, size.y);
        }

        public static Vector2 Center(this RectTransform rt)
        {
            var p = rt.anchoredPosition;
            return p + (new Vector2(0.5f, 0.5f) - rt.pivot) * rt.sizeDelta;
        }

        /// <summary>Et elements centrum i et andet elements lokale koordinater.</summary>
        public static Vector2 CenterIn(this RectTransform rt, RectTransform space)
        {
            var world = rt.TransformPoint(rt.rect.center);
            var local = (Vector2)space.InverseTransformPoint(world);
            return local - space.rect.min;
        }

        public static void SetAlpha(this Graphic g, float a)
        {
            var c = g.color;
            c.a = a;
            g.color = c;
        }
    }
}
