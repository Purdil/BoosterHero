using System.Collections.Generic;
using _Project._Scripts.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace _Project._Scripts.MapSystem
{
    public class MapSelector : MonoBehaviour
    {
        [SerializeField] private List<MapData> mapDataList = new();

        private readonly Dictionary<(int level, MapType type), List<MapData>> _mapDataDict = new();
        private readonly Dictionary<(int level, MapType type), List<MapData>> _remaining = new();
        private readonly Dictionary<(int level, MapType type), GameObject> _lastPrefab = new();

        private void Awake()
        {
            SetMapDict();
        }

        public bool TryGetMapData(int mapLevel, MapType mapType, out MapData mapData)
        {
            return TryGetMapData(mapLevel, mapType, null, out mapData);
        }

        public bool TryGetMapData(int mapLevel, MapType mapType,
            ISet<GameObject> excludedPrefabs, out MapData mapData)
        {
            mapData = default;

            if (mapLevel < 0)
            {
                return false;
            }

            var key = (level: mapLevel, type: mapType);
            _mapDataDict.TryGetValue(key, out List<MapData> mapDatas);

            if (mapDatas != null &&
                mapDatas.Count > 0)
            {
                if (!_remaining.TryGetValue(key, out var remaining))
                {
                    remaining = new List<MapData>(mapDatas.Count);
                    _remaining.Add(key, remaining);
                }
                _lastPrefab.TryGetValue(key, out var last);
                if (remaining.Count == 0) remaining.AddRange(mapDatas);
                int index = PickIndex(remaining, excludedPrefabs, last);
                // Exclusions can reserve the remaining entries for another slot.
                // Refill only when necessary, never bypass the theme exclusions.
                if (index < 0)
                {
                    remaining.Clear();
                    remaining.AddRange(mapDatas);
                    index = PickIndex(remaining, excludedPrefabs, last);
                }
                if (index >= 0)
                {
                    mapData = remaining[index];
                    remaining[index] = remaining[remaining.Count - 1];
                    remaining.RemoveAt(remaining.Count - 1);
                    _lastPrefab[key] = mapData.mapItem.prefab;
                    return true;
                }
            }

            CLog.LogWarning($"요청한 조건의 맵 데이터 {mapLevel},{mapType} 가 존재하지 않습니다.");
            return false;
        }

        public void ResetSelection(MapData previousStart = null)
        {
            _remaining.Clear();
            _lastPrefab.Clear();
            // Prefer a different first stage on the next run when variants exist.
            if (previousStart != null && previousStart.mapItem != null)
                _lastPrefab[(previousStart.mapLevel, previousStart.mapType)] = previousStart.mapItem.prefab;
        }

        private static int PickIndex(List<MapData> candidates,
            ISet<GameObject> excluded, GameObject last)
        {
            // Reservoir sampling: no temporary candidate list or LINQ allocation.
            for (int pass = 0; pass < 2; pass++)
            {
                int selected = -1;
                int count = 0;
                for (int i = 0; i < candidates.Count; i++)
                {
                    var data = candidates[i];
                    if (data == null || data.mapItem == null || data.mapItem.prefab == null)
                        continue;
                    var prefab = data.mapItem.prefab;
                    if (excluded != null && excluded.Contains(prefab)) continue;
                    if (pass == 0 && prefab == last) continue;
                    if (Random.Range(0, ++count) == 0) selected = i;
                }
                if (selected >= 0) return selected;
            }
            return -1;
        }

        private void SetMapDict()
        {
            _mapDataDict.Clear();
            ResetSelection();

            foreach (MapData mapData in mapDataList)
            {
                if (mapData == null || mapData.mapItem == null || mapData.mapItem.prefab == null)
                {
                    continue;
                }

                (int level, MapType type) key = (mapData.mapLevel, mapData.mapType);
                if (!_mapDataDict.TryGetValue(key, out List<MapData> mapDatas))
                {
                    mapDatas = new List<MapData>();
                    _mapDataDict.Add(key, mapDatas);
                }

                // Different SOs pointing at the same prefab are one map, not variants.
                bool duplicate = false;
                foreach (var existing in mapDatas)
                    if (existing.mapItem.prefab == mapData.mapItem.prefab) duplicate = true;
                if (!duplicate) mapDatas.Add(mapData);
            }
        }
    }
}
