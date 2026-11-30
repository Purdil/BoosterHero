using DevLib.ModuleSystem;
using UnityEngine;

namespace _Project._Scripts.Player
{
    [DisallowMultipleComponent, DefaultExecutionOrder(1050)]
    public sealed class PlayerBoostEffects : Module, IAfterInitModule
    {
        [SerializeField] private Transform[] feet;
        [SerializeField] private Transform thrustOrientation;
        [SerializeField] private Renderer[] jets;
        [SerializeField] private ParticleSystem[] embers;
        [SerializeField] private ParticleSystem launchBurst;
        [SerializeField] private ParticleSystem smoke;
        [SerializeField, Min(0.05f)] private float jetWidth = 0.42f;
        [SerializeField, Min(0.1f)] private float jetLength = 1.15f;

        private Player _player;
        private IMovement _movement;
        private UnityEngine.Camera _camera;
        private MaterialPropertyBlock _properties;
        private bool _boosting;
        private float _startedAt;
        private static readonly int Power = Shader.PropertyToID("_Power");
        private static readonly int Seed = Shader.PropertyToID("_Seed");

        public void AfterInit()
        {
            _player = _owner as Player;
            _movement = _owner.GetModule<IMovement>();
            if (_player == null || _movement == null || thrustOrientation == null || feet == null || feet.Length != 2
                || jets == null || jets.Length != feet.Length || embers == null || embers.Length != feet.Length
                || launchBurst == null || smoke == null)
            {
                Debug.LogError("PlayerBoostEffects requires movement, thrust orientation, two feet/jets/ember emitters, a burst and smoke.", this);
                enabled = false;
                return;
            }
            for (int i = 0; i < feet.Length; i++)
            {
                if (feet[i] != null && jets[i] != null && embers[i] != null) continue;
                Debug.LogError("PlayerBoostEffects has a missing foot or emitter reference.", this);
                enabled = false;
                return;
            }
            _properties = new MaterialPropertyBlock();
            _movement.BoostStateChanged += HandleBoostState;
            Clear();
        }

        private void HandleBoostState(BoostState state)
        {
            if (state != BoostState.Active) StopEmission();
            // Start in LateUpdate, after animated feet and the camera have their final pose.
        }

        private void LateUpdate()
        {
            if (_movement == null || _properties == null) return;
            if (!_player.GameplayEnabled || _player.Health == null || _player.Health.IsDead)
            {
                Clear();
                return;
            }
            if (_camera == null) _camera = UnityEngine.Camera.main;
            if (_camera == null) return;

            bool active = _movement.IsBoosting && _movement.MovementEnabled;
            if (!active) { StopEmission(); return; }

            float elapsed = _boosting ? Time.time - _startedAt : 0f;
            float ignition = Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(elapsed / 0.08f));
            float flicker = 1f + 0.07f * Mathf.Sin(Mathf.Floor(Time.time * 12f) * 2.4f);
            Transform view = _camera.transform;
            Vector3 thrustUp = thrustOrientation.up;
            Vector3 exhaustDirection = -thrustUp;
            // Face the camera, but preserve the character's roll in the screen plane.
            Vector3 screenUp = Vector3.ProjectOnPlane(thrustUp, view.forward);
            if (screenUp.sqrMagnitude < 0.0001f) screenUp = view.up;
            Quaternion jetRotation = Quaternion.LookRotation(view.forward, screenUp);
            // Particle systems emit along local +Z. World simulation retains old trails.
            Quaternion emitterRotation = Quaternion.LookRotation(exhaustDirection, view.right);
            Vector3 center = Vector3.zero;
            for (int i = 0; i < feet.Length; i++)
            {
                // Keep the nozzle just in front of the boot, with exhaust below its sole.
                Vector3 nozzle = feet[i].position + exhaustDirection * 0.035f - view.forward * 0.10f;
                center += nozzle;
                float length = jetLength * ignition * flicker;
                // Use the quad's up axis for its offset too, keeping its top at the boot.
                jets[i].transform.SetPositionAndRotation(nozzle - jetRotation * Vector3.up * (length * 0.5f), jetRotation);
                jets[i].transform.localScale = new Vector3(jetWidth, length, 1f);
                jets[i].enabled = true;
                _properties.Clear();
                _properties.SetFloat(Power, ignition);
                _properties.SetFloat(Seed, i * 7.13f);
                jets[i].SetPropertyBlock(_properties);
                embers[i].transform.SetPositionAndRotation(nozzle + exhaustDirection * 0.12f, emitterRotation);
            }
            center /= feet.Length;
            smoke.transform.SetPositionAndRotation(center + exhaustDirection * 0.38f, emitterRotation);
            launchBurst.transform.SetPositionAndRotation(center, emitterRotation);
            if (_boosting) return;
            _boosting = true;
            _startedAt = Time.time;
            for (int i = 0; i < embers.Length; i++) embers[i].Play(false);
            smoke.Play(false);
            launchBurst.Emit(14);
        }

        private void StopEmission()
        {
            _boosting = false;
            if (jets != null)
                for (int i = 0; i < jets.Length; i++) if (jets[i] != null) jets[i].enabled = false;
            if (embers != null)
                for (int i = 0; i < embers.Length; i++)
                    if (embers[i] != null && embers[i].isEmitting)
                        embers[i].Stop(false, ParticleSystemStopBehavior.StopEmitting);
            if (smoke != null && smoke.isEmitting) smoke.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }

        private void Clear()
        {
            StopEmission();
            if (embers != null)
                for (int i = 0; i < embers.Length; i++) if (embers[i] != null && embers[i].particleCount > 0) embers[i].Clear(false);
            if (smoke != null && smoke.particleCount > 0) smoke.Clear(false);
            if (launchBurst != null && launchBurst.particleCount > 0) launchBurst.Clear(false);
        }

        private void OnDisable() => Clear();
        private void OnDestroy()
        {
            if (_movement != null) _movement.BoostStateChanged -= HandleBoostState;
        }
    }
}
