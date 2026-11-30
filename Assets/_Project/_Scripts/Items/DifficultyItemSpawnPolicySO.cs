using UnityEngine;

namespace _Project._Scripts.Items
{
    [CreateAssetMenu(menuName = "BoosterHero/Items/Difficulty Spawn Policy")]
    public sealed class DifficultyItemSpawnPolicySO : ItemSpawnPolicySO
    {
        [SerializeField, Range(0f, 1f)] private float baseChance = 0.06f;
        [SerializeField, Range(0f, 1f)] private float chancePerDifficulty = 0.06f;
        [SerializeField, Range(0f, 1f)] private float maximumChance = 0.6f;
        [SerializeField, Min(0)] private int baseMaximum = 2;
        [SerializeField, Min(0)] private int maximumPerDifficulty = 2;
        [SerializeField, Min(0)] private int maximumLimit = 12;

        public override ItemSpawnRule Evaluate(int difficulty)
        {
            difficulty = Mathf.Max(0, difficulty);
            float chance = Mathf.Min(Mathf.Max(baseChance, maximumChance),
                baseChance + Mathf.Max(0f, chancePerDifficulty) * difficulty);
            long maximum = (long)Mathf.Max(0, baseMaximum)
                + (long)Mathf.Max(0, maximumPerDifficulty) * difficulty;
            return new ItemSpawnRule(chance, (int)System.Math.Min(
                Mathf.Max(baseMaximum, maximumLimit), maximum));
        }
    }
}
