using System;
using UnityEngine;

namespace _Project._Scripts.GameManager
{
    // Implement this component with the project's rewarded-ad SDK and assign it to GameOverUI.
    // Complete exactly once, with true only when the SDK confirms the earned reward.
    public abstract class RewardedReviveAdProvider : MonoBehaviour
    {
        public abstract bool IsAvailable { get; }
        public abstract void Show(Action<bool> completed);
    }
}
