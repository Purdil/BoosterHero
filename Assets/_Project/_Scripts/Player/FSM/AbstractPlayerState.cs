using _Project._Scripts.FSM;
using DevLib.FsmSystem.Runtime;
using UnityEngine;

namespace _Project._Scripts.Player.FSM
{
    public abstract class AbstractPlayerState : AgentState
    {
        protected readonly Player _player;
        protected readonly IMovement _movement;

        protected AbstractPlayerState(GameObject owner, StateSO stateSO) : base(owner, stateSO)
        {
            _player = (Player)_agent;
            _movement = _player.GetModule<IMovement>();
        }

        public override void Enter(float transitionDuration, int layerIndex = 0)
        {
            base.Enter(transitionDuration, layerIndex);
            _movement.BoostStateChanged += HandleBoostStateChanged;
        }

        public override void Exit()
        {
            _movement.BoostStateChanged -= HandleBoostStateChanged;
            base.Exit();
        }

        protected override bool OnUpdate()
        {
            if (base.OnUpdate())
                return true;
            return !_player.isActiveAndEnabled || _player.StateMachine.CurrentState != this;
        }

        private void HandleBoostStateChanged(BoostState state)
        {
            if (state == BoostState.Active)
                _player.ChangeState(PlayerState.Move);
            else if (_player.CurrentState == PlayerState.Move)
                _player.ChangeState(PlayerState.Fall);
        }
    }
}
