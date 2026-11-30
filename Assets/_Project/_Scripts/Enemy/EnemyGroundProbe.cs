using UnityEngine;

namespace _Project._Scripts.Enemy
{
    [DisallowMultipleComponent]
    public sealed class EnemyGroundProbe : MonoBehaviour
    {
        [SerializeField] private LayerMask groundLayers = 1 << 3;
        [SerializeField, Min(0f)] private float lookAheadDistance = 0.65f;
        [SerializeField, Min(0.01f)] private float probeHeight = 0.25f;
        [SerializeField, Min(0.01f)] private float groundCheckDistance = 0.6f;

        public bool HasGroundAhead(Vector3 localDirection, float moveDistance)
        {
            Vector3 origin = GetProbeOrigin(localDirection, moveDistance);
            return Physics.Raycast(origin, Vector3.down, Mathf.Max(0.01f, groundCheckDistance),
                groundLayers, QueryTriggerInteraction.Ignore);
        }

        private Vector3 GetProbeOrigin(Vector3 localDirection, float moveDistance)
        {
            // MoveLocal uses the parent's coordinate space, including its rotation and scale.
            Vector3 offset = localDirection.normalized
                * (Mathf.Max(0f, lookAheadDistance) + Mathf.Max(0f, moveDistance));
            if (transform.parent != null)
                offset = transform.parent.TransformVector(offset);

            return transform.position + offset + Vector3.up * Mathf.Max(0.01f, probeHeight);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            float distance = Mathf.Max(0.01f, groundCheckDistance);
            Gizmos.DrawRay(GetProbeOrigin(Vector3.left, 0f), Vector3.down * distance);
            Gizmos.DrawRay(GetProbeOrigin(Vector3.right, 0f), Vector3.down * distance);
        }
    }
}
