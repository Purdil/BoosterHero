using UnityEngine;

namespace _Project._Scripts.MapSystem
{
    [CreateAssetMenu(menuName = "BoosterHero/Maps/Seasonal Feature Settings")]
    public sealed class SeasonalFeatureSettings : ScriptableObject
    {
        [SerializeField, Min(0.01f)] private float bloomLaunchSpeed = 12.5f;
        [SerializeField, Min(0f)] private float updraftAcceleration = 6f;
        [SerializeField, Min(0f)] private float windAcceleration = 2f;
        [SerializeField, Min(0f)] private float windSpeed = 0.8f;
        [SerializeField, Range(0f, 1f)] private float iceDragMultiplier = 0.25f;

        public float BloomLaunchSpeed => bloomLaunchSpeed;
        public float UpdraftAcceleration => updraftAcceleration;
        public float WindAcceleration => windAcceleration;
        public float WindSpeed => windSpeed;
        public float IceDragMultiplier => iceDragMultiplier;
    }
}
