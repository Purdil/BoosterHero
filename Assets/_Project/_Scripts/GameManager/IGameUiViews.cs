using System;

namespace _Project._Scripts.GameManager
{
    public interface IMainMenuView
    {
        event Action StartRequested;
        event Action ExitCancelled;
        void SetVisible(bool visible);
        void SetStartEnabled(bool enabled);
        void SetBestScore(string text);
        void SetCurrency(string text);
        void PlayExit(Action completed);
        void CancelExit();
    }

    public interface IInGameView
    {
        event Action SettingsRequested;
        event Action ResumeRequested;
        event Action ReturnToMenuConfirmed;
        void SetVisible(bool visible);
        void SetGameplayState(GameFlowState state);
        void SetScore(string current, string best, bool newRecord);
        void SetFuel(float current, float max);
    }
}
