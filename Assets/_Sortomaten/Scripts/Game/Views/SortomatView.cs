using System.Collections;
using System.Collections.Generic;
using Sortomaten.Art;
using Sortomaten.Audio;
using Sortomaten.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Sortomaten.Views
{
    public enum RobotMood
    {
        Off,
        Idle,
        Watch,
        Think,
        Smug,
        Deal,
        Proud,
    }

    /// <summary>
    /// Sortomaten på storskærmen: CRT-ansigt, sikkerhedsviser, gæt og tre ligner-billeder.
    /// Ansigtet er altid selvsikkert, også når den tager fejl. Det er bare en skærm.
    /// </summary>
    public sealed class SortomatView : MonoBehaviour
    {
        // Skærmens glas i hovedets koordinater (nederst til venstre = 0,0).
        static readonly Vector2 ScreenCenter = new Vector2(32f, 29f);

        RectTransform rt, robot, head, face;
        Image body, headImage, antenna, antennaBulb, screenOff;
        Image eyeL, eyeR, browL, browR, mouth, glasses, hand;
        readonly Image[] dots = new Image[3];
        readonly List<Image> glitchBars = new List<Image>();
        PixelDigits screenDigits;

        Image gauge, needle, bubble, bubbleTail, plate, icon;
        PixelDigits gaugeDigits;
        readonly NeighborFrame[] frames = new NeighborFrame[3];

        RobotMood mood = RobotMood.Off;
        Vector2 lookTarget;
        bool hasLookTarget;
        float blinkTimer = 2f;
        float glitchTimer;
        float needleValue, needleShown;
        Coroutine needleCo, glassesCo;
        bool glassesOn;
        Vector2 robotHome;

        sealed class NeighborFrame
        {
            public RectTransform Root;
            public Image Border, Back, Sprite, Team;
        }

        public RectTransform Rect => rt;

        public static SortomatView Create(RectTransform parent)
        {
            var rt = Ui.Rect("Sortomaten", parent);
            var view = rt.gameObject.AddComponent<SortomatView>();
            view.rt = rt;
            view.Build();
            return view;
        }

        void Build()
        {
            robot = Ui.Rect("Robot", rt);
            body = Ui.Image("krop", robot, Sprites.RobotBody);
            head = Ui.Rect("hoved", robot);
            headImage = Ui.Image("sprite", head, Sprites.RobotHead);
            headImage.rectTransform.Place(0, 0, 64, 52);
            antenna = Ui.Image("antenne", head, Sprites.Antenna);
            antenna.rectTransform.Place(46, 50, 8, 12);
            antennaBulb = Ui.Image("pære", head, Sprites.Circle(4), (Color)Palette.Hot);
            antennaBulb.rectTransform.Place(48, 57, 4, 4);

            face = Ui.Rect("ansigt", head);
            face.Place(0, 0, 64, 52);
            eyeL = Ui.Image("øjeV", face, Sprites.EyeOpen);
            eyeR = Ui.Image("øjeH", face, Sprites.EyeOpen);
            browL = Ui.Image("brynV", face, Sprites.Brow);
            browR = Ui.Image("brynH", face, Sprites.Brow);
            mouth = Ui.Image("mund", face, Sprites.MouthSmirk);
            for (int i = 0; i < dots.Length; i++)
                dots[i] = Ui.Image("prik" + i, face, Sprites.LoadDot);
            screenDigits = PixelDigits.Create("procent", face, 1, (Color)Palette.Cyan);
            glasses = Ui.Image("solbriller", face, Sprites.Sunglasses);
            for (int i = 0; i < 5; i++)
                glitchBars.Add(Ui.Image("glitch" + i, face, Sprites.Pixel, (Color)Palette.Cyan));
            screenOff = Ui.Image("slukket", head, Sprites.Pixel, (Color)Palette.Ink);
            screenOff.rectTransform.Place(8, 13, 48, 32);

            hand = Ui.Image("tommel", robot, Sprites.Hand);
            hand.rectTransform.localScale = Vector3.zero;

            gauge = Ui.Image("viser", rt, Sprites.GaugeFace(true));
            needle = Ui.Image("nål", gauge.transform, Sprites.Needle);
            gaugeDigits = PixelDigits.Create("procent", rt, 1, (Color)Palette.Beige);

            bubbleTail = Ui.Image("hale", rt, Sprites.BubbleTail);
            bubble = Ui.Image("boble", rt, Sprites.Bubble);
            plate = Ui.Image("plade", rt, Sprites.Pixel);
            icon = Ui.Image("ikon", rt, Sprites.Icon(Category.Metal));

            for (int i = 0; i < frames.Length; i++)
            {
                var f = new NeighborFrame { Root = Ui.Rect("ligner" + i, rt) };
                f.Border = Ui.Image("kant", f.Root, Sprites.Pixel);
                f.Back = Ui.Image("bund", f.Root, Sprites.Pixel, (Color)Palette.NavyDark);
                f.Sprite = Ui.Image("ting", f.Root, null);
                f.Team = Ui.Image("hold", f.Root, Sprites.Pixel);
                f.Border.rectTransform.Place(0, 0, 22, 22);
                f.Back.rectTransform.Place(2, 2, 18, 18);
                f.Sprite.rectTransform.Place(3, 3, 16, 16);
                f.Team.rectTransform.Place(16, 16, 4, 4);
                f.Root.localScale = Vector3.zero;
                frames[i] = f;
            }

            SetMood(RobotMood.Off);
            HideGuess(true);
        }

        public void Layout(float x, float y, float w, float h)
        {
            rt.Place(x, y, w, h);
            float headX = Mathf.Round(w * 0.42f);
            float headBottom = Mathf.Round(h - 64f);
            robotHome = new Vector2(headX - 32f, headBottom);
            robot.Place(robotHome.x, robotHome.y, 64, 52);
            head.Place(0, 0, 64, 52);
            body.rectTransform.pivot = new Vector2(0.5f, 1f);
            body.rectTransform.anchoredPosition = new Vector2(32f, 2f);
            body.rectTransform.sizeDelta = new Vector2(60, 40);
            hand.rectTransform.Place(62, -30, 14, 16);

            // Sikkerhedsviseren til højre for hovedet, ligner-billederne under den.
            float gx = Mathf.Min(w - 32f, headX + 32f + 40f);
            gauge.rectTransform.PlaceCenter(gx, h - 28f, 56, 32);
            var nrt = needle.rectTransform;
            nrt.pivot = new Vector2(0.5f, 0f);
            nrt.sizeDelta = new Vector2(3, 24);
            nrt.anchoredPosition = new Vector2(28, 2);
            gaugeDigits.PlaceCenter(gx, h - 50f);
            for (int i = 0; i < frames.Length; i++)
                frames[i].Root.Place(Mathf.Round(gx - 35f + i * 24f), h - 82f, 22, 22);

            // Gættet i en taleboble til venstre for hovedet.
            float bx = Mathf.Max(4f, headX - 32f - 42f);
            bubble.rectTransform.Place(bx, h - 46f, 34, 30);
            plate.rectTransform.PlaceCenter(bx + 17f, h - 31f, 22, 22);
            icon.rectTransform.PlaceCenter(bx + 17f, h - 31f, Icons.Size, Icons.Size);
            bubbleTail.rectTransform.pivot = new Vector2(0f, 0.5f);
            bubbleTail.rectTransform.sizeDelta = new Vector2(8, 6);
            bubbleTail.rectTransform.anchoredPosition = new Vector2(bx + 33f, h - 28f);
            bubbleTail.rectTransform.localEulerAngles = new Vector3(0, 0, 90f);
            LayoutFace();
        }

        void LayoutFace(Vector2 look = default)
        {
            var c = ScreenCenter + look;
            eyeL.rectTransform.PlaceCenter(c.x - 9f, c.y + 3f, 8, 10);
            eyeR.rectTransform.PlaceCenter(c.x + 9f, c.y + 3f, 8, 10);
            browL.rectTransform.PlaceCenter(c.x - 9f, c.y + 10f, 9, 2);
            browR.rectTransform.PlaceCenter(c.x + 9f, c.y + 11f, 9, 2);
            var ms = mouth.sprite.rect.size;
            mouth.rectTransform.PlaceCenter(c.x + 1f, c.y - 8f, ms.x, ms.y);
            for (int i = 0; i < dots.Length; i++)
                dots[i].rectTransform.PlaceCenter(ScreenCenter.x - 8f + i * 8f, ScreenCenter.y + 2f, 4, 4);
            screenDigits.PlaceCenter(ScreenCenter.x, ScreenCenter.y - 9f);
            if (!glassesOn && glassesCo == null)
                glasses.rectTransform.PlaceCenter(ScreenCenter.x, ScreenCenter.y + 26f, 36, 8);
        }

        // ---------- Humør ----------

        public void SetMood(RobotMood value)
        {
            mood = value;
            bool on = value != RobotMood.Off;
            face.gameObject.SetActive(on);
            screenOff.enabled = !on;
            antennaBulb.enabled = on;

            bool think = value == RobotMood.Think;
            foreach (var d in dots)
                d.enabled = think;
            eyeL.enabled = eyeR.enabled = !think;
            mouth.enabled = !think;

            switch (value)
            {
                case RobotMood.Idle:
                case RobotMood.Smug:
                case RobotMood.Deal:
                    eyeL.sprite = Sprites.EyeSmug;
                    eyeR.sprite = Sprites.EyeOpen;
                    mouth.sprite = value == RobotMood.Deal ? Sprites.MouthGrin : Sprites.MouthSmirk;
                    browL.enabled = false;
                    browR.enabled = true;
                    break;
                case RobotMood.Watch:
                    eyeL.sprite = Sprites.EyeOpen;
                    eyeR.sprite = Sprites.EyeOpen;
                    mouth.sprite = Sprites.MouthSmirk;
                    browL.enabled = browR.enabled = false;
                    break;
                case RobotMood.Proud:
                    eyeL.sprite = Sprites.EyeSmug;
                    eyeR.sprite = Sprites.EyeSmug;
                    mouth.sprite = Sprites.MouthGrin;
                    browL.enabled = browR.enabled = true;
                    break;
                case RobotMood.Think:
                    browL.enabled = browR.enabled = false;
                    break;
            }

            if (value != RobotMood.Deal && value != RobotMood.Proud)
                TakeOffGlasses();
            if (value != RobotMood.Smug && value != RobotMood.Deal)
                screenDigits.SetText("");
            LayoutFace();
        }

        public void LookAt(Vector2 fxLayerPos)
        {
            lookTarget = fxLayerPos;
            hasLookTarget = true;
        }

        public void StopLooking() => hasLookTarget = false;

        /// <summary>Holdet overrulede: et kort glitch, så er den lige så selvsikker igen.</summary>
        public void Glitch(float duration = 0.4f)
        {
            glitchTimer = duration;
            Sfx.Play("glitch", 0.6f);
        }

        public void ThumbsUp()
        {
            hand.rectTransform.localScale = Vector3.zero;
            Tween.Scale(hand.rectTransform, Vector3.one, 0.3f, Ease.OutBack);
            Tween.Delay(1.4f, () => Tween.Scale(hand.rectTransform, Vector3.zero, 0.2f));
        }

        public void Nod() => Tween.Squash(head, 0.12f, 0.3f);

        /// <summary>Kører ind fra neden med firma-jingle.</summary>
        public IEnumerator RollIn()
        {
            var below = robotHome + new Vector2(0, -90f);
            robot.anchoredPosition = below;
            SetMood(RobotMood.Off);
            Sfx.Play("whoosh", 0.6f, 0.7f);
            yield return Tween.Co(0.7f, t => robot.anchoredPosition = Vector2.LerpUnclamped(below, robotHome, t), null, Ease.OutBack);
            Sfx.Play("click", 0.6f);
            yield return new WaitForSeconds(0.15f);
            SetMood(RobotMood.Idle);
            Sfx.Play("jingle", 0.6f);
            Nod();
        }

        public IEnumerator PowerDown()
        {
            HideGuess(false);
            SetMood(RobotMood.Off);
            Sfx.Play("powerdown", 0.6f);
            screenOff.color = (Color)Palette.White;
            yield return Tween.Co(0.25f, t => screenOff.rectTransform.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.06f, t), 1f));
            yield return Tween.Co(0.25f, t => screenOff.rectTransform.localScale = new Vector3(Mathf.Lerp(1f, 0.04f, t), 0.06f, 1f));
            screenOff.color = (Color)Palette.Ink;
            screenOff.rectTransform.localScale = Vector3.one;
        }

        public void ResetView()
        {
            robot.anchoredPosition = robotHome;
            screenOff.color = (Color)Palette.Ink;
            screenOff.rectTransform.localScale = Vector3.one;
            glitchTimer = 0f;
            TakeOffGlasses();
            HideGuess(true);
            SetMood(RobotMood.Off);
            hand.rectTransform.localScale = Vector3.zero;
        }

        // ---------- Gæt ----------

        public void ShowGuess(Guess guess)
        {
            if (!guess.HasGuess)
            {
                HideGuess(false);
                return;
            }

            plate.color = (Color)Palette.For(guess.Category);
            icon.sprite = Sprites.Icon(guess.Category);
            foreach (var g in new Graphic[] { bubble, bubbleTail, plate, icon })
                g.enabled = true;
            Tween.Squash(bubble.transform, 0.2f, 0.25f);

            SetNeedle(guess.Confidence);
            int percent = Mathf.RoundToInt(guess.Confidence * 100f);
            gaugeDigits.SetText(percent + "%");
            gaugeDigits.Color = guess.Confidence >= 0.9f ? (Color)Palette.Red : (Color)Palette.Beige;
            gaugeDigits.PlaceCenter(gauge.rectTransform.anchoredPosition.x, rt.sizeDelta.y - 50f);

            for (int i = 0; i < frames.Length; i++)
            {
                var f = frames[i];
                if (i >= guess.Neighbors.Count)
                {
                    f.Root.localScale = Vector3.zero;
                    continue;
                }

                var ex = guess.Neighbors[i].Example;
                f.Sprite.sprite = Sprites.ItemSmall(ex.Item);
                f.Border.color = (Color)Palette.For(ex.Label);
                f.Team.color = (Color)Palette.Team(ex.TeamId);
                f.Root.localScale = Vector3.zero;
                int index = i;
                Tween.Delay(0.12f * i, () =>
                {
                    Sfx.Play("click", 0.35f, 1.4f + index * 0.2f);
                    Tween.Scale(frames[index].Root, Vector3.one, 0.25f, Ease.OutBack);
                });
            }

            if (guess.Confidence >= 0.9f)
            {
                SetMood(RobotMood.Deal);
                PutOnGlasses();
                Fx.Sparks(Fx.CenterOf(gauge.rectTransform) + new Vector2(18f, 4f), (Color)Palette.Amber, 8);
            }
            else
            {
                SetMood(RobotMood.Smug);
            }
        }

        public void HideGuess(bool instant)
        {
            foreach (var g in new Graphic[] { bubble, bubbleTail, plate, icon })
                g.enabled = false;
            foreach (var f in frames)
            {
                if (instant)
                    f.Root.localScale = Vector3.zero;
                else
                    Tween.Scale(f.Root, Vector3.zero, 0.15f);
            }

            gaugeDigits.SetText("");
            SetNeedle(0f);
        }

        void SetNeedle(float value)
        {
            needleValue = value;
            if (needleCo != null)
                StopCoroutine(needleCo);
            float from = needleShown;
            needleCo = StartCoroutine(Tween.Co(value > from ? 0.7f : 0.3f, t => needleShown = Mathf.LerpUnclamped(from, value, t), null, value > from ? Ease.OutElastic : Ease.OutQuad));
            if (value >= 0.9f)
                Tween.Delay(0.15f, () => { Sfx.Play("dingLow", 0.5f, 1.5f); Fx.Shake(1.5f, 0.15f); });
        }

        void PutOnGlasses()
        {
            if (glassesOn)
                return;
            glassesOn = true;
            if (glassesCo != null)
                StopCoroutine(glassesCo);
            var from = new Vector2(ScreenCenter.x, ScreenCenter.y + 26f);
            var to = new Vector2(ScreenCenter.x, ScreenCenter.y + 3f);
            glasses.enabled = true;
            Sfx.Play("deal", 0.6f);
            glassesCo = StartCoroutine(Tween.Co(0.5f, t =>
            {
                var p = Vector2.LerpUnclamped(from, to, t);
                glasses.rectTransform.PlaceCenter(p.x, p.y, 36, 8);
            }, () => glassesCo = null, Ease.OutBounce));
        }

        void TakeOffGlasses()
        {
            glassesOn = false;
            if (glassesCo != null)
            {
                StopCoroutine(glassesCo);
                glassesCo = null;
            }

            glasses.enabled = false;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            needle.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.LerpUnclamped(80f, -80f, needleShown) + (needleValue >= 0.9f ? Mathf.Sin(Time.time * 50f) * 1.5f : 0f));

            if (mood == RobotMood.Off)
                return;

            antennaBulb.enabled = Mathf.Repeat(Time.time, 1.2f) < 0.6f;

            // Øjnene følger tingen.
            var look = Vector2.zero;
            if (hasLookTarget && (mood == RobotMood.Watch || mood == RobotMood.Idle || mood == RobotMood.Smug))
            {
                var headCenter = Fx.CenterOf(head);
                var dir = lookTarget - headCenter;
                look = new Vector2(Mathf.Clamp(dir.x / 60f, -2f, 2f), Mathf.Clamp(dir.y / 60f, -2f, 1f));
                look = new Vector2(Mathf.Round(look.x), Mathf.Round(look.y));
            }

            if (mood == RobotMood.Think)
            {
                int lit = (int)(Time.time * 6f) % 3;
                for (int i = 0; i < dots.Length; i++)
                    dots[i].color = i == lit ? (Color)Palette.Cyan : (Color)Palette.Forest;
            }

            blinkTimer -= dt;
            bool blink = blinkTimer < 0f && blinkTimer > -0.12f;
            if (blinkTimer < -0.12f)
                blinkTimer = Random.Range(2f, 5f);
            float sy = blink ? 0.2f : 1f;
            eyeL.rectTransform.localScale = new Vector3(1f, sy, 1f);
            eyeR.rectTransform.localScale = new Vector3(1f, sy, 1f);

            // Glitch: tilfældige streger og et rystende ansigt.
            if (glitchTimer > 0f)
            {
                glitchTimer -= dt;
                foreach (var bar in glitchBars)
                {
                    bar.enabled = true;
                    bar.color = Random.value > 0.5f ? (Color)Palette.Cyan : (Color)Palette.Hot;
                    bar.rectTransform.Place(Random.Range(8, 40), Random.Range(13, 44), Random.Range(6, 20), 1 + Random.Range(0, 2));
                }

                look += new Vector2(Random.Range(-2, 3), Random.Range(-1, 2));
            }
            else
            {
                foreach (var bar in glitchBars)
                    bar.enabled = false;
            }

            LayoutFace(look);
        }
    }
}
