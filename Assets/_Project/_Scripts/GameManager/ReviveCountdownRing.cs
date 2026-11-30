using UnityEngine;
using UnityEngine.UIElements;

namespace _Project._Scripts.GameManager
{
    public sealed class ReviveCountdownRing : VisualElement
    {
        private float _remaining = 1f;
        private bool _warning;
        private float _nextShaderFrame;
        private UiShaderSurface _dial;

        public void SetCountdown(float remaining, float seconds, bool paused)
        {
            float ratio = Mathf.Clamp01(remaining);
            float now = Time.unscaledTime;
            bool warning = seconds <= 3f;
            if (_remaining == ratio && _warning == warning && (paused || !warning || ratio <= 0f) && _nextShaderFrame > 0f)
                return;
            if (ratio > 0f && now < _nextShaderFrame && warning == _warning) return;

            _remaining = ratio;
            _warning = warning;
            _nextShaderFrame = now + 1f / 30f;
            _dial ??= new UiShaderSurface(this, "ReviveDial", 256, 256);
            _drawFallback = !_dial.Draw(_remaining, now, warning ? 1f : 0f);
            MarkDirtyRepaint();
        }

        private bool _drawFallback = true;

        public ReviveCountdownRing()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<DetachFromPanelEvent>(_ => Release());
        }

        internal void Release()
        {
            _dial?.Dispose();
            _dial = null;
            _nextShaderFrame = 0f;
            _drawFallback = true;
        }

        private void Draw(MeshGenerationContext context)
        {
            if (!_drawFallback) return;
            Vector2 center = contentRect.center;
            float radius = Mathf.Min(contentRect.width, contentRect.height) * 0.5f - 18f;
            if (radius <= 0f) return;
            var painter = context.painter2D;
            painter.lineWidth = 26f;
            painter.lineCap = LineCap.Butt;
            painter.strokeColor = new Color32(211, 188, 146, 255);
            painter.BeginPath();
            painter.Arc(center, radius, 0f, 360f);
            painter.Stroke();
            if (_remaining <= 0f) return;
            painter.strokeColor = _warning
                ? new Color32(166, 87, 48, 255) : new Color32(125, 151, 52, 255);
            painter.BeginPath();
            painter.Arc(center, radius, -90f, -90f + 360f * _remaining);
            painter.Stroke();
        }
    }
}
