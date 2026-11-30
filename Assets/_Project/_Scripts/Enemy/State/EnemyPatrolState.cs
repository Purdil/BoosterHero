using DevLib.FsmSystem.Runtime;
using UnityEngine;

namespace _Project._Scripts.Enemy
{
    public sealed class EnemyPatrolState : EnemyMoveState
    {
        private readonly IEnemyPatrol _patrol;
        private readonly int _direction;

        [UnityEngine.Scripting.Preserve]
        public EnemyPatrolState(GameObject owner, StateSO stateSO) : base(owner, stateSO)
        {
            _patrol = _enemy as IEnemyPatrol
                ?? throw new System.InvalidOperationException($"{nameof(EnemyPatrolState)} requires {nameof(IEnemyPatrol)}.");
            if (_patrol.MoveLeftStateIndex == _patrol.MoveRightStateIndex
                || (stateSO.assetIndex != _patrol.MoveLeftStateIndex
                    && stateSO.assetIndex != _patrol.MoveRightStateIndex))
                throw new System.InvalidOperationException("Patrol requires distinct left/right state indices matching the state assets.");

            _direction = stateSO.assetIndex == _patrol.MoveLeftStateIndex ? -1 : 1;
        }

        protected override bool OnUpdate()
        {
            if (base.OnUpdate())
                return true;

            float delta = Time.deltaTime;
            float moveDistance = _movement.MoveSpeed * delta;
            if (moveDistance <= 0f)
                return false;

            if (!_patrol.HasGroundAhead(_direction, moveDistance))
            {
                // Stay put when neither side has ground instead of flipping every frame.
                if (!_patrol.HasGroundAhead(-_direction, moveDistance))
                    return false;

                _enemy.ChangeState(_direction > 0
                    ? _patrol.MoveLeftStateIndex : _patrol.MoveRightStateIndex);
                return true;
            }

            Move(Vector3.right * _direction, delta);
            return false;
        }
    }
}
