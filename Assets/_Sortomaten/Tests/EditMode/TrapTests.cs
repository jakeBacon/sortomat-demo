using NUnit.Framework;
using Sortomaten.Model;

namespace Sortomaten.Tests
{
    /// <summary>
    /// Testet pædagogik: de planlagte aha-øjeblikke skal ske hver gang.
    /// Fejler en af disse, er læringen tunet væk.
    /// </summary>
    public class TrapTests
    {
        [Test]
        public void Formiddag_RobotOnlyWatches()
        {
            var run = Simulation.Run(Simulation.PerfectTeam);
            foreach (var id in DemoScript.Formiddag)
                Assert.IsFalse(run.GuessFor(Phase.Formiddag, id).HasGuess, $"Sortomaten må ikke gætte på {id} i formiddagen.");
        }

        [Test]
        public void BlanktErMetal_ChipsposeGuessedAsMetal_AtLeast90Percent()
        {
            var guess = Simulation.Run(Simulation.PerfectTeam).GuessFor(Phase.Middag, "chipspose");
            Assert.AreEqual(Category.Metal, guess.Category);
            Assert.GreaterOrEqual(guess.Confidence, 0.9f);
        }

        [Test]
        public void GultErMad_BadeandGuessedAsMad_AtLeast70Percent()
        {
            var guess = Simulation.Run(Simulation.PerfectTeam).GuessFor(Phase.Middag, "badeand");
            Assert.AreEqual(Category.Mad, guess.Category);
            Assert.GreaterOrEqual(guess.Confidence, 0.7f);
        }

        [Test]
        public void SjuskSmitter_AvisGuessedAsPlast_BecauseOfSloppyTeam()
        {
            var guess = Simulation.Run(Simulation.PerfectTeam).GuessFor(Phase.Middag, "avis");
            Assert.AreEqual(Category.Plast, guess.Category);
            Assert.GreaterOrEqual(guess.Confidence, 0.7f);

            var nearest = guess.Neighbors[0].Example;
            Assert.AreEqual("avis", nearest.Item.Id, "Ligner-billedet skal vise det sjuskede holds avis.");
            Assert.AreNotEqual(DemoScript.PlayerTeamId, nearest.TeamId);
            Assert.IsTrue(nearest.IsWrong);
        }

        [Test]
        public void Middag_TrustBuildersAreRight()
        {
            var run = Simulation.Run(Simulation.PerfectTeam);
            foreach (var id in new[] { "soelvdaase", "bananskraal", "yoghurtbaeger", "aebleskrog", "plastpose" })
            {
                var guess = run.GuessFor(Phase.Middag, id);
                Assert.IsTrue(ItemCatalog.Get(id).IsCorrect(guess.Category), $"{id} skulle gættes rigtigt, men blev {guess}.");
            }
        }

        [Test]
        public void TrustingTeam_TrapsComeBackInFyraften()
        {
            var run = Simulation.Run(Simulation.TrustingTeam);
            Assert.IsFalse(run.RobotSortOf("chipspose").IsCorrect, "Godkendt chipspose skal ende i metal ved fyraften.");
            Assert.IsFalse(run.RobotSortOf("badeand").IsCorrect, "Godkendt badeand skal ende i mad ved fyraften.");
            Assert.AreEqual(1f, run.RobotSortOf("chipspose").Guess.Confidence, 1e-5f, "Og den skal være skråsikker.");
        }

        [Test]
        public void CorrectingTeam_FixesTrapsInFyraften()
        {
            var run = Simulation.Run(Simulation.PerfectTeam);
            Assert.IsTrue(run.RobotSortOf("chipspose").IsCorrect);
            Assert.IsTrue(run.RobotSortOf("badeand").IsCorrect);
            // Rettelsen hjælper, men det gamle mønster trækker stadig.
            Assert.Less(run.RobotSortOf("chipspose").Guess.Confidence, 0.9f);
        }

        [Test]
        public void Fyraften_EasyItemsAreRight_ForAnyTeam()
        {
            foreach (var policy in new Simulation.TeamPolicy[] { Simulation.PerfectTeam, Simulation.TrustingTeam })
            {
                var run = Simulation.Run(policy);
                foreach (var id in new[] { "noegle", "majskolbe", "aebleskrog", "soelvdaase", "papkasse" })
                    Assert.IsTrue(run.RobotSortOf(id).IsCorrect, $"{id} skulle sorteres rigtigt ved fyraften.");
            }
        }

        [Test]
        public void Bamse_GetsAGuessAnyway()
        {
            var run = Simulation.Run(Simulation.PerfectTeam);
            var guess = run.GuessFor(Phase.Fyraften, "bamse");
            Assert.IsTrue(guess.HasGuess);
            Assert.Greater(guess.Confidence, 0.5f);
        }

        [Test]
        public void AnySingleMistakeInFormiddag_StillTriggersBothTraps()
        {
            for (int mistakeAt = 0; mistakeAt < DemoScript.Formiddag.Length; mistakeAt++)
            {
                foreach (var wrong in Categories.All)
                {
                    var item = ItemCatalog.Get(DemoScript.Formiddag[mistakeAt]);
                    if (item.IsCorrect(wrong))
                        continue;

                    var at = mistakeAt;
                    var label = wrong;
                    var run = Simulation.Run((phase, index, i, guess) =>
                        phase == Phase.Formiddag && index == at ? label : Simulation.PerfectTeam(phase, index, i, guess));

                    var chips = run.GuessFor(Phase.Middag, "chipspose");
                    var and = run.GuessFor(Phase.Middag, "badeand");
                    Assert.AreEqual(Category.Metal, chips.Category, $"Fejl i {item.Id} → {label} ødelagde chipsfælden ({chips}).");
                    Assert.AreEqual(Category.Mad, and.Category, $"Fejl i {item.Id} → {label} ødelagde andefælden ({and}).");
                }
            }
        }

        [Test]
        public void Purity_CountsEveryTeam()
        {
            var run = Simulation.Run(Simulation.PerfectTeam);
            var purity = run.Timeline.Purity;
            // 16 holdsorteringer + 3 NPC-hold × 16 + 7 robotsorteringer (bamsen tæller ikke).
            Assert.AreEqual(16 + 48 + 7, purity.Sorted);
            Assert.Less(purity.Value, 1f, "Det sjuskede hold trækker renheden ned.");
        }
    }
}
