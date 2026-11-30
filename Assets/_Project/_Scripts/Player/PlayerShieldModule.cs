using System;
using _Project._Scripts.Combat;
using _Project._Scripts.Items;
using DevLib.ModuleSystem;
using UnityEngine;

namespace _Project._Scripts.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerShieldModule : Module, IAfterInitModule, IShieldReceiver
    {
        private HealthModule _health;
        private bool _previousShield;
        public bool HasShield => _health != null && _health.TemporaryHealth > 0f;
        public event Action<bool> ShieldChanged;

        public void AfterInit()
        {
            _health = _owner.GetModule<HealthModule>();
            if (_health == null)
            {
                Debug.LogError("PlayerShieldModule requires HealthModule.", this);
                enabled = false;
                return;
            }
            _health.HealthChanged += HandleHealthChanged;
        }

        public bool TryGrantShield() => isActiveAndEnabled && _health != null && _health.TryAddTemporaryHealth(1f);

        private void HandleHealthChanged(float current, float max)
        {
            bool active = HasShield;
            if (_previousShield == active) return;
            _previousShield = active;
            ShieldChanged?.Invoke(active);
        }

        private void OnDestroy()
        {
            if (_health != null) _health.HealthChanged -= HandleHealthChanged;
        }
    }
}
