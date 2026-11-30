using _Project._Scripts.Items;
using DevLib.ModuleSystem;
using UnityEngine;

namespace _Project._Scripts.Player
{
    [DisallowMultipleComponent, DefaultExecutionOrder(1100)]
    public sealed class PlayerShieldEffect : Module, IAfterInitModule
    {
        [SerializeField] private GameObject effectRoot;
        [SerializeField] private Renderer characterRenderer;
        [SerializeField, Min(0f)] private float edgePadding = 0.12f;
        [SerializeField, Min(0.01f)] private float frontOffset = 0.08f;
        private IShieldReceiver _shield;
        private UnityEngine.Camera _camera;

        public void AfterInit()
        {
            _shield = _owner.GetModule<IShieldReceiver>();
            if (_shield == null || effectRoot == null || characterRenderer == null)
            {
                Debug.LogError("PlayerShieldEffect requires IShieldReceiver, an effect root and the character renderer.", this);
                enabled = false;
                return;
            }
            _shield.ShieldChanged += SetVisible;
            SetVisible(_shield.HasShield);
        }

        private void SetVisible(bool active)
        {
            effectRoot.SetActive(active && isActiveAndEnabled);
            if (effectRoot.activeSelf) UpdatePose();
        }

        private void LateUpdate()
        {
            if (effectRoot != null && effectRoot.activeSelf) UpdatePose();
        }

        private void UpdatePose()
        {
            if (characterRenderer == null) return;
            if (_camera == null) _camera = UnityEngine.Camera.main;
            if (_camera == null) return;

            Bounds body = characterRenderer.bounds;
            Transform view = _camera.transform;
            float halfWidth = ProjectExtent(body.extents, view.right);
            float halfHeight = ProjectExtent(body.extents, view.up);
            // The rounded block contains a square of half-size 0.88 in shader space.
            // Fit the whole animated silhouette inside that square, including hair/arms.
            float diameter = 2f * (Mathf.Max(halfWidth, halfHeight) + edgePadding) / 0.88f;
            float depth = ProjectExtent(body.extents, view.forward);
            // Keep the entire translucent surface in front of every animated body part.
            // It still uses normal world depth testing; walls can occlude it.
            effectRoot.transform.SetPositionAndRotation(body.center - view.forward * (depth + frontOffset), view.rotation);
            Vector3 parentScale = effectRoot.transform.parent != null
                ? effectRoot.transform.parent.lossyScale : Vector3.one;
            effectRoot.transform.localScale = new Vector3(diameter / Mathf.Max(0.001f, Mathf.Abs(parentScale.x)),
                diameter / Mathf.Max(0.001f, Mathf.Abs(parentScale.y)),
                diameter / Mathf.Max(0.001f, Mathf.Abs(parentScale.z)));
        }

        private static float ProjectExtent(Vector3 extents, Vector3 axis) =>
            Mathf.Abs(axis.x) * extents.x + Mathf.Abs(axis.y) * extents.y + Mathf.Abs(axis.z) * extents.z;
        private void OnEnable() { if (_shield != null) SetVisible(_shield.HasShield); }
        private void OnDisable() { if (effectRoot != null) effectRoot.SetActive(false); }
        private void OnDestroy() { if (_shield != null) _shield.ShieldChanged -= SetVisible; }
    }
}
