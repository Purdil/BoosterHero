using UnityEngine;

namespace _Project._Scripts.Items
{
    [RequireComponent(typeof(SphereCollider))]
    public abstract class Item : MonoBehaviour
    {
        private bool _collecting;
        private bool _collected;
        public bool IsCollected => _collected;

        protected virtual void Awake() => GetComponent<SphereCollider>().isTrigger = true;

        private void OnTriggerEnter(Collider other) => TryCollect(other.GetComponentInParent<IItemCollector>());
        // A duplicate remains available and can be collected after the current shield breaks.
        private void OnTriggerStay(Collider other) => TryCollect(other.GetComponentInParent<IItemCollector>());

        public bool TryCollect(IItemCollector collector)
        {
            if (_collecting || _collected || !isActiveAndEnabled || collector == null || !collector.CanCollect) return false;
            _collecting = true;
            try
            {
                if (!ApplyTo(collector)) return false;
                _collected = true;
                gameObject.SetActive(false);
                return true;
            }
            finally { _collecting = false; }
        }

        protected abstract bool ApplyTo(IItemCollector collector);

        public void ResetForSpawn()
        {
            _collected = false;
            gameObject.SetActive(true);
        }
    }
}
