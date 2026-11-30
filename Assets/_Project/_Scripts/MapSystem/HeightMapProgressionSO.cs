using UnityEngine;

namespace _Project._Scripts.MapSystem
{
    [CreateAssetMenu(menuName = "BoosterHero/Maps/Height Progression")]
    public sealed class HeightMapProgressionSO : ScriptableObject
    {
        [SerializeField, Min(1f)] private float difficultyStepHeight = 200f;
        [SerializeField, Min(0f)] private float maximumDifficultyHeight = 1000f;
        [SerializeField, Min(1f)] private float themeStepHeight = 100f;

        public int GetDifficulty(float height)
        {
            float cappedHeight = Mathf.Clamp(height, 0f, Mathf.Max(0f, maximumDifficultyHeight));
            return Mathf.FloorToInt(cappedHeight / Mathf.Max(1f, difficultyStepHeight));
        }

        public int GetThemeBlock(float height) =>
            Mathf.FloorToInt(Mathf.Max(0f, height) / Mathf.Max(1f, themeStepHeight));
    }
}
