using System;
using System.Globalization;

namespace _Project._Scripts.GameManager
{
    public sealed class GameUiPresenter : IDisposable
    {
        private readonly IMainMenuView _menu;
        private readonly IInGameView _hud;
        private readonly IGameFlowModel _flow;
        private readonly IScoreModel _score;
        private readonly IFuelModel _fuel;
        private bool _disposed;

        public GameUiPresenter(IMainMenuView menu, IInGameView hud, IGameFlowModel flow,
            IScoreModel score, IFuelModel fuel, int currency)
        {
            _menu = menu;
            _hud = hud;
            _flow = flow;
            _score = score;
            _fuel = fuel;
            _menu.StartRequested += OnStartRequested;
            _menu.ExitCancelled += OnExitCancelled;
            _hud.SettingsRequested += OnSettingsRequested;
            _hud.ResumeRequested += OnResumeRequested;
            _hud.ReturnToMenuConfirmed += OnReturnToMenuConfirmed;
            _flow.Initialized += RefreshState;
            _flow.StateChanged += OnStateChanged;
            _score.Changed += RefreshScore;
            _fuel.Changed += RefreshFuel;
            _menu.SetCurrency(currency.ToString("N0", CultureInfo.InvariantCulture));
            RefreshScore();
            RefreshFuel();
            RefreshState();
        }

        private void OnStartRequested()
        {
            if (_disposed || !_flow.BeginStart()) return;
            _menu.PlayExit(OnExitCompleted);
        }

        private void OnExitCompleted()
        {
            if (_disposed || _flow.State != GameFlowState.Starting) return;
            if (!_flow.CompleteStart()) OnExitCancelled();
        }

        private void OnExitCancelled()
        {
            if (_disposed) return;
            _flow.CancelStart();
            RefreshState();
        }

        private void OnStateChanged(GameFlowState previous, GameFlowState current) => RefreshState();

        private void OnSettingsRequested() => _flow.PauseGame();
        private void OnResumeRequested() => _flow.ResumeGame();
        private void OnReturnToMenuConfirmed()
        {
            if (_flow.State == GameFlowState.Paused) _flow.ReturnToMenu();
        }

        private void RefreshState()
        {
            bool menuVisible = _flow.State == GameFlowState.Ready || _flow.State == GameFlowState.Starting;
            _menu.SetVisible(menuVisible);
            _menu.SetStartEnabled(_flow.IsInitialized && _flow.State == GameFlowState.Ready);
            _hud.SetVisible(!menuVisible);
            _hud.SetGameplayState(_flow.State);
        }

        private void RefreshScore()
        {
            _menu.SetBestScore($"{_score.BestScore}m");
            _hud.SetScore($"{_score.CurrentScore}m", $"최고 기록 {_score.BestScore}m", _score.IsNewRecord);
        }

        private void RefreshFuel() => _hud.SetFuel(_fuel.CurrentFuel, _fuel.MaxFuel);

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _menu.StartRequested -= OnStartRequested;
            _menu.ExitCancelled -= OnExitCancelled;
            _hud.SettingsRequested -= OnSettingsRequested;
            _hud.ResumeRequested -= OnResumeRequested;
            _hud.ReturnToMenuConfirmed -= OnReturnToMenuConfirmed;
            _flow.Initialized -= RefreshState;
            _flow.StateChanged -= OnStateChanged;
            _score.Changed -= RefreshScore;
            _fuel.Changed -= RefreshFuel;
            _menu.CancelExit();
            _flow.CancelStart();
        }
    }
}
