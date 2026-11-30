using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace _Project._Scripts.GameManager
{
    // UI Toolkit samples a texture produced by the shader through its regular UI renderer.
    internal sealed class UiShaderSurface : IDisposable
    {
        private static readonly int EffectId = Shader.PropertyToID("_Effect");
        private Material _material;
        private RenderTexture _texture;
        private VisualElement _host;

        public UiShaderSurface(VisualElement host, string shader, int width, int height)
        {
            Shader asset = Resources.Load<Shader>("UI/" + shader);
            if (asset == null || !asset.isSupported || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGB32))
                return;

            _host = host;
            _material = new Material(asset) { hideFlags = HideFlags.HideAndDontSave };
            _texture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
            {
                name = shader + " UI",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
        }

        public bool Draw(float progress, float time, float intensity = 1f, Texture source = null, int pass = 0)
        {
            if (_texture == null) return false;
            if (!_texture.IsCreated())
            {
                if (!_texture.Create()) return false;
                _host.style.backgroundImage = Background.FromRenderTexture(_texture);
            }

            _material.SetVector(EffectId, new Vector4(progress, time, intensity, 0f));
            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(source != null ? source : Texture2D.whiteTexture, _texture, _material, pass);
            RenderTexture.active = previous;
            return true;
        }

        public void Dispose()
        {
            if (_texture == null) return;
            _host.style.backgroundImage = StyleKeyword.Null;
            _texture.Release();
            UnityEngine.Object.Destroy(_texture);
            UnityEngine.Object.Destroy(_material);
            _texture = null;
            _material = null;
            _host = null;
        }
    }
}
