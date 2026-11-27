namespace Sortomaten.Model
{
    /// <summary>De ti farver, kameraet kender. Grafikken bruger de tydeligste farver i paletten til dem.</summary>
    public enum SurfaceColor
    {
        Soelv,
        Hvid,
        Graa,
        Roed,
        Lyseroed,
        Gul,
        Groen,
        Blaa,
        Brun,
        Klar,
    }

    public enum Shine
    {
        Mat,
        Blank,
    }

    public enum Shape
    {
        Cylinder,
        Kugle,
        Pose,
        Aflang,
        Kasse,
        Flad,
        Figur,
        Organisk,
    }

    public enum ItemSize
    {
        Lille,
        Normal,
        Stor,
    }

    public enum Label
    {
        Ingen,
        Metal,
        Plast,
        PapirPap,
        Mad,
    }

    /// <summary>Det eneste, Sortomatens kamera kan se. Materialet er ikke med.</summary>
    public readonly struct SurfaceFeatures
    {
        public readonly SurfaceColor Color;
        public readonly Shine Shine;
        public readonly Shape Shape;
        public readonly ItemSize Size;
        public readonly bool Transparent;
        public readonly Label Label;

        public SurfaceFeatures(
            SurfaceColor color,
            Shine shine,
            Shape shape,
            ItemSize size = ItemSize.Normal,
            bool transparent = false,
            Label label = Label.Ingen)
        {
            Color = color;
            Shine = shine;
            Shape = shape;
            Size = size;
            Transparent = transparent;
            Label = label;
        }

        public override string ToString() =>
            $"{Color}/{Shine}/{Shape}/{Size}{(Transparent ? "/klar" : "")}{(Label != Label.Ingen ? "/mærkat:" + Label : "")}";
    }
}
