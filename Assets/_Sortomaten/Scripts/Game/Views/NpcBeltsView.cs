using System.Collections.Generic;
using Sortomaten.Art;
using Sortomaten.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Sortomaten.Views
{
    /// <summary>De andre hold i klassen. I demoen spiller de selv og træner den samme Sortomat.</summary>
    public sealed class NpcBeltsView : MonoBehaviour
    {
        sealed class Lane
        {
            public NpcTeam Team;
            public RectTransform Root;
            public Image Flag, Back;
            public RawImage Belt;
            public Image Item;
            public Image[] Chutes = new Image[Categories.Count];
            public int Step;
            public float Scroll;
            public float ItemX;
            public Coroutine Anim;
        }

        RectTransform rt;
        readonly List<Lane> lanes = new List<Lane>();
        bool running;

        public static NpcBeltsView Create(RectTransform parent)
        {
            var rt = Ui.Rect("NPC-hold", parent);
            var view = rt.gameObject.AddComponent<NpcBeltsView>();
            view.rt = rt;
            foreach (var team in DemoScript.NpcTeams)
            {
                var lane = new Lane { Team = team, Root = Ui.Rect("Hold" + team.TeamId, rt) };
                lane.Back = Ui.Image("bg", lane.Root, Sprites.Inset);
                lane.Belt = Ui.Raw("bånd", lane.Root, Sprites.BeltTexture);
                lane.Flag = Ui.Image("flag", lane.Root, Sprites.Pixel, (Color)Palette.Team(team.TeamId));
                for (int i = 0; i < Categories.Count; i++)
                    lane.Chutes[i] = Ui.Image("skakt" + i, lane.Root, Sprites.Pixel, (Color)Palette.For((Category)i));
                lane.Item = Ui.Image("ting", lane.Root, null);
                view.lanes.Add(lane);
            }

            return view;
        }

        public void Layout(float x, float y, float w, float h)
        {
            rt.Place(x, y, w, h);
            float laneH = Mathf.Floor((h - 4f) / lanes.Count);
            for (int i = 0; i < lanes.Count; i++)
            {
                var l = lanes[i];
                float ly = h - (i + 1) * laneH;
                l.Root.Place(0, ly, w, laneH - 2f);
                l.Back.rectTransform.Place(0, 0, w, laneH - 2f);
                l.Flag.rectTransform.Place(4, laneH - 12f, 6, 8);
                l.Belt.rectTransform.Place(12, 4, w - 52f, 12);
                for (int c = 0; c < Categories.Count; c++)
                    l.Chutes[c].rectTransform.Place(w - 38f + c * 9f, 4, 7, 7);
                l.Item.rectTransform.sizeDelta = new Vector2(16, 16);
                PlaceItem(l);
            }
        }

        void PlaceItem(Lane l) => l.Item.rectTransform.Place(Mathf.Round(l.ItemX), 13, 16, 16);

        public void ResetView()
        {
            running = false;
            foreach (var l in lanes)
            {
                l.Step = 0;
                l.ItemX = 12f;
                ShowNext(l);
            }
        }

        public void SetRunning(bool value) => running = value;

        void ShowNext(Lane l)
        {
            if (l.Step < l.Team.Sorts.Count)
            {
                l.Item.enabled = true;
                l.Item.sprite = Sprites.ItemSmall(ItemCatalog.Get(l.Team.Sorts[l.Step].ItemId));
            }
            else
            {
                l.Item.enabled = false;
            }

            l.ItemX = 12f;
            l.Item.rectTransform.localScale = Vector3.one;
            PlaceItem(l);
        }

        /// <summary>Et NPC-hold har sorteret: tingen hopper i den valgte skakt, og den næste kommer.</summary>
        public void OnNpcSorted(int teamId, Category label)
        {
            var l = lanes.Find(x => x.Team.TeamId == teamId);
            if (l == null)
                return;

            var chute = l.Chutes[(int)label];
            var to = chute.rectTransform.anchoredPosition + new Vector2(-4f, 2f);
            float delay = Random.Range(0.1f, 0.9f);
            l.Step++;
            Tween.Delay(delay, () =>
            {
                var from = l.Item.rectTransform.anchoredPosition;
                Tween.Run(0.25f, t =>
                {
                    var p = Vector2.LerpUnclamped(from, to, t);
                    p.y += Mathf.Sin(t * Mathf.PI) * 8f;
                    l.Item.rectTransform.anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));
                    float s = Mathf.Lerp(1f, 0.4f, t);
                    l.Item.rectTransform.localScale = new Vector3(s, s, 1f);
                }, () =>
                {
                    Tween.Squash(chute.transform, 0.5f, 0.2f);
                    ShowNext(l);
                }, Ease.InQuad);
            });
        }

        void Update()
        {
            if (!running)
                return;

            foreach (var l in lanes)
            {
                l.Scroll += Time.deltaTime * 1.5f;
                l.Belt.uvRect = new Rect(-l.Scroll, 0, l.Belt.rectTransform.sizeDelta.x / 16f, 1);
                float maxX = rt.sizeDelta.x - 62f;
                if (l.ItemX < maxX)
                {
                    l.ItemX = Mathf.Min(maxX, l.ItemX + Time.deltaTime * 22f);
                    PlaceItem(l);
                }
            }
        }
    }
}
