using UnityEngine;

namespace _Project._Scripts.Enemy
{
    public interface IEnemyMovement
    {
        float MoveSpeed { get; }

        // The enemy decides how to apply displacement in its local movement space.
        void MoveLocal(Vector3 displacement);
    }
}
