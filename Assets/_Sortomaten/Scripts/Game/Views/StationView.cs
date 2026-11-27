using System;
using System.Collections;
using System.Collections.Generic;
using Sortomaten.Art;
using Sortomaten.Audio;
using Sortomaten.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Sortomaten.Views
{
    /// <summary>
    /// Holdets station: tingen stort på båndet, metaldetektoren til venstre, lysscanneren til højre
    /// og fire skaktlemme nederst. To spillere kan stå ved hver sin side af samme iPad.
    /// </summary>
    public sealed class StationView : MonoBehaviour
    {
        const float ChuteH = 46f;
        const float QueueSpacing = 62f;

        RectTransform rt, floorLayer, itemsLayer, panelLayer, beamLayer, dragLayer;
        Image floor, floorLine, beltShadow;
        Image cameraPole, cameraBody, cameraCone, cameraLed;
        int cameraMode;
        RawImage belt;
        readonly List<ItemView> queue = new List<ItemView>();
        readonly ChuteView[] chutes = new ChuteView[Categories.Count];
        float beltScroll;
        Vector2 size;
        float scanX, itemY, entryX;

        public MetalDetectorView Detector { get; private set; }
        public LightScannerView Scanner { get; private set; }
        public LeverView Lever { get; private set; }
        public EmergencyStopView Stop { get; private set; }
        public GuessBadge Badge { get; private set; }
        public RectTransform Rect => rt;

        public float BeltSpeed { get; set; } = 34f;

        /// <summary>Om holdet må trække tingen i en skakt lige nu.</summary>
        public bool AllowManualSort { get; set; } = true;

        public bool BeltRunning { get; set; } = true;

        public ItemView Front => queue.Count > 0 ? queue[0] : null;
        public int QueueCount => queue.Count;

        public event Action<ItemView, Category> ItemDropped;
        public event Action<ItemView> ItemArrived;

        public static StationView Create(RectTransform parent)
        {
            var rt = Ui.Rect("Station", parent);
            var view = rt.gameObject.AddComponent<StationView>();
            view.rt = rt;
            view.Build();
            return view;
        }

        void Build()
        {
            floorLayer = Ui.Rect("Gulv", rt);
            floor = Ui.Image("floor", floorLayer, Sprites.Pixel, (Color)Palette.NavyDark);
            floorLine = Ui.Image("line", floorLayer, Sprites.Pixel, (Color)Palette.Ink);
            beltShadow = Ui.Image("beltShadow", floorLayer, Sprites.Pixel, (Color)Palette.Ink);
            belt = Ui.Raw("Bånd", floorLayer, Sprites.BeltTexture);
            for (int i = 0; i < Categories.Count; i++)
                chutes[i] = ChuteView.Create((Category)i, floorLayer);

            Lever = LeverView.Create(floorLayer);

            // Sortomatens kamera hænger over båndet. Det ser kun overfladen, holdet måler materialet.
            cameraCone = Ui.Image("synsfelt", floorLayer, Sprites.Cone, new Color(0.17f, 0.91f, 0.96f, 0f));
            cameraPole = Ui.Image("stang", floorLayer, Sprites.Pixel, (Color)Palette.Slate);
            cameraBody = Ui.Image("kamera", floorLayer, Sprites.Camera);
            cameraLed = Ui.Image("rec", floorLayer, Sprites.Circle(4), (Color)Palette.RedDark);

            itemsLayer = Ui.Rect("Ting", rt);
            panelLayer = Ui.Rect("Paneler", rt);
            beamLayer = Ui.Rect("Stråle", rt);
            Badge = GuessBadge.Create(beamLayer);
            Stop = EmergencyStopView.Create(beamLayer);
            dragLayer = Ui.Rect("Træk", rt);

            Detector = MetalDetectorView.Create(panelLayer, dragLayer);
            Scanner = LightScannerView.Create(panelLayer, beamLayer);
            Detector.CurrentItem = () => Front;
            Scanner.CurrentItem = () => Front;
        }

        public void Layout(Vector2 newSize)
        {
            size = newSize;
            float w = size.x, h = size.y;
            rt.Place(0, 0, w, h);
            foreach (var layer in new[] { floorLayer, itemsLayer, panelLayer, beamLayer, dragLayer })
                layer.Place(0, 0, w, h);

            float pw = Mathf.Round(Mathf.Clamp(w * 0.27f, 118f, 170f));
            float cx0 = pw, cx1 = w - pw, cw = cx1 - cx0;

            floor.rectTransform.Place(0, 0, w, h);
            floorLine.rectTransform.Place(0, h - 2, w, 2);

            // Skakte nederst i midten.
            float chuteW = Mathf.Min(54f, Mathf.Floor((cw - 8f - 3f * 4f) / 4f));
            float total = chuteW * 4f + 3f * 4f;
            float startX = Mathf.Round(cx0 + (cw - total) / 2f);
            for (int i = 0; i < chutes.Length; i++)
                chutes[i].Layout(startX + i * (chuteW + 4f), 4f, chuteW, ChuteH);

            // Båndet løber ind under metaldetektoren og stopper ved lysscanneren.
            // På høje skærme (iPad) løftes det, så tingen ikke står helt nede ved skaktene.
            float spare = h - ChuteH - 10f - 140f;
            float beltY = ChuteH + 10f + Mathf.Floor(Mathf.Max(0f, spare) * 0.4f);
            belt.rectTransform.Place(0, beltY, cx1, 12);
            belt.uvRect = new Rect(-beltScroll, 0, cx1 / 16f, 1);
            beltShadow.rectTransform.Place(0, beltY - 2, cx1, 2);
            scanX = Mathf.Round(cx0 + cw / 2f - 6f);
            itemY = beltY + 10f + ItemView.Size / 2f;
            entryX = -ItemView.Size;

            Lever.Place(cx1 - 30f, beltY + 14f);
            Stop.Place(cx0 + 6f, h - 44f);

            // Kameraet hænger fra loftet lige over scanpunktet.
            float itemTop = itemY + ItemView.Size / 2f;
            float camY = Mathf.Round(Mathf.Max(itemTop + 4f, Mathf.Min(h - 34f, itemTop + 26f)));
            cameraBody.rectTransform.PlaceCenter(scanX, camY + 9f, 28, 18);
            cameraPole.rectTransform.Place(scanX - 1f, camY + 16f, 3, Mathf.Max(0f, h - camY - 16f));
            cameraLed.rectTransform.PlaceCenter(scanX + 8f, camY + 12f, 4, 4);
            float coneH = Mathf.Max(8f, camY - itemTop + 18f);
            var cone = cameraCone.rectTransform;
            cone.pivot = new Vector2(0.5f, 1f);
            cone.sizeDelta = new Vector2(ItemView.Size, coneH);
            cone.anchoredPosition = new Vector2(scanX, camY + 2f);

            Detector.Layout(0, 0, pw, h);
            Scanner.Layout(cx1, 0, pw, h);

            for (int i = 0; i < queue.Count; i++)
            {
                if (!queue[i].IsDragging && !queue[i].Busy)
                    queue[i].SetPos(new Vector2(queue[i].Pos.x, itemY));
            }
        }

        Vector2 Slot(int index) => new Vector2(scanX - index * QueueSpacing, itemY);

        public ItemView Spawn(ItemDef item)
        {
            var view = ItemView.Create(item, itemsLayer, rt);
            view.SetPos(new Vector2(entryX - queue.Count * 8f, itemY));
            view.Grabbed += OnGrabbed;
            view.Moved += OnMoved;
            view.Released += OnReleased;
            view.Rect.SetAsFirstSibling();
            queue.Add(view);
            return view;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            bool moving = false;
            for (int i = 0; i < queue.Count; i++)
            {
                var item = queue[i];
                if (item.IsDragging || item.Busy)
                    continue;

                var slot = Slot(i);
                float x = item.Pos.x;
                if (x < slot.x - 0.5f)
                {
                    if (BeltRunning)
                    {
                        x = Mathf.Min(slot.x, x + BeltSpeed * dt * (i == 0 ? 1f : 1.3f));
                        moving = true;
                        item.SetPos(new Vector2(x, Mathf.Round(slot.y + Mathf.Sin(Time.time * 18f + i) * 0.4f)));
                    }
                }
                else if (Mathf.Abs(item.Pos.y - slot.y) > 0.5f || x > slot.x + 0.5f)
                {
                    // Tilbage på båndet efter et træk, der ikke ramte en skakt.
                    item.SetPos(Vector2.MoveTowards(item.Pos, slot, 400f * dt));
                    moving = true;
                }

                bool arrived = i == 0 && Mathf.Abs(item.Pos.x - slot.x) < 0.5f && Mathf.Abs(item.Pos.y - slot.y) < 0.5f;
                if (arrived && !item.Arrived)
                {
                    item.Arrived = true;
                    Sfx.Play("clunk", 0.4f, 1.6f);
                    Tween.Squash(item.transform, 0.15f, 0.2f);
                    ItemArrived?.Invoke(item);
                }

                item.Draggable = i == 0 && item.Arrived && AllowManualSort;
                item.SetTint(i == 0 ? Color.white : new Color(0.75f, 0.78f, 0.85f, 1f));
            }

            if (moving && BeltRunning)
            {
                beltScroll += BeltSpeed * dt / 16f;
                belt.uvRect = new Rect(-beltScroll, 0, belt.rectTransform.sizeDelta.x / 16f, 1);
            }

            if (Front != null && Front.Arrived && !Front.Busy && !Front.IsDragging)
                Badge.PlaceNear(Front.Pos);

            UpdateCamera();
        }

        /// <summary>0 = slukket, 1 = kigger med, 2 = scanner overfladen lige nu.</summary>
        public void SetCameraMode(int mode)
        {
            if (mode == 2 && cameraMode != 2)
                Sfx.Play("click", 0.35f, 2f);
            cameraMode = mode;
        }

        void UpdateCamera()
        {
            bool hasItem = Front != null && Front.Arrived && !Front.Busy && !Front.IsDragging;
            float target = !hasItem ? 0f : cameraMode == 2 ? 0.28f + Mathf.Sin(Time.time * 20f) * 0.06f : cameraMode == 1 ? 0.1f : 0f;
            var c = cameraCone.color;
            c.a = Mathf.MoveTowards(c.a, target, Time.deltaTime * 2f);
            cameraCone.color = c;
            bool rec = cameraMode > 0 && Mathf.Repeat(Time.time, 1f) < 0.55f;
            cameraLed.color = rec ? (Color)Palette.Hot : (Color)Palette.RedDark;
        }

        void OnGrabbed(ItemView item)
        {
            item.Reparent(dragLayer);
            item.Rect.SetAsLastSibling();
            Badge.Hide();
        }

        void OnMoved(ItemView item, Vector2 screenPos)
        {
            var hovered = ChuteAt(screenPos);
            for (int i = 0; i < chutes.Length; i++)
                chutes[i].Hover = chutes[i] == hovered;
        }

        void OnReleased(ItemView item, Vector2 screenPos)
        {
            var chute = ChuteAt(screenPos) ?? ChuteNear(item.Pos);
            foreach (var c in chutes)
                c.Hover = false;

            item.Reparent(itemsLayer);
            if (chute != null && AllowManualSort && item == Front)
            {
                ItemDropped?.Invoke(item, chute.Category);
                return;
            }

            Sfx.Play("drop", 0.5f);
            GuessVisibleAgain?.Invoke();
        }

        /// <summary>Kaldes, når et træk ender uden sortering, så gættet kan vises igen.</summary>
        public event Action GuessVisibleAgain;

        ChuteView ChuteAt(Vector2 screenPos)
        {
            foreach (var c in chutes)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(c.Rect, screenPos, null))
                    return c;
            }

            return null;
        }

        /// <summary>Tilgivende: slipper man tingen lige over en skakt, tæller det også.</summary>
        ChuteView ChuteNear(Vector2 itemPos)
        {
            ChuteView best = null;
            float bestD = 30f;
            foreach (var c in chutes)
            {
                float d = Vector2.Distance(itemPos, c.Mouth);
                if (d < bestD)
                {
                    best = c;
                    bestD = d;
                }
            }

            return best;
        }

        public ChuteView ChuteFor(Category category) => chutes[(int)category];

        /// <summary>Midten af skaktrækken i Fx-lagets koordinater. Bruges af hjælpehånden.</summary>
        public Vector2 ChutesCenterFx() => Fx.ToLayer(rt, (chutes[0].Mouth + chutes[chutes.Length - 1].Mouth) / 2f);

        /// <summary>Tingen falder ned i skakten. Skakten reagerer bagefter efter resultatet.</summary>
        public IEnumerator AnimateSort(ItemView item, Category category, ChuteReaction reaction, float flightTime = 0.28f)
        {
            item.Busy = true;
            item.Draggable = false;
            item.CancelDrag();
            foreach (var c in chutes)
                c.Hover = false;
            queue.Remove(item);
            Badge.Hide();
            var chute = ChuteFor(category);
            var from = item.Pos;
            var to = chute.Mouth;
            Sfx.Play("whoosh", 0.5f);
            yield return Tween.Co(flightTime, t =>
            {
                var p = Vector2.LerpUnclamped(from, to, t);
                p.y += Mathf.Sin(t * Mathf.PI) * 24f;
                item.SetPos(p);
                float s = Mathf.Lerp(1f, 0.55f, t);
                item.transform.localScale = new Vector3(s, s, 1f);
            }, null, Ease.InQuad);

            yield return Tween.Co(0.12f, t =>
            {
                item.SetPos(to + new Vector2(0, -10f * t));
                float s = Mathf.Lerp(0.55f, 0.1f, t);
                item.transform.localScale = new Vector3(s, s, 1f);
            });

            Destroy(item.gameObject);
            switch (reaction)
            {
                case ChuteReaction.Gulp: chute.Gulp(); break;
                case ChuteReaction.Cough: chute.Cough(); break;
                case ChuteReaction.Explode: chute.Explode(); break;
            }
        }

        /// <summary>Bamsen: skakten spytter den ud igen.</summary>
        public IEnumerator AnimateSpitOut(ItemView item, Category category)
        {
            item.Busy = true;
            queue.Remove(item);
            Badge.Hide();
            var chute = ChuteFor(category);
            var from = item.Pos;
            var mouth = chute.Mouth;
            Sfx.Play("whoosh", 0.5f);
            yield return Tween.Co(0.3f, t =>
            {
                var p = Vector2.LerpUnclamped(from, mouth, t);
                p.y += Mathf.Sin(t * Mathf.PI) * 24f;
                item.SetPos(p);
            }, null, Ease.InQuad);

            item.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
            Sfx.Play("glitch", 0.8f);
            Fx.Shake(4f, 0.8f);
            for (int i = 0; i < 6; i++)
            {
                chute.Rect.localEulerAngles = new Vector3(0, 0, i % 2 == 0 ? 4f : -4f);
                yield return new WaitForSeconds(0.08f);
            }

            chute.Rect.localEulerAngles = Vector3.zero;
            Sfx.Play("boom", 0.7f, 1.4f);
            Fx.Smoke(Fx.ToLayer(rt, mouth), 14, new Color(0.5f, 0.1f, 0.2f, 0.9f));
            var land = new Vector2(scanX, itemY);
            yield return Tween.Co(0.7f, t =>
            {
                var p = Vector2.LerpUnclamped(mouth, land, t);
                p.y += Mathf.Sin(t * Mathf.PI) * 70f;
                item.SetPos(p);
                float s = Mathf.Lerp(0.6f, 1.2f, t);
                item.transform.localScale = new Vector3(s, s, 1f);
                item.transform.localEulerAngles = new Vector3(0, 0, t * 720f);
            }, null, Ease.OutQuad);
            item.transform.localEulerAngles = Vector3.zero;
            Sfx.Play("thunk", 0.8f, 0.7f);
            Fx.Shake(3f, 0.3f);
        }

        public void ClearAll()
        {
            foreach (var item in queue)
            {
                if (item != null)
                    Destroy(item.gameObject);
            }

            queue.Clear();
            foreach (Transform child in itemsLayer)
                Destroy(child.gameObject);
            foreach (Transform child in dragLayer)
            {
                if (child.GetComponent<ItemView>() != null)
                    Destroy(child.gameObject);
            }

            Badge.Hide();
            Lever.SetActive(false);
            Detector.ForceHome();
        }

        public void ShowStop(bool show)
        {
            Stop.gameObject.SetActive(show);
            if (show)
                Stop.ResetStops();
        }
    }

    public enum ChuteReaction
    {
        Gulp,
        Cough,
        Explode,
    }
}
