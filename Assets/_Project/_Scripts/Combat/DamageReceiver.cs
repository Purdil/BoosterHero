using DevLib.ModuleSystem;
using UnityEngine;

namespace _Project._Scripts.Combat
{
    [DisallowMultipleComponent]
    public sealed class DamageReceiver : Module, IDamageReceiver, IAfterInitModule
    {
        private HealthModule _health;
        private float _invulnerableUntil;
        private bool _receiving;
        public bool IsInvulnerable => Time.time < _invulnerableUntil;

        public void AfterInit()
        {
            _health = _owner.GetModule<HealthModule>();
            if (_health == null) { Debug.LogError("DamageReceiver requires HealthModule.", this); enabled = false; return; }
            _health.Reset += ResetInvulnerability;
        }

        public DamageResult TryReceiveDamage(DamageContext damage)
        {
            if (!isActiveAndEnabled || _health == null || _health.IsDead || _receiving || IsInvulnerable
                || !HealthModule.IsPositiveFinite(damage.Amount)) return default;
            _receiving = true;
            // Reserve invulnerability before callbacks, so reentrant hits cannot bypass it.
            _invulnerableUntil = Time.time + (_health.Data != null ? _health.Data.InvulnerabilityDuration : 0f);
            try { return _health.ApplyDamage(damage); }
            finally { _receiving = false; }
        }

        private void ResetInvulnerability() => _invulnerableUntil = 0f;
        public void GrantInvulnerability(float seconds)
        {
            if (seconds > 0f && !float.IsInfinity(seconds))
                _invulnerableUntil = Mathf.Max(_invulnerableUntil, Time.time + seconds);
        }
        private void OnDestroy() { if (_health != null) _health.Reset -= ResetInvulnerability; }
    }
}
