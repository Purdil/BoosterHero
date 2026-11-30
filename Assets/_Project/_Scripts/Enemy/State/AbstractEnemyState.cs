using DevLib.FsmSystem.Runtime;
using UnityEngine;

namespace _Project._Scripts.Enemy
{
    public abstract class AbstractEnemyState : AbstractState
    {
        protected readonly Enemy _enemy;

        protected AbstractEnemyState(GameObject owner, StateSO stateSO) : base(owner, stateSO)
        {
            _enemy = owner.GetComponent<Enemy>();
        }

        protected override bool OnUpdate()
        {
            if (base.OnUpdate())
                return true;

            return !_enemy.isActiveAndEnabled || !_enemy.IsStateMachineRunning
                || _enemy.StateMachine.CurrentState != this;
        }
    }
}
