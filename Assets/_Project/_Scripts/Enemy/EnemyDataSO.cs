using _Project._Scripts.Combat;
using UnityEngine;

namespace _Project._Scripts.Enemy
{
    [CreateAssetMenu(menuName = "BoosterHero/Enemy Data")]
    public sealed class EnemyDataSO : HealthDataSO
    {
        [SerializeField, Min(0.01f)] private float stompBounceSpeed = 6.6f;
        [SerializeField, Min(0f)] private float contactDamage = 1f;
        public float StompBounceSpeed => Mathf.Max(0.01f, stompBounceSpeed);
        public float ContactDamage => Mathf.Max(0f, contactDamage);
    }
}
