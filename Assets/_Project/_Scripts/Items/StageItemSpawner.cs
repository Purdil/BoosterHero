using UnityEngine;

namespace _Project._Scripts.Items
{
    [DisallowMultipleComponent]
    public sealed class StageItemSpawner : MonoBehaviour
    {
        [SerializeField] private Item itemPrefab;
        [SerializeField] private ItemSpawnPolicySO policy;
        [Tooltip("One marker above each platform; each platform can spawn at most one item.")]
        [SerializeField] private Transform[] platformPoints = System.Array.Empty<Transform>();
        [SerializeField] private Transform[] seasonalExclusions = System.Array.Empty<Transform>();

        private Item[] _instances;
        private StageItemLayout _layout;
        public int PlatformCount => platformPoints.Length;

        public StageItemLayout Prepare(int difficulty, StageItemLayout cachedLayout)
        {
            ClearSpawn();
            if (itemPrefab == null || policy == null)
            {
                Debug.LogError("StageItemSpawner requires an item prefab and spawn policy.", this);
                return null;
            }
            _instances ??= new Item[platformPoints.Length];
            _layout = cachedLayout != null && cachedLayout.Selected.Length == platformPoints.Length
                ? cachedLayout : StageItemLayout.Roll(platformPoints.Length, policy.Evaluate(difficulty),
                    new System.Random(Random.Range(0, int.MaxValue)), IsEligible);
            for (int i = 0; i < platformPoints.Length; i++)
            {
                if (!_layout.Selected[i] || _layout.Collected[i] || !IsEligible(i)) continue;
                if (_instances[i] == null) _instances[i] = Instantiate(itemPrefab, platformPoints[i]);
                _instances[i].ResetForSpawn();
            }
            return _layout;
        }

        private bool IsEligible(int index) => platformPoints[index] != null
            && System.Array.IndexOf(seasonalExclusions, platformPoints[index]) < 0;

        public void CaptureCollected()
        {
            if (_layout == null || _instances == null) return;
            for (int i = 0; i < _instances.Length; i++)
                if (_layout.Selected[i] && _instances[i] != null && _instances[i].IsCollected)
                    _layout.Collected[i] = true;
        }

        public void ClearSpawn()
        {
            CaptureCollected();
            _layout = null;
            if (_instances == null) return;
            for (int i = 0; i < _instances.Length; i++)
                if (_instances[i] != null) _instances[i].gameObject.SetActive(false);
        }
    }
}
