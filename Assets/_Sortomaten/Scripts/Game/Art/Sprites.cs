using System.Collections.Generic;
using Sortomaten.Model;
using UnityEngine;

namespace Sortomaten.Art
{
    /// <summary>Alle sprites i demoen, genereret i kode og gemt i en cache. 1 sprite-pixel = 1 logisk pixel.</summary>
    public static class Sprites
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, PixelCanvas> itemCanvases = new Dictionary<string, PixelCanvas>();

        static Sprite Cached(string key, System.Func<Sprite> make)
        {
            // Projektet genindlæser ikke domænet ved Play, så cachen overlever, men sprites
            // skabt i forrige Play-session er ødelagt. Unitys == null fanger dem, og de laves igen.
            if (!cache.TryGetValue(key, out var sprite) || sprite == null)
            {
                sprite = make();
                cache[key] = sprite;
            }

            return sprite;
        }

        static PixelCanvas ItemCanvas(ItemDef item)
        {
            if (!itemCanvases.TryGetValue(item.Id, out var canvas))
            {
                canvas = ItemArt.Draw(item);
                itemCanvases[item.Id] = canvas;
            }

            return canvas;
        }

        public static Sprite Item(ItemDef item) => Cached("item." + item.Id, () => ItemCanvas(item).ToSprite(item.Id));

        public static Sprite ItemSmall(ItemDef item) => Cached("item16." + item.Id, () => ItemCanvas(item).Downsample(2).ToSprite(item.Id + "_16"));

        public static Sprite ItemTiny(ItemDef item) => Cached("item8." + item.Id, () => ItemCanvas(item).Downsample(4).ToSprite(item.Id + "_8"));

        public static Sprite Icon(Category category) => Cached("icon." + category, () =>
        {
            var c = new PixelCanvas(Icons.Size, Icons.Size);
            Icons.Stamp(c, category, 0, 0, Palette.White);
            return c.ToSprite("icon_" + category);
        });

        public static Sprite Glyph(string name, string[] rows) => Cached("glyph." + name, () =>
        {
            var c = new PixelCanvas(rows[0].Length, rows.Length);
            c.Map(0, 0, Palette.White, rows);
            return c.ToSprite("glyph_" + name);
        });

        // ---------- Grundformer ----------

        public static Sprite Pixel => Cached("pixel", () =>
        {
            var c = new PixelCanvas(4, 4);
            c.Rect(0, 0, 3, 3, Palette.White);
            return c.ToSprite("pixel", null, new Vector4(1, 1, 1, 1));
        });

        public static Sprite Circle(int diameter) => Cached("circle." + diameter, () =>
        {
            var c = new PixelCanvas(diameter, diameter);
            c.Ellipse(diameter / 2f, diameter / 2f, diameter / 2f, diameter / 2f, Palette.White);
            return c.ToSprite("circle_" + diameter);
        });

        public static Sprite Ring(int diameter, float thickness) => Cached("ring." + diameter + "." + thickness, () =>
        {
            var m = new PixelMask(diameter, diameter)
                .Ellipse(diameter / 2f, diameter / 2f, diameter / 2f, diameter / 2f)
                .Ellipse(diameter / 2f, diameter / 2f, diameter / 2f - thickness, diameter / 2f - thickness, false);
            var c = new PixelCanvas(diameter, diameter);
            c.Fill(m, Palette.White);
            return c.ToSprite("ring_" + diameter);
        });

        /// <summary>Metalpanel med fas og nitter, 9-slice.</summary>
        public static Sprite Panel => Cached("panel", () =>
        {
            var c = new PixelCanvas(12, 12);
            c.Rect(0, 0, 11, 11, Palette.Ink);
            c.Rect(1, 1, 10, 10, Palette.Navy);
            c.HLine(1, 10, 1, Palette.Slate);
            c.VLine(1, 1, 10, Palette.Slate);
            c.HLine(1, 10, 10, Palette.NavyDark);
            c.VLine(10, 1, 10, Palette.NavyDark);
            c.Set(3, 3, Palette.Grey);
            c.Set(8, 3, Palette.Grey);
            c.Set(3, 8, Palette.Grey);
            c.Set(8, 8, Palette.Grey);
            return c.ToSprite("panel", null, new Vector4(5, 5, 5, 5));
        });

        /// <summary>Indfældet mørk skærm, 9-slice.</summary>
        public static Sprite Inset => Cached("inset", () =>
        {
            var c = new PixelCanvas(8, 8);
            c.Rect(0, 0, 7, 7, Palette.Ink);
            c.Rect(1, 1, 6, 6, Palette.NavyDark);
            c.HLine(1, 6, 6, Palette.Navy);
            c.VLine(6, 1, 6, Palette.Navy);
            return c.ToSprite("inset", null, new Vector4(3, 3, 3, 3));
        });

        /// <summary>Hvid taleboble, 9-slice.</summary>
        public static Sprite Bubble => Cached("bubble", () =>
        {
            var c = new PixelCanvas(10, 10);
            c.Rect(1, 0, 8, 9, Palette.Ink);
            c.Rect(0, 1, 9, 8, Palette.Ink);
            c.Rect(1, 1, 8, 8, Palette.White);
            c.HLine(2, 8, 8, Palette.Silver);
            return c.ToSprite("bubble", null, new Vector4(4, 4, 4, 4));
        });

        public static Sprite BubbleTail => Cached("bubbletail", () =>
        {
            var c = new PixelCanvas(8, 6);
            c.Map(0, 0, ch => ch == '#' ? Palette.Ink : ch == 'w' ? Palette.White : (Color32?)null,
                "#wwwww#.",
                ".#wwww#.",
                "..#www#.",
                "...#ww#.",
                "....#w#.",
                ".....##.");
            return c.ToSprite("bubbletail", new Vector2(0.5f, 1f));
        });

        // ---------- Bånd og skakte ----------

        public static Texture2D BeltTexture => beltTexture != null ? beltTexture : (beltTexture = MakeBelt());
        static Texture2D beltTexture;

        static Texture2D MakeBelt()
        {
            var c = new PixelCanvas(16, 12);
            c.Rect(0, 0, 15, 11, Palette.NavyDark);
            c.Rect(0, 2, 15, 9, Palette.Slate);
            for (int x = 0; x < 16; x += 8)
            {
                for (int i = 0; i < 4; i++)
                {
                    c.Set(x + i + 2, 3 + i, Palette.Navy);
                    c.Set(x + i + 3, 3 + i, Palette.Navy);
                    c.Set(x + i + 2, 4 + i, Palette.Grey);
                }
            }

            c.HLine(0, 15, 1, Palette.Grey);
            c.HLine(0, 15, 10, Palette.Ink);
            var tex = c.ToTexture("belt");
            tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }

        public static Sprite ChuteHole => Cached("chutehole", () =>
        {
            var c = new PixelCanvas(12, 12);
            c.Rect(0, 0, 11, 11, Palette.Ink);
            c.Rect(1, 1, 10, 10, Palette.Ink);
            c.HLine(1, 10, 1, Palette.NavyDark);
            c.HLine(1, 10, 2, Palette.NavyDark);
            return c.ToSprite("chutehole", null, new Vector4(4, 4, 4, 4));
        });

        /// <summary>Skaktens kant. Tones med kategoriens farve.</summary>
        public static Sprite ChuteLip => Cached("chutelip", () =>
        {
            var c = new PixelCanvas(12, 8);
            c.Rect(0, 0, 11, 7, Palette.Ink);
            c.Rect(1, 1, 10, 6, Palette.Silver);
            c.HLine(1, 10, 1, Palette.White);
            c.HLine(1, 10, 6, Palette.Grey);
            return c.ToSprite("chutelip", null, new Vector4(3, 3, 3, 3));
        });

        // ---------- Sortomaten ----------

        public static Sprite RobotHead => Cached("robothead", () =>
        {
            var c = new PixelCanvas(64, 52);
            var casing = new PixelMask(64, 52).Rect(3, 1, 60, 50).Rect(1, 3, 62, 48)
                .Ellipse(3.5f, 3.5f, 3f, 3f).Ellipse(60.5f, 3.5f, 3f, 3f).Ellipse(3.5f, 48.5f, 3f, 3f).Ellipse(60.5f, 48.5f, 3f, 3f);
            c.Shade(casing, new Ramp(Palette.Grey, Palette.Silver, Palette.White, Palette.White));

            // Skærmkant og glas.
            c.Rect(6, 5, 57, 40, Palette.Navy);
            c.Rect(7, 6, 56, 39, Palette.Ink);
            c.Rect(8, 7, 55, 38, Palette.Teal);
            for (int y = 8; y <= 38; y += 2)
                c.HLine(8, 55, y, Palette.Hex(0x16343a));
            c.HLine(9, 20, 8, Palette.Forest);
            c.VLine(9, 8, 14, Palette.Forest);

            // Orange stribe, LED og drejeknapper.
            c.Rect(3, 43, 60, 44, Palette.Orange);
            c.Rect(8, 46, 10, 48, Palette.Hot);
            c.Ellipse(50f, 47f, 2.5f, 2.5f, Palette.Slate);
            c.Ellipse(57f, 47f, 2.5f, 2.5f, Palette.Slate);
            c.Set(49, 46, Palette.Silver);
            c.Set(56, 46, Palette.Silver);
            for (int x = 16; x <= 40; x += 3)
                c.VLine(x, 46, 48, Palette.Grey);
            c.Outline(Palette.Ink);
            return c.ToSprite("robothead", new Vector2(0.5f, 0f));
        });

        public static Sprite RobotBody => Cached("robotbody", () =>
        {
            var c = new PixelCanvas(60, 40);
            var body = new PixelMask(60, 40).Rect(4, 4, 55, 39).Rect(2, 8, 57, 39).Ellipse(6f, 8f, 5f, 5f).Ellipse(53f, 8f, 5f, 5f);
            c.Shade(body, new Ramp(Palette.Grey, Palette.Silver, Palette.White, Palette.White));
            c.Rect(24, 0, 35, 4, Palette.Slate);

            // Brystpanel med logo: en orange cirkel med et selvsikkert flueben.
            c.Rect(14, 10, 45, 34, Palette.Navy);
            c.Rect(15, 11, 44, 33, Palette.NavyDark);
            c.Ellipse(30f, 21f, 8f, 8f, Palette.Orange);
            c.Ellipse(30f, 21f, 6.5f, 6.5f, Palette.Amber);
            c.Map(25, 17, Palette.White,
                "........##",
                ".......##.",
                "#.....##..",
                "##...##...",
                ".##.##....",
                "..###.....",
                "...#......");
            for (int i = 0; i < 4; i++)
                c.Rect(17 + i * 7, 30, 20 + i * 7, 31, i == 0 ? Palette.Green : Palette.Slate);
            c.Outline(Palette.Ink);
            return c.ToSprite("robotbody", new Vector2(0.5f, 1f));
        });

        public static Sprite Antenna => Cached("antenna", () =>
        {
            var c = new PixelCanvas(8, 12);
            c.Rect(3, 4, 4, 11, Palette.Slate);
            c.Ellipse(4f, 3f, 3f, 3f, Palette.White);
            c.Outline(Palette.Ink);
            return c.ToSprite("antenna", new Vector2(0.5f, 0f));
        });

        public static Sprite EyeOpen => Cached("eyeopen", () =>
        {
            var c = new PixelCanvas(8, 10);
            c.Map(0, 0, ch => ch == '#' ? Palette.Cyan : ch == 'w' ? Palette.White : (Color32?)null,
                ".######.",
                "##ww####",
                "##ww####",
                "########",
                "########",
                "########",
                "########",
                "########",
                "########",
                ".######.");
            return c.ToSprite("eyeopen");
        });

        /// <summary>Halvt lukket, selvglad.</summary>
        public static Sprite EyeSmug => Cached("eyesmug", () =>
        {
            var c = new PixelCanvas(8, 10);
            c.Map(0, 0, ch => ch == '#' ? Palette.Cyan : ch == 'w' ? Palette.White : (Color32?)null,
                "........",
                "........",
                "........",
                "........",
                "########",
                "#ww#####",
                "########",
                "########",
                "########",
                ".######.");
            return c.ToSprite("eyesmug");
        });

        public static Sprite Brow => Cached("brow", () =>
        {
            var c = new PixelCanvas(9, 2);
            c.Rect(0, 0, 8, 1, Palette.Cyan);
            return c.ToSprite("brow");
        });

        public static Sprite MouthSmirk => Cached("mouthsmirk", () =>
        {
            var c = new PixelCanvas(16, 4);
            c.Map(0, 0, Palette.Cyan,
                "..............##",
                ".............##.",
                "##.........###..",
                ".##########.....");
            return c.ToSprite("mouthsmirk");
        });

        public static Sprite MouthGrin => Cached("mouthgrin", () =>
        {
            var c = new PixelCanvas(18, 6);
            c.Map(0, 0, ch => ch == '#' ? Palette.Cyan : ch == 'w' ? Palette.White : (Color32?)null,
                "##..............##",
                "###############.##",
                ".#wwwwwwwwwwwww#..",
                "..#############...",
                "...###########....",
                "..................");
            return c.ToSprite("mouthgrin");
        });

        public static Sprite MouthO => Cached("moutho", () =>
        {
            var c = new PixelCanvas(6, 6);
            c.Map(0, 0, Palette.Cyan, ".####.", "##..##", "#....#", "#....#", "##..##", ".####.");
            return c.ToSprite("moutho");
        });

        /// <summary>»Deal with it«: falder ned over øjnene, når Sortomaten er skråsikker.</summary>
        public static Sprite Sunglasses => Cached("sunglasses", () =>
        {
            var c = new PixelCanvas(36, 8);
            c.Map(0, 0, ch => ch == '#' ? Palette.Ink : ch == 'w' ? Palette.White : (Color32?)null,
                "####################################",
                "####################################",
                "..##w###########....##w###########..",
                "..###w##########....###w##########..",
                "..##############....##############..",
                "...############......############...",
                "....##########........##########....",
                "....................................");
            return c.ToSprite("sunglasses");
        });

        public static Sprite LoadDot => Cached("loaddot", () =>
        {
            var c = new PixelCanvas(4, 4);
            c.Rect(0, 0, 3, 3, Palette.Cyan);
            return c.ToSprite("loaddot");
        });

        public static Sprite Hand => Cached("hand", () =>
        {
            var c = new PixelCanvas(14, 16);
            c.Map(0, 0, ch => ch == '#' ? Palette.Silver : ch == 'd' ? Palette.Grey : (Color32?)null,
                ".....##.......",
                "....###.......",
                "....###.......",
                "...####.......",
                "...####.......",
                "##########....",
                "##dd#######...",
                "##.########...",
                "##dd#######...",
                "##.#######....",
                "##dd#######...",
                "##.#######....",
                "##dd######....",
                "##.#####......",
                "..............",
                "..............");
            c.Outline(Palette.Ink);
            return c.ToSprite("hand");
        });

        // ---------- Instrumenter ----------

        /// <summary>Halvcirkulær viser. Yderst til højre er den røde zone: sikker er ikke det samme som rigtig.</summary>
        public static Sprite GaugeFace(bool redZone) => Cached("gauge." + redZone, () =>
        {
            const int w = 56, h = 32;
            var c = new PixelCanvas(w, h);
            float cx = w / 2f, cy = h - 2f;
            var outer = new PixelMask(w, h).Ellipse(cx, cy, 27f, 29f).Rect(0, h - 2, w - 1, h - 1, false);
            c.Fill(outer, Palette.Ink);
            var face = new PixelMask(w, h).Ellipse(cx, cy, 25.5f, 27.5f).Rect(0, h - 2, w - 1, h - 1, false);
            c.Fill(face, Palette.Beige);

            // Farvet bue.
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x + 0.5f - cx, dy = cy - (y + 0.5f);
                    float r = Mathf.Sqrt(dx * dx / (25.5f * 25.5f) + dy * dy / (27.5f * 27.5f));
                    if (dy < 0 || r > 0.96f || r < 0.78f)
                        continue;
                    float t = 1f - Mathf.Atan2(dy, dx) / Mathf.PI;
                    Color32 col = !redZone ? (t < 0.5f ? Palette.Silver : Palette.Grey)
                        : t < 0.5f ? Palette.Silver : t < 0.8f ? Palette.Amber : Palette.Red;
                    c.Set(x, y, col);
                }
            }

            // Streger for hver tiendedel.
            for (int i = 0; i <= 10; i++)
            {
                float a = Mathf.PI * (1f - i / 10f);
                float len = i % 5 == 0 ? 0.62f : 0.7f;
                for (float r = len; r <= 0.78f; r += 0.02f)
                    c.Set(Mathf.RoundToInt(cx + Mathf.Cos(a) * 25.5f * r - 0.5f), Mathf.RoundToInt(cy - Mathf.Sin(a) * 27.5f * r - 0.5f), Palette.Ink);
            }

            c.Rect(0, h - 2, w - 1, h - 1, Palette.Ink);
            c.Ellipse(cx, cy, 3f, 3f, Palette.Ink);
            return c.ToSprite(redZone ? "gauge_red" : "gauge", new Vector2(0.5f, 0f));
        });

        public static Sprite Needle => Cached("needle", () =>
        {
            var c = new PixelCanvas(3, 24);
            c.Rect(0, 4, 2, 23, Palette.Ink);
            c.Rect(1, 0, 1, 23, Palette.Ink);
            c.Rect(1, 2, 1, 8, Palette.Red);
            return c.ToSprite("needle", new Vector2(0.5f, 0f));
        });

        /// <summary>Metaldetektorens stav: håndtag nederst, spole øverst.</summary>
        public static Sprite Wand => Cached("wand", () =>
        {
            var c = new PixelCanvas(26, 60);
            var coil = new PixelMask(26, 60).Ellipse(13f, 9f, 12f, 8f).Ellipse(13f, 9f, 8f, 4.5f, false);
            c.Shade(coil, new Ramp(Palette.Slate, Palette.Grey, Palette.Silver, Palette.White));
            c.Rect(12, 16, 14, 40, Palette.Grey);
            c.VLine(12, 16, 40, Palette.Silver);
            c.Rect(10, 38, 16, 44, Palette.Amber);
            c.HLine(10, 16, 38, Palette.Yellow);
            c.Rect(11, 44, 15, 58, Palette.NavyDark);
            for (int y = 46; y <= 56; y += 2)
                c.HLine(11, 15, y, Palette.Navy);
            c.Outline(Palette.Ink);
            return c.ToSprite("wand", new Vector2(0.5f, 1f - 9f / 60f));
        });

        public static Sprite Knob => Cached("knob", () =>
        {
            var c = new PixelCanvas(34, 34);
            var ridges = new PixelMask(34, 34).Ellipse(17f, 17f, 16f, 16f);
            c.Fill(ridges, Palette.Slate);
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI * 2f / 16f;
                c.Set(Mathf.RoundToInt(17 + Mathf.Cos(a) * 15f - 0.5f), Mathf.RoundToInt(17 + Mathf.Sin(a) * 15f - 0.5f), Palette.Navy);
            }

            var top = new PixelMask(34, 34).Ellipse(17f, 17f, 12.5f, 12.5f);
            c.ShadeSphere(top, new Ramp(Palette.Slate, Palette.Grey, Palette.Silver, Palette.White), 15f, 15f, 13f, 13f, false);
            c.Outline(Palette.Ink);
            return c.ToSprite("knob");
        });

        public static Sprite LeverBase => Cached("leverbase", () =>
        {
            var c = new PixelCanvas(26, 56);
            c.Rect(0, 0, 25, 55, Palette.Ink);
            c.Rect(1, 1, 24, 54, Palette.Slate);
            c.HLine(1, 24, 1, Palette.Grey);
            c.Rect(11, 4, 14, 40, Palette.Ink);
            c.Rect(3, 44, 22, 53, Palette.Forest);
            c.Map(7, 43, Palette.Green,
                "...##.......",
                "...##.......",
                "..###.......",
                "#######.....",
                "#.######....",
                "#.#####.....",
                "#.######....",
                "#.#####.....",
                "#.####......",
                "............",
                "............");
            return c.ToSprite("leverbase", new Vector2(0.5f, 0f));
        });

        public static Sprite LeverKnob => Cached("leverknob", () =>
        {
            var c = new PixelCanvas(18, 18);
            var m = new PixelMask(18, 18).Ellipse(9f, 9f, 8f, 8f);
            c.ShadeSphere(m, new Ramp(Palette.Forest, Palette.GreenDark, Palette.Green, Palette.White), 7.5f, 7.5f, 8f, 8f, true);
            c.Outline(Palette.Ink);
            return c.ToSprite("leverknob");
        });

        public static Sprite StopButton => Cached("stopbutton", () =>
        {
            var c = new PixelCanvas(30, 30);
            c.Rect(0, 0, 29, 29, Palette.Ink);
            for (int y = 1; y < 29; y++)
                for (int x = 1; x < 29; x++)
                    c.Set(x, y, ((x + y) / 4) % 2 == 0 ? Palette.Amber : Palette.Ink);
            var m = new PixelMask(30, 30).Ellipse(15f, 15f, 11f, 11f);
            c.Fill(m, Palette.Ink);
            var top = new PixelMask(30, 30).Ellipse(15f, 14f, 9.5f, 9.5f);
            c.ShadeSphere(top, new Ramp(Palette.RedDark, Palette.Red, Palette.Pink, Palette.White), 13f, 12f, 9.5f, 9.5f, true);
            return c.ToSprite("stopbutton");
        });

        /// <summary>Sortomatens kamera over båndet. Det ser kun overfladen.</summary>
        public static Sprite Camera => Cached("camera", () =>
        {
            var c = new PixelCanvas(28, 18);
            var body = new PixelMask(28, 18).Rect(2, 2, 25, 11);
            c.Shade(body, new Ramp(Palette.Grey, Palette.Silver, Palette.White, Palette.White));
            c.Rect(4, 4, 8, 6, Palette.Orange);
            c.Rect(10, 11, 17, 15, Palette.Slate);
            c.Ellipse(14f, 15f, 4f, 2.5f, Palette.Ink);
            c.Ellipse(14f, 15f, 2.5f, 1.5f, Palette.Cyan);
            c.Set(13, 15, Palette.White);
            c.Outline(Palette.Ink);
            return c.ToSprite("camera", new Vector2(0.5f, 0f));
        });

        /// <summary>Kameraets synsfelt: en svag kegle ned mod tingen. Tones og strækkes, hvor den bruges.</summary>
        public static Sprite Cone => Cached("cone", () =>
        {
            const int w = 33, h = 24;
            var c = new PixelCanvas(w, h);
            for (int y = 0; y < h; y++)
            {
                float half = 1.5f + (w / 2f - 1.5f) * (y / (float)(h - 1));
                for (int x = 0; x < w; x++)
                {
                    if (Mathf.Abs(x + 0.5f - w / 2f) <= half)
                        c.Set(x, y, new Color32(255, 255, 255, (byte)(((x + y) & 1) == 0 ? 255 : 120)));
                }
            }

            return c.ToSprite("cone", new Vector2(0.5f, 1f));
        });

        // ---------- Partikler ----------

        public static Sprite Puff => Cached("puff", () =>
        {
            var c = new PixelCanvas(10, 10);
            c.Ellipse(5f, 5f, 4.6f, 4.6f, Palette.White);
            c.Set(2, 2, Palette.Clear);
            c.Set(7, 2, Palette.Clear);
            c.Set(2, 7, Palette.Clear);
            c.Set(7, 7, Palette.Clear);
            return c.ToSprite("puff");
        });

        public static Sprite Spark => Cached("spark", () =>
        {
            var c = new PixelCanvas(3, 3);
            c.Map(0, 0, Palette.White, ".#.", "###", ".#.");
            return c.ToSprite("spark");
        });

        public static Sprite Star => Cached("star", () =>
        {
            var c = new PixelCanvas(7, 7);
            c.Map(0, 0, Palette.White, "...#...", "...#...", "..###..", "#######", "..###..", "...#...", "...#...");
            return c.ToSprite("star");
        });

        // ---------- Tid og fase ----------

        public static Sprite Sun => Cached("sun", () =>
        {
            var c = new PixelCanvas(14, 14);
            c.Map(0, 0, ch => ch == '#' ? Palette.Yellow : ch == 'o' ? Palette.Amber : (Color32?)null,
                "......#.......",
                "..#...#...#...",
                "...#.....#....",
                ".....ooo......",
                "....o###o.....",
                "...o#####o....",
                "##.o#####o.##.",
                "...o#####o....",
                "....o###o.....",
                ".....ooo......",
                "...#.....#....",
                "..#...#...#...",
                "......#.......",
                "..............");
            return c.ToSprite("sun");
        });

        public static Sprite Moon => Cached("moon", () =>
        {
            var c = new PixelCanvas(14, 14);
            var m = new PixelMask(14, 14).Ellipse(7f, 7f, 6f, 6f).Ellipse(10f, 5.5f, 5f, 5f, false);
            c.Fill(m, Palette.Silver);
            c.Outline(Palette.Ink);
            return c.ToSprite("moon");
        });

        // ---------- Stempelur til titelskærmen ----------

        public static Sprite TimeCard => Cached("timecard", () =>
        {
            var c = new PixelCanvas(30, 40);
            c.Rect(0, 0, 29, 39, Palette.Ink);
            c.Rect(1, 1, 28, 38, Palette.Beige);
            c.Rect(1, 1, 28, 6, Palette.Orange);
            for (int y = 10; y <= 34; y += 4)
            {
                c.HLine(3, 26, y, Palette.Tan);
                c.VLine(14, y - 3, y, Palette.Tan);
            }

            c.Rect(16, 11, 25, 13, Palette.Red);
            return c.ToSprite("timecard", new Vector2(0.5f, 0f));
        });

        public static Sprite PunchClock => Cached("punchclock", () =>
        {
            var c = new PixelCanvas(56, 48);
            var body = new PixelMask(56, 48).Rect(2, 2, 53, 47);
            c.Shade(body, new Ramp(Palette.BrownDark, Palette.BrownLight, Palette.Tan, Palette.Beige));
            c.Ellipse(28f, 18f, 13f, 13f, Palette.Ink);
            c.Ellipse(28f, 18f, 11.5f, 11.5f, Palette.Beige);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                c.Set(Mathf.RoundToInt(28 + Mathf.Cos(a) * 9.5f - 0.5f), Mathf.RoundToInt(18 + Mathf.Sin(a) * 9.5f - 0.5f), Palette.Ink);
            }

            c.Line(28, 18, 28, 11, 1.2f, Palette.Ink);
            c.Line(28, 18, 33, 18, 1.2f, Palette.Ink);
            c.Rect(12, 37, 43, 40, Palette.Ink);
            c.Rect(13, 38, 42, 39, Palette.Umber);
            c.Outline(Palette.Ink);
            return c.ToSprite("punchclock", new Vector2(0.5f, 0f));
        });

        // ---------- Cifre ----------

        static readonly Dictionary<char, string[]> digitRows = new Dictionary<char, string[]>
        {
            ['0'] = new[] { ".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###." },
            ['1'] = new[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." },
            ['2'] = new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####" },
            ['3'] = new[] { "#####", "...#.", "..#..", "...#.", "....#", "#...#", ".###." },
            ['4'] = new[] { "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#." },
            ['5'] = new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." },
            ['6'] = new[] { "..##.", ".#...", "#....", "####.", "#...#", "#...#", ".###." },
            ['7'] = new[] { "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..." },
            ['8'] = new[] { ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###." },
            ['9'] = new[] { ".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##.." },
            ['%'] = new[] { "##..#", "##..#", "...#.", "..#..", ".#...", "#..##", "#..##" },
            ['×'] = new[] { ".....", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "....." },
            ['?'] = new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#.." },
            ['!'] = new[] { "..#..", "..#..", "..#..", "..#..", "..#..", ".....", "..#.." },
            [' '] = new[] { ".....", ".....", ".....", ".....", ".....", ".....", "....." },
        };

        public static Sprite Digit(char ch) => Cached("digit." + ch, () =>
        {
            if (!digitRows.TryGetValue(ch, out var rows))
                rows = digitRows['?'];
            var c = new PixelCanvas(5, 7);
            c.Map(0, 0, Palette.White, rows);
            return c.ToSprite("digit_" + ch, new Vector2(0f, 0f));
        });
    }
}
