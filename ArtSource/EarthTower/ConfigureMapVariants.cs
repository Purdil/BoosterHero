// Permanent authoring source. Extends approved 50m maps without regenerating their art.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using _Project._Scripts.MapSystem;
using DevLib.ObjectPool.Runtime;
using Object = UnityEngine.Object;

public static class ConfigureMapVariants
{
    public static object Main()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Run authoring in Edit Mode.");
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != "Assets/_Project/_Scenes/_GameScene.unity") throw new InvalidOperationException("Open _GameScene first.");
        var manager = Object.FindFirstObjectByType<MapManager>();
        var managerSo = new SerializedObject(manager);
        var poolManager = (PoolManagerSO)managerSo.FindProperty("poolManager").objectReferenceValue;
        var selector = manager.GetComponent<MapSelector>();
        var selectorSo = new SerializedObject(selector);
        var oldList = selectorSo.FindProperty("mapDataList");
        var maps = new List<MapData>();
        var known = new HashSet<MapData>();
        var summary = new List<object>();
        int created = 0;
        foreach (MapType theme in Enum.GetValues(typeof(MapType)))
        for (int difficulty = 0; difficulty < 2; difficulty++)
        for (int variant = 0; variant < 3; variant++)
        {
            string tier = difficulty == 0 ? "Easy" : "Normal";
            string name = $"{theme}_50m_{tier}_{(char)('A' + variant)}";
            string prefabPath = $"Assets/_Project/_Prefabs/EarthTower/{theme}/Stages50m/{name}.prefab";
            bool isNew = !File.Exists(prefabPath);
            string sourcePath = isNew
                ? $"Assets/_Project/_Prefabs/EarthTower/{theme}/Stages50m/{theme}_50m_{tier}_A.prefab" : prefabPath;
            var root = PrefabUtility.LoadPrefabContents(sourcePath);
            try
            {
                root.name = name;
                if (isNew)
                {
                    // C is a real layout variation. Keep every approved mesh/material/prop.
                    foreach (Transform landing in root.transform.Find("Platforms"))
                    {
                        string[] pieces = landing.name.Split('_');
                        int face = int.Parse(pieces[1].Substring(1));
                        int row = int.Parse(pieces[2]) - 1;
                        Vector3 tangent = landing.localRotation * Vector3.right;
                        Vector3 p = landing.localPosition;
                        float oldH = Vector3.Dot(p, tangent);
                        float h = -oldH * (difficulty == 0 ? 0.72f : 0.94f)
                                  + Mathf.Sin(row * 1.17f + face) * 0.22f;
                        p += tangent * (h - oldH);
                        if (row > 0 && row < (difficulty == 0 ? 9 : 8))
                            p.y += Mathf.Sin(row * 0.9f + face) * 0.25f;
                        landing.localPosition = p;
                    }
                    created++;
                }

                // Pick the lowest platform on the actual world-facing front, not a name
                // which may have been rotated by the source prefab's root transform.
                var support = root.GetComponentsInChildren<BoxCollider>(true)
                    .Where(c => c.name.StartsWith("Platform_F", StringComparison.Ordinal)
                             && c.transform.TransformPoint(c.center).z < root.transform.position.z - 3f)
                    .OrderBy(c => c.transform.TransformPoint(c.center + Vector3.up * c.size.y * 0.5f).y)
                    .FirstOrDefault();
                if (support == null) throw new InvalidOperationException(name + " has no front starting ledge.");
                var stage = root.GetComponent<MapStage>();
                var marker = stage.GetComponentInChildren<MapSpawnPoint>(true);
                if (marker == null)
                {
                    var go = new GameObject("PlayerSpawnPoint");
                    marker = go.AddComponent<MapSpawnPoint>();
                }
                marker.transform.SetParent(support.transform, false);
                marker.transform.localPosition = support.center + Vector3.up * support.size.y * 0.5f;
                marker.transform.localRotation = Quaternion.identity;
                marker.transform.localScale = Vector3.one;
                var markerSo = new SerializedObject(marker);
                markerSo.FindProperty("faceIndex").intValue = 0;
                markerSo.FindProperty("support").objectReferenceValue = support;
                markerSo.ApplyModifiedPropertiesWithoutUndo();
                var stageSo = new SerializedObject(stage);
                stageSo.FindProperty("playerSpawnPoint").objectReferenceValue = marker;
                stageSo.ApplyModifiedPropertiesWithoutUndo();

                string poolPath = $"Assets/_Project/_Data/_SO/PoolItem/{name}.asset";
                var pool = AssetDatabase.LoadAssetAtPath<PoolItemSO>(poolPath);
                if (pool == null)
                {
                    pool = ScriptableObject.CreateInstance<PoolItemSO>();
                    pool.poolingName = name;
                    pool.initCount = 0;
                    AssetDatabase.CreateAsset(pool, poolPath);
                }
                stage.PoolItem = pool;
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                pool.prefab = prefab;
                EditorUtility.SetDirty(pool);
                string dataPath = $"Assets/_Project/_Data/_SO/MapData/{name}.asset";
                var data = AssetDatabase.LoadAssetAtPath<MapData>(dataPath);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<MapData>();
                    AssetDatabase.CreateAsset(data, dataPath);
                }
                data.mapType = theme;
                data.mapLevel = difficulty;
                data.mapItem = pool;
                EditorUtility.SetDirty(data);
                maps.Add(data);
                known.Add(data);
                if (!poolManager.itemList.Contains(pool)) poolManager.itemList.Add(pool);
                summary.Add(new { theme = theme.ToString(), difficulty = tier, variant = ((char)('A' + variant)).ToString(), prefabPath,
                    spawnLocal = root.transform.InverseTransformPoint(marker.transform.position).ToString("F4"), support = support.name });
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        // Keep unrelated user-authored selector entries and pool entries.
        for (int i = 0; i < oldList.arraySize; i++)
        {
            var old = oldList.GetArrayElementAtIndex(i).objectReferenceValue as MapData;
            if (old != null && known.Add(old)) maps.Add(old);
        }
        oldList.arraySize = maps.Count;
        for (int i = 0; i < maps.Count; i++) oldList.GetArrayElementAtIndex(i).objectReferenceValue = maps[i];
        selectorSo.FindProperty("repeatLevelCount").intValue = 2;
        selectorSo.ApplyModifiedProperties();
        managerSo.FindProperty("chunksPerMapLevel").intValue = 1;
        managerSo.FindProperty("mapLevelsPerTheme").intValue = 2;
        managerSo.ApplyModifiedProperties();
        EditorUtility.SetDirty(poolManager);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        var result = new { themes = 4, difficultyLevelsPerTheme = 2, variantsPerDifficulty = 3,
            authoredMaps = summary.Count, newPrefabs = created, registeredMaps = maps.Count, mapHeight = 50, themeHeight = 100, maps = summary };
        File.WriteAllText("ArtSource/EarthTower/MapVariantsAndSpawns.json", Newtonsoft.Json.JsonConvert.SerializeObject(result, Newtonsoft.Json.Formatting.Indented));
        return result;
    }
}
