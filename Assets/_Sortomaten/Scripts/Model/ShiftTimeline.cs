using System;
using System.Collections.Generic;

namespace Sortomaten.Model
{
    public enum SortedBy
    {
        Team,
        Npc,
        Robot,
    }

    public readonly struct SortResult
    {
        public SortResult(ItemDef item, Category category, SortedBy sortedBy, int teamId, Guess guess, bool approvedGuess)
        {
            Item = item;
            Category = category;
            SortedBy = sortedBy;
            TeamId = teamId;
            Guess = guess;
            ApprovedGuess = approvedGuess;
        }

        public ItemDef Item { get; }
        public Category Category { get; }
        public SortedBy SortedBy { get; }
        public int TeamId { get; }

        /// <summary>Sortomatens gæt i det øjeblik, tingen blev sorteret. Kan være <see cref="Model.Guess.None"/>.</summary>
        public Guess Guess { get; }

        /// <summary>Holdet trak i det grønne håndtag.</summary>
        public bool ApprovedGuess { get; }

        public bool IsCorrect => Item.IsCorrect(Category);

        /// <summary>Sortomaten gættede forkert, og holdet sorterede rigtigt alligevel.</summary>
        public bool CaughtTrap => Guess != null && Guess.HasGuess && !Item.IsCorrect(Guess.Category) && IsCorrect;
    }

    /// <summary>Én renhedsmåler for hele anlægget. Ingen individuel rangliste.</summary>
    public sealed class PurityMeter
    {
        public int Sorted { get; private set; }
        public int Correct { get; private set; }

        /// <summary>Andel rigtigt sorteret, 0–1. Starter på 1, så måleren ikke viser 0 % ved vagtstart.</summary>
        public float Value => Sorted == 0 ? 1f : (float)Correct / Sorted;

        public void Register(bool correct)
        {
            Sorted++;
            if (correct)
                Correct++;
        }

        public void Reset()
        {
            Sorted = 0;
            Correct = 0;
        }
    }

    /// <summary>
    /// Vagtens tilstand uden grafik og tid: hvilken genstand er på båndet, hvad Sortomaten gætter,
    /// og hvad der sker, når nogen sorterer. NPC-holdene sorterer én ting, hver gang holdet gør,
    /// så fælderne udløses ens, uanset hvor hurtigt holdet spiller.
    /// </summary>
    public sealed class ShiftTimeline
    {
        readonly List<SortResult> history = new List<SortResult>();
        int npcStep;

        public ShiftTimeline(SortomatModel model)
        {
            Model = model ?? throw new ArgumentNullException(nameof(model));
        }

        public SortomatModel Model { get; }

        public PurityMeter Purity { get; } = new PurityMeter();

        public Phase Phase { get; private set; } = Phase.StempelInd;

        public int Index { get; private set; }

        public IReadOnlyList<string> Sequence => DemoScript.SequenceFor(Phase);

        public IReadOnlyList<SortResult> History => history;

        public bool HasCurrentItem => Index < Sequence.Count;

        public ItemDef CurrentItem => HasCurrentItem ? ItemCatalog.Get(Sequence[Index]) : null;

        public bool PhaseComplete => Phase != Phase.StempelInd && Phase != Phase.Slut && !HasCurrentItem;

        /// <summary>I formiddagen kigger Sortomaten kun med og gætter ikke.</summary>
        public bool RobotGuesses => Phase == Phase.Middag || Phase == Phase.Fyraften;

        public event Action<Phase> PhaseChanged;

        public event Action<SortResult> Sorted;

        public void Reset()
        {
            Model.Clear();
            Purity.Reset();
            history.Clear();
            npcStep = 0;
            Index = 0;
            SetPhase(Phase.StempelInd);
        }

        public void NextPhase()
        {
            if (Phase == Phase.Slut)
                return;

            Index = 0;
            SetPhase(Phase + 1);
        }

        /// <summary>Hopper direkte til en fase. Kun til operatørgenveje: NPC-trin og hukommelse springes ikke over.</summary>
        public void JumpTo(Phase phase)
        {
            Index = 0;
            SetPhase(phase);
        }

        public Guess GuessCurrent() =>
            HasCurrentItem && RobotGuesses ? Model.Guess(CurrentItem) : Guess.None;

        /// <summary>Holdet sorterer tingen på båndet. Valget bliver et eksempel, også når det er forkert.</summary>
        public SortResult SortByTeam(Category category, bool approvedGuess = false)
        {
            if (Phase != Phase.Formiddag && Phase != Phase.Middag && Phase != Phase.Fyraften)
                throw new InvalidOperationException($"Holdet kan ikke sortere i fasen {Phase}.");
            if (!HasCurrentItem)
                throw new InvalidOperationException("Der er ingen ting på båndet.");

            var item = CurrentItem;
            var guess = GuessCurrent();
            var result = new SortResult(item, category, SortedBy.Team, DemoScript.PlayerTeamId, guess, approvedGuess);
            Register(result);

            // Bamsen kan ikke sorteres og skal ikke lære Sortomaten noget.
            if (item.IsSortable && Phase != Phase.Fyraften)
            {
                Model.Learn(item, category, DemoScript.PlayerTeamId);
                StepNpcTeams();
            }

            Index++;
            return result;
        }

        /// <summary>Fyraften: Sortomaten sorterer selv med sit eget gæt. Den lærer ikke af sig selv.</summary>
        public SortResult SortByRobot()
        {
            if (Phase != Phase.Fyraften)
                throw new InvalidOperationException("Sortomaten sorterer kun alene ved fyraften.");
            if (!HasCurrentItem)
                throw new InvalidOperationException("Der er ingen ting på båndet.");

            var item = CurrentItem;
            var guess = GuessCurrent();
            var category = guess.HasGuess ? guess.Category : Category.Metal;
            var result = new SortResult(item, category, SortedBy.Robot, -1, guess, false);
            Register(result);
            Index++;
            return result;
        }

        void StepNpcTeams()
        {
            foreach (var team in DemoScript.NpcTeams)
            {
                if (npcStep >= team.Sorts.Count)
                    continue;

                var sort = team.Sorts[npcStep];
                var item = ItemCatalog.Get(sort.ItemId);
                Model.Learn(item, sort.Label, team.TeamId);
                Register(new SortResult(item, sort.Label, SortedBy.Npc, team.TeamId, Guess.None, false));
            }

            npcStep++;
        }

        void Register(SortResult result)
        {
            // Bamsen tæller ikke i renhedsmåleren; den er et gag.
            if (result.Item.IsSortable)
                Purity.Register(result.IsCorrect);
            history.Add(result);
            Sorted?.Invoke(result);
        }

        void SetPhase(Phase phase)
        {
            Phase = phase;
            PhaseChanged?.Invoke(phase);
        }
    }
}
