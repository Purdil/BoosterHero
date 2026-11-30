using System;
using _Project._Scripts.Combat;
using _Project._Scripts.MapSystem;
using UnityEngine;
using GamePlayer = _Project._Scripts.Player.Player;

namespace _Project._Scripts.GameManager
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-500)]
    public sealed class GameFlowManager : MonoBehaviour, IGameFlowModel
    {
        [SerializeField] private GamePlayer player;
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private MapStreamingController mapStreaming;
        [SerializeField] private FuelManager fuelManager;
        [SerializeField, Min(0f)] private float voidDepthBelowSpawn = 8f;

        public GameFlowState State { get; private set; } = GameFlowState.Ready;
        public bool IsPlaying => isActiveAndEnabled && State == GameFlowState.Playing;
        public bool IsInitialized => _initialized;
        public event Action Initialized;
        public event Action<GameFlowState, GameFlowState> StateChanged;
        public event Action<DamageContext> GameOver;

        private bool _subscribed;
        private bool _initialized;
        private bool _initializationAttempted;
        private bool _ownsTimeStop;
        private bool _transitioning;
        private bool _deathPending;
        private DamageContext _pendingDamage;
        private float _resumeTimeScale;
        private float _voidY;

        private void Awake()
        {
            if (player == null || scoreManager == null || mapStreaming == null || fuelManager == null)
            {
                Debug.LogError("GameFlowManager requires Player, ScoreManager, FuelManager and MapStreamingController references.", this);
                enabled = false;
                return;
            }
            Subscribe();
            ApplyState();
        }

        private void LateUpdate()
        {
            if (_initialized)
            {
                if (IsPlaying && player.transform.position.y < _voidY)
                    player.Health.ApplyDamage(new DamageContext(player.Health.Current));
                return;
            }

            // All scene Start callbacks have completed before the first LateUpdate.
            // Unlike a startup coroutine, this also survives deactivation before initialization.
            if (_initializationAttempted) return;
            _initializationAttempted = true;
            if (player == null || player.Health == null || player.StateMachine == null || !player.enabled)
            {
                Debug.LogError("GameFlowManager cannot start: Player initialization failed.", this);
                return;
            }
            if (!mapStreaming.TryPrepareStart(out MapSpawnPoint spawn) || !player.PrepareForMenu(spawn))
            {
                Debug.LogError("GameFlowManager cannot prepare the map spawn platform and menu idle presentation.", this);
                return;
            }
            _voidY = spawn.FeetPosition.y - voidDepthBelowSpawn;
            scoreManager.SetRunOrigin(player.transform.position);
            _initialized = true;
            if (isActiveAndEnabled)
            {
                ApplyState();
                Initialized?.Invoke();
            }
        }

        private void OnEnable()
        {
            Subscribe();
            if (!_initialized) return;
            CheckDeath();
            ApplyState();
        }

        private void OnDisable()
        {
            Unsubscribe();
            player?.SetGameplayEnabled(false);
            scoreManager?.SetGameplayEnabled(false);
            mapStreaming?.SetGameplayEnabled(false);
            fuelManager?.SetGameplayEnabled(false);
            ReleaseTimeStop();
        }

        private void OnDestroy()
        {
            Unsubscribe();
            ReleaseTimeStop();
        }

        public bool BeginStart() => TryTransition(GameFlowState.Ready, GameFlowState.Starting);
        public bool CompleteStart() => TryTransition(GameFlowState.Starting, GameFlowState.Playing);
        public bool CancelStart() => TryTransition(GameFlowState.Starting, GameFlowState.Ready);
        public bool PauseGame() => TryTransition(GameFlowState.Playing, GameFlowState.Paused);
        public bool ResumeGame() => TryTransition(GameFlowState.Paused, GameFlowState.Playing);

        internal void SetPointerPressBlocker(Func<Vector2, bool> blocker)
        {
            var controls = player?.GetModule<_Project._Scripts.Player.PlayerControlModule>();
            if (controls != null) controls.BlocksPointerPress = blocker;
        }

        public bool ReturnToMenu()
        {
            if (!_initialized || !isActiveAndEnabled || _transitioning
                || (State != GameFlowState.GameOver && State != GameFlowState.Paused)) return false;
            bool keepRecord = State == GameFlowState.GameOver;
            mapStreaming.ResetRun();
            if (!mapStreaming.TryPrepareStart(out MapSpawnPoint spawn) || !player.PrepareForMenu(spawn)) return false;
            _voidY = spawn.FeetPosition.y - voidDepthBelowSpawn;
            player.Health.ResetHealth();
            player.GetModule<_Project._Scripts.Player.PlayerFuelModule>()?.Refill();
            scoreManager.ResetRun(player.transform.position, keepRecord);
            ResetCamera();
            Transition(GameFlowState.Ready);
            return true;
        }

        // Only call after the rewarded ad provider confirms its reward.
        public bool ReviveAfterReward()
        {
            if (!_initialized || !isActiveAndEnabled || _transitioning || State != GameFlowState.GameOver) return false;
            if (player.transform.position.y < _voidY)
            {
                if (!mapStreaming.TryPrepareStart(out MapSpawnPoint spawn) || !player.TryPlaceAtSpawn(spawn)) return false;
                ResetCamera();
            }
            player.Revive();
            Transition(GameFlowState.Playing);
            return true;
        }

        private static void ResetCamera()
        {
            foreach (var camera in FindObjectsByType<_Project._Scripts.Camera.FacingCam>(FindObjectsSortMode.None))
                camera.ResetToTarget();
        }

        private bool TryTransition(GameFlowState expected, GameFlowState next)
        {
            if (this == null || !_initialized || !isActiveAndEnabled || _transitioning || State != expected || player == null) return false;
            if (player.Health.IsDead)
            {
                HandleDied(default);
                return false;
            }
            Transition(next);
            return true;
        }

        private void Transition(GameFlowState next)
        {
            _transitioning = true;
            GameFlowState previous = State;
            State = next;
            try
            {
                ApplyState();
                StateChanged?.Invoke(previous, next);
            }
            finally
            {
                _transitioning = false;
                if (_deathPending)
                {
                    _deathPending = false;
                    HandleDied(_pendingDamage);
                }
            }
        }

        private void HandleDied(DamageContext damage)
        {
            if (!isActiveAndEnabled || State == GameFlowState.GameOver
                || State == GameFlowState.Ready || State == GameFlowState.Starting) return;
            if (_transitioning)
            {
                _deathPending = true;
                _pendingDamage = damage;
                return;
            }
            // Capture the final position even if death happened before ScoreManager.Update.
            scoreManager.CaptureFinalScore();
            Transition(GameFlowState.GameOver);
            GameOver?.Invoke(damage);
        }

        private void CheckDeath()
        {
            if (player != null && player.Health != null && player.Health.IsDead) HandleDied(default);
        }

        private void ApplyState()
        {
            bool playing = IsPlaying;
            bool stopped = !playing;
            if (stopped && !_ownsTimeStop)
            {
                _resumeTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
                _ownsTimeStop = true;
                Time.timeScale = 0f;
            }
            else if (!stopped) ReleaseTimeStop();
            player?.SetGameplayEnabled(playing);
            scoreManager?.SetGameplayEnabled(playing);
            mapStreaming?.SetGameplayEnabled(playing);
            fuelManager?.SetGameplayEnabled(playing);
        }

        private void ReleaseTimeStop()
        {
            if (!_ownsTimeStop) return;
            if (Time.timeScale == 0f) Time.timeScale = _resumeTimeScale;
            _ownsTimeStop = false;
        }

        private void Subscribe()
        {
            if (_subscribed || player == null) return;
            player.Died += HandleDied;
            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            if (player != null) player.Died -= HandleDied;
            _subscribed = false;
        }
    }
}
