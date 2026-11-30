namespace _Project._Scripts.Player
{
    using _Project._Scripts.Core;
    using _Project._Scripts.Player.FSM;
    using DevLib.FsmSystem.Runtime;
    using UnityEngine;
    using System;
    using _Project._Scripts.Combat;
    using _Project._Scripts.MapSystem;

    public class Player : Agent
    {
        [SerializeField] private StateListSO playerStates;
        public StateMachine StateMachine { get; private set; }
        public PlayerState CurrentState { get; private set; }
        public PlayerInputSO PlayerInput => _control.Input;
        public event Action<DamageContext> Died;
        public IHealth Health => _health;
        public bool GameplayEnabled => _gameplayEnabled && isActiveAndEnabled;
        private HealthModule _health;
        private IMovement _movement;
        private PlayerControlModule _control;
        private bool _started;
        private bool _running;
        private bool _gameplayEnabled = true;
        private PlayerRenderer _presentationRenderer;
        private int _menuIdleHash;
        private bool _menuIdleRequested;

        protected override void AfterInitializeModules()
        {
            base.AfterInitializeModules();
            _movement = GetModule<IMovement>();
            _control = GetModule<PlayerControlModule>();
            _presentationRenderer = GetModule<PlayerRenderer>();
            _control?.SetInputEnabled(_gameplayEnabled);
            _health = GetModule<HealthModule>();
            if (_health != null)
            {
                _health.Died += HandleDied;
                _health.Reset += HandleHealthReset;
            }
            if (Renderer?.Animator == null || _movement == null || _control?.Input == null
                || _health == null || !(_health.Data is PlayerDataSO)
                || playerStates?.states == null || playerStates.states.Length != 3)
            {
                Debug.LogError("Player requires an Animator, IMovement, input, PlayerDataSO health and three FSM states.", this);
                enabled = false;
                return;
            }
            StateMachine = new StateMachine(gameObject, playerStates.states);
        }

        protected override void Start()
        {
            base.Start();
            _started = true;
            if (enabled) ActivateStateMachine();
        }

        private void OnEnable()
        {
            if (!_started) return;
            if (_menuIdleRequested) _presentationRenderer?.BeginMenuIdle(_menuIdleHash);
            else ActivateStateMachine();
        }

        private void OnDisable()
        {
            if (_running) StateMachine.CurrentState?.Exit();
            _running = false;
            _control?.SetInputEnabled(false);
            _presentationRenderer?.EndMenuIdle();
        }

        private void Update()
        {
            if (_running && _gameplayEnabled) StateMachine.UpdateMachine();
        }

        public void SetGameplayEnabled(bool isEnabled)
        {
            _gameplayEnabled = isEnabled;
            _control?.SetInputEnabled(isEnabled && isActiveAndEnabled && _health != null && !_health.IsDead);
            if (isEnabled && _started && isActiveAndEnabled && !_running)
            {
                float blend = _menuIdleRequested ? 0.1f : 0f;
                _menuIdleRequested = false;
                _presentationRenderer?.EndMenuIdle();
                ActivateStateMachine(blend);
            }
        }

        public bool PrepareForMenu(MapSpawnPoint spawn)
        {
            if (!_started || _presentationRenderer == null) return false;
            StateSO idle = Array.Find(playerStates.states, state => state != null && state.assetIndex == (int)PlayerState.Idle);
            if (idle == null || idle.stateParam == null || idle.stateParam.HashValue == 0 || !TryPlaceAtSpawn(spawn)) return false;
            _menuIdleHash = idle.stateParam.HashValue;
            _menuIdleRequested = true;
            CurrentState = PlayerState.Idle;
            _control.SetInputEnabled(false);
            _presentationRenderer.BeginMenuIdle(_menuIdleHash);
            return true;
        }

        internal bool TryPlaceAtSpawn(MapSpawnPoint spawn)
        {
            return _started && _movement != null && spawn != null
                && _movement.TryPlaceOnGround(spawn.FeetPosition, spawn.FaceIndex, spawn.Support);
        }

        public void ChangeState(PlayerState nextState, float transitionDuration = 0.05f)
        {
            if (!_running || !_gameplayEnabled || (StateMachine.CurrentState != null && CurrentState == nextState))
                return;
            CurrentState = nextState;
            StateMachine.ChangeState((int)nextState, transitionDuration);
        }

        private void HandleDied(DamageContext damage)
        {
            _control.SetInputEnabled(false);
            _movement.SetMovementEnabled(false);
            _movement.Stop();
            bool wasRunning = _running;
            _running = false;
            if (wasRunning) StateMachine.CurrentState?.Exit();
            _presentationRenderer?.BeginDeath();
            Died?.Invoke(damage);
        }

        private void HandleHealthReset()
        {
            _presentationRenderer?.EndDeath();
            _movement.SetMovementEnabled(true);
            _movement.Stop();
            if (_started && isActiveAndEnabled) ActivateStateMachine();
        }

        public void Revive()
        {
            _health.ResetHealth();
            GetModule<PlayerFuelModule>()?.Refill();
            GetModule<DamageReceiver>()?.GrantInvulnerability(3f);
            _movement.AddImpulse(Vector3.up * 8f);
        }

        private void OnDestroy()
        {
            if (_health == null) return;
            _health.Died -= HandleDied;
            _health.Reset -= HandleHealthReset;
        }

        private void ActivateStateMachine(float transitionDuration = 0f)
        {
            if (!_gameplayEnabled || _running || StateMachine == null || (_health != null && _health.IsDead)) return;
            _control.SetInputEnabled(true);
            _running = true;
            PlayerState initial = _movement.IsBoosting ? PlayerState.Move
                : _movement.IsGrounded ? PlayerState.Idle : PlayerState.Fall;
            CurrentState = initial;
            StateMachine.ChangeState((int)initial, transitionDuration);
        }
    }
}
