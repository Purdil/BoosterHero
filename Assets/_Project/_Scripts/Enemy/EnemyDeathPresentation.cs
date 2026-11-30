using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project._Scripts.Enemy
{
    // Owned by Enemy: one common presentation for every enemy type and pooled spawn.
    internal sealed class EnemyDeathPresentation
    {
        private sealed class Surface
        {
            public Renderer Renderer;
            public Material[] Originals, Effects;
            public MaterialPropertyBlock[] Saved, Blocks;
            public Color[] Colors;
            public Color[] Emissions;
            public ShadowCastingMode Shadow;
        }
        private readonly Transform _root;
        private readonly Surface[] _surfaces;
        private readonly Animator[] _animators;
        private readonly float[] _speeds;
        private Vector3 _origin;
        private float _elapsed;
        private bool _active;
        private bool _appearanceActive;
        private float _flashRemaining, _flashDuration;
        private Color _hitColor;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        public EnemyDeathPresentation(Transform root, Renderer[] renderers)
        {
            _root = root;
            _animators = root.GetComponentsInChildren<Animator>(true);
            _speeds = new float[_animators.Length];
            var template = Resources.Load<Material>("EnemyDeathDissolve");
            var surfaces = new List<Surface>();
            if (template == null) Debug.LogError("Enemy death requires Resources/EnemyDeathDissolve.mat", root);
            foreach (var renderer in renderers)
            {
                if (renderer is not MeshRenderer && renderer is not SkinnedMeshRenderer) continue;
                var originals = renderer.sharedMaterials;
                var surface = new Surface { Renderer = renderer, Originals = originals,
                    Effects = new Material[originals.Length], Saved = new MaterialPropertyBlock[originals.Length],
                    Blocks = new MaterialPropertyBlock[originals.Length], Colors = new Color[originals.Length],
                    Emissions = new Color[originals.Length] };
                for (int i = 0; i < originals.Length; i++)
                {
                    var source = originals[i];
                    var effect = template != null ? new Material(template) : new Material(source);
                    effect.name = source.name + " (Enemy Dissolve)";
                    foreach (string property in new[] { "_BaseMap", "_EmissionMap", "_BumpMap" })
                        if (source.HasProperty(property) && effect.HasProperty(property))
                        {
                            effect.SetTexture(property, source.GetTexture(property));
                            effect.SetTextureScale(property, source.GetTextureScale(property));
                            effect.SetTextureOffset(property, source.GetTextureOffset(property));
                        }
                    foreach (string property in new[] { "_Smoothness", "_Metallic", "_Cull", "_BumpScale" })
                        if (source.HasProperty(property) && effect.HasProperty(property)) effect.SetFloat(property, source.GetFloat(property));
                    if (source.HasProperty("_EmissionColor")) effect.SetColor("_EmissionColor", source.GetColor("_EmissionColor"));
                    surface.Effects[i] = effect;
                    surface.Saved[i] = new MaterialPropertyBlock();
                    surface.Blocks[i] = new MaterialPropertyBlock();
                }
                surfaces.Add(surface);
            }
            _surfaces = surfaces.ToArray();
        }

        public void Begin()
        {
            if (_active) return;
            _active = true;
            _elapsed = 0f;
            _origin = _root.position;
            for (int i = 0; i < _animators.Length; i++) { _speeds[i] = _animators[i].speed; _animators[i].speed = 0f; }
            EnsureAppearance();
            foreach (var surface in _surfaces) surface.Renderer.shadowCastingMode = ShadowCastingMode.Off;
            SetAlpha(1f);
        }

        public void Flash(Color color, float duration)
        {
            _hitColor = color;
            _flashDuration = Mathf.Max(0.01f, duration);
            _flashRemaining = _flashDuration;
            EnsureAppearance();
            SetAlpha(1f);
        }

        private void EnsureAppearance()
        {
            if (_appearanceActive) return;
            _appearanceActive = true;
            foreach (var surface in _surfaces)
            {
                surface.Shadow = surface.Renderer.shadowCastingMode;
                for (int i = 0; i < surface.Originals.Length; i++)
                {
                    surface.Renderer.GetPropertyBlock(surface.Saved[i], i);
                    surface.Renderer.GetPropertyBlock(surface.Blocks[i], i);
                    var source = surface.Originals[i];
                    surface.Colors[i] = surface.Saved[i].HasColor(BaseColor) ? surface.Saved[i].GetColor(BaseColor)
                        : source.HasProperty(BaseColor) ? source.GetColor(BaseColor) : Color.white;
                    surface.Emissions[i] = surface.Saved[i].HasColor(EmissionColor) ? surface.Saved[i].GetColor(EmissionColor)
                        : source.HasProperty(EmissionColor) ? source.GetColor(EmissionColor) : Color.black;
                }
                surface.Renderer.sharedMaterials = surface.Effects;
            }
        }

        public void Tick(float deltaTime, float speed, float gravity, float duration)
        {
            if (!_appearanceActive) return;
            _flashRemaining = Mathf.Max(0f, _flashRemaining - deltaTime);
            if (!_active)
            {
                if (_flashRemaining > 0f) SetAlpha(1f); else Restore();
                return;
            }
            _elapsed = Mathf.Min(_elapsed + deltaTime, duration);
            _root.position = _origin + Vector3.up * (speed * _elapsed - 0.5f * gravity * _elapsed * _elapsed);
            float fadeStart = duration * 0.2f;
            float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(fadeStart, duration, _elapsed));
            SetAlpha(alpha);
            if (_elapsed >= duration)
            {
                foreach (var surface in _surfaces) surface.Renderer.enabled = false;
                // Keep the dead instance hidden until its stage returns it to the pool.
                Restore();
            }
        }

        private void SetAlpha(float alpha)
        {
            foreach (var surface in _surfaces)
                for (int i = 0; i < surface.Effects.Length; i++)
                {
                    float flash = _flashDuration > 0f ? _flashRemaining / _flashDuration : 0f;
                    var color = Color.Lerp(surface.Colors[i], _hitColor, flash);
                    color.a = surface.Colors[i].a * alpha;
                    surface.Blocks[i].SetColor(BaseColor, color);
                    surface.Blocks[i].SetColor(EmissionColor, Color.Lerp(surface.Emissions[i], _hitColor * 1.5f, flash));
                    surface.Renderer.SetPropertyBlock(surface.Blocks[i], i);
                }
        }

        public void Restore()
        {
            if (!_appearanceActive) return;
            bool wasDying = _active;
            _active = false;
            _appearanceActive = false;
            _flashRemaining = 0f;
            if (wasDying)
                for (int i = 0; i < _animators.Length; i++) if (_animators[i] != null) _animators[i].speed = _speeds[i];
            foreach (var surface in _surfaces)
            {
                if (surface.Renderer == null) continue;
                surface.Renderer.sharedMaterials = surface.Originals;
                surface.Renderer.shadowCastingMode = surface.Shadow;
                for (int i = 0; i < surface.Saved.Length; i++) surface.Renderer.SetPropertyBlock(surface.Saved[i], i);
            }
        }

        public void Dispose()
        {
            Restore();
            foreach (var surface in _surfaces)
                foreach (var material in surface.Effects) if (material != null) Object.Destroy(material);
        }
    }
}
