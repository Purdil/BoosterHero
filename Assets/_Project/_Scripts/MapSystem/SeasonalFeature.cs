using UnityEngine;

namespace _Project._Scripts.MapSystem
{
    [DisallowMultipleComponent]
    public sealed class SeasonalFeature : MonoBehaviour
    {
        [SerializeField] private MapType season;
        [SerializeField] private SeasonalFeatureSettings settings;
        [SerializeField] private Vector3 zoneSize;
        [SerializeField] private ParticleSystem particles;
        [SerializeField] private LineRenderer bloomRing;

        private const float RingDuration = 0.26f;
        private const int RingSegments = 20;
        private float _ringRemaining;
        private Vector3 _ringCenter;
        private Transform _stageRoot;

        public MapType Season => season;
        public SeasonalFeatureSettings Settings => settings;
        public bool IsReady => _stageRoot != null && settings != null && isActiveAndEnabled;
        public int ExitDirection { get; private set; }

        internal void Prepare(Transform stageRoot, int exitDirection)
        {
            ResetFeature();
            _stageRoot = stageRoot;
            ExitDirection = exitDirection < 0 ? -1 : 1;
            if (particles == null || (season != MapType.Summer && season != MapType.Fall)) return;

            if (season == MapType.Fall)
            {
                var velocity = particles.velocityOverLifetime;
                // The marker points out of the tower, so its local right faces the negative tangent.
                velocity.x = -ExitDirection * 1.1f;
            }
            particles.Play();
        }

        internal bool ContainsAirPoint(Vector3 position, Vector3 playerFaceNormal)
        {
            if (!IsReady || (season != MapType.Summer && season != MapType.Fall)
                || Vector3.Dot(transform.forward, playerFaceNormal) < 0.99f) return false;

            Vector3 offset = transform.InverseTransformPoint(position);
            Vector3 halfSize = zoneSize * 0.5f;
            return Mathf.Abs(offset.x) <= halfSize.x
                && Mathf.Abs(offset.y) <= halfSize.y
                && Mathf.Abs(offset.z) <= halfSize.z;
        }

        internal void PlayBloom(Vector3 feet)
        {
            if (!IsReady) return;
            _ringCenter = feet + Vector3.up * 0.05f;
            if (bloomRing != null)
            {
                _ringRemaining = RingDuration;
                bloomRing.positionCount = RingSegments;
                DrawBloomRing(0f);
                bloomRing.enabled = true;
            }
            if (particles != null)
            {
                if (!particles.isPlaying) particles.Play();
                particles.Emit(new ParticleSystem.EmitParams { position = _ringCenter, applyShapeToPosition = true }, 16);
            }
        }

        internal void EmitBloomTrail(Vector3 feet)
        {
            if (IsReady && particles != null)
                particles.Emit(new ParticleSystem.EmitParams { position = feet, applyShapeToPosition = true }, 2);
        }

        private void LateUpdate()
        {
            if (_ringRemaining <= 0f || Time.deltaTime <= 0f) return;
            _ringRemaining = Mathf.Max(0f, _ringRemaining - Time.deltaTime);
            bloomRing.enabled = _ringRemaining > 0f;
            if (bloomRing.enabled) DrawBloomRing(1f - _ringRemaining / RingDuration);
        }

        private void DrawBloomRing(float progress)
        {
            float radius = Mathf.Lerp(0.26f, 0.95f, progress);
            for (int i = 0; i < RingSegments; i++)
            {
                float angle = i * (2f * Mathf.PI / RingSegments);
                bloomRing.SetPosition(i, _ringCenter + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius);
            }
            bloomRing.widthMultiplier = Mathf.Lerp(0.09f, 0.015f, progress);
        }

        internal void ResetFeature()
        {
            _stageRoot = null;
            ExitDirection = 0;
            _ringRemaining = 0f;
            if (bloomRing != null) bloomRing.enabled = false;
            if (particles != null) particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void OnDisable() => ResetFeature();
    }
}
