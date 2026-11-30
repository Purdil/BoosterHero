using UnityEngine;

namespace _Project._Scripts.GameManager
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(200)]
    public sealed class GameUiInstaller : MonoBehaviour
    {
        [SerializeField] private MainMenuUI mainMenu;
        [SerializeField] private InGameUI inGame;
        [SerializeField] private GameFlowManager gameFlow;
        [SerializeField] private ScoreManager score;
        [SerializeField] private FuelManager fuel;
        [SerializeField, Min(0)] private int currency;

        private GameUiPresenter _presenter;

        private void OnEnable()
        {
            if (mainMenu == null || inGame == null || gameFlow == null || score == null || fuel == null)
            {
                Debug.LogError("GameUiInstaller requires both views and all three game models.", this);
                enabled = false;
                return;
            }
            _presenter = new GameUiPresenter(mainMenu, inGame, gameFlow, score, fuel, currency);
            gameFlow.SetPointerPressBlocker(inGame.IsSettingsPress);
        }

        private void OnDisable()
        {
            if (_presenter != null && gameFlow != null) gameFlow.SetPointerPressBlocker(null);
            _presenter?.Dispose();
            _presenter = null;
        }
    }
}
