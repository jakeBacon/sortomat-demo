using System;
using System.Collections.Generic;

namespace Sortomaten.Model
{
    /// <summary>Vægte for de overfladetræk, der ikke matcher. Startvægtene kommer fra udviklingsplanen.</summary>
    public sealed class FeatureWeights
    {
        public float Label = 3f;
        public float Color = 2f;
        public float Shine = 2f;
        public float Shape = 1f;
        public float Transparency = 1f;
        public float Size = 0.5f;

        public static FeatureWeights Default => new FeatureWeights();
    }

    /// <summary>Et eksempel i Sortomatens hukommelse: hvad holdet viste den, også når det var forkert.</summary>
    public sealed class Example
    {
        public Example(ItemDef item, Category label, int teamId, int sequence)
        {
            Item = item;
            Label = label;
            TeamId = teamId;
            Sequence = sequence;
        }

        public ItemDef Item { get; }

        /// <summary>Holdets valg. Sortomaten ved ikke, om det var rigtigt.</summary>
        public Category Label { get; }

        public int TeamId { get; }

        /// <summary>Rækkefølgen, eksemplet blev lært i. Højere er nyere.</summary>
        public int Sequence { get; }

        public bool IsWrong => !Item.IsCorrect(Label);
    }

    public readonly struct Neighbor
    {
        public Neighbor(Example example, float distance, float weight)
        {
            Example = example;
            Distance = distance;
            Weight = weight;
        }

        public Example Example { get; }
        public float Distance { get; }
        public float Weight { get; }
    }

    public sealed class Guess
    {
        public static readonly Guess None = new Guess(false, default, 0f, Array.Empty<Neighbor>(), new float[Categories.Count]);

        public Guess(bool hasGuess, Category category, float confidence, IReadOnlyList<Neighbor> neighbors, float[] votes)
        {
            HasGuess = hasGuess;
            Category = category;
            Confidence = confidence;
            Neighbors = neighbors;
            Votes = votes;
        }

        /// <summary>Falsk kun, når hukommelsen er tom. Ellers gætter Sortomaten altid.</summary>
        public bool HasGuess { get; }

        public Category Category { get; }

        /// <summary>Den afstandsvægtede stemmeandel for det valgte gæt, 0–1.</summary>
        public float Confidence { get; }

        /// <summary>De nærmeste eksempler, nærmeste først. Det er ligner-billederne.</summary>
        public IReadOnlyList<Neighbor> Neighbors { get; }

        /// <summary>Stemmevægt pr. kategori, indekseret med (int)Category.</summary>
        public float[] Votes { get; }

        public override string ToString() => HasGuess ? $"{Category} {Confidence:P0}" : "intet gæt";
    }

    /// <summary>
    /// Sortomatens hjerne: k-nærmeste-nabo over overfladetrækkene.
    /// Den lærer kun af holdenes sorteringer og kan kun det, den har set.
    /// </summary>
    public sealed class SortomatModel
    {
        readonly List<Example> memory = new List<Example>();
        readonly List<Neighbor> scratch = new List<Neighbor>();
        int nextSequence;

        public SortomatModel(FeatureWeights weights = null, int k = 3, float distanceOffset = 0.5f)
        {
            if (k < 1)
                throw new ArgumentOutOfRangeException(nameof(k));
            if (distanceOffset <= 0f)
                throw new ArgumentOutOfRangeException(nameof(distanceOffset));

            Weights = weights ?? FeatureWeights.Default;
            K = k;
            DistanceOffset = distanceOffset;
        }

        public FeatureWeights Weights { get; }

        public int K { get; }

        /// <summary>Lægges til afstanden før vægten beregnes, så et eksempel med afstand 0 ikke giver uendelig vægt.</summary>
        public float DistanceOffset { get; }

        public IReadOnlyList<Example> Memory => memory;

        public event Action<Example> Learned;

        public event Action Cleared;

        /// <summary>Hver sortering bliver et eksempel med holdets valg som facit, også når valget er forkert.</summary>
        public Example Learn(ItemDef item, Category label, int teamId)
        {
            if (item == null)
                throw new ArgumentNullException(nameof(item));

            var example = new Example(item, label, teamId, nextSequence++);
            memory.Add(example);
            Learned?.Invoke(example);
            return example;
        }

        public void Clear()
        {
            memory.Clear();
            nextSequence = 0;
            Cleared?.Invoke();
        }

        /// <summary>Vægtet sum af de træk, der ikke matcher.</summary>
        public float Distance(in SurfaceFeatures a, in SurfaceFeatures b)
        {
            float d = 0f;
            if (a.Label != b.Label) d += Weights.Label;
            if (a.Color != b.Color) d += Weights.Color;
            if (a.Shine != b.Shine) d += Weights.Shine;
            if (a.Shape != b.Shape) d += Weights.Shape;
            if (a.Transparent != b.Transparent) d += Weights.Transparency;
            if (a.Size != b.Size) d += Weights.Size;
            return d;
        }

        public Guess Guess(ItemDef item)
        {
            if (item == null)
                throw new ArgumentNullException(nameof(item));
            if (memory.Count == 0)
                return Model.Guess.None;

            scratch.Clear();
            var surface = item.Surface;
            foreach (var example in memory)
            {
                var distance = Distance(surface, example.Item.Surface);
                scratch.Add(new Neighbor(example, distance, 1f / (distance + DistanceOffset)));
            }

            // Nærmeste først. Ved lige afstand vinder det nyeste eksempel, så en rettelse slår igennem.
            scratch.Sort((x, y) =>
            {
                var byDistance = x.Distance.CompareTo(y.Distance);
                return byDistance != 0 ? byDistance : y.Example.Sequence.CompareTo(x.Example.Sequence);
            });

            var count = Math.Min(K, scratch.Count);
            var neighbors = new Neighbor[count];
            var votes = new float[Categories.Count];
            float total = 0f;
            for (int i = 0; i < count; i++)
            {
                neighbors[i] = scratch[i];
                votes[(int)scratch[i].Example.Label] += scratch[i].Weight;
                total += scratch[i].Weight;
            }

            // Højeste stemmevægt vinder. Står det lige, vinder den nærmeste nabos kategori.
            var best = neighbors[0].Example.Label;
            for (int c = 0; c < votes.Length; c++)
            {
                if (votes[c] > votes[(int)best] + 1e-5f)
                    best = (Category)c;
            }

            return new Guess(true, best, votes[(int)best] / total, neighbors, votes);
        }
    }
}
