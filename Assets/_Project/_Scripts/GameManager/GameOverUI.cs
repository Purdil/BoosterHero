using System;
using System.Collections.Concurrent;
using System.Globalization;
using _Project._Scripts.Player;
using UnityEngine;
using UnityEngine.UIElements;

namespace _Project._Scripts.GameManager
{
    [DisallowMultipleComponent, RequireComponent(typeof(UIDocument))]
    public sealed class GameOverUI : MonoBehaviour
    {
        [SerializeField] private GameFlowManager gameFlow;
        [SerializeField] private ScoreManager score;
        [SerializeField] private GameOverLocalization localization;
        [SerializeField] private RewardedReviveAdProvider rewardedAd;
        [SerializeField, Min(1f)] private float countdownSeconds = 10f;
        private UIDocument _document;
        private VisualElement _overlay, _safeArea, _card, _adIcon;
        private Label _title, _description, _count, _seconds, _status, _score, _scoreCaption, _adLabel;
        private Button _return, _ad;
        private ReviveCountdownRing _ring;
        private GameOverLocalization.Copy _copy;
        private bool _dead, _visible, _adPending;
        private bool _autoReturnAttempted;
        private float _showAt, _remaining, _openedAt, _adStartedAt;
        private float _countChangedAt;
        private int _shownSeconds;
        private int _session;
        private SystemLanguage? _languageOverride;
        private readonly ConcurrentQueue<(int session, bool earned)> _adResults = new();

        private void OnEnable()
        {
            _document = GetComponent<UIDocument>();
            if (gameFlow == null || score == null || localization == null)
            {
                Debug.LogError("GameOverUI requires game flow, score and localization assets.", this);
                enabled = false;
                return;
            }
            gameFlow.StateChanged += OnStateChanged;
            Resolve();
            if (gameFlow.State == GameFlowState.GameOver) BeginDeath();
        }

        public void SetLanguage(SystemLanguage language)
        {
            _languageOverride = language;
            ApplyCopy();
        }

        private bool Resolve()
        {
            var root = _document != null ? _document.rootVisualElement : null;
            if (root == null) return false;
            if (_overlay != null && _overlay.parent != null && _overlay.panel == root.panel) return true;
            UnbindButtons();
            _overlay = root.Q("game-over-overlay");
            _safeArea = root.Q("game-over-safe-area");
            _card = root.Q("game-over-card");
            _title = root.Q<Label>("game-over-title");
            _description = root.Q<Label>("game-over-description");
            _count = root.Q<Label>("revive-count");
            _seconds = root.Q<Label>("revive-seconds");
            _status = root.Q<Label>("game-over-status");
            _score = root.Q<Label>("game-over-score");
            _scoreCaption = root.Q<Label>("game-over-score-caption");
            _return = root.Q<Button>("game-over-return");
            _ad = root.Q<Button>("game-over-ad");
            _adLabel = root.Q<Label>("game-over-ad-label");
            _adIcon = root.Q("game-over-ad-icon");
            var ringHost = root.Q("revive-ring");
            if (_overlay == null || _safeArea == null || _card == null || _title == null || _description == null || _count == null
                || _seconds == null || _status == null || _score == null || _scoreCaption == null
                || _return == null || _ad == null || _adLabel == null || _adIcon == null || ringHost == null)
            {
                _overlay = null;
                return false;
            }
            _ring = new ReviveCountdownRing();
            _ring.style.flexGrow = 1;
            ringHost.Clear();
            ringHost.Add(_ring);
            _adIcon.generateVisualContent += DrawPlayIcon;
            _return.clicked += OnReturn;
            _ad.clicked += OnAd;
            _overlay.style.display = _visible ? DisplayStyle.Flex : DisplayStyle.None;
            ApplyCopy();
            return true;
        }

        private void ApplyCopy()
        {
            if (_title == null || localization == null) return;
            _copy = localization.Get(_languageOverride ?? Application.systemLanguage);
            if (_copy == null) return;
            if (_copy.font != null) _overlay.style.unityFontDefinition = FontDefinition.FromSDFFont(_copy.font);
            _title.text = _copy.title;
            _scoreCaption.text = _copy.scoreCaption;
            _description.text = _copy.description;
            _seconds.text = _copy.seconds;
            _return.text = _copy.returnButton;
            _adLabel.text = _copy.adButton;
            _score.text = string.Format(CultureInfo.CurrentCulture, _copy.scoreFormat, score.CurrentScore);
            _status.text = _adPending ? _copy.adPlaying : AdAvailable ? string.Empty : _copy.adUnavailable;
        }

        private bool AdAvailable => rewardedAd != null && rewardedAd.isActiveAndEnabled && rewardedAd.IsAvailable;

        private static void DrawPlayIcon(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            Rect rect = context.visualElement.contentRect;
            painter.fillColor = new Color32(255, 241, 213, 255);
            painter.BeginPath();
            painter.MoveTo(new Vector2(rect.xMin, rect.yMin));
            painter.LineTo(new Vector2(rect.xMax, rect.center.y));
            painter.LineTo(new Vector2(rect.xMin, rect.yMax));
            painter.ClosePath();
            painter.Fill();
        }

        private void OnStateChanged(GameFlowState previous, GameFlowState current)
        {
            if (current == GameFlowState.GameOver) BeginDeath(); else Hide();
        }

        private void BeginDeath()
        {
            Hide();
            _dead = true;
            _remaining = countdownSeconds;
            _autoReturnAttempted = false;
            _shownSeconds = -1;
            _showAt = Time.unscaledTime + PlayerRenderer.DeathDuration + 0.15f;
        }

        private void Update()
        {
            if (!Resolve() || !_dead) return;
            if (!_visible)
            {
                if (Time.unscaledTime < _showAt) return;
                _visible = true;
                _openedAt = Time.unscaledTime;
                _overlay.style.display = DisplayStyle.Flex;
                ApplyCopy();
                _return.schedule.Execute(() =>
                {
                    if (_visible && !_adPending) _return.Focus();
                });
            }
            while (_adResults.TryDequeue(out var result))
            {
                if (!_adPending || result.session != _session) continue;
                _adPending = false;
                if (result.earned && gameFlow.ReviveAfterReward()) return;
                _status.text = _copy.adFailed;
            }
            if (_adPending && Time.unscaledTime - _adStartedAt > 120f)
            {
                _adPending = false;
                ++_session;
                _status.text = _copy.adFailed;
            }
            if (!_adPending) _remaining = Mathf.Max(0f, _remaining - Time.unscaledDeltaTime);
            int seconds = Mathf.CeilToInt(_remaining);
            if (seconds != _shownSeconds)
            {
                _shownSeconds = seconds;
                _count.text = seconds.ToString(CultureInfo.InvariantCulture);
                _countChangedAt = Time.unscaledTime;
            }
            float punch = UiMotion.Punch(Time.unscaledTime - _countChangedAt, 0.32f);
            UiMotion.Pose(_count, -6f * punch, 1f + (seconds <= 3 ? 0.24f : 0.14f) * punch);
            _count.EnableInClassList("game-over__count--critical", seconds <= 3);
            _ring.SetCountdown(_remaining / countdownSeconds, _remaining, _adPending);
            bool available = AdAvailable;
            _ad.SetEnabled(!_adPending && available && _remaining > 0f);
            _return.SetEnabled(!_adPending);
            if (!_adPending && available && _status.text == _copy.adUnavailable) _status.text = string.Empty;
            if (!_adPending && !available && string.IsNullOrEmpty(_status.text)) _status.text = _copy.adUnavailable;
            ApplyLayout();
            if (!_adPending && _remaining <= 0f && !_autoReturnAttempted)
            {
                _autoReturnAttempted = true;
                OnReturn();
            }
        }

        private void OnReturn()
        {
            if (!_visible || _adPending) return;
            if (!gameFlow.ReturnToMenu()) _status.text = _copy.returnFailed;
        }

        private void OnAd()
        {
            if (!_visible || _adPending || _remaining <= 0f || !AdAvailable) return;
            _adPending = true;
            _adStartedAt = Time.unscaledTime;
            _status.text = _copy.adPlaying;
            _return.SetEnabled(false);
            _ad.SetEnabled(false);
            int session = ++_session;
            try { rewardedAd.Show(earned => _adResults.Enqueue((session, earned))); }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                _adResults.Enqueue((session, false));
            }
        }

        private void ApplyLayout()
        {
            var root = _document.rootVisualElement;
            if (root.panel == null || Screen.width <= 0 || Screen.height <= 0) return;
            Rect safe = Screen.safeArea;
            if (safe.width <= 0f || safe.height <= 0f) safe = new Rect(0, 0, Screen.width, Screen.height);
            Vector2 a = root.WorldToLocal(RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(safe.xMin, Screen.height - safe.yMax)));
            Vector2 b = root.WorldToLocal(RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(safe.xMax, Screen.height - safe.yMin)));
            _safeArea.style.left = a.x;
            _safeArea.style.top = a.y;
            _safeArea.style.width = b.x - a.x;
            _safeArea.style.height = b.y - a.y;
            ApplyEntrance(Time.unscaledTime - _openedAt);
        }

        private void ApplyEntrance(float elapsed)
        {
            const float expansionDuration = 0.24f;
            const float settleDuration = 0.17f;
            const float peakScale = 1.045f;
            float scale = elapsed < expansionDuration
                ? Mathf.SmoothStep(0.48f, peakScale, elapsed / expansionDuration)
                : Mathf.SmoothStep(peakScale, 1f, (elapsed - expansionDuration) / settleDuration);
            float lift = Mathf.SmoothStep(26f, 0f, elapsed / expansionDuration);
            UiMotion.Pose(_card, lift, scale, Mathf.SmoothStep(0f, 1f, elapsed / 0.13f));
            _overlay.style.backgroundColor = new Color(0.114f, 0.09f, 0.071f,
                Mathf.SmoothStep(0f, 0.64f, elapsed / 0.26f));

            RevealContent(_title.parent, elapsed - 0.04f);
            RevealContent(_score.parent, elapsed - 0.08f);
            RevealContent(_description.parent, elapsed - 0.11f);
            RevealContent(_return.parent, elapsed - 0.15f);
        }

        private static void RevealContent(VisualElement element, float elapsed)
        {
            float reveal = Mathf.SmoothStep(0f, 1f, elapsed / 0.19f);
            UiMotion.Pose(element, 20f * (1f - reveal), 1f, reveal);
        }

        private void Hide()
        {
            ++_session;
            _dead = _visible = _adPending = false;
            if (_overlay != null) _overlay.style.display = DisplayStyle.None;
            while (_adResults.TryDequeue(out _)) { }
        }

        private void UnbindButtons()
        {
            if (_return != null) _return.clicked -= OnReturn;
            if (_ad != null) _ad.clicked -= OnAd;
            if (_adIcon != null) _adIcon.generateVisualContent -= DrawPlayIcon;
            _ring?.Release();
        }

        private void OnDisable()
        {
            if (gameFlow != null) gameFlow.StateChanged -= OnStateChanged;
            Hide();
            UnbindButtons();
            _overlay = null;
        }
    }
}
