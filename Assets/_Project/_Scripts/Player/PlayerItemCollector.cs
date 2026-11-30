using _Project._Scripts.Items;
using DevLib.ModuleSystem;
using UnityEngine;

namespace _Project._Scripts.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerItemCollector : Module, IItemCollector
    {
        public bool CanCollect => isActiveAndEnabled && _owner is Player player
            && player.GameplayEnabled && player.Health != null && !player.Health.IsDead;

        public T GetCapability<T>() where T : class => _owner.GetModule<T>();
    }
}
