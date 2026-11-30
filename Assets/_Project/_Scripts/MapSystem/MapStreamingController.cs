using _Project._Scripts.Player;
using UnityEngine;

namespace _Project._Scripts.MapSystem
{
    [DisallowMultipleComponent]
    public class MapStreamingController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private Agent target;
        [SerializeField] private MapManager mapManager;

        [Header("Prediction")]
        [SerializeField, Min(0f)] private float predictionTime = 0.75f;
        [SerializeField, Min(0f)] private float velocitySmoothTime = 0.15f;

        private IMovement _movement;
        private float _smoothedVerticalVelocity;
        private float _velocitySmoothReference;
        private bool _gameplayEnabled = true;

        public void SetGameplayEnabled(bool isEnabled) => _gameplayEnabled = isEnabled;

        public bool TryPrepareStart(out MapSpawnPoint spawnPoint)
        {
            spawnPoint = null;
            return mapManager != null && mapManager.TryPrepareStart(out spawnPoint);
        }

        public void ResetRun()
        {
            _smoothedVerticalVelocity = _velocitySmoothReference = 0f;
            mapManager.ResetMap();
        }

        private void Start()
        {
            if (target == null || mapManager == null)
            {
                Debug.LogError(
                    $"{nameof(MapStreamingController)}: Target과 MapManager 참조가 필요합니다.",
                    this);
                enabled = false;
                return;
            }

            _movement = target.GetModule<IMovement>();
            if (_movement == null)
            {
                Debug.LogError(
                    $"{nameof(MapStreamingController)}: Target에 {nameof(IMovement)} 모듈이 필요합니다.",
                    this);
                enabled = false;
                return;
            }

            _smoothedVerticalVelocity = _movement.Velocity.y;
            target.GetModule<PlayerMovementModule>()?.SetSeasonalMap(mapManager);
            RefreshStreaming(0f);
        }

        private void LateUpdate()
        {
            if (!_gameplayEnabled || _movement == null)
            {
                return;
            }

            RefreshStreaming(Time.deltaTime);
        }

        private void RefreshStreaming(float deltaTime)
        {
            float verticalVelocity = _movement.Velocity.y;
            if (verticalVelocity * _smoothedVerticalVelocity < 0f)
            {
                _smoothedVerticalVelocity = 0f;
                _velocitySmoothReference = 0f;
            }

            _smoothedVerticalVelocity = velocitySmoothTime <= Mathf.Epsilon
                                        || deltaTime <= Mathf.Epsilon
                ? verticalVelocity
                : Mathf.SmoothDamp(
                    _smoothedVerticalVelocity,
                    verticalVelocity,
                    ref _velocitySmoothReference,
                    velocitySmoothTime,
                    Mathf.Infinity,
                    deltaTime);

            float currentY = target.transform.position.y;
            float predictedY = currentY + _smoothedVerticalVelocity * predictionTime;
            mapManager.RefreshVisibleChunks(currentY, predictedY);
        }
    }
}
