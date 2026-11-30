using DevLib.AnimatorSystem;
using DevLib.FsmSystem.Runtime;
using UnityEngine;

namespace _Project._Scripts.FSM
{
    public abstract class AgentState : AbstractState
    {
        protected readonly Agent _agent;
        protected readonly IRenderer _renderer;
        protected readonly int _stateClipHash;

        protected AgentState(GameObject owner, StateSO stateSO) : base(owner, stateSO)
        {
            _agent = owner.GetComponent<Agent>();
            _renderer = _agent.GetModule<IRenderer>();
            _stateClipHash = stateSO.stateParam == null ? 0 : stateSO.stateParam.HashValue;
        }

        public override void Enter(float transitionDuration, int layerIndex = 0)
        {
            base.Enter(transitionDuration, layerIndex);
            _renderer.PlayClip(_stateClipHash, 0f, transitionDuration, layerIndex);
        }
    }
}
