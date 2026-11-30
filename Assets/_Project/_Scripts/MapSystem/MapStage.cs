using DevLib.ObjectPool.Runtime;
using UnityEngine;
using _Project._Scripts.Items;
using EnemyAgent = _Project._Scripts.Enemy.Enemy;

namespace _Project._Scripts.MapSystem
{
    public class MapStage : PoolableMono
    {
        [SerializeField] private MapSpawnPoint playerSpawnPoint;
        [SerializeField] private SeasonalFeature seasonalFeature;
        public MapSpawnPoint PlayerSpawnPoint => playerSpawnPoint;
        public SeasonalFeature SeasonalFeature => seasonalFeature;
        public StageItemSpawner ItemSpawner => GetComponent<StageItemSpawner>();
        public int Difficulty { get; private set; }
        public void SetDifficulty(int difficulty) => Difficulty = Mathf.Max(0, difficulty);
        public void PrepareSeasonalFeature(int exitDirection)
        {
            if (seasonalFeature != null) seasonalFeature.Prepare(transform, exitDirection);
        }
        private EnemyAgent[] _enemies;
        private Item[] _items;
        private void Awake() => CacheEnemies();
        private void CacheEnemies()
        {
            if (_enemies == null) _enemies = GetComponentsInChildren<EnemyAgent>(true);
            if (_items == null) _items = GetComponentsInChildren<Item>(true);
        }
        public override void ResetItem()
        {
            base.ResetItem();
            if (seasonalFeature != null) seasonalFeature.ResetFeature();
            CacheEnemies();
            for (int i = 0; i < _enemies.Length; i++)
                if (_enemies[i] != null) _enemies[i].ResetForSpawn();
            for (int i = 0; i < _items.Length; i++)
                if (_items[i] != null) _items[i].ResetForSpawn();
            ItemSpawner?.ClearSpawn();
        }
    }
}
