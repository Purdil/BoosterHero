using UnityEngine;

namespace _Project._Scripts.Items
{
    public readonly struct ItemSpawnRule
    {
        public readonly float ChancePerPlatform;
        public readonly int MaximumPerStage;

        public ItemSpawnRule(float chancePerPlatform, int maximumPerStage)
        {
            ChancePerPlatform = Mathf.Clamp01(chancePerPlatform);
            MaximumPerStage = Mathf.Max(0, maximumPerStage);
        }
    }

    public abstract class ItemSpawnPolicySO : ScriptableObject
    {
        public abstract ItemSpawnRule Evaluate(int difficulty);
    }
}
