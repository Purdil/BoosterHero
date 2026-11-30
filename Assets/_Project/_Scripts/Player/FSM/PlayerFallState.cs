using DevLib.FsmSystem.Runtime;
using UnityEngine;

namespace _Project._Scripts.Player.FSM
{
    public sealed class PlayerFallState : AbstractPlayerState
    {
        [UnityEngine.Scripting.Preserve]
        public PlayerFallState(GameObject owner, StateSO stateSO) : base(owner, stateSO) { }

        public override void Enter(float transitionDuration, int layerIndex = 0)
        {
            base.Enter(transitionDuration, layerIndex);
            _movement.Landed += HandleLanded;
        }
        public override void Exit()
        {
            _movement.Landed -= HandleLanded;
            base.Exit();
        }
        protected override bool OnUpdate()
        {
            if (base.OnUpdate()) return true;
            if (_movement.IsBoosting) { _player.ChangeState(PlayerState.Move); return true; }
            if (_movement.IsGrounded) { _player.ChangeState(PlayerState.Idle, 0.1f); return true; }
            return false;
        }
        private void HandleLanded() => _player.ChangeState(PlayerState.Idle, 0.1f);
    }
}
