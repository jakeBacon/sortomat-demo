using System;
using System.Collections.Generic;

namespace Sortomaten.Model
{
    /// <summary>
    /// Alle genstande fra udviklingsplanen. Demoen bruger 12 af dem plus bamsen.
    /// Overfladen er kuratereret: i formiddagen er alt metal blankt, og alt gult er mad.
    /// </summary>
    public static class ItemCatalog
    {
        static readonly Dictionary<string, ItemDef> items = new Dictionary<string, ItemDef>();

        static ItemCatalog()
        {
            // Metal
            Add("soelvdaase", "Sølvdåse", Material.Metal, new SurfaceFeatures(SurfaceColor.Soelv, Shine.Blank, Shape.Cylinder));
            Add("roed_sodavandsdaase", "Rød sodavandsdåse", Material.Metal, new SurfaceFeatures(SurfaceColor.Roed, Shine.Blank, Shape.Cylinder));
            Add("noegle", "Nøgle", Material.Metal, new SurfaceFeatures(SurfaceColor.Soelv, Shine.Blank, Shape.Aflang, ItemSize.Lille));
            Add("soelvpapirkugle", "Sølvpapirkugle", Material.Metal, new SurfaceFeatures(SurfaceColor.Soelv, Shine.Blank, Shape.Kugle));
            Add("blaa_metalboette", "Blåmalet metalbøtte", Material.Metal, new SurfaceFeatures(SurfaceColor.Blaa, Shine.Mat, Shape.Cylinder));
            Add("daase_i_brunt_papir", "Dåse i brunt papir", Material.Metal, new SurfaceFeatures(SurfaceColor.Brun, Shine.Mat, Shape.Cylinder, label: Label.PapirPap));

            // Plast
            Add("yoghurtbaeger", "Yoghurtbæger", Material.Plast, new SurfaceFeatures(SurfaceColor.Hvid, Shine.Mat, Shape.Cylinder));
            Add("shampooflaske", "Shampooflaske", Material.Plast, new SurfaceFeatures(SurfaceColor.Groen, Shine.Mat, Shape.Cylinder));
            Add("plastpose", "Plastpose", Material.Plast, new SurfaceFeatures(SurfaceColor.Blaa, Shine.Mat, Shape.Pose));
            Add("tandboerste", "Tandbørste", Material.Plast, new SurfaceFeatures(SurfaceColor.Roed, Shine.Mat, Shape.Aflang, ItemSize.Lille));
            Add("klar_plastboette", "Klar plastbøtte", Material.Plast, new SurfaceFeatures(SurfaceColor.Klar, Shine.Mat, Shape.Cylinder, transparent: true, label: Label.Plast));
            Add("chipspose", "Chipspose", Material.Plast, new SurfaceFeatures(SurfaceColor.Soelv, Shine.Blank, Shape.Pose));
            Add("legetoejsrobot", "Legetøjsrobot", Material.Plast, new SurfaceFeatures(SurfaceColor.Soelv, Shine.Blank, Shape.Figur));
            Add("badeand", "Badeand", Material.Plast, new SurfaceFeatures(SurfaceColor.Gul, Shine.Mat, Shape.Figur));

            // Papir og pap
            Add("papkasse", "Papkasse", Material.PapirPap, new SurfaceFeatures(SurfaceColor.Brun, Shine.Mat, Shape.Kasse, label: Label.PapirPap));
            Add("toiletrulle", "Toiletrulle", Material.PapirPap, new SurfaceFeatures(SurfaceColor.Brun, Shine.Mat, Shape.Cylinder));
            Add("avis", "Avis", Material.PapirPap, new SurfaceFeatures(SurfaceColor.Graa, Shine.Mat, Shape.Flad));
            Add("boernetegning", "Børnetegning", Material.PapirPap, new SurfaceFeatures(SurfaceColor.Hvid, Shine.Mat, Shape.Flad));
            Add("kaerlighedsbrev", "Kærlighedsbrev", Material.PapirPap, new SurfaceFeatures(SurfaceColor.Lyseroed, Shine.Mat, Shape.Flad));

            // Madaffald
            Add("bananskraal", "Bananskræl", Material.Mad, new SurfaceFeatures(SurfaceColor.Gul, Shine.Mat, Shape.Organisk));
            Add("majskolbe", "Majskolbe", Material.Mad, new SurfaceFeatures(SurfaceColor.Gul, Shine.Mat, Shape.Organisk));
            Add("aebleskrog", "Æbleskrog", Material.Mad, new SurfaceFeatures(SurfaceColor.Roed, Shine.Mat, Shape.Organisk));
            Add("fiskeben", "Fiskeben", Material.Mad, new SurfaceFeatures(SurfaceColor.Hvid, Shine.Mat, Shape.Organisk));
            Add("gammel_sandwich", "Gammel sandwich", Material.Mad, new SurfaceFeatures(SurfaceColor.Brun, Shine.Mat, Shape.Organisk));

            // Finalens gag: kan ikke sorteres, men Sortomaten gætter alligevel.
            Add("bamse", "Forbandet bamse", Material.Forbandet, new SurfaceFeatures(SurfaceColor.Brun, Shine.Mat, Shape.Figur));
        }

        static void Add(string id, string name, Material material, SurfaceFeatures surface) =>
            items.Add(id, new ItemDef(id, name, material, surface));

        public static IEnumerable<ItemDef> All => items.Values;

        public static ItemDef Get(string id)
        {
            if (items.TryGetValue(id, out var item))
                return item;
            throw new ArgumentException($"Ukendt genstand: {id}", nameof(id));
        }
    }
}
