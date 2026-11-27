using System.Collections.Generic;
using Sortomaten.Model;
using UnityEngine;

namespace Sortomaten.Art
{
    /// <summary>
    /// Tegner genstandene i 32 × 32 px ud fra deres overfladetræk. Farve, glans og mærkat
    /// kommer fra dataene, så grafikken altid viser præcis det, Sortomaten kan se.
    /// En grafiker kan senere erstatte tegningerne uden at røre modellen.
    /// </summary>
    public static class ItemArt
    {
        public const int Size = 32;

        static readonly Dictionary<string, Vector2Int> glintPoints = new Dictionary<string, Vector2Int>();

        /// <summary>Hvor glimmeranimationen sidder på en blank ting, i sprite-pixels med (0,0) øverst til venstre.</summary>
        public static bool TryGetGlint(string itemId, out Vector2Int point) => glintPoints.TryGetValue(itemId, out point);

        public static PixelCanvas Draw(ItemDef item)
        {
            var c = new PixelCanvas(Size, Size);
            var ramp = Palette.For(item.Surface.Color);
            bool shiny = item.Surface.Shine == Shine.Blank;

            switch (item.Id)
            {
                case "soelvdaase": Can(c, ramp, shiny); break;
                case "roed_sodavandsdaase": Can(c, ramp, shiny); break;
                case "blaa_metalboette": Can(c, ramp, shiny); break;
                case "daase_i_brunt_papir": Can(c, ramp, shiny); break;
                case "noegle": Key(c, ramp, shiny); break;
                case "soelvpapirkugle": FoilBall(c, ramp, shiny); break;
                case "yoghurtbaeger": Cup(c, ramp); break;
                case "plastpose": Bag(c, ramp); break;
                case "chipspose": ChipsBag(c, ramp, shiny); break;
                case "badeand": Duck(c, ramp); break;
                case "bananskraal": BananaPeel(c, ramp); break;
                case "majskolbe": Corn(c, ramp); break;
                case "aebleskrog": AppleCore(c, ramp); break;
                case "papkasse": Box(c, ramp); break;
                case "avis": Newspaper(c, ramp); break;
                case "bamse": Teddy(c, ramp); break;
                default: Blob(c, ramp, shiny); break;
            }

            if (item.Surface.Label != Label.Ingen)
                Sticker(c, LabelPoint(item.Id), item.Surface.Label);

            c.Outline(Palette.Outline);
            return c;
        }

        static Vector2Int LabelPoint(string id)
        {
            switch (id)
            {
                case "papkasse": return new Vector2Int(11, 20);
                default: return new Vector2Int(15, 17);
            }
        }

        static void Glint(PixelCanvas c, string id, int x, int y)
        {
            // Blank betyder et fast glimt på 2 px plus en glimmeranimation.
            c.SetOnOpaque(x, y, Palette.White);
            c.SetOnOpaque(x + 1, y - 1, Palette.White);
            glintPoints[id] = new Vector2Int(x, y - 1);
        }

        static PixelMask M() => new PixelMask(Size, Size);

        // ---------- Metal ----------

        static void Can(PixelCanvas c, Ramp r, bool shiny)
        {
            var m = M().Rect(10, 8, 21, 25).Ellipse(16f, 8f, 6f, 2.4f).Ellipse(16f, 25.5f, 6f, 2.4f);
            c.ShadeCylinder(m, r, 10, 21, shiny);

            // Låg med fordybning og oplukker.
            c.Ellipse(16f, 7.6f, 5f, 1.7f, r.Light);
            c.Ellipse(16f, 7.9f, 3.6f, 1.1f, r.Mid);
            c.HLine(15, 17, 6, r.Dark);
            c.Set(17, 7, r.Dark);

            // Falsede kanter.
            for (int x = 10; x <= 21; x++)
            {
                c.SetOnOpaque(x, 11, r.Dark);
                c.SetOnOpaque(x, 23, r.Dark);
            }

            if (shiny)
                Glint(c, "soelvdaase", 12, 15);
        }

        static void Key(PixelCanvas c, Ramp r, bool shiny)
        {
            var m = M()
                .Ellipse(10f, 16f, 5.5f, 5.5f)
                .Ellipse(10f, 16f, 2.2f, 2.2f, false)
                .Rect(15, 15, 26, 17)
                .Rect(21, 18, 22, 20)
                .Rect(24, 18, 25, 21)
                .Rect(27, 15, 27, 16);
            c.Shade(m, r, shiny);
            c.HLine(16, 26, 16, r.Mid);
            if (shiny)
                Glint(c, "noegle", 7, 13);
        }

        static void FoilBall(PixelCanvas c, Ramp r, bool shiny)
        {
            var m = M()
                .Ellipse(16f, 17f, 10f, 9.5f)
                .Ellipse(8.5f, 13f, 3f, 3f)
                .Ellipse(23.5f, 22.5f, 3f, 3f)
                .Ellipse(18f, 8f, 3.5f, 2.2f);
            c.ShadeSphere(m, r, 15f, 16f, 10.5f, 10f, shiny);

            // Krøller i folien.
            foreach (var (x0, y0, x1, y1) in new[] { (8, 19, 13, 15), (13, 15, 16, 21), (16, 21, 23, 17), (19, 10, 21, 14), (11, 24, 17, 25) })
            {
                var line = M().Line(x0, y0, x1, y1, 1f);
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                        if (line[x, y])
                            c.SetOnOpaque(x, y, r.Dark);
            }

            c.SetOnOpaque(20, 19, r.Light);
            c.SetOnOpaque(21, 19, r.Light);
            c.SetOnOpaque(14, 22, r.Light);
            if (shiny)
                Glint(c, "soelvpapirkugle", 11, 12);
        }

        // ---------- Plast ----------

        static void Cup(PixelCanvas c, Ramp r)
        {
            var m = M().Poly(new Vector2(8, 9), new Vector2(25, 9), new Vector2(22, 28), new Vector2(11, 28));
            c.ShadeCylinder(m, r, 8, 24, false);
            c.Rect(7, 6, 25, 8, r.Light);
            c.HLine(7, 25, 8, r.Mid);
            c.HLine(8, 24, 6, r.Highlight);
            // Lille jordbær på bægeret.
            c.Rect(15, 16, 17, 18, Palette.Pink);
            c.Set(16, 19, Palette.Pink);
            c.HLine(15, 17, 15, Palette.Green);
        }

        static void Bag(PixelCanvas c, Ramp r)
        {
            var m = M()
                .Poly(new Vector2(7, 13), new Vector2(25, 13), new Vector2(28, 28), new Vector2(4, 28))
                .Ellipse(16f, 27.5f, 12f, 2.5f)
                .Ellipse(11f, 10f, 3.5f, 4.5f)
                .Ellipse(11f, 10f, 1.6f, 2.8f, false)
                .Ellipse(21f, 10f, 3.5f, 4.5f)
                .Ellipse(21f, 10f, 1.6f, 2.8f, false)
                .Rect(10, 13, 22, 14, true);
            c.Shade(m, r);

            foreach (var (x0, y0, x1, y1, col) in new[] { (10, 17, 13, 25, r.Dark), (19, 16, 23, 23, r.Dark), (13, 16, 15, 21, r.Light), (22, 18, 24, 25, r.Light) })
            {
                var line = M().Line(x0, y0, x1, y1, 1f);
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                        if (line[x, y])
                            c.SetOnOpaque(x, y, col);
            }
        }

        static void ChipsBag(PixelCanvas c, Ramp r, bool shiny)
        {
            var m = M().Ellipse(16f, 16.5f, 10f, 13f).Rect(7, 7, 25, 26);
            for (int x = 7; x <= 25; x++)
            {
                m[x, 4] = x % 2 == 0;
                m[x, 5] = true;
                m[x, 6] = true;
                m[x, 27] = true;
                m[x, 28] = true;
                m[x, 29] = x % 2 == 0;
            }

            c.ShadeSphere(m, r, 15f, 16f, 11f, 14f, shiny);

            // Svejste kanter med riller.
            for (int x = 7; x <= 25; x += 2)
            {
                c.SetOnOpaque(x, 5, r.Dark);
                c.SetOnOpaque(x, 6, r.Dark);
                c.SetOnOpaque(x, 27, r.Dark);
                c.SetOnOpaque(x, 28, r.Dark);
            }

            // Logo: en chip på en rød plet.
            c.Ellipse(16.5f, 17f, 5f, 4f, Palette.Red);
            c.Ellipse(16.5f, 17f, 3f, 2.2f, Palette.Yellow);
            c.Set(15, 16, Palette.Amber);
            c.Set(18, 18, Palette.Amber);
            if (shiny)
                Glint(c, "chipspose", 10, 11);
        }

        static void Duck(PixelCanvas c, Ramp r)
        {
            var body = M()
                .Ellipse(15f, 21.5f, 10.5f, 6.5f)
                .Poly(new Vector2(4, 14), new Vector2(10, 18), new Vector2(6, 21));
            c.ShadeSphere(body, r, 13f, 19f, 11f, 8f, false);

            var head = M().Ellipse(20.5f, 11f, 5.5f, 5.5f);
            c.ShadeSphere(head, r, 19f, 9.5f, 5.5f, 5.5f, false);

            // Næb, øje og vinge.
            var beak = M().Poly(new Vector2(25, 10), new Vector2(30, 11), new Vector2(29, 14), new Vector2(25, 14));
            c.Fill(beak, Palette.Orange);
            c.HLine(26, 29, 13, Palette.Clay);
            c.Rect(21, 8, 22, 9, Palette.Ink);
            c.Set(21, 8, Palette.White);

            var wing = M().Line(10, 19, 17, 22, 1f).Line(11, 22, 18, 24, 1f);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    if (wing[x, y])
                        c.SetOnOpaque(x, y, r.Dark);
        }

        // ---------- Mad ----------

        static void BananaPeel(PixelCanvas c, Ramp r)
        {
            var m = M()
                .Ellipse(16f, 12.5f, 4.5f, 4f)
                .Poly(new Vector2(13, 11), new Vector2(17, 14), new Vector2(10, 25), new Vector2(6, 28), new Vector2(4, 25))
                .Poly(new Vector2(19, 11), new Vector2(15, 14), new Vector2(22, 25), new Vector2(27, 28), new Vector2(28, 25))
                .Poly(new Vector2(14, 13), new Vector2(18, 13), new Vector2(18, 28), new Vector2(16, 30), new Vector2(14, 28));
            c.Shade(m, r);

            // Lys inderside på flapperne.
            var inner = M()
                .Poly(new Vector2(14, 14), new Vector2(15, 15), new Vector2(9, 25), new Vector2(7, 26))
                .Poly(new Vector2(18, 14), new Vector2(17, 15), new Vector2(23, 25), new Vector2(25, 26));
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    if (inner[x, y])
                        c.SetOnOpaque(x, y, r.Light);

            // Stilk og brune pletter.
            c.Rect(15, 4, 17, 8, Palette.BrownLight);
            c.VLine(17, 4, 8, Palette.BrownDark);
            c.Rect(15, 3, 17, 3, Palette.BrownDark);
            foreach (var (x, y) in new[] { (9, 21), (24, 21), (16, 24), (12, 17), (20, 18), (6, 26), (26, 26), (16, 28) })
                c.SetOnOpaque(x, y, Palette.BrownLight);
        }

        static void Corn(PixelCanvas c, Ramp r)
        {
            var cob = M().Ellipse(16f, 14.5f, 6.5f, 11.5f);
            c.ShadeSphere(cob, r, 14.5f, 12f, 7f, 12f, false);

            // Majskorn i et gitter.
            for (int y = 5; y <= 23; y += 3)
            {
                for (int x = 11; x <= 20; x += 3)
                {
                    c.SetOnOpaque(x, y, r.Light);
                    c.SetOnOpaque(x + 1, y + 1, r.Dark);
                }
            }

            // Grønne blade ved bunden.
            var leaves = M()
                .Poly(new Vector2(8, 30), new Vector2(12, 18), new Vector2(17, 30))
                .Poly(new Vector2(24, 30), new Vector2(20, 18), new Vector2(15, 30));
            c.Shade(leaves, new Ramp(Palette.Forest, Palette.GreenDark, Palette.Green, Palette.Green));
            c.Rect(15, 29, 17, 30, Palette.Forest);
        }

        static void AppleCore(PixelCanvas c, Ramp r)
        {
            var flesh = M().Poly(
                new Vector2(11, 9), new Vector2(21, 9), new Vector2(18.5f, 16), new Vector2(21, 24),
                new Vector2(11, 24), new Vector2(13.5f, 16));
            c.Shade(flesh, new Ramp(Palette.Tan, Palette.Beige, Palette.PaleYellow, Palette.White));

            var top = M().Ellipse(16f, 8f, 6.5f, 3.8f);
            c.ShadeSphere(top, r, 14f, 6.5f, 6.5f, 4f, false);
            var bottom = M().Ellipse(16f, 25.5f, 6.5f, 3.8f);
            c.ShadeSphere(bottom, r, 14f, 24f, 6.5f, 4f, false);

            // Kerner, stilk og blad.
            foreach (var (x, y) in new[] { (15, 13), (17, 15), (15, 18), (17, 20) })
            {
                c.Set(x, y, Palette.BrownDark);
                c.Set(x, y + 1, Palette.Umber);
            }

            c.Rect(16, 1, 17, 4, Palette.BrownDark);
            c.Fill(M().Poly(new Vector2(18, 3), new Vector2(23, 1), new Vector2(21, 5)), Palette.Green);
        }

        // ---------- Papir og pap ----------

        static void Box(PixelCanvas c, Ramp r)
        {
            c.Fill(M().Rect(5, 12, 22, 28), r.Mid);
            c.Fill(M().Poly(new Vector2(5, 12), new Vector2(10, 7), new Vector2(28, 7), new Vector2(23, 12)), r.Light);
            c.Fill(M().Poly(new Vector2(23, 12), new Vector2(28, 7), new Vector2(28, 24), new Vector2(23, 29)), r.Dark);

            // Tape over låget og ned ad fronten.
            c.Fill(M().Poly(new Vector2(13, 12), new Vector2(18, 7), new Vector2(21, 7), new Vector2(16, 12)), r.Highlight);
            c.Rect(13, 12, 15, 15, r.Highlight);

            // Kanter og papstruktur.
            c.HLine(5, 22, 12, r.Dark);
            foreach (var (x, y) in new[] { (7, 25), (19, 15), (20, 26), (8, 16) })
                c.Set(x, y, r.Dark);
        }

        static void Newspaper(PixelCanvas c, Ramp r)
        {
            c.Rect(4, 7, 27, 25, r.Light);
            c.VLine(27, 8, 25, r.Mid);
            c.HLine(5, 27, 25, r.Mid);
            c.VLine(16, 7, 25, r.Mid);

            // Overskrift, billede og spalter.
            c.Rect(6, 9, 25, 10, Palette.Navy);
            c.Rect(6, 12, 13, 17, r.Mid);
            c.Rect(8, 14, 10, 17, Palette.Slate);
            for (int y = 12; y <= 23; y += 2)
                c.HLine(18, 25, y, Palette.Slate);
            for (int y = 19; y <= 23; y += 2)
                c.HLine(6, 14, y, Palette.Slate);

            // Æseløre.
            c.Fill(M().Poly(new Vector2(23, 26), new Vector2(28, 21), new Vector2(28, 26)), r.Mid);
        }

        // ---------- Finalen ----------

        static void Teddy(PixelCanvas c, Ramp r)
        {
            var m = M()
                .Ellipse(16f, 11f, 7.5f, 6.5f)
                .Ellipse(9.5f, 5.5f, 3f, 3f)
                .Ellipse(22.5f, 5.5f, 3f, 3f)
                .Ellipse(16f, 23f, 7f, 6.5f)
                .Ellipse(8f, 21f, 2.5f, 3.5f)
                .Ellipse(24f, 21f, 2.5f, 3.5f)
                .Ellipse(11f, 28.5f, 3f, 2.2f)
                .Ellipse(21f, 28.5f, 3f, 2.2f);
            c.Shade(m, r);

            c.Ellipse(9.5f, 5.5f, 1.5f, 1.5f, r.Light);
            c.Ellipse(22.5f, 5.5f, 1.5f, 1.5f, r.Light);
            c.Ellipse(16f, 13.5f, 3.5f, 2.5f, r.Light);
            c.Ellipse(16f, 24f, 4f, 3.5f, r.Light);
            c.HLine(15, 17, 12, Palette.Ink);

            // Glødende øjne og en lappet søm.
            c.Rect(11, 8, 13, 9, Palette.Red);
            c.Rect(19, 8, 21, 9, Palette.Red);
            c.Set(12, 8, Palette.Hot);
            c.Set(20, 8, Palette.Hot);
            c.Line(11, 20, 14, 23, 1f, Palette.Umber);
            c.Line(14, 20, 11, 23, 1f, Palette.Umber);
        }

        static void Blob(PixelCanvas c, Ramp r, bool shiny)
        {
            var m = M().Ellipse(16f, 17f, 10f, 9f);
            c.ShadeSphere(m, r, 14f, 15f, 10f, 9f, shiny);
        }

        // ---------- Mærkater ----------

        static void Sticker(PixelCanvas c, Vector2Int at, Label label)
        {
            var category = label == Label.Metal ? Category.Metal
                : label == Label.Plast ? Category.Plast
                : label == Label.PapirPap ? Category.PapirPap
                : Category.Mad;
            var color = Palette.For(category);
            c.Ellipse(at.x + 0.5f, at.y + 0.5f, 4.5f, 4.5f, color);
            c.Ellipse(at.x + 0.5f, at.y + 0.5f, 3.4f, 3.4f, Palette.White);
            Icons.Stamp(c, category, at.x - 2, at.y - 2, color, mini: true);
        }
    }
}
