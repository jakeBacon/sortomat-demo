using Sortomaten.Model;
using UnityEngine;

namespace Sortomaten.Art
{
    /// <summary>Fire toner til én overfladefarve: mørk, mellem, lys og glimt.</summary>
    public readonly struct Ramp
    {
        public readonly Color32 Dark;
        public readonly Color32 Mid;
        public readonly Color32 Light;
        public readonly Color32 Highlight;

        public Ramp(Color32 dark, Color32 mid, Color32 light, Color32 highlight)
        {
            Dark = dark;
            Mid = mid;
            Light = light;
            Highlight = highlight;
        }
    }

    /// <summary>Endesga 32 fra Lospec, som stilguiden foreslår.</summary>
    public static class Palette
    {
        public static readonly Color32 Rust = Hex(0xbe4a2f);
        public static readonly Color32 Clay = Hex(0xd77643);
        public static readonly Color32 Beige = Hex(0xead4aa);
        public static readonly Color32 Tan = Hex(0xe4a672);
        public static readonly Color32 BrownLight = Hex(0xb86f50);
        public static readonly Color32 BrownDark = Hex(0x733e39);
        public static readonly Color32 Umber = Hex(0x3e2731);
        public static readonly Color32 RedDark = Hex(0xa22633);
        public static readonly Color32 Red = Hex(0xe43b44);
        public static readonly Color32 Orange = Hex(0xf77622);
        public static readonly Color32 Amber = Hex(0xfeae34);
        public static readonly Color32 Yellow = Hex(0xfee761);
        public static readonly Color32 Green = Hex(0x63c74d);
        public static readonly Color32 GreenDark = Hex(0x3e8948);
        public static readonly Color32 Forest = Hex(0x265c42);
        public static readonly Color32 Teal = Hex(0x193c3e);
        public static readonly Color32 BlueDark = Hex(0x124e89);
        public static readonly Color32 Blue = Hex(0x0099db);
        public static readonly Color32 Cyan = Hex(0x2ce8f5);
        public static readonly Color32 White = Hex(0xffffff);
        public static readonly Color32 Silver = Hex(0xc0cbdc);
        public static readonly Color32 Grey = Hex(0x8b9bb4);
        public static readonly Color32 Slate = Hex(0x5a6988);
        public static readonly Color32 Navy = Hex(0x3a4466);
        public static readonly Color32 NavyDark = Hex(0x262b44);
        public static readonly Color32 Ink = Hex(0x181425);
        public static readonly Color32 Hot = Hex(0xff0044);
        public static readonly Color32 Purple = Hex(0x68386c);
        public static readonly Color32 Magenta = Hex(0xb55088);
        public static readonly Color32 Pink = Hex(0xf6757a);
        public static readonly Color32 Skin = Hex(0xe8b796);
        public static readonly Color32 SkinDark = Hex(0xc28569);

        public static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        public static readonly Color32 Outline = Ink;
        public static readonly Color32 PaleYellow = Hex(0xfff6b8);

        public static Color32 Hex(int rgb) =>
            new Color32((byte)((rgb >> 16) & 0xff), (byte)((rgb >> 8) & 0xff), (byte)(rgb & 0xff), 255);

        public static Color32 WithAlpha(Color32 c, byte a) => new Color32(c.r, c.g, c.b, a);

        /// <summary>De ti farver, modellen kender, som tydelige ramper.</summary>
        public static Ramp For(SurfaceColor color)
        {
            switch (color)
            {
                case SurfaceColor.Soelv: return new Ramp(Slate, Grey, Silver, White);
                case SurfaceColor.Hvid: return new Ramp(Grey, Silver, White, White);
                case SurfaceColor.Graa: return new Ramp(Slate, Grey, Silver, Silver);
                case SurfaceColor.Roed: return new Ramp(RedDark, Red, Pink, White);
                case SurfaceColor.Lyseroed: return new Ramp(Magenta, Pink, Skin, White);
                case SurfaceColor.Gul: return new Ramp(Amber, Yellow, PaleYellow, White);
                case SurfaceColor.Groen: return new Ramp(Forest, GreenDark, Green, White);
                case SurfaceColor.Blaa: return new Ramp(BlueDark, Blue, Cyan, White);
                case SurfaceColor.Brun: return new Ramp(BrownDark, BrownLight, Tan, Beige);
                case SurfaceColor.Klar: return new Ramp(Grey, Silver, White, White);
                default: return new Ramp(Slate, Grey, Silver, White);
            }
        }

        /// <summary>Skaktenes farver. Altid sammen med et ikon af hensyn til farveblinde.</summary>
        public static Color32 For(Category category)
        {
            switch (category)
            {
                case Category.Metal: return Grey;
                case Category.Plast: return Magenta;
                case Category.PapirPap: return Blue;
                case Category.Mad: return GreenDark;
                default: return Grey;
            }
        }

        public static Color32 DarkFor(Category category)
        {
            switch (category)
            {
                case Category.Metal: return Slate;
                case Category.Plast: return Purple;
                case Category.PapirPap: return BlueDark;
                case Category.Mad: return Forest;
                default: return Slate;
            }
        }

        /// <summary>Holdfarver på hukommelsesvæggen. Holdet selv er orange.</summary>
        public static Color32 Team(int teamId)
        {
            switch (teamId)
            {
                case 0: return Orange;
                case 1: return Yellow;
                case 2: return Cyan;
                case 3: return Pink;
                default: return White;
            }
        }
    }
}
