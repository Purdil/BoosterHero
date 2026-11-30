using DevLib.FsmSystem.Runtime;
using UnityEngine;

namespace _Project._Scripts.Player.FSM
{
    public sealed class PlayerIdleState : AbstractPlayerState
    {
        [UnityEngine.Scripting.Preserve]
        public PlayerIdleState(GameObject owner, StateSO stateSO) : base(owner, stateSO) { }

        protected override bool OnUpdate()
        {
            if (base.OnUpdate()) return true;
            if (_movement.IsBoosting) { _player.ChangeState(PlayerState.Move); return true; }
            if (!_movement.IsGrounded) { _player.ChangeState(PlayerState.Fall); return true; }
            return false;
        }
    }
}
