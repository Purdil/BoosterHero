using System;
using System.Collections.Generic;
using DevLib.FsmSystem.Runtime;
using DevLib.ModuleSystem;
using _Project._Scripts.Combat;
using UnityEngine;

namespace _Project._Scripts.Enemy
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(HealthModule), typeof(DamageReceiver))]
    public abstract class Enemy : ModuleOwner
    {
        [SerializeField] private StateListSO stateList;
        [Header("Hit Feedback")]
        [SerializeField, ColorUsage(false, true)] private Color hitColor = new(1f, 0.04f, 0.02f, 1f);
        [SerializeField, Min(0.01f)] private float hitFlashDuration = 0.14f;
        private float _previousHealth;
        [Header("Death Presentation")]
        [SerializeField, Min(0f)] private float deathLaunchSpeed = 5f;
        [SerializeField, Min(0.1f)] private float deathGravity = 16f;
        [SerializeField, Min(0.1f)] private float deathDuration = 1.8f;
        private EnemyDeathPresentation _deathPresentation;

        public StateMachine StateMachine { get; private set; }
        public bool IsStateMachineRunning { get; private set; }
        protected abstract int InitialStateIndex { get; }

        public HealthModule Health { get; private set; }
        public IDamageReceiver DamageReceiver { get; private set; }
        public EnemyDataSO Data => Health != null ? Health.Data as EnemyDataSO : null;
        public bool IsDead => Health == null || Health.IsDead;
        public uint SpawnVersion { get; private set; }
        private Vector3 _spawnLocalPosition;
        private Collider[] _hitboxes;
        private Renderer[] _visuals;
        private bool[] _hitboxDefaults;
        private bool[] _visualDefaults;
        private bool _deathPending;
        private DamageContext _fatalDamage;

        protected override void Awake()
        {
            _spawnLocalPosition = transform.localPosition;
            base.Awake();
            Health = GetModule<HealthModule>();
            DamageReceiver = GetModule<IDamageReceiver>();
            _hitboxes = GetComponentsInChildren<Collider>(true);
            _visuals = GetComponentsInChildren<Renderer>(true);
            _hitboxDefaults = new bool[_hitboxes.Length];
            _visualDefaults = new bool[_visuals.Length];
            for (int i = 0; i < _hitboxes.Length; i++) _hitboxDefaults[i] = _hitboxes[i].enabled;
            for (int i = 0; i < _visuals.Length; i++) _visualDefaults[i] = _visuals[i].enabled;
            _deathPresentation = new EnemyDeathPresentation(transform, _visuals);
            _previousHealth = Health.Current;
            Health.HealthChanged += HandleHealthChanged;
            Health.Reset += HandleHealthReset;
            Health.Died += HandleDied;
            if (Data == null)
            {
                Debug.LogError("Enemy requires EnemyDataSO on its HealthModule.", this);
                enabled = false;
                return;
            }
            if (!ValidateStates(stateList))
            {
                enabled = false;
                return;
            }

            StateMachine = new StateMachine(gameObject, stateList.states);
        }

        protected virtual void OnEnable()
        {
            if (StateMachine == null || IsDead)
                return;

            IsStateMachineRunning = true;
            ChangeState(InitialStateIndex, 0f);
        }

        protected virtual void FixedUpdate()
        {
            if (IsStateMachineRunning)
                StateMachine.UpdateMachine();
        }

        protected virtual void OnDisable()
        {
            StopStateMachine();
            _deathPresentation?.Restore();
            if (IsDead && _visuals != null)
                foreach (var visual in _visuals) visual.enabled = false;
        }

        private void StopStateMachine()
        {
            bool wasRunning = IsStateMachineRunning;
            IsStateMachineRunning = false;
            if (wasRunning)
                StateMachine.CurrentState?.Exit();
        }

        private void HandleDied(DamageContext damage)
        {
            _fatalDamage = damage;
            _deathPending = true;
            StopStateMachine();
        }

        private void HandleHealthChanged(float current, float max)
        {
            if (current < _previousHealth && isActiveAndEnabled)
                _deathPresentation.Flash(hitColor, hitFlashDuration);
            _previousHealth = current;
        }

        private void HandleHealthReset()
        {
            _deathPresentation?.Restore();
            _previousHealth = Health.Current;
        }

        // Non-stomp attacks also finish death after their damage transaction returns.
        private void LateUpdate()
        {
            CompleteDeath();
            _deathPresentation?.Tick(Time.deltaTime, deathLaunchSpeed, deathGravity, deathDuration);
        }

        public void CompleteDeath()
        {
            if (!_deathPending) return;
            _deathPending = false;
            IKillRewardReceiver reward = _fatalDamage.RewardReceiver;
            if (reward == null && _fatalDamage.Source != null)
                reward = _fatalDamage.Source.GetComponentInParent<IKillRewardReceiver>();
            reward?.OnEnemyKilled();
            for (int i = 0; i < _hitboxes.Length; i++) _hitboxes[i].enabled = false;
            _deathPresentation.Begin();
        }

        public void ResetForSpawn()
        {
            if (Health == null) return;
            StopStateMachine();
            _deathPresentation?.Restore();
            SpawnVersion++;
            _deathPending = false;
            _fatalDamage = default;
            transform.localPosition = _spawnLocalPosition;
            Health.ResetHealth();
            for (int i = 0; i < _hitboxes.Length; i++) _hitboxes[i].enabled = _hitboxDefaults[i];
            for (int i = 0; i < _visuals.Length; i++) _visuals[i].enabled = _visualDefaults[i];
            if (isActiveAndEnabled) OnEnable();
        }

        protected virtual void OnDestroy()
        {
            if (Health != null) Health.Died -= HandleDied;
            if (Health != null) Health.HealthChanged -= HandleHealthChanged;
            if (Health != null) Health.Reset -= HandleHealthReset;
            _deathPresentation?.Dispose();
        }

        public void ChangeState(int stateIndex, float transitionDuration = 0.1f)
        {
            if (IsStateMachineRunning)
                StateMachine.ChangeState(stateIndex, transitionDuration);
        }

        protected virtual bool ValidateStates(StateListSO states)
        {
            if (states == null || states.states == null || states.states.Length == 0)
            {
                Debug.LogError($"{GetType().Name} requires an FSM state list.", this);
                return false;
            }

            var indices = new HashSet<int>();
            foreach (StateSO state in states.states)
            {
                Type type = state == null || string.IsNullOrEmpty(state.className)
                    ? null : Type.GetType(state.className);
                if (type == null || type.IsAbstract || !typeof(AbstractEnemyState).IsAssignableFrom(type))
                {
                    Debug.LogError($"{GetType().Name} states must use concrete AbstractEnemyState types.", this);
                    return false;
                }

                if (!indices.Add(state.assetIndex))
                {
                    Debug.LogError($"{GetType().Name} has duplicate state index {state.assetIndex}.", this);
                    return false;
                }
            }

            if (!indices.Contains(InitialStateIndex))
            {
                Debug.LogError($"{GetType().Name} requires initial state index {InitialStateIndex}.", this);
                return false;
            }

            return true;
        }
    }
}
