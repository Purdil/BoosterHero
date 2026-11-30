using System;
using _Project._Scripts.Traversal;
using DevLib.AnimatorSystem;
using DevLib.ModuleSystem;
using UnityEngine;

namespace _Project._Scripts.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerRenderer : Module, IAnimatorRenderer
    {
        [Header("Animation")]
        [SerializeField] private Animator animator;

        [Header("Visual Hierarchy")]
        [SerializeField] private SurfaceAgent surfaceAgent;
        [SerializeField] private Transform visualFacingRoot;
        [SerializeField] private Transform leanPivot;
        [SerializeField] private Material deathEffectMaterial;

        [Header("Horizontal Lean")]
        [SerializeField, Range(0f, 45f)] private float maxLeanAngle = 14f;
        [SerializeField, Min(0.01f)] private float leanSmoothTime = 0.08f;

        public Animator Animator => animator;

        public event Action OnAnimationEnd;
        public event Action OnDamageCast;
        public event Action<Vector2> OnFootstep;

        private Vector2 _movementDirection;
        private Quaternion _initialLeanRotation;
        private float _currentLeanAngle;
        private float _leanAngularVelocity;
        private float _transitionLeanAngle;
        private bool _wasTransitioning;
        private bool _isInitialized;
        private bool _menuIdleActive;
        private AnimatorUpdateMode _previousUpdateMode;
        public const float DeathDuration = 1.45f;
        private bool _deathActive;
        private float _deathStarted;
        private float _previousAnimatorSpeed;
        private Vector3 _initialLeanPosition;
        private Vector3 _initialLeanScale;
        private PlayerDeathEffects _deathEffects;
        private Renderer[] _bodyRenderers;
        private UnityEngine.Rendering.ShadowCastingMode[] _shadowModes;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            if (surfaceAgent == null)
                surfaceAgent = owner.GetComponent<SurfaceAgent>();

            if (visualFacingRoot == null)
                visualFacingRoot = transform;

            if (surfaceAgent == null || leanPivot == null)
            {
                Debug.LogError(
                    $"{nameof(PlayerRenderer)} requires a {nameof(SurfaceAgent)} and a lean pivot.",
                    this);
                enabled = false;
                return;
            }

            _initialLeanRotation = leanPivot.localRotation;
            _initialLeanPosition = leanPivot.localPosition;
            _initialLeanScale = leanPivot.localScale;
            _bodyRenderers = leanPivot.GetComponentsInChildren<Renderer>(true);
            _shadowModes = new UnityEngine.Rendering.ShadowCastingMode[_bodyRenderers.Length];
            for (int i = 0; i < _bodyRenderers.Length; i++) _shadowModes[i] = _bodyRenderers[i].shadowCastingMode;
            if (deathEffectMaterial != null) _deathEffects = new PlayerDeathEffects(visualFacingRoot, deathEffectMaterial);
            _isInitialized = true;
        }

        private void LateUpdate()
        {
            if (!_isInitialized)
                return;

            if (_deathActive)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - _deathStarted) / DeathDuration);
                float launch = 1f - Mathf.Pow(1f - Mathf.Min(1f, t / 0.22f), 3f);
                float slide = Mathf.Pow(Mathf.Max(0f, (t - 0.24f) / 0.76f), 2f) * 5.4f;
                float impact = Mathf.Sin(Mathf.Min(1f, t / 0.18f) * Mathf.PI);
                float shrink = 1f - Mathf.Max(0f, (t - 0.78f) / 0.22f) * 0.65f;
                leanPivot.localRotation = _initialLeanRotation * Quaternion.Euler(-t * 1.25f * Mathf.Rad2Deg, 0f, -(0.28f + t * 1.15f) * Mathf.Rad2Deg);
                // Unity faces the camera along local -Z; Three.js uses +Z.
                leanPivot.localPosition = _initialLeanPosition + new Vector3(0f, launch * 0.2f - slide, -launch * 1.9f);
                leanPivot.localScale = Vector3.Scale(_initialLeanScale, new Vector3(1f + impact * 0.34f, 1f - impact * 0.18f, 1f) * shrink);
                _deathEffects?.Update(t, launch, slide);
                return;
            }

            SurfaceTraversalSnapshot snapshot = surfaceAgent.GetRenderSnapshot();
            if (snapshot.Surface != null)
            {
                float viewYaw = snapshot.Surface.EvaluateViewYaw(snapshot);
                visualFacingRoot.rotation = Quaternion.Euler(0f, viewYaw, 0f);
            }

            if (snapshot.IsTransitioning && !_wasTransitioning)
                _transitionLeanAngle = _currentLeanAngle;

            float targetLeanAngle = snapshot.IsTransitioning
                ? _transitionLeanAngle
                : Mathf.Clamp(
                    -_movementDirection.x * maxLeanAngle,
                    -maxLeanAngle,
                    maxLeanAngle);

            _currentLeanAngle = Mathf.SmoothDampAngle(
                _currentLeanAngle,
                targetLeanAngle,
                ref _leanAngularVelocity,
                leanSmoothTime);
            _currentLeanAngle = Mathf.Clamp(
                Mathf.DeltaAngle(0f, _currentLeanAngle),
                -maxLeanAngle,
                maxLeanAngle);

            leanPivot.localRotation = _initialLeanRotation
                                      * Quaternion.AngleAxis(
                                          _currentLeanAngle,
                                          Vector3.forward);
            _wasTransitioning = snapshot.IsTransitioning;
        }

        public void RenderClip(int clipHash)
        {
            if (animator == null || clipHash == 0)
                return;

            animator.Play(clipHash, 0, 0f);
        }

        public void BeginMenuIdle(int clipHash)
        {
            EndDeath();
            if (animator == null || clipHash == 0) return;
            if (!_menuIdleActive) _previousUpdateMode = animator.updateMode;
            _menuIdleActive = true;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            _movementDirection = Vector2.zero;
            _currentLeanAngle = _leanAngularVelocity = 0f;
            if (leanPivot != null) leanPivot.localRotation = _initialLeanRotation;
            animator.Play(clipHash, 0, 0f);
            animator.Update(0f);
        }

        public void EndMenuIdle()
        {
            if (!_menuIdleActive) return;
            if (animator != null) animator.updateMode = _previousUpdateMode;
            _menuIdleActive = false;
        }

        public void BeginDeath()
        {
            if (!_isInitialized || _deathActive) return;
            EndMenuIdle();
            _deathActive = true;
            _deathStarted = Time.unscaledTime;
            _movementDirection = Vector2.zero;
            if (animator != null)
            {
                _previousAnimatorSpeed = animator.speed;
                animator.speed = 0f;
            }
            foreach (var bodyRenderer in _bodyRenderers) bodyRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void EndDeath()
        {
            if (!_deathActive) return;
            _deathActive = false;
            if (animator != null) animator.speed = _previousAnimatorSpeed;
            if (leanPivot != null)
            {
                leanPivot.localRotation = _initialLeanRotation;
                leanPivot.localPosition = _initialLeanPosition;
                leanPivot.localScale = _initialLeanScale;
            }
            _deathEffects?.Hide();
            for (int i = 0; i < _bodyRenderers.Length; i++) _bodyRenderers[i].shadowCastingMode = _shadowModes[i];
            _currentLeanAngle = _leanAngularVelocity = 0f;
        }

        public void RenderClipIfNotPlaying(int clipHash)
        {
            if (animator == null || clipHash == 0 || IsPlaying(clipHash))
                return;

            RenderClip(clipHash);
        }

        private void OnDestroy() => _deathEffects?.Dispose();

        public void PlayClip(int clipHash, float normalizedTime, float crossFadeDuration, int layerIndex = 0)
        {
            if (animator == null || clipHash == 0)
                return;
            if (crossFadeDuration <= 0f)
                animator.Play(clipHash, layerIndex, normalizedTime);
            else
                animator.CrossFadeInFixedTime(clipHash, crossFadeDuration, layerIndex,
                    normalizedTime == 0f ? 0f : normalizedTime * GetClipLength(clipHash));
        }

        private float GetClipLength(int clipHash)
        {
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
                if (Animator.StringToHash(clip.name) == clipHash)
                    return clip.length;
            return 0f;
        }

        public void SetMovementDirection(Vector2 dir)
        {
            _movementDirection = new Vector2(
                Mathf.Clamp(dir.x, -1f, 1f),
                Mathf.Clamp(dir.y, -1f, 1f));
        }

        public Vector2 GetFacingDirection()
        {
            return _movementDirection;
        }

        public void NotifyAnimationEnd()
        {
            OnAnimationEnd?.Invoke();
        }

        public void NotifyDamageCast()
        {
            OnDamageCast?.Invoke();
        }

        public void NotifyFootstep(Vector2 direction)
        {
            OnFootstep?.Invoke(direction);
        }

        private bool IsPlaying(int clipHash)
        {
            AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(0);
            if (Matches(current, clipHash))
                return true;

            return animator.IsInTransition(0)
                   && Matches(animator.GetNextAnimatorStateInfo(0), clipHash);
        }

        private static bool Matches(AnimatorStateInfo state, int clipHash)
        {
            return state.shortNameHash == clipHash || state.fullPathHash == clipHash;
        }
    }
}
