using _Project._Scripts.Combat;
using UnityEngine;

namespace _Project._Scripts.Player
{
    [CreateAssetMenu(menuName = "BoosterHero/Player Data")]
    public sealed class PlayerDataSO : HealthDataSO
    {
        [SerializeField, Min(0f)] private float invulnerabilityDuration = 1f;
        public override float InvulnerabilityDuration => Mathf.Max(0f, invulnerabilityDuration);
    }
}
