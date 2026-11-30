using System;
using DevLib.ModuleSystem;
using UnityEngine;

namespace _Project._Scripts.Combat
{
    [DisallowMultipleComponent]
    public sealed class HealthModule : Module, IHealth
    {
        [SerializeField] private HealthDataSO data;
        public HealthDataSO Data => data;
        public float Current { get; private set; }
        public float Max => (data != null ? data.MaxHealth : 1f) + TemporaryHealth;
        public float TemporaryHealth { get; private set; }
        public bool IsDead { get; private set; }
        public event Action<float, float> HealthChanged;
        public event Action<DamageContext> Died;
        public event Action Reset;
        private bool _applyingDamage;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            ResetHealth();
        }

        public DamageResult ApplyDamage(DamageContext damage)
        {
            if (_applyingDamage || IsDead || !IsPositiveFinite(damage.Amount)) return default;
            // Temporary health lasts for one accepted hit, even for fractional damage.
            float applied = Mathf.Min(Current, Mathf.Max(damage.Amount, TemporaryHealth));
            if (applied <= 0f) return default;
            _applyingDamage = true;
            Current -= applied;
            TemporaryHealth = 0f;
            IsDead = Current <= 0f;
            bool killed = IsDead;
            try
            {
                HealthChanged?.Invoke(Current, Max);
                if (killed) Died?.Invoke(damage);
            }
            finally { _applyingDamage = false; }
            return new DamageResult(applied, killed);
        }

        public void Restore(float amount)
        {
            if (_applyingDamage || IsDead || !IsPositiveFinite(amount)) return;
            float next = Mathf.Min(Max, Current + amount);
            if (Mathf.Approximately(next, Current)) return;
            Current = next;
            HealthChanged?.Invoke(Current, Max);
        }

        public bool TryAddTemporaryHealth(float amount)
        {
            if (_applyingDamage || IsDead || TemporaryHealth > 0f || !IsPositiveFinite(amount)) return false;
            TemporaryHealth = amount;
            Current += amount;
            HealthChanged?.Invoke(Current, Max);
            return true;
        }

        public void ResetHealth()
        {
            if (_applyingDamage) return;
            IsDead = false;
            TemporaryHealth = 0f;
            Current = Max;
            Reset?.Invoke();
            HealthChanged?.Invoke(Current, Max);
        }

        internal static bool IsPositiveFinite(float value) => value > 0f && !float.IsInfinity(value) && !float.IsNaN(value);
    }
}
