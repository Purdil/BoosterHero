using UnityEngine;

namespace _Project._Scripts.Items
{
    // Shared by the collectible and the equipped barrier; contains no gameplay rules.
    [DefaultExecutionOrder(1000)]
    public sealed class ShieldVisual : MonoBehaviour
    {
        [SerializeField] private bool bob;
        [SerializeField] private float bobHeight = 0.12f;
        private Vector3 _restPosition;
        private UnityEngine.Camera _camera;

        private void Awake() => _restPosition = transform.localPosition;
        private void LateUpdate()
        {
            if (_camera == null) _camera = UnityEngine.Camera.main;
            if (_camera != null) transform.rotation = _camera.transform.rotation;
            if (bob) transform.localPosition = _restPosition + Vector3.up * (Mathf.Sin(Time.time * 2.8f) * bobHeight);
        }
    }
}
