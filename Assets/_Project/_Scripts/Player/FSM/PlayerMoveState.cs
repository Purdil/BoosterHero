using DevLib.FsmSystem.Runtime;
using UnityEngine;

namespace _Project._Scripts.Player.FSM
{
    public sealed class PlayerMoveState : AbstractPlayerState
    {
        [UnityEngine.Scripting.Preserve]
        public PlayerMoveState(GameObject owner, StateSO stateSO) : base(owner, stateSO) { }

        public override void Enter(float transitionDuration, int layerIndex = 0)
        {
            base.Enter(transitionDuration, layerIndex);
            _player.PlayerInput.PointerReleased += HandlePointerReleased;
        }
        public override void Exit()
        {
            _player.PlayerInput.PointerReleased -= HandlePointerReleased;
            base.Exit();
        }
        protected override bool OnUpdate()
        {
            if (base.OnUpdate()) return true;
            if (!_movement.IsBoosting) { _player.ChangeState(PlayerState.Fall); return true; }
            return false;
        }
        private void HandlePointerReleased() => _player.ChangeState(PlayerState.Fall);
    }
}
