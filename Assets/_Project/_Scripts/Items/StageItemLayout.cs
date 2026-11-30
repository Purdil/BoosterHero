using System;

namespace _Project._Scripts.Items
{
    // Owned by the run's chunk cache, so pooled stages cannot reroll or replenish pickups.
    public sealed class StageItemLayout
    {
        public bool[] Selected { get; }
        public bool[] Collected { get; }

        private StageItemLayout(int count)
        {
            Selected = new bool[count];
            Collected = new bool[count];
        }

        public static StageItemLayout Roll(int platformCount, ItemSpawnRule rule, Random random,
            Predicate<int> isEligible = null)
        {
            platformCount = Math.Max(0, platformCount);
            var layout = new StageItemLayout(platformCount);
            var order = new int[platformCount];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            // Shuffle before applying the cap; hierarchy order must not favor lower platforms.
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            int spawned = 0;
            for (int i = 0; i < order.Length && spawned < rule.MaximumPerStage; i++)
            {
                if (isEligible != null && !isEligible(order[i])) continue;
                if (random.NextDouble() >= rule.ChancePerPlatform) continue;
                layout.Selected[order[i]] = true;
                spawned++;
            }
            return layout;
        }
    }
}
