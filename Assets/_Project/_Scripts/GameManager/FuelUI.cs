using UnityEngine;
using UnityEngine.UIElements;

namespace _Project._Scripts.GameManager
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public class FuelUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform player;
        [SerializeField] private UIDocument uiDocument;
        [SerializeField] private UnityEngine.Camera targetCamera;

        [Header("Position (UI panel units)")]
        [Tooltip("Offset from the player to the bottom center of the gauge. Positive Y points down.")]
        [SerializeField] private Vector2 playerOffset = new Vector2(-178f, 86f);
        [SerializeField] private Vector2 screenPadding = new Vector2(40f, 40f);

        [Header("Size (UI panel units)")]
        [SerializeField, Min(0.1f)] private float uiScale = 1f;
        [SerializeField] private Vector2 gaugeSize = new Vector2(36f, 294f);
        [SerializeField, Min(1f)] private float containerWidth = 60f;
        [SerializeField, Min(1f)] private float fontSize = 33f;
        [SerializeField, Min(0f)] private float textSpacing = 15f;
        [SerializeField, Min(0f)] private float borderWidth = 3.6f;
        [SerializeField, Min(0f)] private float fillInset = 2.4f;

        private VisualElement _root;
        private VisualElement _container;
        private VisualElement _gauge;
        private VisualElement _track;
        private Label _label;
        private VisualElement _fill;
        private UiShaderSurface _fuelCells;
        private float _currentFuel;
        private float _maxFuel;
        private float _fuelRatio;
        private float _nextShaderFrame;
        private bool _dataDirty = true;
        private bool _layoutDirty = true;

        private void OnEnable()
        {
            _root = null;
            _layoutDirty = true;
        }

        private void LateUpdate()
        {
            if (player == null || targetCamera == null || uiDocument == null)
                return;

            if (!ResolveElements())
                return;

            if (_layoutDirty)
                ApplyLayout();
            if (_dataDirty) ApplyFuel();

            UpdatePosition();
            float now = Time.unscaledTime;
            if (_root.resolvedStyle.display != DisplayStyle.None
                && _container.resolvedStyle.visibility == Visibility.Visible && now >= _nextShaderFrame)
            {
                if (_fuelCells.Draw(_fuelRatio, now)) _fill.style.display = DisplayStyle.None;
                else _fill.style.display = DisplayStyle.Flex;
                _nextShaderFrame = now + 1f / 30f;
            }
        }

        private bool ResolveElements()
        {
            VisualElement root = uiDocument.rootVisualElement;
            if (root?.panel == null)
                return false;

            if (_root == root && _container?.panel == root.panel
                && _gauge != null && _track != null && _label != null && _fill != null)
                return true;

            _root = root;
            _container = root.Q<VisualElement>("fuel-container");
            _gauge = _container?.Q<VisualElement>("fuel-gauge");
            _track = _gauge?.Q<VisualElement>(className: "in-game__fuel-track");
            _label = _container?.Q<Label>("fuel-cur");
            _fill = _track?.Q<VisualElement>("fuel-fill");
            _fuelCells?.Dispose();
            _fuelCells = _track != null ? new UiShaderSurface(_track, "FuelCells", 48, 256) : null;
            _nextShaderFrame = 0f;
            _layoutDirty = true;
            _dataDirty = true;
            return _container != null && _gauge != null && _track != null && _label != null && _fill != null;
        }

        public void SetFuel(float current, float max)
        {
            _currentFuel = current;
            _maxFuel = max;
            _dataDirty = true;
        }

        private void ApplyFuel()
        {
            _fuelRatio = _maxFuel > 0f ? Mathf.Clamp01(_currentFuel / _maxFuel) : 0f;
            _fill.style.height = Length.Percent(_fuelRatio * 100f);
            _fill.style.backgroundColor = (Color)(_fuelRatio < 0.25f
                ? new Color32(201, 83, 80, 255) : new Color32(230, 179, 107, 255));
            _label.text = Mathf.CeilToInt(Mathf.Max(0f, _currentFuel)).ToString();
            _dataDirty = false;
        }

        private void ApplyLayout()
        {
            _container.style.width = Mathf.Max(containerWidth, gaugeSize.x) * uiScale;
            _gauge.style.width = gaugeSize.x * uiScale;
            _gauge.style.height = gaugeSize.y * uiScale;
            float border = borderWidth * uiScale;
            _gauge.style.borderLeftWidth = border;
            _gauge.style.borderRightWidth = border;
            _gauge.style.borderTopWidth = border;
            _gauge.style.borderBottomWidth = border;
            float inset = fillInset * uiScale;
            _track.style.left = inset;
            _track.style.right = inset;
            _track.style.top = inset;
            _track.style.bottom = inset;
            _label.style.fontSize = fontSize * uiScale;
            _label.style.marginTop = textSpacing * uiScale;
            _layoutDirty = false;
        }

        private void UpdatePosition()
        {
            VisualElement parent = _container.parent;
            Vector2 available = parent.contentRect.size;
            if (!(available.x > 0f) || !(available.y > 0f))
                return;

            Vector3 screen = targetCamera.WorldToScreenPoint(player.position);
            _container.style.visibility = screen.z > 0f ? Visibility.Visible : Visibility.Hidden;
            if (screen.z <= 0f)
                return;

            Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(_root.panel,
                new Vector2(screen.x, Screen.height - screen.y));
            Vector2 local = parent.WorldToLocal(panelPosition);
            float width = Mathf.Max(containerWidth, gaugeSize.x) * uiScale;
            float height = _container.resolvedStyle.height;
            if (!(height > 0f))
                height = (gaugeSize.y + textSpacing + fontSize * 1.5f) * uiScale;

            float left = local.x + playerOffset.x - width * 0.5f;
            float top = local.y + playerOffset.y - gaugeSize.y * uiScale;
            _container.style.left = Mathf.Clamp(left, screenPadding.x,
                Mathf.Max(screenPadding.x, available.x - screenPadding.x - width));
            _container.style.top = Mathf.Clamp(top, screenPadding.y,
                Mathf.Max(screenPadding.y, available.y - screenPadding.y - height));
        }

        private void OnValidate()
        {
            uiScale = Mathf.Max(0.1f, uiScale);
            gaugeSize = new Vector2(Mathf.Max(1f, gaugeSize.x), Mathf.Max(1f, gaugeSize.y));
            screenPadding = new Vector2(Mathf.Max(0f, screenPadding.x), Mathf.Max(0f, screenPadding.y));
            _layoutDirty = true;
        }

        private void OnDisable()
        {
            _fuelCells?.Dispose();
            _fuelCells = null;
            if (_fill != null) _fill.style.display = DisplayStyle.Flex;
            _root = null;
        }
    }
}
