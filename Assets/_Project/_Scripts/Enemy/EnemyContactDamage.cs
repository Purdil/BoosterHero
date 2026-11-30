using _Project._Scripts.Player;
using UnityEngine;

namespace _Project._Scripts.Enemy
{
    [DisallowMultipleComponent, RequireComponent(typeof(Collider))]
    public sealed class EnemyContactDamage : MonoBehaviour
    {
        public Enemy Owner { get; private set; }
        public Collider Hitbox { get; private set; }
        private void Awake()
        {
            Owner = GetComponentInParent<Enemy>();
            Hitbox = GetComponent<Collider>();
        }
        private void OnTriggerEnter(Collider other) => Record(other);
        private void OnTriggerStay(Collider other) => Record(other);
        private void Record(Collider other)
        {
            if (Owner == null || Owner.IsDead) return;
            ResolvePlayer(other)?.RecordBodyContact(this);
        }
        private void OnTriggerExit(Collider other)
        {
            ResolvePlayer(other)?.EndBodyContact(this);
        }

        private static PlayerStompModule ResolvePlayer(Collider other)
        {
            if (other.TryGetComponent(out PlayerDamageHitbox hitbox)) return hitbox.Receiver;
            // Older player setups can still use their root collider. Once a dedicated
            // hitbox exists, ignore the movement capsule so its Exit cannot clear a
            // contact that the larger damage area is still maintaining.
            return other.TryGetComponent(out PlayerStompModule player) && player.DamageHitbox == null
                ? player : null;
        }
    }
}
