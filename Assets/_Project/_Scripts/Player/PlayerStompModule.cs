using _Project._Scripts.Combat;
using _Project._Scripts.Enemy;
using DevLib.ModuleSystem;
using UnityEngine;

namespace _Project._Scripts.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerStompModule : Module, IAfterInitModule
    {
        private const int Capacity = 32;
        [SerializeField, Min(0.01f)] private float stompDamage = 1f;
        [SerializeField] private LayerMask headAndGroundMask;
        [SerializeField, Range(0.1f, 0.9f)] private float footRadiusRatio = 0.55f;
        private readonly RaycastHit[] _hits = new RaycastHit[Capacity];
        private readonly BodyContact[] _bodies = new BodyContact[Capacity];
        private readonly HeadLock[] _lockedHeads = new HeadLock[Capacity];
        private int _bodyCount;
        private int _lockCount;
        private Collider _feet;
        private IHealth _health;
        private IDamageReceiver _receiver;
        private IKillRewardReceiver _rewards;
        private IStompResponder _bounce;
        private Vector3 _previousFoot;
        private bool _hasPreviousFoot;
        private bool _reportedOverflow;
        public PlayerDamageHitbox DamageHitbox { get; private set; }

        private struct BodyContact
        {
            public EnemyContactDamage Body;
            public bool Suppressed;
            public float SeenAt;
            public uint SpawnVersion;
        }

        private struct HeadLock
        {
            public EnemyHeadHitbox Head;
            public uint SpawnVersion;
        }

        public void AfterInit()
        {
            DamageHitbox = _owner.GetComponentInChildren<PlayerDamageHitbox>(true);
            _feet = _owner.GetComponent<Collider>();
            _health = _owner.GetModule<IHealth>();
            _receiver = _owner.GetModule<IDamageReceiver>();
            _rewards = _owner.GetModule<IKillRewardReceiver>();
            _bounce = _owner.GetModule<IStompResponder>();
            if (_feet == null || _health == null || _receiver == null || _bounce == null)
            {
                Debug.LogError("PlayerStompModule requires a collider, health, damage receiver and stomp responder.", this);
                enabled = false;
            }
            HealthModule health = _owner.GetModule<HealthModule>();
            if (health != null) health.Reset += ResetContacts;
        }

        private void OnEnable() => ResetContacts();
        private void OnDisable() => ResetContacts();
        private void OnDestroy()
        {
            if (_owner != null)
            {
                HealthModule health = _owner.GetModule<HealthModule>();
                if (health != null) health.Reset -= ResetContacts;
            }
        }

        private void ResetContacts()
        {
            System.Array.Clear(_bodies, 0, _bodies.Length);
            System.Array.Clear(_lockedHeads, 0, _lockedHeads.Length);
            _bodyCount = _lockCount = 0;
            _hasPreviousFoot = false;
        }

        // Called by the single movement writer before committing this step's velocity.
        public void ProcessPhysicsStep(Vector3 predictedVelocity, float deltaTime, bool bloomAttack = false)
        {
            if (!isActiveAndEnabled || _feet == null || _health == null || _health.IsDead) return;
            Bounds bounds = _feet.bounds;
            Vector3 foot = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            if (!_hasPreviousFoot) { _previousFoot = foot; _hasPreviousFoot = true; }
            ReleaseHeadLocks(bounds);
            if (predictedVelocity.y < -0.01f) TryStomp(foot, bounds, predictedVelocity, deltaTime);
            _previousFoot = foot;
            ProcessBodyDamage(bloomAttack);
        }

        private void TryStomp(Vector3 foot, Bounds bounds, Vector3 velocity, float deltaTime)
        {
            float radius = Mathf.Min(bounds.extents.x, bounds.extents.z) * footRadiusRatio;
            if (radius <= 0f) return;
            // Sweep from last step's feet through the upcoming step, including fast falls.
            Vector3 startFoot = _previousFoot.y >= foot.y ? _previousFoot : foot;
            Vector3 origin = startFoot + Vector3.up * (radius + 0.04f);
            Vector3 destination = foot + velocity * deltaTime + Vector3.up * radius;
            Vector3 displacement = destination - origin;
            float distance = displacement.magnitude;
            if (distance <= 0f) return;
            int count = Physics.SphereCastNonAlloc(origin, radius, displacement / distance,
                _hits, distance, headAndGroundMask, QueryTriggerInteraction.Collide);
            if (count == _hits.Length) { ReportOverflow(); return; }
            EnemyHeadHitbox nearest = null;
            float headDistance = float.PositiveInfinity;
            float groundDistance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _hits[i];
                if (hit.collider == null || hit.collider == _feet) continue;
                if (hit.collider.TryGetComponent(out EnemyHeadHitbox head))
                {
                    if (head.Owner == null || head.Owner.IsDead || IsLocked(head)
                        || hit.normal.y < 0.5f || startFoot.y < hit.collider.bounds.max.y - 0.03f) continue;
                    if (hit.distance < headDistance) { nearest = head; headDistance = hit.distance; }
                }
                else if (!hit.collider.isTrigger && hit.distance < groundDistance)
                    groundDistance = hit.distance;
            }
            if (nearest == null || headDistance >= groundDistance) return;
            if (_lockCount == Capacity) { ReportOverflow(); return; }
            _Project._Scripts.Enemy.Enemy enemy = nearest.Owner;
            DamageResult result = enemy.DamageReceiver.TryReceiveDamage(new DamageContext(stompDamage, _owner.gameObject, _rewards));
            if (!result.Accepted) return;
            _lockedHeads[_lockCount++] = new HeadLock { Head = nearest, SpawnVersion = enemy.SpawnVersion };
            for (int i = 0; i < _bodyCount; i++)
                if (_bodies[i].Body != null && _bodies[i].Body.Owner == enemy) _bodies[i].Suppressed = true;
            _bounce.ApplyStompBounce(enemy.Data.StompBounceSpeed);
            enemy.CompleteDeath();
        }

        private bool IsLocked(EnemyHeadHitbox head)
        {
            for (int i = 0; i < _lockCount; i++)
                if (_lockedHeads[i].Head != null && _lockedHeads[i].Head.Owner == head.Owner
                    && _lockedHeads[i].SpawnVersion == head.Owner.SpawnVersion) return true;
            return false;
        }

        private void ReleaseHeadLocks(Bounds playerBounds)
        {
            for (int i = _lockCount - 1; i >= 0; i--)
            {
                EnemyHeadHitbox head = _lockedHeads[i].Head;
                bool separated = head == null || head.Owner == null || head.Owner.IsDead || !head.Hitbox.enabled
                    || _lockedHeads[i].SpawnVersion != head.Owner.SpawnVersion;
                if (!separated)
                {
                    Bounds area = head.Hitbox.bounds;
                    area.Expand(0.06f);
                    separated = playerBounds.min.y > area.max.y || playerBounds.max.y < area.min.y
                        || playerBounds.max.x < area.min.x || playerBounds.min.x > area.max.x
                        || playerBounds.max.z < area.min.z || playerBounds.min.z > area.max.z;
                }
                if (separated) { _lockedHeads[i] = _lockedHeads[--_lockCount]; _lockedHeads[_lockCount] = default; }
            }
        }

        public void RecordBodyContact(EnemyContactDamage body)
        {
            if (!isActiveAndEnabled || _health == null || _health.IsDead) return;
            for (int i = 0; i < _bodyCount; i++)
            {
                if (_bodies[i].Body != body) continue;
                _bodies[i].SeenAt = Time.fixedTime;
                if (_bodies[i].SpawnVersion != body.Owner.SpawnVersion)
                {
                    _bodies[i].SpawnVersion = body.Owner.SpawnVersion;
                    _bodies[i].Suppressed = false;
                }
                return;
            }
            if (_bodyCount == Capacity) { ReportOverflow(); return; }
            bool suppressed = false;
            for (int i = 0; i < _lockCount; i++)
                if (_lockedHeads[i].Head != null && _lockedHeads[i].Head.Owner == body.Owner
                    && _lockedHeads[i].SpawnVersion == body.Owner.SpawnVersion) suppressed = true;
            // A new body collider belonging to an already suppressed enemy shares the suppression.
            for (int i = 0; i < _bodyCount; i++)
                if (_bodies[i].Body != null && _bodies[i].Body.Owner == body.Owner && _bodies[i].Suppressed
                    && _bodies[i].SpawnVersion == body.Owner.SpawnVersion) suppressed = true;
            _bodies[_bodyCount++] = new BodyContact { Body = body, SeenAt = Time.fixedTime, Suppressed = suppressed, SpawnVersion = body.Owner.SpawnVersion };
        }

        public void EndBodyContact(EnemyContactDamage body)
        {
            for (int i = _bodyCount - 1; i >= 0; i--)
                if (_bodies[i].Body == body) RemoveBody(i);
        }

        private void ProcessBodyDamage(bool bloomAttack)
        {
            for (int i = _bodyCount - 1; i >= 0; i--)
            {
                BodyContact contact = _bodies[i];
                EnemyContactDamage body = contact.Body;
                if (body == null || !body.isActiveAndEnabled || body.Owner == null || body.Owner.IsDead
                    || !body.Hitbox.enabled || contact.SpawnVersion != body.Owner.SpawnVersion || Time.fixedTime - contact.SeenAt > Time.fixedDeltaTime * 1.5f)
                { RemoveBody(i); continue; }
                if (bloomAttack)
                {
                    var enemy = body.Owner;
                    enemy.DamageReceiver.TryReceiveDamage(new DamageContext(enemy.Health.Current, _owner.gameObject, _rewards));
                    enemy.CompleteDeath();
                    continue;
                }
                if (!contact.Suppressed)
                    _receiver.TryReceiveDamage(new DamageContext(body.Owner.Data.ContactDamage, body.Owner.gameObject));
                if (_health.IsDead) return;
            }
        }

        private void RemoveBody(int index)
        {
            _bodies[index] = _bodies[--_bodyCount];
            _bodies[_bodyCount] = default;
        }

        private void ReportOverflow()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!_reportedOverflow) { _reportedOverflow = true; Debug.LogWarning("Combat query capacity exceeded; increase PlayerStompModule.Capacity.", this); }
#endif
        }
    }
}
