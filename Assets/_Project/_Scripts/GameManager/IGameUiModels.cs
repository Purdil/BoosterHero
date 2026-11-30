using System;

namespace _Project._Scripts.GameManager
{
    public interface IGameFlowModel
    {
        GameFlowState State { get; }
        bool IsInitialized { get; }
        event Action Initialized;
        event Action<GameFlowState, GameFlowState> StateChanged;
        bool BeginStart();
        bool CompleteStart();
        bool CancelStart();
        bool PauseGame();
        bool ResumeGame();
        bool ReturnToMenu();
    }

    public interface IScoreModel
    {
        int CurrentScore { get; }
        int BestScore { get; }
        bool IsNewRecord { get; }
        event Action Changed;
    }

    public interface IFuelModel
    {
        float CurrentFuel { get; }
        float MaxFuel { get; }
        event Action Changed;
    }
}
