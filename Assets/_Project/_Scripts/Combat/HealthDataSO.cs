using UnityEngine;

namespace _Project._Scripts.Combat
{
    public abstract class HealthDataSO : ScriptableObject
    {
        [SerializeField, Min(1f)] private float maxHealth = 1f;
        public float MaxHealth => HealthModule.IsPositiveFinite(maxHealth) ? Mathf.Max(1f, maxHealth) : 1f;
        public virtual float InvulnerabilityDuration => 0f;
    }
}
