namespace Sortomaten.Model
{
    /// <summary>De fire skakte i demoen. Værdierne matcher de første fire i <see cref="Material"/>.</summary>
    public enum Category
    {
        Metal = 0,
        Plast = 1,
        PapirPap = 2,
        Mad = 3,
    }

    /// <summary>Det sande materiale, som instrumenterne måler. Bamsen passer ikke i nogen skakt.</summary>
    public enum Material
    {
        Metal = 0,
        Plast = 1,
        PapirPap = 2,
        Mad = 3,
        Forbandet = 4,
    }

    public static class Categories
    {
        public const int Count = 4;

        public static readonly Category[] All = { Category.Metal, Category.Plast, Category.PapirPap, Category.Mad };

        public static bool Matches(this Material material, Category category) => (int)material == (int)category;

        public static bool TryGetCategory(this Material material, out Category category)
        {
            if (material == Material.Forbandet)
            {
                category = default;
                return false;
            }

            category = (Category)(int)material;
            return true;
        }
    }
}
