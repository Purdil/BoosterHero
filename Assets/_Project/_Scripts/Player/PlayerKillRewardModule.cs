using _Project._Scripts.Combat;
using DevLib.ModuleSystem;
using UnityEngine;

namespace _Project._Scripts.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerKillRewardModule : Module, IKillRewardReceiver, IAfterInitModule
    {
        private IFuel _fuel;
        private IHealth _health;
        public void AfterInit()
        {
            _fuel = _owner.GetModule<IFuel>();
            _health = _owner.GetModule<IHealth>();
        }
        public void OnEnemyKilled()
        {
            if (isActiveAndEnabled && _health != null && !_health.IsDead) _fuel?.Refill();
        }
    }
}
