using System;
using LitMotion;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace _Project._Scripts.GameManager
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class MainMenuUI : MonoBehaviour, IMainMenuView
    {
        private const float TitleImpactTime = 0.22f;
        private const float TitleIntroDuration = 0.82f;
        [SerializeField, Min(0.05f)] private float exitDuration = 0.42f;
        public event Action StartRequested;
        public event Action ExitCancelled;

        private UIDocument _document;
        private VisualElement _root;
        private VisualElement _safeArea;
        private VisualElement _topbar;
        private VisualElement _currency;
        private Label _currencyValue;
        private Button _settings;
        private Button _closeSettings;
        private VisualElement _settingsOverlay;
        private VisualElement _settingsSafeArea;
        private AudioSettingsView _audioSettings;
        private AccountSettingsView _accountSettings;
        private bool _settingsOpen;
        private VisualElement _settingsIcon;
        private VisualElement _brand;
        private VisualElement _logo;
        private VisualElement _titleImpactHost;
        private VisualElement _titleGlintHost;
        private VisualElement _best;
        private Label _bestCaption;
        private Label _bestValue;
        private VisualElement _actions;
        private VisualElement _start;
        private VisualElement _navigation;
        private Button _startButton;
        private UiShaderSurface _startShine;
        private UiShaderSurface _titleImpact;
        private UiShaderSurface _titleGlint;
        private MotionHandle _exitMotion;
        private float _exitProgress;
        private float _enteredAt;
        private float _titleIntroElapsed;
        private float _nextShineFrame;
        private float _nextTitleEffectFrame;
        private bool _shineVisible;
        private bool _exitPlaying;
        private bool _visible = true;
        private bool _titleIntroPending;
        private bool _titleIntroPlaying;
        private bool _startEnabled;
        private string _bestText = "0m";
        private string _currencyText = "0";
        private Vector2Int _lastScreenSize;
        private Rect _lastSafeArea;
        private bool _layoutDirty;

        private void OnEnable()
        {
            Screen.orientation = ScreenOrientation.Portrait;
            _document = GetComponent<UIDocument>();
            _layoutDirty = true;
            _enteredAt = Time.unscaledTime;
            _titleIntroPending = true;
            ResolveElements();
        }

        private void LateUpdate()
        {
            if (!ResolveElements() || _root.panel == null) return;
            var size = new Vector2Int(Screen.width, Screen.height);
            if (_layoutDirty || size != _lastScreenSize || Screen.safeArea != _lastSafeArea)
            {
                _lastScreenSize = size;
                _lastSafeArea = Screen.safeArea;
                ApplyScreenLayout();
            }
            if (!_visible) return;
            float now = Time.unscaledTime;
            if (_titleIntroPlaying)
            {
                // On cold launches a stalled frame can take longer than the entire intro.
                if (Application.isEditor || SplashScreen.isFinished)
                    _titleIntroElapsed += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            }
            if (!_exitPlaying && (_titleIntroPlaying || now - _enteredAt <= 0.45f)) ApplyExitProgress();
            if (_titleIntroPlaying) return;
            float sweep = _exitPlaying
                ? Mathf.Clamp01(_exitProgress / 0.45f)
                : Mathf.Repeat(now - _enteredAt + 2.35f, 2.8f) / 0.72f;
            bool shine = sweep < 1f;
            if (now >= _nextShineFrame && (shine || _shineVisible))
            {
                _nextShineFrame = now + 1f / 30f;
                _startShine?.Draw(Mathf.Clamp01(sweep), now, _exitPlaying ? 1.45f : 0.85f);
                _shineVisible = shine;
            }
        }

        private bool ResolveElements()
        {
            VisualElement root = _document != null ? _document.rootVisualElement : null;
            if (root == null) return false;
            if (_root == root && _safeArea?.panel == root.panel && _safeArea?.parent != null) return true;
            if (_startButton != null) _startButton.clicked -= OnStartClicked;
            UnbindSettings();
            if (_root != null) _root.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            _startShine?.Dispose();
            ReleaseTitleEffects();
            _root = root;
            _safeArea = root.Q("main-menu-safe-area");
            _topbar = root.Q("main-menu-topbar");
            _currency = root.Q("main-menu-currency");
            _currencyValue = root.Q<Label>("main-menu-currency-value");
            _settings = root.Q<Button>("main-menu-settings");
            _closeSettings = root.Q<Button>("title-settings-close");
            _settingsOverlay = root.Q("title-settings-overlay");
            _settingsSafeArea = root.Q("title-settings-safe-area");
            if (_settings != null) _settings.clicked += OnOpenSettings;
            if (_closeSettings != null) _closeSettings.clicked += OnCloseSettings;
            if (_settingsOverlay != null) _audioSettings = new AudioSettingsView(_settingsOverlay);
            _settingsIcon = root.Q("main-menu-settings-icon");
            _brand = root.Q("main-menu-brand");
            _logo = root.Q("main-menu-logo");
            _titleImpactHost = root.Q("main-menu-title-impact");
            _titleGlintHost = root.Q("main-menu-title-glint");
            _best = root.Q("main-menu-best");
            _bestCaption = root.Q<Label>("main-menu-best-caption");
            _bestValue = root.Q<Label>("main-menu-best-value");
            _actions = root.Q("main-menu-actions");
            _start = root.Q("main-menu-start");
            _startButton = root.Q<Button>("main-menu-start");
            if (_startButton != null) _startButton.clicked += OnStartClicked;
            var shine = root.Q("main-menu-start-shine");
            _startShine = shine != null ? new UiShaderSurface(shine, "LaunchShine", 256, 80) : null;
            _nextShineFrame = 0f;
            _shineVisible = false;
            _navigation = root.Q("main-menu-navigation");
            _root.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            _layoutDirty = true;
            _root.style.display = _visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (_bestValue != null) _bestValue.text = _bestText;
            if (_currencyValue != null) _currencyValue.text = _currencyText;
            _startButton?.SetEnabled(_startEnabled);
            return _safeArea != null && _topbar != null && _currency != null && _currencyValue != null
                && _settings != null && _settingsIcon != null && _brand != null && _logo != null
                && _best != null && _bestCaption != null && _bestValue != null && _actions != null
                && _start != null && _navigation != null;
        }

        private void OnGeometryChanged(GeometryChangedEvent evt) => _layoutDirty = true;

        private void OnStartClicked()
        {
            if (isActiveAndEnabled && _startEnabled && !_settingsOpen) StartRequested?.Invoke();
        }

        private void OnOpenSettings()
        {
            if (!_visible || _settingsOpen || _exitPlaying || _settingsOverlay == null) return;
            _settingsOpen = true;
            _audioSettings.Refresh();
            _accountSettings ??= new AccountSettingsView(_settingsOverlay);
            _accountSettings.Open();
            _settingsOverlay.style.display = DisplayStyle.Flex;
            _safeArea.SetEnabled(false);
        }

        private void OnCloseSettings()
        {
            if (!_settingsOpen) return;
            _settingsOpen = false;
            _accountSettings?.Close();
            _settingsOverlay.style.display = DisplayStyle.None;
            _safeArea.SetEnabled(true);
            PlayerPrefs.Save();
        }

        private void UnbindSettings()
        {
            OnCloseSettings();
            if (_settings != null) _settings.clicked -= OnOpenSettings;
            if (_closeSettings != null) _closeSettings.clicked -= OnCloseSettings;
            _audioSettings?.Dispose();
            _audioSettings = null;
            _accountSettings?.Dispose();
            _accountSettings = null;
        }

        public void SetVisible(bool visible)
        {
            if (visible && !_visible) _enteredAt = Time.unscaledTime;
            _visible = visible;
            if (!visible)
            {
                OnCloseSettings();
                EndTitleIntro();
                CancelExit();
            }
            if (ResolveElements()) _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (visible && !_exitPlaying) ApplyExitProgress();
            _layoutDirty = true;
        }

        public void SetStartEnabled(bool value)
        {
            _startEnabled = value;
            if (ResolveElements()) _startButton.SetEnabled(value);
        }

        public void SetBestScore(string text)
        {
            _bestText = text;
            if (ResolveElements()) _bestValue.text = text;
        }

        public void SetCurrency(string text)
        {
            _currencyText = text;
            if (ResolveElements()) _currencyValue.text = text;
        }

        public void PlayExit(Action completed)
        {
            EndTitleIntro();
            CancelExit();
            if (!isActiveAndEnabled || !ResolveElements() || _root.panel == null)
            {
                ExitCancelled?.Invoke();
                return;
            }
            _exitPlaying = true;
            _exitMotion = LMotion.Create(0f, 1f, exitDuration)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(() =>
                {
                    _exitPlaying = false;
                    completed?.Invoke();
                })
                .Bind(this, (value, view) =>
                {
                    view._exitProgress = value;
                    view.ApplyExitProgress();
                });
        }

        public void CancelExit()
        {
            _exitMotion.TryCancel();
            _exitPlaying = false;
            _exitProgress = 0f;
            ApplyExitProgress();
        }

        private void ApplyExitProgress()
        {
            if (_topbar == null || _brand == null || _actions == null || _root == null) return;
            float height = _root.resolvedStyle.height;
            if (!(height > 0f)) return;
            if (_exitPlaying)
            {
                float windup = Mathf.Sin(Mathf.Clamp01(_exitProgress / 0.22f) * Mathf.PI);
                float launch = Mathf.Clamp01((_exitProgress - 0.14f) / 0.86f);
                float travel = launch * launch;
                float opacity = 1f - Mathf.InverseLerp(0.46f, 0.92f, launch);
                UiMotion.Pose(_topbar, height * (0.015f * windup - 0.35f * travel), 1f, opacity);
                UiMotion.Pose(_brand, height * (0.025f * windup - 0.65f * travel), 1f - 0.07f * windup, opacity);
                UiMotion.Pose(_actions, height * (-0.019f * windup + 0.55f * travel), 1f - 0.055f * windup, opacity);
                return;
            }

            float elapsed = Time.unscaledTime - _enteredAt;
            if (_titleIntroPlaying)
            {
                ApplyTitleIntro(_titleIntroElapsed, height);
                return;
            }
            ApplyEntrance(_topbar, elapsed, -height * 0.045f);
            ApplyEntrance(_brand, elapsed - 0.035f, -height * 0.08f);
            ApplyEntrance(_actions, elapsed - 0.09f, height * 0.10f);
        }

        private void ApplyTitleIntro(float elapsed, float height)
        {
            float drop = Mathf.Clamp01((elapsed - 0.035f) / (TitleImpactTime - 0.035f));
            float landing = Mathf.Pow(drop, 1.65f);
            float impactElapsed = Mathf.Max(0f, elapsed - TitleImpactTime);
            float squash = Mathf.SmoothStep(0f, 1f, impactElapsed / 0.055f)
                           * (1f - Mathf.SmoothStep(0f, 1f, (impactElapsed - 0.055f) / 0.15f));
            float rebound = Mathf.Sin(Mathf.Clamp01((impactElapsed - 0.055f) / 0.22f) * Mathf.PI);
            float scale = Mathf.Lerp(0.72f, 1.10f, landing)
                          - 0.10f * Mathf.SmoothStep(0f, 1f, impactElapsed / 0.23f);
            _logo.style.translate = new Translate(0f, height * (-0.16f * (1f - landing) - 0.012f * rebound), 0f);
            _logo.style.scale = new Scale(new Vector3(scale + 0.07f * squash, scale - 0.16f * squash, 1f));
            _logo.style.rotate = new Rotate(new Angle(-4f * (1f - landing)));
            _logo.style.opacity = Mathf.SmoothStep(0f, 1f, (elapsed - 0.035f) / 0.095f);

            ApplyEntrance(_best, elapsed - 0.30f, height * 0.023f);
            ApplyEntrance(_topbar, elapsed - 0.30f, -height * 0.045f);
            ApplyEntrance(_actions, elapsed - 0.39f, height * 0.065f);
            DrawTitleEffects(elapsed, impactElapsed);
            if (elapsed >= TitleIntroDuration) EndTitleIntro();
        }

        private void DrawTitleEffects(float elapsed, float impactElapsed)
        {
            if (elapsed < TitleImpactTime || elapsed < _nextTitleEffectFrame) return;
            _nextTitleEffectFrame = elapsed + 1f / 30f;
            if (_titleImpactHost != null)
            {
                _titleImpact ??= new UiShaderSurface(_titleImpactHost, "TitleIntro", 480, 288);
                float progress = Mathf.Clamp01(impactElapsed / 0.43f);
                _titleImpact.Draw(progress, 0f, 1.25f);
            }

            if (_titleGlintHost == null || impactElapsed < 0.045f) return;
            Background background = _logo.resolvedStyle.backgroundImage;
            Texture source = background.texture != null ? background.texture : background.sprite?.texture;
            float logoHeight = _logo.resolvedStyle.height;
            if (source == null || !(logoHeight > 0f)) return;
            float fit = Mathf.Min(1f, _logo.resolvedStyle.width * source.height / (source.width * logoHeight));
            _titleGlint ??= new UiShaderSurface(_titleGlintHost, "TitleIntro", 512, 240);
            float sweep = Mathf.Clamp01((impactElapsed - 0.045f) / 0.43f);
            _titleGlint.Draw(sweep, fit, 1.1f, source, pass: 1);
        }

        private void EndTitleIntro()
        {
            _titleIntroPending = false;
            if (!_titleIntroPlaying) return;
            _titleIntroPlaying = false;
            ReleaseTitleEffects();
            if (_logo != null)
            {
                UiMotion.Pose(_logo, 0f, 1f);
                _logo.style.rotate = StyleKeyword.Null;
            }
            if (_best != null) UiMotion.Pose(_best, 0f, 1f);
        }

        private void ReleaseTitleEffects()
        {
            _titleImpact?.Dispose();
            _titleGlint?.Dispose();
            _titleImpact = _titleGlint = null;
            if (_titleImpactHost != null) _titleImpactHost.style.display = DisplayStyle.None;
            if (_titleGlintHost != null) _titleGlintHost.style.display = DisplayStyle.None;
        }

        private static void ApplyEntrance(VisualElement element, float elapsed, float offset)
        {
            float travel = UiMotion.Overshoot(elapsed / 0.32f);
            UiMotion.Pose(element, offset * (1f - travel), 0.94f + 0.06f * travel,
                Mathf.Clamp01(elapsed / 0.095f));
        }

        private void ApplyScreenLayout()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;
            Rect safe = Screen.safeArea;
            if (safe.width <= 0 || safe.height <= 0) safe = new Rect(0, 0, Screen.width, Screen.height);
            Vector2 topLeft = _root.WorldToLocal(RuntimePanelUtils.ScreenToPanel(_root.panel,
                new Vector2(safe.xMin, Screen.height - safe.yMax)));
            Vector2 bottomRight = _root.WorldToLocal(RuntimePanelUtils.ScreenToPanel(_root.panel,
                new Vector2(safe.xMax, Screen.height - safe.yMin)));
            ApplyLayout(new Rect(topLeft, bottomRight - topLeft));
        }

        // Presentation geometry remains independent from game models and the presenter.
        private void ApplyLayout(Rect safe)
        {
            if (!(safe.width > 0f) || !(safe.height > 0f)) return;
            if (_settingsSafeArea != null)
                Place(_settingsSafeArea, safe.x, safe.y, safe.width, safe.height);
            // Retain the same portrait composition on tablets and wide Editor previews.
            float portraitWidth = Mathf.Min(safe.width, safe.height * (9f / 16f));
            safe.x += (safe.width - portraitWidth) * 0.5f;
            safe.width = portraitWidth;
            Place(_safeArea, safe.x, safe.y, safe.width, safe.height);
            float unit = Mathf.Min(safe.width / 1080f, safe.height / 1920f);
            float contentWidth = Mathf.Min(safe.width - 80f * unit, 1000f * unit);
            Place(_topbar, 40f * unit, 24f * unit, safe.width - 80f * unit, 144f * unit);
            Size(_currency, 330f * unit, 110f * unit);
            Size(_currencyValue, 240f * unit, 90f * unit);
            _currencyValue.style.fontSize = 44f * unit;
            _currencyValue.style.marginRight = 8f * unit;
            Size(_settings, 132f * unit, 136f * unit);
            Size(_settingsIcon, 78f * unit, 78f * unit);
            _settingsIcon.style.marginBottom = 8f * unit;

            float brandWidth = Mathf.Min(contentWidth, 930f * unit);
            float logoHeight = brandWidth * 0.48f;
            float brandHeight = logoHeight + 142f * unit;
            float brandX = (safe.width - brandWidth) * 0.5f;
            float brandY = safe.height * 0.10f;
            Place(_brand, brandX, brandY, brandWidth, brandHeight);
            _logo.style.height = logoHeight;
            if (_titleImpactHost != null)
            {
                _titleImpactHost.style.top = -logoHeight * 0.30f;
                _titleImpactHost.style.height = logoHeight * 1.60f;
            }
            Size(_best, 470f * unit, 136f * unit);
            _best.style.marginTop = 6f * unit;
            _bestCaption.style.fontSize = 40f * unit;
            _bestValue.style.fontSize = 43f * unit;
            _bestValue.style.marginLeft = 18f * unit;
            _bestCaption.style.marginBottom = 10f * unit;
            _bestValue.style.marginBottom = 10f * unit;

            float actionsWidth = 870f * unit;
            float startHeight = actionsWidth * (606f / 1984f);
            float tileWidth = 245f * unit;
            float tileHeight = tileWidth * (1047f / 1023f);
            float gap = 58f * unit;
            float actionsHeight = startHeight + gap + tileHeight;
            float actionsX = (safe.width - actionsWidth) * 0.5f;
            float actionsY = safe.height - actionsHeight - 38f * unit;
            Place(_actions, actionsX, actionsY, actionsWidth, actionsHeight);
            Size(_start, actionsWidth, startHeight);
            _navigation.style.marginTop = gap;
            _navigation.style.height = tileHeight;
            foreach (VisualElement tile in _navigation.Children())
            {
                Size(tile, tileWidth, tileHeight);
                VisualElement icon = tile.Q(className: "main-menu__nav-icon");
                Label label = tile.Q<Label>(className: "main-menu__nav-label");
                Label status = tile.Q<Label>(className: "main-menu__nav-status");
                Size(icon, tileWidth * 0.60f, tileHeight * (status == null ? 0.40f : 0.30f));
                icon.style.marginTop = -10f * unit;
                label.style.fontSize = 43f * unit;
                label.style.marginTop = (status == null ? 14f : 6f) * unit;
                if (status != null)
                {
                    status.style.fontSize = 30f * unit;
                    status.style.marginTop = 5f * unit;
                    status.style.paddingLeft = status.style.paddingRight = 14f * unit;
                }
            }
            _layoutDirty = false;
            if (_titleIntroPending && _visible)
            {
                _titleIntroPending = false;
                _titleIntroPlaying = true;
                _enteredAt = Time.unscaledTime;
                _titleIntroElapsed = 0f;
                _nextTitleEffectFrame = 0f;
                UiMotion.Pose(_brand, 0f, 1f);
                if (_titleImpactHost != null) _titleImpactHost.style.display = DisplayStyle.Flex;
                if (_titleGlintHost != null) _titleGlintHost.style.display = DisplayStyle.Flex;
            }
            ApplyExitProgress();
        }

        private static void Size(VisualElement element, float width, float height)
        {
            element.style.width = width;
            element.style.height = height;
        }

        private static void Place(VisualElement element, float left, float top, float width, float height)
        {
            element.style.left = left;
            element.style.top = top;
            Size(element, width, height);
        }

        private void OnDisable()
        {
            bool cancelled = _exitPlaying;
            EndTitleIntro();
            CancelExit();
            if (_startButton != null) _startButton.clicked -= OnStartClicked;
            UnbindSettings();
            if (_root != null) _root.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            _startShine?.Dispose();
            _startShine = null;
            _root = null;
            _safeArea = null;
            if (cancelled) ExitCancelled?.Invoke();
        }
    }
}
