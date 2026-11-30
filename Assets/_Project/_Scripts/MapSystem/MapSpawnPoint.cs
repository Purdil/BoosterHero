using UnityEngine;

namespace _Project._Scripts.MapSystem
{
    [DisallowMultipleComponent]
    public sealed class MapSpawnPoint : MonoBehaviour
    {
        [SerializeField, Range(0, 3)] private int faceIndex;
        [SerializeField] private Collider support;

        public int FaceIndex => faceIndex;
        public Collider Support => support;
        public Vector3 FeetPosition => transform.position;

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, 0.2f);
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 2f);
        }
    }
}
