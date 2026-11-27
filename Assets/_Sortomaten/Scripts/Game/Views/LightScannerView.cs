using System;
using Sortomaten.Art;
using Sortomaten.Audio;
using Sortomaten.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Sortomaten.Views
{
    /// <summary>
    /// Lysscanneren: drej frekvensknappen, til bølgen låser. Den eneste, der giver hele svaret,
    /// men den er langsom. Brummen bliver renere tæt på, og der lyder et ding ved lås.
    /// </summary>
    public sealed class LightScannerView : MonoBehaviour
    {
        const int TexW = 92, TexH = 36;
        const float TurnsForFullRange = 1.3f;

        RectTransform panel;
        Image bg, screenFrame, knob, knobDot, resultFrame, resultPlate, resultIcon, lamp;
        RawImage screen;
        Texture2D tex;
        Color32[] pixels;
        DragHandle handle;
        RectTransform beam;
        Image beamImage;

        float value = 0.5f;
        float velocity;
        float lastAngle;
        float touchTimer;
        float target;
        float lockTimer;
        float phase;
        ItemView scannedItem;

        public Func<ItemView> CurrentItem;

        /// <summary>Hvor tæt frekvensen skal være for at låse. Bredere i de første faser.</summary>
        public float LockWindow { get; set; } = 0.06f;

        public bool Locked { get; private set; }

        public RectTransform KnobRect => knob.rectTransform;
        public bool InUse => handle.Held || touchTimer > 0f;

        public event Action<ItemView> LockedOn;

        public static LightScannerView Create(RectTransform panelParent, RectTransform beamLayer)
        {
            var panel = Ui.Rect("Lysscanner", panelParent);
            var view = panel.gameObject.AddComponent<LightScannerView>();
            view.panel = panel;
            view.bg = Ui.Image("bg", panel, Sprites.Panel);
            view.screenFrame = Ui.Image("screenFrame", panel, Sprites.Inset);
            view.tex = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            view.pixels = new Color32[TexW * TexH];
            view.screen = Ui.Raw("screen", panel, view.tex);
            view.knob = Ui.Image("knob", panel, Sprites.Knob);
            view.knobDot = Ui.Image("dot", view.knob.transform, Sprites.Circle(6), (Color)Palette.Orange);
            view.resultFrame = Ui.Image("resultFrame", panel, Sprites.Inset);
            view.resultPlate = Ui.Image("resultPlate", panel, Sprites.Pixel, new Color(0, 0, 0, 0));
            view.resultIcon = Ui.Image("resultIcon", panel, Sprites.Icon(Category.Metal));
            view.resultIcon.enabled = false;
            view.lamp = Ui.Image("lamp", panel, Sprites.Circle(8), (Color)Palette.Forest);

            var hit = Ui.Image("greb", view.knob.transform, Sprites.Pixel, new Color(1, 1, 1, 0), true);
            hit.rectTransform.Place(-10, -10, 54, 54);
            view.handle = hit.gameObject.AddComponent<DragHandle>();
            view.handle.Down += e => view.lastAngle = view.AngleOf(e);
            view.handle.Dragged += view.OnTurn;

            view.beam = Ui.Rect("Lysstråle", beamLayer);
            view.beamImage = Ui.Image("beam", view.beam, Sprites.Pixel, new Color(0.17f, 0.91f, 0.96f, 0f));
            view.NewTarget();
            return view;
        }

        public void Layout(float x, float y, float w, float h)
        {
            panel.Place(x, y, w, h);
            bg.rectTransform.Place(0, 0, w, h);
            float sw = Mathf.Min(w - 12f, TexW + 4f);
            screenFrame.rectTransform.PlaceCenter(w / 2f, h - 26f, sw, TexH + 4f);
            screen.rectTransform.PlaceCenter(w / 2f, h - 26f, sw - 4f, TexH);
            float knobY = Mathf.Min(h - 74f, 58f);
            knob.rectTransform.PlaceCenter(w / 2f - 18f, knobY, 34, 34);
            resultFrame.rectTransform.PlaceCenter(w / 2f + 30f, knobY + 4f, 24, 24);
            resultPlate.rectTransform.PlaceCenter(w / 2f + 30f, knobY + 4f, 20, 20);
            resultIcon.rectTransform.PlaceCenter(w / 2f + 30f, knobY + 4f, Icons.Size, Icons.Size);
            lamp.rectTransform.PlaceCenter(w / 2f + 30f, knobY - 16f, 8, 8);
            UpdateKnob();
        }

        float AngleOf(UnityEngine.EventSystems.PointerEventData e)
        {
            var local = DragHandle.Local(e, knob.rectTransform) - knob.rectTransform.rect.size / 2f;
            return Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg;
        }

        void OnTurn(UnityEngine.EventSystems.PointerEventData e)
        {
            float a = AngleOf(e);
            float delta = Mathf.DeltaAngle(lastAngle, a);
            lastAngle = a;
            // Med uret øger frekvensen.
            float dv = -delta / (360f * TurnsForFullRange);
            value += dv;
            velocity = Mathf.Lerp(velocity, dv / Mathf.Max(Time.deltaTime, 1e-3f), 0.5f);
            touchTimer = 0.4f;
        }

        void NewTarget()
        {
            target = UnityEngine.Random.Range(0.12f, 0.88f);
            // Undgå at målet ligger lige ved knappens nuværende stilling, så man skal lede.
            if (Mathf.Abs(target - value) < 0.25f)
                target = value > 0.5f ? UnityEngine.Random.Range(0.1f, 0.3f) : UnityEngine.Random.Range(0.7f, 0.9f);
        }

        void ResetFor(ItemView item)
        {
            scannedItem = item;
            Locked = false;
            lockTimer = 0f;
            resultIcon.enabled = false;
            resultPlate.color = new Color(0, 0, 0, 0);
            lamp.color = (Color)Palette.Forest;
            NewTarget();
        }

        void Lock(ItemView item)
        {
            Locked = true;
            var material = item.Item.Material;
            resultIcon.enabled = true;
            if (material.TryGetCategory(out var category))
            {
                resultIcon.sprite = Sprites.Icon(category);
                resultPlate.color = (Color)Palette.For(category);
            }
            else
            {
                resultIcon.sprite = Sprites.Glyph("skull", Icons.Skull);
                resultPlate.color = (Color)Palette.Hot;
            }

            lamp.color = (Color)Palette.Green;
            Sfx.Play("lock", 0.8f);
            Fx.Shake(2.5f, 0.2f);
            Fx.Stars(Fx.ToLayer(resultFrame.rectTransform, new Vector2(12, 12)), (Color)Palette.Cyan, 6);
            Tween.Squash(resultFrame.transform, 0.3f, 0.3f);
            LockedOn?.Invoke(item);
        }

        void UpdateKnob()
        {
            // Knappen kan dreje 1,3 omgang. Prikken viser stillingen.
            float angle = (0.5f - value) * 360f * TurnsForFullRange + 90f;
            float r = 10f;
            var c = new Vector2(17, 17) + new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * r;
            knobDot.rectTransform.PlaceCenter(c.x, c.y, 6, 6);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var item = CurrentItem?.Invoke();
            var active = item != null && item.Arrived && !item.Busy ? item : null;
            if (active != scannedItem)
                ResetFor(active);

            if (!handle.Held)
            {
                // Inerti: knappen snurrer lidt videre, når man slipper.
                value += velocity * dt;
                velocity *= Mathf.Exp(-dt * 5f);
                if (Mathf.Abs(velocity) < 0.01f)
                    velocity = 0f;
            }

            if (value < 0f || value > 1f)
            {
                if (Mathf.Abs(velocity) > 0.05f || handle.Held)
                    Sfx.Play("clunk", 0.3f, 1.4f);
                value = Mathf.Clamp01(value);
                velocity = 0f;
            }

            touchTimer -= dt;
            UpdateKnob();

            float distance = Mathf.Abs(value - target);
            float clarity = active != null ? 1f - Mathf.Clamp01(distance / 0.2f) : 0f;
            if (active != null && !Locked)
            {
                if (distance < LockWindow)
                {
                    lockTimer += dt;
                    if (lockTimer > 0.35f)
                        Lock(active);
                }
                else
                {
                    lockTimer = 0f;
                }
            }

            bool scanning = active != null && !Locked && (handle.Held || touchTimer > 0f || Mathf.Abs(velocity) > 0.02f);
            Sfx.Scanner(scanning ? 0.6f : 0f, clarity, 0.7f + value * 0.9f);

            DrawWave(active, Locked ? 1f : clarity, scanning);
            UpdateBeam(active, scanning, clarity);
        }

        void DrawWave(ItemView active, float clarity, bool scanning)
        {
            var bgCol = Palette.Teal;
            var grid = Palette.Hex(0x1f4a4a);
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = bgCol;
            for (int x = 0; x < TexW; x += 8)
                for (int y = 0; y < TexH; y += 2)
                    pixels[y * TexW + x] = grid;
            for (int x = 0; x < TexW; x += 2)
                pixels[(TexH / 2) * TexW + x] = grid;

            phase += Time.deltaTime * (Locked ? 2f : 5f);
            float cycles = 1.2f + value * 5f;
            float amp = active == null ? 1.5f : Locked ? 13f : 4f + clarity * 9f;
            var col = Locked ? Palette.Green : Color32.Lerp(Palette.Forest, Palette.Cyan, clarity);
            int lastY = -1;
            for (int x = 0; x < TexW; x++)
            {
                float t = x / (float)TexW;
                float noise = active == null ? UnityEngine.Random.Range(-1f, 1f) : (1f - clarity) * UnityEngine.Random.Range(-9f, 9f);
                float yf = TexH / 2f + Mathf.Sin((t * cycles + phase * 0.3f) * Mathf.PI * 2f) * amp + noise;
                int y = Mathf.Clamp(Mathf.RoundToInt(yf), 1, TexH - 2);
                if (lastY < 0)
                    lastY = y;
                int y0 = Mathf.Min(lastY, y), y1 = Mathf.Max(lastY, y);
                for (int yy = y0; yy <= y1; yy++)
                    pixels[yy * TexW + x] = col;
                lastY = y;
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
        }

        void UpdateBeam(ItemView active, bool scanning, float clarity)
        {
            if (active == null || (!scanning && !Locked))
            {
                beamImage.SetAlpha(0f);
                return;
            }

            // En prikket lysstråle fra scanneren til tingen.
            var start = panel.anchoredPosition + new Vector2(0f, panel.sizeDelta.y - 26f);
            var end = active.Pos + new Vector2(ItemView.Size / 2f - 6f, 0f);
            float y = Mathf.Round(Mathf.Lerp(start.y, end.y, 0.85f));
            float x0 = end.x, x1 = start.x;
            beam.Place(x0, y, Mathf.Max(0f, x1 - x0), 2);
            beamImage.rectTransform.Place(0, 0, Mathf.Max(0f, x1 - x0), 2);
            float flicker = 0.35f + 0.25f * Mathf.Sin(Time.time * 40f);
            beamImage.color = Locked ? new Color(0.4f, 1f, 0.45f, 0.5f) : new Color(0.17f, 0.91f, 0.96f, flicker * (0.4f + clarity));
        }
    }
}
