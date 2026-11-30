using UnityEngine;

namespace _Project._Scripts.Player
{
    // Presentation only: follows the original GLASS ASCENT PlayerView equations.
    internal sealed class PlayerDeathEffects
    {
        private readonly GameObject _root;
        private readonly LineRenderer _ring;
        private readonly Transform[] _pieces = new Transform[12];
        private readonly Renderer[] _renderers = new Renderer[12];
        private readonly MaterialPropertyBlock _block = new();
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public PlayerDeathEffects(Transform parent, Material material)
        {
            _root = new GameObject("Death Effects");
            _root.transform.SetParent(parent, false);
            _root.transform.localPosition = Vector3.up * 0.98f;
            var ringObject = new GameObject("Impact Ring");
            ringObject.transform.SetParent(_root.transform, false);
            _ring = ringObject.AddComponent<LineRenderer>();
            _ring.sharedMaterial = material;
            _ring.useWorldSpace = false;
            _ring.loop = true;
            _ring.positionCount = 8;
            _ring.widthMultiplier = 0.09f;
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f;
                _ring.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 0.45f);
            }
            for (int i = 0; i < 12; i++)
            {
                var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = "Death Fragment " + i;
                piece.transform.SetParent(_root.transform, false);
                var collider = piece.GetComponent<Collider>();
                collider.enabled = false;
                Object.Destroy(collider);
                _pieces[i] = piece.transform;
                _renderers[i] = piece.GetComponent<Renderer>();
                _renderers[i].sharedMaterial = material;
                _renderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Hide();
        }

        public void Update(float progress, float launch, float slide)
        {
            _root.SetActive(true);
            _ring.transform.localPosition = Vector3.back * (launch * 1.9f * 0.45f);
            _ring.transform.localScale = Vector3.one * (1f + progress * 3.4f);
            float ringAlpha = Mathf.Max(0f, 0.92f - progress * 1.65f);
            _ring.enabled = ringAlpha > 0f;
            _block.SetColor(BaseColor, new Color(1f, 0.3f, 0.08f, ringAlpha));
            _ring.SetPropertyBlock(_block);
            for (int i = 0; i < 12; i++)
            {
                _renderers[i].enabled = progress < 0.76f;
                float angle = i / 12f * Mathf.PI * 2f + i * 0.21f;
                float distance = launch * (0.48f + i % 4 * 0.18f);
                _pieces[i].localPosition = new Vector3(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance - slide * 0.24f, -launch * 1.9f * 0.32f - i % 3 * 0.1f);
                _pieces[i].localRotation = Quaternion.Euler(progress * (i + 2) * Mathf.Rad2Deg, progress * (i + 1) * 0.7f * Mathf.Rad2Deg, angle * Mathf.Rad2Deg);
                _pieces[i].localScale = new Vector3(0.08f + i % 3 * 0.025f, 0.08f, 0.035f) * Mathf.Max(0.05f, 1f - progress * 1.25f);
                Color color = i % 3 == 0 ? new Color(1f, 0.3f, 0.08f) : i % 2 == 0 ? new Color(0.49f, 0.59f, 0.2f) : new Color(0.6f, 0.32f, 0.16f);
                color.a = Mathf.Max(0f, 1f - progress * 1.35f);
                _block.SetColor(BaseColor, color);
                _renderers[i].SetPropertyBlock(_block);
            }
        }

        public void Hide() => _root.SetActive(false);
        public void Dispose() { if (_root != null) Object.Destroy(_root); }
    }
}
