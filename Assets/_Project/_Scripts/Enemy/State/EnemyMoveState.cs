using System;
using DevLib.FsmSystem.Runtime;
using UnityEngine;

namespace _Project._Scripts.Enemy
{
    public abstract class EnemyMoveState : AbstractEnemyState
    {
        protected readonly IEnemyMovement _movement;

        protected EnemyMoveState(GameObject owner, StateSO stateSO) : base(owner, stateSO)
        {
            _movement = _enemy as IEnemyMovement
                ?? throw new InvalidOperationException($"{GetType().Name} requires {nameof(IEnemyMovement)}.");
        }

        protected void Move(Vector3 localDirection, float deltaTime)
        {
            _movement.MoveLocal(localDirection * (_movement.MoveSpeed * deltaTime));
        }
    }
}
