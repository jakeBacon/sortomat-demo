using System;
using UnityEngine;

namespace Sortomaten.Art
{
    /// <summary>En form uden farve. Koordinater har (0,0) øverst til venstre.</summary>
    public sealed class PixelMask
    {
        public readonly int Width;
        public readonly int Height;
        readonly bool[] bits;

        public PixelMask(int width, int height)
        {
            Width = width;
            Height = height;
            bits = new bool[width * height];
        }

        public bool this[int x, int y]
        {
            get => x >= 0 && y >= 0 && x < Width && y < Height && bits[y * Width + x];
            set
            {
                if (x >= 0 && y >= 0 && x < Width && y < Height)
                    bits[y * Width + x] = value;
            }
        }

        public PixelMask Rect(int x0, int y0, int x1, int y1, bool on = true)
        {
            for (int y = Math.Max(0, y0); y <= Math.Min(Height - 1, y1); y++)
                for (int x = Math.Max(0, x0); x <= Math.Min(Width - 1, x1); x++)
                    this[x, y] = on;
            return this;
        }

        public PixelMask Ellipse(float cx, float cy, float rx, float ry, bool on = true)
        {
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    float dx = (x + 0.5f - cx) / rx;
                    float dy = (y + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy <= 1f)
                        this[x, y] = on;
                }
            }

            return this;
        }

        public PixelMask Poly(bool on, params Vector2[] pts)
        {
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (Inside(pts, x + 0.5f, y + 0.5f))
                        this[x, y] = on;
                }
            }

            return this;
        }

        public PixelMask Poly(params Vector2[] pts) => Poly(true, pts);

        public PixelMask Line(float x0, float y0, float x1, float y1, float thickness, bool on = true)
        {
            var a = new Vector2(x0, y0);
            var b = new Vector2(x1, y1);
            float r = thickness * 0.5f;
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    if (DistanceToSegment(p, a, b) <= r)
                        this[x, y] = on;
                }
            }

            return this;
        }

        static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        static bool Inside(Vector2[] pts, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
            {
                if ((pts[i].y > y) != (pts[j].y > y) &&
                    x < (pts[j].x - pts[i].x) * (y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x)
                    inside = !inside;
            }

            return inside;
        }
    }

    /// <summary>Et lille lærred til pixelart. Koordinater har (0,0) øverst til venstre.</summary>
    public sealed class PixelCanvas
    {
        public readonly int Width;
        public readonly int Height;
        readonly Color32[] px;

        public PixelCanvas(int width, int height)
        {
            Width = width;
            Height = height;
            px = new Color32[width * height];
        }

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        public Color32 Get(int x, int y) => InBounds(x, y) ? px[y * Width + x] : Palette.Clear;

        public bool IsOpaque(int x, int y) => InBounds(x, y) && px[y * Width + x].a > 0;

        public void Set(int x, int y, Color32 c)
        {
            if (InBounds(x, y))
                px[y * Width + x] = c;
        }

        /// <summary>Tegner kun, hvor der allerede er tegnet. Godt til detaljer inden for en form.</summary>
        public void SetOnOpaque(int x, int y, Color32 c)
        {
            if (IsOpaque(x, y))
                px[y * Width + x] = c;
        }

        public void Rect(int x0, int y0, int x1, int y1, Color32 c)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    Set(x, y, c);
        }

        public void HLine(int x0, int x1, int y, Color32 c)
        {
            for (int x = x0; x <= x1; x++)
                Set(x, y, c);
        }

        public void VLine(int x, int y0, int y1, Color32 c)
        {
            for (int y = y0; y <= y1; y++)
                Set(x, y, c);
        }

        public void Fill(PixelMask mask, Color32 c)
        {
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (mask[x, y])
                        Set(x, y, c);
        }

        public void Ellipse(float cx, float cy, float rx, float ry, Color32 c) =>
            Fill(new PixelMask(Width, Height).Ellipse(cx, cy, rx, ry), c);

        public void Line(float x0, float y0, float x1, float y1, float thickness, Color32 c) =>
            Fill(new PixelMask(Width, Height).Line(x0, y0, x1, y1, thickness), c);

        /// <summary>
        /// Fylder en form med en rampe og et fast lys fra øverst til venstre:
        /// lys kant mod lyset, mørk kant væk fra det og mellemtone indeni.
        /// </summary>
        public void Shade(PixelMask mask, Ramp ramp, bool shiny = false)
        {
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (!mask[x, y])
                        continue;

                    Color32 c;
                    if (!mask[x + 1, y] || !mask[x, y + 1])
                        c = ramp.Dark;
                    else if (!mask[x + 2, y + 1] || !mask[x + 1, y + 2])
                        c = shiny ? ramp.Dark : ramp.Mid;
                    else if (!mask[x - 1, y] || !mask[x, y - 1])
                        c = ramp.Light;
                    else if (shiny && (!mask[x - 2, y] || !mask[x, y - 2]))
                        c = ramp.Highlight;
                    else
                        c = ramp.Mid;
                    Set(x, y, c);
                }
            }
        }

        /// <summary>Lodret cylinder: lys til venstre, mørk til højre. Blanke ting får en hård glanskant.</summary>
        public void ShadeCylinder(PixelMask mask, Ramp ramp, int x0, int x1, bool shiny)
        {
            float span = Math.Max(1, x1 - x0);
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (!mask[x, y])
                        continue;

                    float t = (x - x0) / span;
                    Color32 c;
                    if (shiny && t > 0.16f && t < 0.3f) c = ramp.Highlight;
                    else if (t < 0.34f) c = ramp.Light;
                    else if (t < 0.72f) c = ramp.Mid;
                    else c = ramp.Dark;
                    Set(x, y, c);
                }
            }
        }

        /// <summary>Kugle eller ellipse belyst fra øverst til venstre.</summary>
        public void ShadeSphere(PixelMask mask, Ramp ramp, float cx, float cy, float rx, float ry, bool shiny)
        {
            var light = new Vector3(-0.55f, -0.6f, 0.58f).normalized;
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (!mask[x, y])
                        continue;

                    float nx = Mathf.Clamp((x + 0.5f - cx) / rx, -1f, 1f);
                    float ny = Mathf.Clamp((y + 0.5f - cy) / ry, -1f, 1f);
                    float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - nx * nx - ny * ny));
                    float l = Vector3.Dot(new Vector3(nx, ny, nz), light);
                    Color32 c;
                    if (shiny && l > 0.93f) c = ramp.Highlight;
                    else if (l > 0.6f) c = ramp.Light;
                    else if (l > 0.15f) c = ramp.Mid;
                    else c = ramp.Dark;
                    Set(x, y, c);
                }
            }
        }

        /// <summary>Mørk kontur rundt om alt tegnet, så tingen står klart på båndet.</summary>
        public void Outline(Color32 c)
        {
            var copy = (Color32[])px.Clone();
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (copy[y * Width + x].a > 0)
                        continue;

                    bool near =
                        (x > 0 && copy[y * Width + x - 1].a > 0) ||
                        (x < Width - 1 && copy[y * Width + x + 1].a > 0) ||
                        (y > 0 && copy[(y - 1) * Width + x].a > 0) ||
                        (y < Height - 1 && copy[(y + 1) * Width + x].a > 0);
                    if (near)
                        px[y * Width + x] = c;
                }
            }
        }

        /// <summary>Stempler et tegn-kort. Tegn, som paletten ikke kender, er gennemsigtige.</summary>
        public void Map(int ox, int oy, Func<char, Color32?> palette, params string[] rows)
        {
            for (int y = 0; y < rows.Length; y++)
            {
                var row = rows[y];
                for (int x = 0; x < row.Length; x++)
                {
                    var c = palette(row[x]);
                    if (c.HasValue)
                        Set(ox + x, oy + y, c.Value);
                }
            }
        }

        public void Map(int ox, int oy, Color32 color, params string[] rows) =>
            Map(ox, oy, ch => ch == '#' ? color : (Color32?)null, rows);

        /// <summary>Et halvt gennemsigtigt ternmønster for gennemsigtige ting.</summary>
        public void Dither(PixelMask mask)
        {
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (mask[x, y] && ((x + y) & 1) == 0)
                        Set(x, y, Palette.Clear);
        }

        public Texture2D ToTexture(string name = "pixels")
        {
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var flipped = new Color32[px.Length];
            for (int y = 0; y < Height; y++)
                Array.Copy(px, y * Width, flipped, (Height - 1 - y) * Width, Width);
            tex.SetPixels32(flipped);
            tex.Apply(false, false);
            return tex;
        }

        public Sprite ToSprite(string name, Vector2? pivot = null, Vector4 border = default)
        {
            var tex = ToTexture(name);
            var sprite = Sprite.Create(tex, new Rect(0, 0, Width, Height), pivot ?? new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            sprite.name = name;
            return sprite;
        }

        /// <summary>Mindre udgave til hukommelsesvæggen: den hyppigste farve i hver blok.</summary>
        public PixelCanvas Downsample(int factor)
        {
            var result = new PixelCanvas(Width / factor, Height / factor);
            var counts = new System.Collections.Generic.Dictionary<int, int>();
            for (int by = 0; by < result.Height; by++)
            {
                for (int bx = 0; bx < result.Width; bx++)
                {
                    counts.Clear();
                    int opaque = 0;
                    for (int y = 0; y < factor; y++)
                    {
                        for (int x = 0; x < factor; x++)
                        {
                            var c = Get(bx * factor + x, by * factor + y);
                            if (c.a == 0)
                                continue;
                            opaque++;
                            int key = (c.r << 16) | (c.g << 8) | c.b;
                            counts.TryGetValue(key, out var n);
                            counts[key] = n + 1;
                        }
                    }

                    if (opaque * 2 < factor * factor)
                        continue;

                    int best = 0, bestN = -1;
                    foreach (var kv in counts)
                    {
                        if (kv.Value > bestN && kv.Key != ((Palette.Outline.r << 16) | (Palette.Outline.g << 8) | Palette.Outline.b))
                        {
                            best = kv.Key;
                            bestN = kv.Value;
                        }
                    }

                    if (bestN < 0)
                        result.Set(bx, by, Palette.Outline);
                    else
                        result.Set(bx, by, new Color32((byte)(best >> 16), (byte)(best >> 8), (byte)best, 255));
                }
            }

            return result;
        }
    }
}
