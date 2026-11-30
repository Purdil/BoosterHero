using System;
using System.Collections.Generic;
using DevLib.ObjectPool.Runtime;
using UnityEngine;
using _Project._Scripts.Items;

namespace _Project._Scripts.MapSystem
{
    [RequireComponent(typeof(MapSelector))]
    public class MapManager : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private PoolManagerSO poolManager;
        [SerializeField] private ChunkSystem chunkSystem;

        [Header("Map Progression")]
        [SerializeField] private MapType currentMapType = MapType.Spring;
        [SerializeField] private HeightMapProgressionSO progression;
        [Tooltip("Empty uses CurrentMapType. Theme changes independently of difficulty height.")]
        [SerializeField] private List<MapType> mapTypeCycle = new();

        [Header("Loaded Chunk Window")]
        [SerializeField, Min(0)] private int chunksBelow = 1;
        [SerializeField, Min(0)] private int chunksAbove = 2;
        [SerializeField, Min(0)] private int predictivePaddingChunks = 1;
        [SerializeField, Min(0)] private int maxPredictiveChunks = 2;
        [SerializeField, Min(0)] private int unloadPaddingChunks = 1;
        [SerializeField, Min(0.1f)] private float failedLoadRetryInterval = 1f;

        private readonly Dictionary<int, MapData> _mapDataByChunk = new();
        private readonly Dictionary<int, HashSet<GameObject>> _usedPrefabsByTheme = new();
        private readonly Dictionary<int, MapStage> _loadedStageByChunk = new();
        private readonly Dictionary<int, StageItemLayout> _itemLayoutsByChunk = new();
        private readonly List<Chunk> _requiredChunks = new();
        private readonly List<int> _indicesToUnload = new();

        private MapSelector _mapSelector;
        private int _lastLoadMinIndex = -1;
        private int _lastLoadMaxIndex = -1;
        private int _lastKeepMinIndex = -1;
        private int _lastKeepMaxIndex = -1;
        private bool _lastRefreshSucceeded;
        private float _nextRetryTime;

        public event Action<Chunk, MapStage> StageLoaded;
        public event Action<Chunk, MapStage> StageWillUnload;

        public MapType CurrentMapType
        {
            get => currentMapType;
            set => currentMapType = value;
        }

        public int GetDifficultyAtHeight(float height) => progression.GetDifficulty(height);

        private void Awake()
        {
            _mapSelector = GetComponent<MapSelector>();
        }

        private void OnDisable()
        {
            UnloadAllStages();
            InvalidateRefreshCache();
        }

        public bool RefreshVisibleChunks(float playerY)
        {
            return RefreshVisibleChunks(playerY, playerY);
        }

        public bool RefreshVisibleChunks(float currentY, float predictedY)
        {
            if (!HasRequiredDependencies())
            {
                return false;
            }

            if (!chunkSystem.TryGetChunkIndex(currentY, out int currentIndex))
            {
                return false;
            }

            if (!chunkSystem.TryGetChunkIndex(predictedY, out int predictedIndex))
            {
                predictedIndex = predictedY < currentY ? 0 : currentIndex;
            }

            predictedIndex = Mathf.Clamp(
                predictedIndex,
                Mathf.Max(0, currentIndex - maxPredictiveChunks),
                currentIndex + maxPredictiveChunks);

            int loadMinIndex = Mathf.Max(0, currentIndex - chunksBelow);
            int loadMaxIndex = currentIndex + chunksAbove;

            if (predictedIndex > currentIndex)
            {
                loadMaxIndex = Mathf.Max(
                    loadMaxIndex,
                    predictedIndex + predictivePaddingChunks);
            }
            else if (predictedIndex < currentIndex)
            {
                loadMinIndex = Mathf.Min(
                    loadMinIndex,
                    Mathf.Max(0, predictedIndex - predictivePaddingChunks));
            }

            int keepMinIndex = Mathf.Max(0, loadMinIndex - unloadPaddingChunks);
            int keepMaxIndex = loadMaxIndex + unloadPaddingChunks;

            bool sameRange = loadMinIndex == _lastLoadMinIndex
                             && loadMaxIndex == _lastLoadMaxIndex
                             && keepMinIndex == _lastKeepMinIndex
                             && keepMaxIndex == _lastKeepMaxIndex;
            if (sameRange)
            {
                if (_lastRefreshSucceeded)
                {
                    return true;
                }

                if (Time.unscaledTime < _nextRetryTime)
                {
                    return false;
                }
            }

            CacheRefreshRange(loadMinIndex, loadMaxIndex, keepMinIndex, keepMaxIndex);

            if (!chunkSystem.EnsureAutomaticChunkRange(loadMaxIndex))
            {
                ScheduleRetry();
                return false;
            }

            if (!chunkSystem.TryGetChunk(currentIndex, out _)
                || !chunkSystem.GetChunksInRange(loadMinIndex, loadMaxIndex, _requiredChunks))
            {
                ScheduleRetry();
                return false;
            }

            CollectChunksToUnload(keepMinIndex, keepMaxIndex);
            foreach (int chunkIndex in _indicesToUnload)
            {
                UnloadChunk(chunkIndex);
            }

            int expectedChunkCount = loadMaxIndex - loadMinIndex + 1;
            bool allRequiredChunksLoaded = _requiredChunks.Count == expectedChunkCount;
            foreach (Chunk chunk in _requiredChunks)
            {
                if (!_loadedStageByChunk.ContainsKey(chunk.Index) && !TryLoadChunk(chunk))
                {
                    allRequiredChunksLoaded = false;
                }
            }

            _lastRefreshSucceeded = allRequiredChunksLoaded;
            if (!allRequiredChunksLoaded)
            {
                _nextRetryTime = Time.unscaledTime + failedLoadRetryInterval;
            }

            return allRequiredChunksLoaded;
        }

        public bool IsChunkLoaded(int chunkIndex)
        {
            return _loadedStageByChunk.ContainsKey(chunkIndex);
        }

        public bool TryGetLoadedStage(int chunkIndex, out MapStage stage)
        {
            return _loadedStageByChunk.TryGetValue(chunkIndex, out stage);
        }

        internal SeasonalFeature GetAirFeature(Vector3 position, Vector3 faceNormal)
        {
            if (!chunkSystem.TryGetChunkIndex(position.y, out int index)
                || !_loadedStageByChunk.TryGetValue(index, out MapStage stage) || stage == null) return null;

            SeasonalFeature feature = stage.SeasonalFeature;
            return feature != null && feature.ContainsAirPoint(position, faceNormal) ? feature : null;
        }

        public bool TryPrepareStart(out MapSpawnPoint spawnPoint)
        {
            spawnPoint = null;
            if (!HasRequiredDependencies() || !chunkSystem.EnsureChunkRange(0)
                || !chunkSystem.TryGetChunk(0, out Chunk first)) return false;
            if (!RefreshVisibleChunks(first.StartY + 0.01f)
                || !TryGetLoadedStage(0, out MapStage stage) || stage == null) return false;
            spawnPoint = stage.PlayerSpawnPoint;
            if (spawnPoint != null && spawnPoint.Support != null) return true;
            Debug.LogError($"{stage.name} requires an authored player spawn point and support platform.", stage);
            return false;
        }

        public void ResetMap()
        {
            _mapDataByChunk.TryGetValue(0, out MapData previousStart);
            UnloadAllStages();
            _mapDataByChunk.Clear();
            _itemLayoutsByChunk.Clear();
            _usedPrefabsByTheme.Clear();
            _mapSelector?.ResetSelection(previousStart);
            InvalidateRefreshCache();
        }

        private bool TryLoadChunk(Chunk chunk)
        {
            if (!_mapDataByChunk.TryGetValue(chunk.Index, out MapData mapData))
            {
                // A preloaded stage uses its own height, never the player's current stage.
                int mapLevel = progression.GetDifficulty(chunk.StartY);
                int themeIndex = progression.GetThemeBlock(chunk.StartY);
                MapType mapType = mapTypeCycle != null && mapTypeCycle.Count > 0
                    ? mapTypeCycle[themeIndex % mapTypeCycle.Count]
                    : currentMapType;
                if (!_usedPrefabsByTheme.TryGetValue(themeIndex, out var usedPrefabs))
                {
                    usedPrefabs = new HashSet<GameObject>();
                    _usedPrefabsByTheme.Add(themeIndex, usedPrefabs);
                }
                if (!_mapSelector.TryGetMapData(mapLevel, mapType, usedPrefabs, out mapData))
                {
                    Debug.LogWarning(
                        $"{nameof(MapManager)}: 청크 {chunk.Index}에 사용할 " +
                        $"MapData(level: {mapLevel}, type: {mapType})가 없습니다.",
                        this);
                    return false;
                }

                _mapDataByChunk.Add(chunk.Index, mapData);
                usedPrefabs.Add(mapData.mapItem.prefab);
            }

            if (mapData == null || mapData.mapItem == null)
            {
                Debug.LogWarning(
                    $"{nameof(MapManager)}: 청크 {chunk.Index}의 MapData 또는 PoolItem이 비어 있습니다.",
                    this);
                return false;
            }

            IPoolable pooledStage;
            try
            {
                pooledStage = poolManager.Pop<IPoolable>(mapData.mapItem);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"{nameof(MapManager)}: 청크 {chunk.Index}의 스테이지 Pop 중 오류가 발생했습니다.\n" +
                    exception.Message,
                    this);
                return false;
            }

            if (pooledStage is not MapStage stage)
            {
                if (pooledStage != null)
                {
                    poolManager.Push(pooledStage);
                }

                Debug.LogWarning(
                    $"{nameof(MapManager)}: 청크 {chunk.Index}의 PoolItem 프리팹에 " +
                    $"{nameof(MapStage)}가 없습니다.",
                    this);
                return false;
            }

            if (stage == null)
            {
                Debug.LogWarning(
                    $"{nameof(MapManager)}: 청크 {chunk.Index}의 스테이지를 풀에서 가져오지 못했습니다.",
                    this);
                return false;
            }

            stage.transform.position = new Vector3(
                transform.position.x,
                chunk.StartY,
                transform.position.z);

            int difficulty = progression.GetDifficulty(chunk.StartY);
            stage.SetDifficulty(difficulty);
            // The current four-face stages have no authored exit. Use a stable direction
            // until the single-face route supplies its exit direction after rotation.
            stage.PrepareSeasonalFeature(chunk.Index % 2 == 0 ? 1 : -1);
            if (stage.ItemSpawner != null)
            {
                _itemLayoutsByChunk.TryGetValue(chunk.Index, out var layout);
                _itemLayoutsByChunk[chunk.Index] = stage.ItemSpawner.Prepare(difficulty, layout);
            }
            _loadedStageByChunk.Add(chunk.Index, stage);
            StageLoaded?.Invoke(chunk, stage);
            return true;
        }

        private void CollectChunksToUnload(int keepMinIndex, int keepMaxIndex)
        {
            _indicesToUnload.Clear();
            foreach (int chunkIndex in _loadedStageByChunk.Keys)
            {
                if (chunkIndex < keepMinIndex || chunkIndex > keepMaxIndex)
                {
                    _indicesToUnload.Add(chunkIndex);
                }
            }
        }

        private void UnloadChunk(int chunkIndex)
        {
            if (!_loadedStageByChunk.TryGetValue(chunkIndex, out MapStage stage))
            {
                return;
            }

            if (stage == null)
            {
                _loadedStageByChunk.Remove(chunkIndex);
                return;
            }

            stage.ItemSpawner?.CaptureCollected();

            if (chunkSystem != null && chunkSystem.TryGetChunk(chunkIndex, out Chunk chunk))
            {
                StageWillUnload?.Invoke(chunk, stage);
            }

            _loadedStageByChunk.Remove(chunkIndex);
            poolManager.Push(stage);
        }

        private void UnloadAllStages()
        {
            if (_loadedStageByChunk.Count == 0)
            {
                return;
            }

            _indicesToUnload.Clear();
            _indicesToUnload.AddRange(_loadedStageByChunk.Keys);
            foreach (int chunkIndex in _indicesToUnload)
            {
                UnloadChunk(chunkIndex);
            }
        }

        private bool HasRequiredDependencies()
        {
            if (chunkSystem != null && poolManager != null && _mapSelector != null && progression != null)
            {
                return true;
            }

            Debug.LogError(
                $"{nameof(MapManager)}: ChunkSystem, PoolManager, MapSelector, HeightMapProgressionSO 참조가 모두 필요합니다.",
                this);
            return false;
        }

        private void CacheRefreshRange(
            int loadMinIndex,
            int loadMaxIndex,
            int keepMinIndex,
            int keepMaxIndex)
        {
            _lastLoadMinIndex = loadMinIndex;
            _lastLoadMaxIndex = loadMaxIndex;
            _lastKeepMinIndex = keepMinIndex;
            _lastKeepMaxIndex = keepMaxIndex;
            _lastRefreshSucceeded = false;
        }

        private void ScheduleRetry()
        {
            _lastRefreshSucceeded = false;
            _nextRetryTime = Time.unscaledTime + failedLoadRetryInterval;
        }

        private void InvalidateRefreshCache()
        {
            _lastLoadMinIndex = -1;
            _lastLoadMaxIndex = -1;
            _lastKeepMinIndex = -1;
            _lastKeepMaxIndex = -1;
            _lastRefreshSucceeded = false;
            _nextRetryTime = 0f;
        }
    }
}
