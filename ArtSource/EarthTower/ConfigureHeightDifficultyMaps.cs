using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using _Project._Scripts.MapSystem;
using _Project._Scripts.Items;
using _Project._Scripts.Enemy;
using DevLib.ObjectPool.Runtime;
using Object = UnityEngine.Object;

// Permanent authoring source: run via `unity command script run --file ...` in Edit Mode.
public static class ConfigureHeightDifficultyMaps
{
    public static object Main()
    {
        if(Application.isPlaying) throw new InvalidOperationException("Run in Edit Mode.");
        var manager=Object.FindFirstObjectByType<MapManager>();
        if(manager==null || manager.gameObject.scene.path!="Assets/_Project/_Scenes/_GameScene.unity")
            throw new InvalidOperationException("Open _GameScene first.");
        var managerSo=new SerializedObject(manager);
        var poolManager=(PoolManagerSO)managerSo.FindProperty("poolManager").objectReferenceValue;
        string configPath="Assets/_Project/_Data/_SO/MapData/HeightMapProgression.asset";
        var progression=AssetDatabase.LoadAssetAtPath<HeightMapProgressionSO>(configPath);
        if(progression==null){progression=ScriptableObject.CreateInstance<HeightMapProgressionSO>();AssetDatabase.CreateAsset(progression,configPath);}
        managerSo.FindProperty("progression").objectReferenceValue=progression;
        managerSo.ApplyModifiedPropertiesWithoutUndo();
        var shieldPolicy=AssetDatabase.LoadAssetAtPath<ItemSpawnPolicySO>("Assets/_Project/_Data/_SO/Items/ShieldSpawnPolicy.asset");
        var shieldPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/_Prefabs/Items/ShieldItem.prefab").GetComponent<Item>();
        var enemyPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/_Prefabs/Enemy/HedgehogEnemy.prefab");
        var maps=new List<MapData>(); var report=new List<object>();
        string[] tiers={"Easy","Normal","Advanced","Hard","Expert","Master"};
        int[] rowsByTier={10,10,9,9,8,8};
        float[] widths={1.1f,1f,.9f,.82f,.74f,.66f};
        foreach(MapType theme in Enum.GetValues(typeof(MapType)))
        for(int difficulty=0;difficulty<6;difficulty++)
        for(int variant=0;variant<3;variant++)
        {
            char letter=(char)('A'+variant);
            string name=$"{theme}_50m_{tiers[difficulty]}_{letter}";
            string folder=$"Assets/_Project/_Prefabs/EarthTower/{theme}/Stages50m";
            string path=$"{folder}/{name}.prefab";
            string source=$"{folder}/{theme}_50m_Easy_{letter}.prefab";
            var root=PrefabUtility.LoadPrefabContents(source);
            try
            {
                root.name=name;
                foreach(var enemy in root.GetComponentsInChildren<Enemy>(true)) Object.DestroyImmediate(enemy.gameObject);
                foreach(var item in root.GetComponentsInChildren<Item>(true)) Object.DestroyImmediate(item.gameObject);
                var platforms=root.transform.Find("Platforms");
                int rows=rowsByTier[difficulty];float width=widths[difficulty];
                var random=new System.Random(9107+difficulty*151+variant*997+(int)theme*31);
                var boxes=new List<BoxCollider>();
                foreach(Transform landing in platforms.Cast<Transform>().ToArray())
                {
                    string[] pieces=landing.name.Split('_');
                    if(pieces.Length!=3 || !pieces[0].Equals("Landing")) continue;
                    int face=int.Parse(pieces[1].Substring(1));int row=int.Parse(pieces[2])-1;
                    if(row>=rows){Object.DestroyImmediate(landing.gameObject);continue;}
                    var box=landing.GetComponentsInChildren<BoxCollider>(true).First(c=>c.name.StartsWith("Platform_"));
                    float oldWidth=box.transform.localScale.x;
                    var tangent=landing.localRotation*Vector3.right;
                    var point=landing.localPosition;point-=tangent*Vector3.Dot(point,tangent);
                    float pattern=variant==0 ? ((row+face)%2==0 ? -1f:1f)
                        : variant==1 ? ((row/2+face)%2==0 ? -1f:1f)
                        : Mathf.Sin(row*1.47f+face*.72f);
                    float offset=pattern*(1.05f+difficulty*.18f)+(float)(random.NextDouble()-.5)*.14f;
                    point+=tangent*offset;
                    point.y=3f+44f*row/(rows-1);
                    if(row>0 && row<rows-1)point.y+=Mathf.Sin(row*1.19f+variant+face)*(.05f+difficulty*.015f);
                    landing.localPosition=point;
                    box.transform.localScale=new Vector3(width,1,1);
                    foreach(Transform decoration in landing)
                    {
                        if(decoration==box.transform)continue;
                        Vector3 p=decoration.localPosition;p.x*=width/oldWidth;decoration.localPosition=p;
                    }
                    boxes.Add(box);
                }
                // Pick the front starting platform by actual geometry, independent of art naming.
                var support=boxes.Where(c=>c.transform.TransformPoint(c.center).z<root.transform.position.z-3f)
                    .OrderBy(c=>c.transform.TransformPoint(c.center).y).First();
                var marker=root.GetComponentInChildren<MapSpawnPoint>(true);
                if(marker==null)marker=new GameObject("PlayerSpawnPoint").AddComponent<MapSpawnPoint>();
                marker.transform.SetParent(support.transform,false);
                marker.transform.localPosition=support.center+Vector3.up*support.size.y*.5f;
                var markerSo=new SerializedObject(marker);markerSo.FindProperty("faceIndex").intValue=0;
                markerSo.FindProperty("support").objectReferenceValue=support;markerSo.ApplyModifiedPropertiesWithoutUndo();
                var stage=root.GetComponent<MapStage>();var stageSo=new SerializedObject(stage);
                stageSo.FindProperty("playerSpawnPoint").objectReferenceValue=marker;stageSo.ApplyModifiedPropertiesWithoutUndo();
                // Keep the entry and exit platforms clear; spread encounters across faces and rows.
                var enemySlots=boxes.Where(c=>int.Parse(c.name.Split('_')[2])>1 && int.Parse(c.name.Split('_')[2])<rows)
                    .OrderBy(c=>c.name).ToList();
                for(int i=enemySlots.Count-1;i>0;i--){int j=random.Next(i+1);(enemySlots[i],enemySlots[j])=(enemySlots[j],enemySlots[i]);}
                for(int i=0;i<=difficulty;i++)
                {
                    var box=enemySlots[i];var enemy=(GameObject)PrefabUtility.InstantiatePrefab(enemyPrefab,root.scene);
                    enemy.transform.SetParent(box.transform,false);
                    enemy.transform.localPosition=box.center+Vector3.up*(box.size.y*.5f+.02f);
                    var parentScale=box.transform.lossyScale;
                    enemy.transform.localScale=new Vector3(1/parentScale.x,1/parentScale.y,1/parentScale.z);
                    var enemySo=new SerializedObject(enemy.GetComponent<HedgehogEnemy>());
                    enemySo.FindProperty("moveSpeed").floatValue=(.8f+difficulty*.06f)/Mathf.Abs(parentScale.x);
                    enemySo.FindProperty("startMovingRight").boolValue=(i+variant)%2==0;enemySo.ApplyModifiedPropertiesWithoutUndo();
                }
                var spawner=root.GetComponent<StageItemSpawner>() ?? root.AddComponent<StageItemSpawner>();
                var spawnerSo=new SerializedObject(spawner);
                spawnerSo.FindProperty("itemPrefab").objectReferenceValue=shieldPrefab;
                spawnerSo.FindProperty("policy").objectReferenceValue=shieldPolicy;
                var points=spawnerSo.FindProperty("platformPoints");points.arraySize=boxes.Count;
                for(int i=0;i<boxes.Count;i++)
                {
                    var box=boxes[i];var point=box.transform.Find("ShieldSpawnPoint");
                    if(point==null){point=new GameObject("ShieldSpawnPoint").transform;point.SetParent(box.transform,false);}
                    point.position=box.transform.TransformPoint(box.center+Vector3.up*box.size.y*.5f)+Vector3.up*1.1f;
                    point.localRotation=Quaternion.identity;
                    var scale=point.parent.lossyScale;point.localScale=new Vector3(1/scale.x,1/scale.y,1/scale.z);
                    points.GetArrayElementAtIndex(i).objectReferenceValue=point;
                }
                spawnerSo.ApplyModifiedPropertiesWithoutUndo();
                string poolPath=$"Assets/_Project/_Data/_SO/PoolItem/{name}.asset";
                var pool=AssetDatabase.LoadAssetAtPath<PoolItemSO>(poolPath);
                if(pool==null){pool=ScriptableObject.CreateInstance<PoolItemSO>();AssetDatabase.CreateAsset(pool,poolPath);}
                pool.poolingName=name;pool.initCount=0;stage.PoolItem=pool;
                pool.prefab=PrefabUtility.SaveAsPrefabAsset(root,path);EditorUtility.SetDirty(pool);
                string dataPath=$"Assets/_Project/_Data/_SO/MapData/{name}.asset";
                var data=AssetDatabase.LoadAssetAtPath<MapData>(dataPath);
                if(data==null){data=ScriptableObject.CreateInstance<MapData>();AssetDatabase.CreateAsset(data,dataPath);}
                data.mapType=theme;data.mapLevel=difficulty;data.mapItem=pool;EditorUtility.SetDirty(data);
                maps.Add(data);if(!poolManager.itemList.Contains(pool))poolManager.itemList.Add(pool);
                report.Add(new{name,difficulty,rows,platforms=boxes.Count,widthScale=width,enemies=difficulty+1,pattern=variant});
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        var selector=manager.GetComponent<MapSelector>();var selectorSo=new SerializedObject(selector);
        var list=selectorSo.FindProperty("mapDataList");list.arraySize=maps.Count;
        for(int i=0;i<maps.Count;i++)list.GetArrayElementAtIndex(i).objectReferenceValue=maps[i];
        selectorSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(poolManager);AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);EditorSceneManager.SaveScene(manager.gameObject.scene);
        var result=new{maps=maps.Count,tiers=6,variants=3,difficultyStepHeight=200,maximumDifficultyHeight=1000,themeStepHeight=100,profiles=report};
        File.WriteAllText("ArtSource/EarthTower/HeightDifficultyMaps.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));
        return result;
    }
}
