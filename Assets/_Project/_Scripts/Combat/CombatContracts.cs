using System;
using UnityEngine;

namespace _Project._Scripts.Combat
{
    public readonly struct DamageContext
    {
        public readonly float Amount;
        public readonly GameObject Source;
        public readonly IKillRewardReceiver RewardReceiver;
        public DamageContext(float amount, GameObject source = null, IKillRewardReceiver rewardReceiver = null)
        { Amount = amount; Source = source; RewardReceiver = rewardReceiver; }
    }

    public readonly struct DamageResult
    {
        public readonly bool Accepted;
        public readonly float AppliedDamage;
        public readonly bool Killed;
        public DamageResult(float appliedDamage, bool killed)
        { Accepted = true; AppliedDamage = appliedDamage; Killed = killed; }
    }

    public interface IHealth
    {
        float Current { get; }
        float Max { get; }
        bool IsDead { get; }
        event Action<float, float> HealthChanged;
        event Action<DamageContext> Died;
        DamageResult ApplyDamage(DamageContext damage);
        void Restore(float amount);
        void ResetHealth();
    }

    public interface IDamageReceiver { DamageResult TryReceiveDamage(DamageContext damage); }
    public interface IKillRewardReceiver { void OnEnemyKilled(); }
    public interface IStompResponder { void ApplyStompBounce(float upwardSpeed); }
}
