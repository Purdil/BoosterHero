using UnityEngine;

namespace _Project._Scripts.Player
{
    // Separate the visible character's damage area from its ground/movement capsule.
    // Keep this trigger under the facing root so its width follows the tower face.
    [DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
    public sealed class PlayerDamageHitbox : MonoBehaviour
    {
        private Player _player;
        public Collider Hitbox { get; private set; }
        public PlayerStompModule Receiver => _player != null && _player.isActiveAndEnabled
            && isActiveAndEnabled && Hitbox != null && Hitbox.enabled
            ? _player.GetModule<PlayerStompModule>() : null;

        private void Awake()
        {
            _player = GetComponentInParent<Player>();
            Hitbox = GetComponent<BoxCollider>();
            if (_player == null || !Hitbox.isTrigger)
            {
                Debug.LogError("PlayerDamageHitbox requires a Player parent and a trigger BoxCollider.", this);
                enabled = false;
            }
        }
    }
}
