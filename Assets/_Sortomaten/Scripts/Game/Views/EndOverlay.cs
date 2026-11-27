using System;
using System.Collections.Generic;
using Sortomaten.Art;
using Sortomaten.Audio;
using Sortomaten.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Sortomaten.Views
{
    /// <summary>
    /// Vagten er slut: renheden, hvilke ting Sortomaten tog fejl af, og de tre eksempler, der fik den til det.
    /// Det er lærerens samtaleåbner. Dækker kun stationen, så hukommelsesvæggen kan ses afsløre sig.
    /// </summary>
    public sealed class EndOverlay : MonoBehaviour
    {
        RectTransform rt, panel, content;
        Image dim, panelBg;
        TapButton replay;
        readonly List<GameObject> spawned = new List<GameObject>();

        public event Action Replay;

        public static EndOverlay Create(RectTransform parent)
        {
            var rt = Ui.Rect("Fyraften", parent);
            var view = rt.gameObject.AddComponent<EndOverlay>();
            view.rt = rt;
            view.dim = Ui.Image("dæmp", rt, Sprites.Pixel, new Color(0.09f, 0.08f, 0.15f, 0.8f), true);
            view.panel = Ui.Rect("panel", rt);
            view.panelBg = Ui.Image("bg", view.panel, Sprites.Panel);
            view.content = Ui.Rect("indhold", view.panel);
            view.replay = TapButton.Create("Ny vagt", view.panel, Sprites.Glyph("replay", Icons.Replay), (Color)Palette.Green, 2);
            view.replay.Clicked += () => view.Replay?.Invoke();
            view.gameObject.SetActive(false);
            return view;
        }

        public void Layout(Rect area)
        {
            rt.Place(area.x, area.y, area.width, area.height);
            dim.rectTransform.Place(0, 0, area.width, area.height);
            float pw = Mathf.Min(area.width - 16f, 380f), ph = area.height - 12f;
            panel.Place(Mathf.Round((area.width - pw) / 2f), 6, pw, ph);
            panelBg.rectTransform.Place(0, 0, pw, ph);
            content.Place(0, 0, pw, ph);
            replay.Place(pw - 48f, 8, 40, 36);
        }

        public void Show(ShiftTimeline timeline, int approvals, int stopsUsed)
        {
            foreach (var go in spawned)
                Destroy(go);
            spawned.Clear();
            gameObject.SetActive(true);
            rt.SetAsLastSibling();

            float pw = panel.sizeDelta.x, ph = panel.sizeDelta.y;

            // Renhed i store tal.
            var star = Add(Ui.Image("stjerne", content, Sprites.Star, (Color)Palette.Yellow));
            star.rectTransform.PlaceCenter(18, ph - 18f, 14, 14);
            var purity = PixelDigits.Create("renhed", content, 3, (Color)Palette.Green);
            spawned.Add(purity.gameObject);
            int percent = Mathf.RoundToInt(timeline.Purity.Value * 100f);
            purity.SetText(percent + "%");
            purity.RectTransform.Place(30, ph - 29f, purity.Size.x, purity.Size.y);
            purity.Color = percent >= 90 ? (Color)Palette.Green : percent >= 75 ? (Color)Palette.Amber : (Color)Palette.Red;

            // Badges: fælder fanget, godkendte gæt og brugte nødstop.
            int trapsCaught = 0;
            var mistakes = new List<SortResult>();
            foreach (var r in timeline.History)
            {
                if (r.SortedBy == SortedBy.Team && r.CaughtTrap)
                    trapsCaught++;
                if (r.SortedBy == SortedBy.Robot && r.Item.IsSortable && !r.IsCorrect)
                    mistakes.Add(r);
            }

            float bx = pw - 150f;
            Badge(Sprites.Glyph("trap", Icons.Trap), (Color)Palette.Cyan, trapsCaught, bx, ph - 20f);
            Badge(Sprites.Glyph("thumb", Icons.ThumbUp), (Color)Palette.Green, approvals, bx + 50f, ph - 20f);
            Badge(Sprites.StopButton, Color.white, stopsUsed, bx + 100f, ph - 20f);

            // Sortomatens fejl ved fyraften og de tre eksempler, der fik den til at tage fejl.
            float cardW = 66f, gap = 6f;
            int max = Mathf.Max(1, Mathf.FloorToInt((pw - 70f) / (cardW + gap)));
            if (mistakes.Count == 0)
            {
                var thumb = Add(Ui.Image("tommel", content, Sprites.Hand));
                thumb.rectTransform.PlaceCenter((pw - 50f) / 2f, ph / 2f - 14f, 42, 48);
            }

            for (int i = 0; i < Mathf.Min(max, mistakes.Count); i++)
                MistakeCard(mistakes[i], 10f + i * (cardW + gap), 8f, cardW, ph - 48f, i);

            panel.localScale = new Vector3(0.6f, 0.6f, 1f);
            Tween.Scale(panel, Vector3.one, 0.35f, Ease.OutBack);
            Sfx.Play("jingle", 0.5f, 0.9f);
        }

        void Badge(Sprite sprite, Color color, int count, float x, float y)
        {
            var icon = Add(Ui.Image("badge", content, sprite, color));
            float s = sprite.rect.height > 20 ? 18f : 14f;
            icon.rectTransform.PlaceCenter(x, y, s * sprite.rect.width / sprite.rect.height, s);
            var digits = PixelDigits.Create("antal", content, 1, (Color)Palette.Beige);
            spawned.Add(digits.gameObject);
            digits.SetText("×" + count);
            digits.RectTransform.Place(x + 12f, y - 4f, digits.Size.x, digits.Size.y);
        }

        void MistakeCard(SortResult r, float x, float y, float w, float h, int index)
        {
            var card = Ui.Rect("fejl", content);
            spawned.Add(card.gameObject);
            card.Place(x, y, w, h);
            var bg = Ui.Image("bg", card, Sprites.Inset);
            bg.rectTransform.Place(0, 0, w, h);

            var item = Ui.Image("ting", card, Sprites.Item(r.Item));
            item.rectTransform.PlaceCenter(w / 2f, h - 22f, 32, 32);
            var wrong = Ui.Image("forkert", card, Sprites.Icon(r.Category), (Color)Palette.Hot);
            wrong.rectTransform.PlaceCenter(w - 9f, h - 9f, Icons.Size, Icons.Size);
            var eq = Ui.Image("lig", card, Sprites.Glyph("equals", Icons.EqualSign), (Color)Palette.Grey);
            eq.rectTransform.PlaceCenter(w / 2f, h - 44f, 6, 6);

            var neighbors = r.Guess.Neighbors;
            for (int n = 0; n < neighbors.Count && n < 3; n++)
            {
                var ex = neighbors[n].Example;
                var frame = Ui.Image("kant", card, Sprites.Pixel, (Color)Palette.For(ex.Label));
                frame.rectTransform.Place(3 + n * 21f, 4, 20, 20);
                var thumb = Ui.Image("ligner", frame.transform, Sprites.ItemSmall(ex.Item));
                thumb.rectTransform.Place(2, 2, 16, 16);
                var team = Ui.Image("hold", frame.transform, Sprites.Pixel, (Color)Palette.Team(ex.TeamId));
                team.rectTransform.Place(15, 15, 3, 3);
            }

            card.localScale = Vector3.zero;
            Tween.Delay(0.3f + index * 0.2f, () =>
            {
                Sfx.Play("pickup", 0.5f, 0.8f + index * 0.1f);
                Tween.Scale(card, Vector3.one, 0.3f, Ease.OutBack);
            });
        }

        Image Add(Image img)
        {
            spawned.Add(img.gameObject);
            return img;
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
