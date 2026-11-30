using _Project._Scripts.Combat;
using DevLib.ModuleSystem;
using UnityEngine;

namespace _Project._Scripts.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerHitFeedback : Module, IAfterInitModule
    {
        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private Material feedbackMaterial;
        [SerializeField, ColorUsage(false, true)] private Color hitColor = new(1f, 0.04f, 0.02f, 1f);
        [SerializeField, Min(0.01f)] private float flashDuration = 0.14f;
        [SerializeField, Min(0.04f)] private float blinkPeriod = 0.24f;
        [SerializeField, Range(0.05f, 0.9f)] private float minimumAlpha = 0.32f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private HealthModule _health;
        private DamageReceiver _damageReceiver;
        private Material[] _originalMaterials, _effectMaterials;
        private MaterialPropertyBlock[] _savedBlocks, _effectBlocks;
        private Color[] _baseColors, _emissionColors;
        private float _previousHealth, _flashEndsAt, _blinkStartedAt;
        private bool _initialized, _subscribed, _active, _hitPending;

        public void AfterInit()
        {
            _health = _owner.GetModule<HealthModule>();
            _damageReceiver = _owner.GetModule<DamageReceiver>();
            if (_health == null || _damageReceiver == null || targetRenderer == null || feedbackMaterial == null)
            {
                Debug.LogError("PlayerHitFeedback requires health, damage receiver, a renderer and a dithered feedback material.", this);
                enabled = false;
                return;
            }
            _originalMaterials = targetRenderer.sharedMaterials;
            int count = _originalMaterials.Length;
            _effectMaterials = new Material[count];
            _savedBlocks = new MaterialPropertyBlock[count];
            _effectBlocks = new MaterialPropertyBlock[count];
            _baseColors = new Color[count];
            _emissionColors = new Color[count];
            for (int i = 0; i < count; i++)
            {
                Material source = _originalMaterials[i];
                var effect = new Material(feedbackMaterial) { name = source.name + " (Player Hit Feedback)" };
                if (source.HasProperty(BaseMap))
                {
                    effect.SetTexture(BaseMap, source.GetTexture(BaseMap));
                    effect.SetTextureScale("_BaseMap", source.GetTextureScale("_BaseMap"));
                    effect.SetTextureOffset("_BaseMap", source.GetTextureOffset("_BaseMap"));
                }
                _effectMaterials[i] = effect;
                _savedBlocks[i] = new MaterialPropertyBlock();
                _effectBlocks[i] = new MaterialPropertyBlock();
            }
            _initialized = true;
            _previousHealth = _health.Current;
            if (isActiveAndEnabled) Subscribe();
        }

        private void OnEnable()
        {
            if (!_initialized) return;
            _previousHealth = _health.Current;
            Subscribe();
        }

        private void Subscribe()
        {
            if (_subscribed) return;
            _health.HealthChanged += OnHealthChanged;
            _health.Reset += OnReset;
            _subscribed = true;
        }

        private void OnHealthChanged(float current, float max)
        {
            if (current < _previousHealth)
            {
                _flashEndsAt = Time.unscaledTime + flashDuration;
                // Start the fade at full visibility as the red flash ends.
                _blinkStartedAt = Time.time + flashDuration;
                _hitPending = true;
                ApplyEffect(1f, 1f);
            }
            _previousHealth = current;
        }

        private void LateUpdate()
        {
            if (!_initialized || !_hitPending) return;
            // A fatal hit stops game time; its single red flash must still finish.
            if (Time.unscaledTime < _flashEndsAt)
            {
                float flash = Mathf.Clamp01((_flashEndsAt - Time.unscaledTime) / flashDuration);
                ApplyEffect(flash, 1f);
            }
            else if (!_health.IsDead && _damageReceiver.IsInvulnerable)
            {
                // Match the actual scaled-time immunity, including pauses/extensions.
                float wave = 0.5f + 0.5f * Mathf.Cos((Time.time - _blinkStartedAt) * (2f * Mathf.PI / blinkPeriod));
                ApplyEffect(0f, Mathf.Lerp(minimumAlpha, 1f, wave));
            }
            else
            {
                _hitPending = false;
                RestoreAppearance();
            }
        }

        private void ApplyEffect(float flash, float alpha)
        {
            if (targetRenderer == null) return;
            if (!_active)
            {
                for (int i = 0; i < _originalMaterials.Length; i++)
                {
                    targetRenderer.GetPropertyBlock(_savedBlocks[i], i);
                    targetRenderer.GetPropertyBlock(_effectBlocks[i], i);
                    _baseColors[i] = _savedBlocks[i].HasColor(BaseColor) ? _savedBlocks[i].GetColor(BaseColor)
                        : _originalMaterials[i].GetColor(BaseColor);
                    _emissionColors[i] = _savedBlocks[i].HasColor(EmissionColor) ? _savedBlocks[i].GetColor(EmissionColor)
                        : _originalMaterials[i].GetColor(EmissionColor);
                }
                targetRenderer.sharedMaterials = _effectMaterials;
                _active = true;
            }
            for (int i = 0; i < _effectMaterials.Length; i++)
            {
                Color color = Color.Lerp(_baseColors[i], hitColor, flash);
                color.a = _baseColors[i].a * alpha;
                _effectBlocks[i].SetColor(BaseColor, color);
                // Emission keeps the flash red even on dark areas of the texture atlas.
                _effectBlocks[i].SetColor(EmissionColor, Color.Lerp(_emissionColors[i], hitColor * 1.5f, flash));
                targetRenderer.SetPropertyBlock(_effectBlocks[i], i);
            }
        }

        private void OnReset()
        {
            _previousHealth = _health.Current;
            _hitPending = false;
            RestoreAppearance();
        }

        private void RestoreAppearance()
        {
            if (!_active) return;
            if (targetRenderer != null)
            {
                targetRenderer.sharedMaterials = _originalMaterials;
                for (int i = 0; i < _savedBlocks.Length; i++) targetRenderer.SetPropertyBlock(_savedBlocks[i], i);
            }
            _active = false;
        }

        private void OnDisable()
        {
            if (_subscribed)
            {
                _health.HealthChanged -= OnHealthChanged;
                _health.Reset -= OnReset;
                _subscribed = false;
            }
            _hitPending = false;
            RestoreAppearance();
        }

        private void OnDestroy()
        {
            OnDisable();
            if (_effectMaterials != null)
                foreach (Material material in _effectMaterials) if (material != null) Destroy(material);
        }
    }
}
