using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace _Project._Scripts.GameManager
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument), typeof(FuelUI))]
    public sealed class InGameUI : MonoBehaviour, IInGameView
    {
        public event Action SettingsRequested;
        public event Action ResumeRequested;
        public event Action ReturnToMenuConfirmed;

        private UIDocument _document;
        private FuelUI _fuelView;
        private VisualElement _root;
        private Label _current;
        private Label _best;
        private VisualElement _newRecord;
        private bool _visible;
        private string _currentText = "0m";
        private string _bestText = "최고 기록 0m";
        private bool _isNewRecord;
        private VisualElement _scoreContainer;
        private float _scorePulseAt = float.NegativeInfinity;
        private float _recordPulseAt = float.NegativeInfinity;
        private int _scoreStep;
        private Button _settingsButton;
        private Button _resumeButton;
        private Button _returnButton;
        private Button _cancelButton;
        private Button _confirmButton;
        private AudioSettingsView _audioSettings;
        private VisualElement _settingsOverlay;
        private VisualElement _settingsSafeArea;
        private VisualElement _settingsCard;
        private VisualElement _returnConfirmation;
        private GameFlowState _state;
        private bool _confirmingReturn;

        private void OnEnable()
        {
            _document = GetComponent<UIDocument>();
            _fuelView = GetComponent<FuelUI>();
            Resolve();
        }

        private void OnDisable()
        {
            UnbindSettings();
            _root = null;
        }

        private void LateUpdate()
        {
            Resolve();
            if (_visible)
            {
                ApplyLayout();
                if (_scoreContainer == null || _newRecord == null) return;
                float now = Time.unscaledTime;
                float entry = UiMotion.Overshoot((now - _scorePulseAt) / 0.24f);
                UiMotion.Pose(_scoreContainer, -_current.resolvedStyle.fontSize * 0.24f * (1f - entry),
                    0.88f + 0.12f * entry);
                float badge = UiMotion.Overshoot((now - _recordPulseAt) / 0.34f);
                UiMotion.Pose(_newRecord, -14f * (1f - badge), 0.64f + 0.36f * badge,
                    Mathf.Clamp01((now - _recordPulseAt) / 0.09f));
            }
        }

        private void Resolve()
        {
            var root = _document != null ? _document.rootVisualElement : null;
            if (root == null || (_root == root && _current?.panel == root.panel && _current?.parent != null)) return;
            UnbindSettings();
            _root = root;
            _current = root.Q<Label>("score-cur");
            _best = root.Q<Label>("score-max");
            _newRecord = root.Q("score-new");
            _scoreContainer = root.Q("score-container");
            BindSettings(root);
            Apply();
            ApplySettings();
        }

        public void SetGameplayState(GameFlowState state)
        {
            if (_state == GameFlowState.Paused && state != GameFlowState.Paused) PlayerPrefs.Save();
            _state = state;
            if (state != GameFlowState.Paused) _confirmingReturn = false;
            Resolve();
            if (state == GameFlowState.Paused) _audioSettings?.Refresh();
            ApplySettings();
        }

        internal bool IsSettingsPress(Vector2 screenPosition)
        {
            if (!isActiveAndEnabled || _state != GameFlowState.Playing || _settingsButton?.panel == null)
                return false;
            screenPosition.y = Screen.height - screenPosition.y;
            Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(_settingsButton.panel, screenPosition);
            return _settingsButton.worldBound.Contains(panelPosition);
        }

        private void BindSettings(VisualElement root)
        {
            _settingsButton = root.Q<Button>("in-game-settings");
            _resumeButton = root.Q<Button>("settings-resume");
            _returnButton = root.Q<Button>("settings-return");
            _cancelButton = root.Q<Button>("settings-cancel-return");
            _confirmButton = root.Q<Button>("settings-confirm-return");
            _settingsOverlay = root.Q("settings-overlay");
            _settingsSafeArea = root.Q("settings-safe-area");
            _settingsCard = root.Q("settings-card");
            _returnConfirmation = root.Q("settings-return-confirmation");
            _audioSettings = new AudioSettingsView(root);
            _audioSettings.Refresh();

            if (_settingsButton != null) _settingsButton.clicked += OpenSettings;
            if (_resumeButton != null) _resumeButton.clicked += Resume;
            if (_returnButton != null) _returnButton.clicked += ShowReturnConfirmation;
            if (_cancelButton != null) _cancelButton.clicked += CancelReturn;
            if (_confirmButton != null) _confirmButton.clicked += ConfirmReturn;
        }

        private void UnbindSettings()
        {
            if (_settingsButton != null) _settingsButton.clicked -= OpenSettings;
            if (_resumeButton != null) _resumeButton.clicked -= Resume;
            if (_returnButton != null) _returnButton.clicked -= ShowReturnConfirmation;
            if (_cancelButton != null) _cancelButton.clicked -= CancelReturn;
            if (_confirmButton != null) _confirmButton.clicked -= ConfirmReturn;
            _audioSettings?.Dispose();
            _audioSettings = null;
        }

        private void OpenSettings() => SettingsRequested?.Invoke();
        private void Resume() => ResumeRequested?.Invoke();
        private void ConfirmReturn() => ReturnToMenuConfirmed?.Invoke();

        private void ShowReturnConfirmation()
        {
            _confirmingReturn = true;
            ApplySettings();
        }

        private void CancelReturn()
        {
            _confirmingReturn = false;
            ApplySettings();
        }

        private void ApplySettings()
        {
            if (_settingsButton == null || _settingsOverlay == null || _settingsCard == null || _returnConfirmation == null)
                return;
            bool paused = _state == GameFlowState.Paused;
            _settingsButton.style.display = _state == GameFlowState.Playing ? DisplayStyle.Flex : DisplayStyle.None;
            _settingsOverlay.style.display = paused ? DisplayStyle.Flex : DisplayStyle.None;
            _settingsCard.style.display = _confirmingReturn ? DisplayStyle.None : DisplayStyle.Flex;
            _returnConfirmation.style.display = _confirmingReturn ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void SetVisible(bool visible)
        {
            if (visible && !_visible) _scorePulseAt = Time.unscaledTime;
            _visible = visible;
            Resolve();
            Apply();
        }

        public void SetScore(string current, string best, bool newRecord)
        {
            if (current.Length > 1 && int.TryParse(current.AsSpan(0, current.Length - 1), out int meters))
            {
                int step = meters / 10;
                if (_visible && step > _scoreStep) _scorePulseAt = Time.unscaledTime;
                _scoreStep = step;
            }
            if (newRecord && !_isNewRecord) _recordPulseAt = Time.unscaledTime;
            _currentText = current;
            _bestText = best;
            _isNewRecord = newRecord;
            Resolve();
            Apply();
        }

        public void SetFuel(float current, float max) => _fuelView.SetFuel(current, max);

        private void ApplyLayout()
        {
            if (_root?.panel == null || _scoreContainer == null || Screen.width <= 0 || Screen.height <= 0) return;
            Rect safe = Screen.safeArea;
            if (safe.width <= 0 || safe.height <= 0) safe = new Rect(0, 0, Screen.width, Screen.height);
            Vector2 a = _root.WorldToLocal(RuntimePanelUtils.ScreenToPanel(_root.panel,
                new Vector2(safe.xMin, Screen.height - safe.yMax)));
            Vector2 b = _root.WorldToLocal(RuntimePanelUtils.ScreenToPanel(_root.panel,
                new Vector2(safe.xMax, Screen.height - safe.yMin)));
            float unit = Mathf.Min((b.x - a.x) / 1080f, (b.y - a.y) / 1920f);
            float width = 500f * unit;
            _scoreContainer.style.left = (a.x + b.x - width) * 0.5f;
            _scoreContainer.style.top = a.y + 40f * unit;
            _scoreContainer.style.width = width;
            _scoreContainer.style.height = 170f * unit;
            _current.style.fontSize = 92f * unit;
            _current.style.paddingBottom = 10f * unit;
            _newRecord.style.width = 120f * unit;
            _newRecord.style.height = 60f * unit;
            _newRecord.style.right = -20f * unit;
            _newRecord.style.top = -16f * unit;

            if (_settingsButton == null || _settingsSafeArea == null) return;
            _settingsButton.style.left = b.x - 172f * unit;
            _settingsButton.style.top = a.y + 40f * unit;
            _settingsButton.style.width = 132f * unit;
            _settingsButton.style.height = 136f * unit;
            _settingsSafeArea.style.left = a.x;
            _settingsSafeArea.style.top = a.y;
            _settingsSafeArea.style.width = b.x - a.x;
            _settingsSafeArea.style.height = b.y - a.y;
        }

        private void Apply()
        {
            if (_root == null) return;
            _root.style.display = _visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (_current != null) _current.text = _currentText;
            if (_best != null) _best.text = _bestText;
            if (_newRecord != null) _newRecord.style.display = _isNewRecord ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
