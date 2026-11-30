using System;

namespace _Project._Scripts.Items
{
    public interface IItemCollector
    {
        bool CanCollect { get; }
        T GetCapability<T>() where T : class;
    }

    public interface IShieldReceiver
    {
        bool HasShield { get; }
        event Action<bool> ShieldChanged;
        bool TryGrantShield();
    }
}
