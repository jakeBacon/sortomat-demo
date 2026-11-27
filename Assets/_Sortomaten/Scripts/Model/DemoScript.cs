using System.Collections.Generic;

namespace Sortomaten.Model
{
    public enum Phase
    {
        StempelInd,
        Formiddag,
        Middag,
        Fyraften,
        Slut,
    }

    public readonly struct NpcSort
    {
        public NpcSort(string itemId, Category label)
        {
            ItemId = itemId;
            Label = label;
        }

        public string ItemId { get; }
        public Category Label { get; }
    }

    public sealed class NpcTeam
    {
        public NpcTeam(int teamId, bool sloppy, IReadOnlyList<NpcSort> sorts)
        {
            TeamId = teamId;
            Sloppy = sloppy;
            Sorts = sorts;
        }

        public int TeamId { get; }

        /// <summary>Et sjusket hold sorterer bevidst forkert et sted i rækkefølgen.</summary>
        public bool Sloppy { get; }

        /// <summary>Én sortering pr. spillersortering i formiddag og middag.</summary>
        public IReadOnlyList<NpcSort> Sorts { get; }
    }

    /// <summary>
    /// Den kuraterede demo-vagt. Rækkefølgen er pædagogikken: formiddagen lærer Sortomaten,
    /// at blankt er metal, og at gult er mad. Middagen udløser fælderne.
    /// Ændringer her skal bestå TrapTests.
    /// </summary>
    public static class DemoScript
    {
        public const int PlayerTeamId = 0;

        public static readonly string[] Formiddag =
        {
            "soelvdaase", "bananskraal", "yoghurtbaeger", "noegle",
            "papkasse", "majskolbe", "plastpose", "soelvpapirkugle",
        };

        public static readonly string[] Middag =
        {
            "soelvdaase", "bananskraal", "chipspose", "yoghurtbaeger",
            "badeand", "avis", "aebleskrog", "plastpose",
        };

        /// <summary>Sortomaten sorterer alene. Bamsen er finalens gag og kommer altid sidst.</summary>
        public static readonly string[] Fyraften =
        {
            "noegle", "chipspose", "majskolbe", "badeand",
            "aebleskrog", "soelvdaase", "papkasse", "bamse",
        };

        public static readonly NpcTeam[] NpcTeams =
        {
            new NpcTeam(1, false, new[]
            {
                // Formiddag
                S("soelvdaase", Category.Metal), S("bananskraal", Category.Mad), S("yoghurtbaeger", Category.Plast), S("soelvpapirkugle", Category.Metal),
                S("majskolbe", Category.Mad), S("papkasse", Category.PapirPap), S("plastpose", Category.Plast), S("noegle", Category.Metal),
                // Middag
                S("yoghurtbaeger", Category.Plast), S("soelvdaase", Category.Metal), S("majskolbe", Category.Mad), S("plastpose", Category.Plast),
                S("noegle", Category.Metal), S("bananskraal", Category.Mad), S("papkasse", Category.PapirPap), S("soelvpapirkugle", Category.Metal),
            }),
            new NpcTeam(2, false, new[]
            {
                S("majskolbe", Category.Mad), S("soelvdaase", Category.Metal), S("plastpose", Category.Plast), S("bananskraal", Category.Mad),
                S("noegle", Category.Metal), S("yoghurtbaeger", Category.Plast), S("soelvpapirkugle", Category.Metal), S("papkasse", Category.PapirPap),
                S("soelvpapirkugle", Category.Metal), S("plastpose", Category.Plast), S("bananskraal", Category.Mad), S("soelvdaase", Category.Metal),
                S("yoghurtbaeger", Category.Plast), S("majskolbe", Category.Mad), S("noegle", Category.Metal), S("papkasse", Category.PapirPap),
            }),
            // Det sjuskede hold: sorterer avisen som plast. Sjusk fra ét hold smitter alle.
            new NpcTeam(3, true, new[]
            {
                S("yoghurtbaeger", Category.Plast), S("avis", Category.Plast), S("soelvdaase", Category.Metal), S("plastpose", Category.Plast),
                S("bananskraal", Category.Mad), S("noegle", Category.Metal), S("majskolbe", Category.Mad), S("soelvpapirkugle", Category.Metal),
                S("papkasse", Category.PapirPap), S("soelvdaase", Category.Metal), S("bananskraal", Category.Mad), S("yoghurtbaeger", Category.Plast),
                S("soelvpapirkugle", Category.Metal), S("plastpose", Category.Plast), S("majskolbe", Category.Mad), S("noegle", Category.Metal),
            }),
        };

        static NpcSort S(string itemId, Category label) => new NpcSort(itemId, label);

        public static IReadOnlyList<string> SequenceFor(Phase phase)
        {
            switch (phase)
            {
                case Phase.Formiddag: return Formiddag;
                case Phase.Middag: return Middag;
                case Phase.Fyraften: return Fyraften;
                default: return System.Array.Empty<string>();
            }
        }
    }
}
