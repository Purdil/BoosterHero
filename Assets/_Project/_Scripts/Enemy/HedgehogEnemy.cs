using DevLib.FsmSystem.Runtime;
using UnityEngine;

namespace _Project._Scripts.Enemy
{
    [RequireComponent(typeof(EnemyGroundProbe))]
    public sealed class HedgehogEnemy : Enemy, IEnemyPatrol
    {
        [SerializeField, Min(0f)] private float moveSpeed = 1f;
        [SerializeField] private bool startMovingRight = true;

        public const int MoveLeft = 0;
        public const int MoveRight = 1;

        public float MoveSpeed => Mathf.Max(0f, moveSpeed);
        public int MoveLeftStateIndex => MoveLeft;
        public int MoveRightStateIndex => MoveRight;
        protected override int InitialStateIndex => startMovingRight ? MoveRight : MoveLeft;

        private EnemyGroundProbe _groundProbe;
        private Rigidbody _body;

        protected override void Awake()
        {
            _groundProbe = GetComponent<EnemyGroundProbe>();
            _body = GetComponent<Rigidbody>();
            if (_groundProbe == null)
            {
                Debug.LogError("Hedgehog requires an EnemyGroundProbe.", this);
                enabled = false;
                return;
            }
            base.Awake();
        }

        protected override bool ValidateStates(StateListSO states)
        {
            if (!base.ValidateStates(states))
                return false;

            if (states.states.Length != 2)
            {
                Debug.LogError("Hedgehog requires its left/right FSM state list.", this);
                return false;
            }

            bool hasLeft = false;
            bool hasRight = false;
            foreach (StateSO state in states.states)
            {
                if (System.Type.GetType(state.className) != typeof(EnemyPatrolState))
                {
                    Debug.LogError("Hedgehog states must use EnemyPatrolState.", this);
                    return false;
                }

                hasLeft |= state.assetIndex == MoveLeft;
                hasRight |= state.assetIndex == MoveRight;
            }

            if (!hasLeft || !hasRight)
            {
                Debug.LogError("Hedgehog requires state indices 0 (left) and 1 (right).", this);
                return false;
            }

            return true;
        }

        public void MoveLocal(Vector3 displacement)
        {
            Vector3 worldDisplacement = transform.parent != null
                ? transform.parent.TransformVector(displacement) : displacement;
            if (_body != null && _body.isKinematic)
                _body.MovePosition(_body.position + worldDisplacement);
            else
                transform.localPosition += displacement;
        }

        public bool HasGroundAhead(int direction, float moveDistance)
        {
            return _groundProbe.HasGroundAhead(Vector3.right * direction, moveDistance);
        }
    }
}
