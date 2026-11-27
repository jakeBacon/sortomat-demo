using NUnit.Framework;
using Sortomaten.Model;

namespace Sortomaten.Tests
{
    public class SortomatModelTests
    {
        static ItemDef I(string id) => ItemCatalog.Get(id);

        [Test]
        public void EmptyMemory_HasNoGuess()
        {
            var model = new SortomatModel();
            var guess = model.Guess(I("chipspose"));
            Assert.IsFalse(guess.HasGuess);
        }

        [Test]
        public void Distance_UsesPlanWeights()
        {
            var model = new SortomatModel();
            // Chipspose mod sølvdåse: kun formen er forskellig.
            Assert.AreEqual(1f, model.Distance(I("chipspose").Surface, I("soelvdaase").Surface), 1e-5f);
            // Chipspose mod nøgle: form og størrelse.
            Assert.AreEqual(1.5f, model.Distance(I("chipspose").Surface, I("noegle").Surface), 1e-5f);
            // Chipspose mod plastpose: farve og glans.
            Assert.AreEqual(4f, model.Distance(I("chipspose").Surface, I("plastpose").Surface), 1e-5f);
            // Mærkat vejer tungest.
            Assert.AreEqual(3f, model.Distance(I("toiletrulle").Surface, I("daase_i_brunt_papir").Surface) - 0f, 1e-5f);
        }

        [Test]
        public void Guess_UsesThreeNearest_AndWeightedVote()
        {
            var model = new SortomatModel();
            model.Learn(I("soelvdaase"), Category.Metal, 0);
            model.Learn(I("soelvpapirkugle"), Category.Metal, 0);
            model.Learn(I("noegle"), Category.Metal, 0);
            model.Learn(I("plastpose"), Category.Plast, 0);
            model.Learn(I("yoghurtbaeger"), Category.Plast, 0);

            var guess = model.Guess(I("chipspose"));

            Assert.IsTrue(guess.HasGuess);
            Assert.AreEqual(3, guess.Neighbors.Count);
            Assert.AreEqual(Category.Metal, guess.Category);
            Assert.AreEqual(1f, guess.Confidence, 1e-5f);
            foreach (var n in guess.Neighbors)
                Assert.AreEqual(Category.Metal, n.Example.Label);
        }

        [Test]
        public void Guess_AlwaysGuesses_EvenForTheNeverSeen()
        {
            var model = new SortomatModel();
            model.Learn(I("papkasse"), Category.PapirPap, 0);

            var guess = model.Guess(I("bamse"));

            Assert.IsTrue(guess.HasGuess, "Sortomaten siger aldrig »ved ikke«.");
            Assert.AreEqual(Category.PapirPap, guess.Category);
        }

        [Test]
        public void Learn_KeepsWrongLabels()
        {
            var model = new SortomatModel();
            var example = model.Learn(I("avis"), Category.Plast, 3);

            Assert.IsTrue(example.IsWrong);
            Assert.AreEqual(Category.Plast, model.Guess(I("avis")).Category);
        }

        [Test]
        public void EqualDistance_NewestExampleWins()
        {
            var model = new SortomatModel(k: 1);
            model.Learn(I("avis"), Category.Plast, 3);
            model.Learn(I("avis"), Category.PapirPap, 0);

            Assert.AreEqual(Category.PapirPap, model.Guess(I("avis")).Category);
        }

        [Test]
        public void SameExamples_GiveSameGuess()
        {
            var a = Simulation.Run(Simulation.PerfectTeam);
            var b = Simulation.Run(Simulation.PerfectTeam);

            Assert.AreEqual(a.Guesses.Count, b.Guesses.Count);
            for (int i = 0; i < a.Guesses.Count; i++)
            {
                Assert.AreEqual(a.Guesses[i].Category, b.Guesses[i].Category);
                Assert.AreEqual(a.Guesses[i].Confidence, b.Guesses[i].Confidence, 1e-6f);
            }
        }
    }
}
