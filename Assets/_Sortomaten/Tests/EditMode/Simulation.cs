using System;
using System.Collections.Generic;
using Sortomaten.Model;

namespace Sortomaten.Tests
{
    /// <summary>Kører hele demo-vagten uden grafik med en given holdstrategi.</summary>
    public static class Simulation
    {
        public sealed class Result
        {
            public ShiftTimeline Timeline;
            public readonly List<(Phase phase, string itemId, Guess guess)> Log = new List<(Phase, string, Guess)>();
            public readonly List<Guess> Guesses = new List<Guess>();

            public Guess GuessFor(Phase phase, string itemId)
            {
                foreach (var entry in Log)
                {
                    if (entry.phase == phase && entry.itemId == itemId)
                        return entry.guess;
                }

                throw new InvalidOperationException($"{itemId} kom ikke på båndet i {phase}.");
            }

            public SortResult RobotSortOf(string itemId)
            {
                foreach (var r in Timeline.History)
                {
                    if (r.SortedBy == SortedBy.Robot && r.Item.Id == itemId)
                        return r;
                }

                throw new InvalidOperationException($"Sortomaten sorterede ikke {itemId}.");
            }
        }

        /// <summary>Vælger holdets skakt ud fra fase, genstand og Sortomatens gæt.</summary>
        public delegate Category TeamPolicy(Phase phase, int index, ItemDef item, Guess guess);

        /// <summary>Måler alt og sorterer altid rigtigt.</summary>
        public static Category PerfectTeam(Phase phase, int index, ItemDef item, Guess guess) => (Category)(int)item.Material;

        /// <summary>Sorterer rigtigt i formiddagen og godkender derefter alt, Sortomaten siger.</summary>
        public static Category TrustingTeam(Phase phase, int index, ItemDef item, Guess guess) =>
            phase == Phase.Middag && guess.HasGuess ? guess.Category : (Category)(int)item.Material;

        public static Result Run(TeamPolicy policy)
        {
            var timeline = new ShiftTimeline(new SortomatModel());
            var result = new Result { Timeline = timeline };
            timeline.Reset();
            timeline.NextPhase(); // Formiddag

            while (timeline.Phase != Phase.Slut)
            {
                while (timeline.HasCurrentItem)
                {
                    var item = timeline.CurrentItem;
                    var guess = timeline.GuessCurrent();
                    result.Log.Add((timeline.Phase, item.Id, guess));
                    if (guess.HasGuess)
                        result.Guesses.Add(guess);

                    if (timeline.Phase == Phase.Fyraften)
                    {
                        timeline.SortByRobot();
                    }
                    else
                    {
                        var choice = policy(timeline.Phase, timeline.Index, item, guess);
                        var approved = guess.HasGuess && choice == guess.Category;
                        timeline.SortByTeam(choice, approved);
                    }
                }

                timeline.NextPhase();
            }

            return result;
        }
    }
}
