using System.Collections.Generic;
using Sortomaten.Art;
using Sortomaten.Audio;
using Sortomaten.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Sortomaten.Views
{
    /// <summary>
    /// Hukommelsesvæggen: alle eksempler som små billeder, kant i skaktens farve og en prik i holdets.
    /// Forkerte eksempler ser normale ud, for Sortomaten ved det jo ikke. Ved fyraften afslører de sig.
    /// </summary>
    public sealed class MemoryWallView : MonoBehaviour
    {
        /// <summary>Holdets 16 sorteringer plus tre NPC-hold à 16. Væggen skal kunne vise dem alle.</summary>
        const int Capacity = 66;

        int Cell = 10;

        sealed class Tile
        {
            public Example Example;
            public RectTransform Root;
            public Image Border, Sprite, Team;
        }

        RectTransform rt, grid;
        Image bg;
        readonly List<Tile> tiles = new List<Tile>();
        int columns = 12;
        bool revealing;

        public static MemoryWallView Create(RectTransform parent)
        {
            var rt = Ui.Rect("Hukommelsesvæg", parent);
            var view = rt.gameObject.AddComponent<MemoryWallView>();
            view.rt = rt;
            view.bg = Ui.Image("bg", rt, Sprites.Inset);
            view.grid = Ui.Rect("gitter", rt);
            return view;
        }

        public void Layout(float x, float y, float w, float h)
        {
            rt.Place(x, y, w, h);
            bg.rectTransform.Place(0, 0, w, h);

            // Største cellestørrelse, hvor hele vagtens eksempler kan være.
            foreach (int c in new[] { 10, 9, 8, 7, 6 })
            {
                Cell = c;
                int cols = Mathf.Max(4, Mathf.FloorToInt((w - 6f) / c));
                int rows = Mathf.FloorToInt((h - 6f) / c);
                if (cols * rows >= Capacity)
                    break;
            }

            columns = Mathf.Max(4, Mathf.FloorToInt((w - 6f) / Cell));
            float gridW = columns * Cell;
            grid.Place(Mathf.Round((w - gridW) / 2f), 3, gridW, h - 6);
            for (int i = 0; i < tiles.Count; i++)
                PlaceTile(tiles[i], i);
        }

        void PlaceTile(Tile tile, int index)
        {
            int col = index % columns, row = index / columns;
            float top = grid.sizeDelta.y;
            int sprite = Mathf.Min(8, Cell - 1);
            tile.Root.Place(col * Cell, top - (row + 1) * Cell, Cell, Cell);
            tile.Border.rectTransform.Place(0, 0, Cell - 1, Cell - 1);
            tile.Sprite.rectTransform.Place(0, 0, sprite, sprite);
            tile.Team.rectTransform.Place(Cell - 3, Cell - 3, 2, 2);
        }

        public void Add(Example example)
        {
            var tile = new Tile { Example = example, Root = Ui.Rect("eksempel", grid) };
            tile.Border = Ui.Image("kant", tile.Root, Sprites.Pixel, (Color)Palette.DarkFor(example.Label));
            tile.Sprite = Ui.Image("ting", tile.Root, Sprites.ItemTiny(example.Item));
            tile.Team = Ui.Image("hold", tile.Root, Sprites.Pixel, (Color)Palette.Team(example.TeamId));
            tiles.Add(tile);
            PlaceTile(tile, tiles.Count - 1);

            tile.Root.localScale = Vector3.zero;
            Tween.Scale(tile.Root, Vector3.one, 0.25f, Ease.OutBack);
            if (example.TeamId == DemoScript.PlayerTeamId)
                Tween.Squash(tile.Root, 0.4f, 0.3f);
        }

        public void Clear()
        {
            foreach (var t in tiles)
                Destroy(t.Root.gameObject);
            tiles.Clear();
            revealing = false;
        }

        /// <summary>Fyraften: de forkerte eksempler glitcher og afslører sig.</summary>
        public void Reveal()
        {
            revealing = true;
            Sfx.Play("glitch", 0.5f, 0.8f);
        }

        void Update()
        {
            if (!revealing)
                return;

            foreach (var t in tiles)
            {
                if (!t.Example.IsWrong)
                {
                    t.Root.localScale = Vector3.one;
                    t.Sprite.color = new Color(1, 1, 1, 0.35f);
                    continue;
                }

                bool on = Mathf.Repeat(Time.time * 4f + t.Example.Sequence * 0.13f, 1f) < 0.6f;
                t.Border.color = on ? (Color)Palette.Hot : (Color)Palette.Yellow;
                t.Sprite.color = Color.white;
                float s = 1f + Mathf.Sin(Time.time * 10f + t.Example.Sequence) * 0.15f;
                t.Root.localScale = new Vector3(s, s, 1f);
                t.Root.SetAsLastSibling();
            }
        }
    }
}
