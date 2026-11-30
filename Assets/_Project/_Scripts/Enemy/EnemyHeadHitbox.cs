using UnityEngine;

namespace _Project._Scripts.Enemy
{
    [DisallowMultipleComponent, RequireComponent(typeof(Collider))]
    public sealed class EnemyHeadHitbox : MonoBehaviour
    {
        public Enemy Owner { get; private set; }
        public Collider Hitbox { get; private set; }
        private void Awake()
        {
            Owner = GetComponentInParent<Enemy>();
            Hitbox = GetComponent<Collider>();
        }
    }
}
