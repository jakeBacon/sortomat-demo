namespace Sortomaten.Model
{
    /// <summary>En genstand på båndet: hvad kameraet ser, og hvad den i virkeligheden er lavet af.</summary>
    public sealed class ItemDef
    {
        public ItemDef(string id, string name, Material material, SurfaceFeatures surface)
        {
            Id = id;
            Name = name;
            Material = material;
            Surface = surface;
        }

        public string Id { get; }

        /// <summary>Dansk navn. Bruges kun i debug og lærerlaget, aldrig i spilfladen.</summary>
        public string Name { get; }

        public Material Material { get; }

        public SurfaceFeatures Surface { get; }

        public bool IsSortable => Material != Material.Forbandet;

        /// <summary>Metaldetektoren reagerer på alt metal, også aluminium.</summary>
        public bool IsMetal => Material == Material.Metal;

        /// <summary>Snuseren reagerer kun på mad.</summary>
        public bool Smells => Material == Material.Mad;

        public bool IsCorrect(Category category) => Material.Matches(category);

        public override string ToString() => $"{Name} ({Material}, {Surface})";
    }
}
