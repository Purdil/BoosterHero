// Permanent Editor authoring recipe: wire approved spring map into existing streaming.
if(UnityEditor.EditorApplication.isPlaying)throw new System.InvalidOperationException("Exit Play Mode before scene wiring.");
var stagePath="Assets/_Project/_Prefabs/EarthTower/Spring/Spring_EarthTower_Stage.prefab";
var data=UnityEditor.AssetDatabase.LoadAssetAtPath<_Project._Scripts.MapSystem.MapData>("Assets/_Project/_Data/_SO/MapData/Spring_EarthTower_MapData.asset");
if(!data||!data.mapItem||!data.mapItem.prefab)throw new System.InvalidOperationException("BuildUnitySpring must run first.");
// Retain the existing stage's patrol enemy, positioned on a matching new ledge.
var root=UnityEditor.PrefabUtility.LoadPrefabContents(stagePath);
try{
    if(!root.GetComponentInChildren<_Project._Scripts.Enemy.HedgehogEnemy>()){
        var asset=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/_Prefabs/Enemy/HedgehogEnemy.prefab");
        if(asset){
            var group=new UnityEngine.GameObject("Enemies");group.transform.SetParent(root.transform,false);
            var enemy=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(asset,root.scene);enemy.name="HedgehogEnemy";enemy.transform.SetParent(group.transform,false);
            var platform=root.transform.Find("Platforms/Platform_F2_04");var collider=platform.GetComponent<UnityEngine.BoxCollider>();
            var position=platform.localPosition+new UnityEngine.Vector3(-1f,collider.center.y+collider.size.y*.5f+.02f,0);
            enemy.transform.localPosition=position;enemy.transform.localRotation=UnityEngine.Quaternion.identity;
        }
    }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root,stagePath);
}finally{UnityEditor.PrefabUtility.UnloadPrefabContents(root);}
var manager=UnityEngine.Object.FindFirstObjectByType<_Project._Scripts.MapSystem.MapManager>();
var surface=UnityEngine.Object.FindFirstObjectByType<_Project._Scripts.Traversal.TowerSurface>();
var chunk=UnityEngine.Object.FindFirstObjectByType<_Project._Scripts.MapSystem.ChunkSystem>();
var player=UnityEngine.Object.FindFirstObjectByType<_Project._Scripts.Player.Player>();
if(!manager||!surface||!chunk||!player)throw new System.InvalidOperationException("Game scene dependencies are missing.");
var selector=manager.GetComponent<_Project._Scripts.MapSystem.MapSelector>();
var streaming=manager.GetComponent<_Project._Scripts.MapSystem.MapStreamingController>();
var managerSO=new UnityEditor.SerializedObject(manager);
var pool=(DevLib.ObjectPool.Runtime.PoolManagerSO)managerSO.FindProperty("poolManager").objectReferenceValue;
if(!pool)throw new System.InvalidOperationException("MapManager has no pool manager.");
UnityEditor.Undo.RecordObjects(new UnityEngine.Object[]{manager,manager.transform,selector,streaming,pool},"Connect spring map streaming");
managerSO.FindProperty("chunkSystem").objectReferenceValue=chunk;
managerSO.FindProperty("currentMapType").enumValueIndex=(int)_Project._Scripts.MapSystem.MapType.Spring;managerSO.ApplyModifiedProperties();
// Old GreyBrick prefab included its centre offset; spring assembly is centred at zero.
// MapManager places chunks using its own XZ, so align it with the existing surface.
manager.transform.position=new UnityEngine.Vector3(surface.Center.x,manager.transform.position.y,surface.Center.z);
var selectorSO=new UnityEditor.SerializedObject(selector);var list=selectorSO.FindProperty("mapDataList");bool registered=false;
for(int i=list.arraySize-1;i>=0;i--){
    var entry=list.GetArrayElementAtIndex(i);var value=entry.objectReferenceValue;
    if(value==data){registered=true;continue;}
    if(UnityEditor.AssetDatabase.GetAssetPath(value)=="Assets/_Project/_Data/_SO/MapData/GreyBrick_4FaceStage_MapData.asset"){
        entry.objectReferenceValue=data;registered=true;
    }
}
if(!registered){int i=list.arraySize;list.arraySize++;list.GetArrayElementAtIndex(i).objectReferenceValue=data;}
if(selectorSO.FindProperty("repeatLevelCount").intValue<1)selectorSO.FindProperty("repeatLevelCount").intValue=1;
selectorSO.ApplyModifiedProperties();
var streamingSO=new UnityEditor.SerializedObject(streaming);streamingSO.FindProperty("target").objectReferenceValue=player;streamingSO.FindProperty("mapManager").objectReferenceValue=manager;streamingSO.ApplyModifiedProperties();
pool.itemList.RemoveAll(i=>UnityEditor.AssetDatabase.GetAssetPath(i)=="Assets/_Project/_Data/_SO/PoolItem/GreyBrick_4FaceStage_PoolItem.asset");
if(!pool.itemList.Contains(data.mapItem))pool.itemList.Add(data.mapItem);
UnityEditor.EditorUtility.SetDirty(pool);UnityEditor.EditorUtility.SetDirty(manager);UnityEditor.EditorUtility.SetDirty(selector);UnityEditor.EditorUtility.SetDirty(streaming);
UnityEditor.AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(manager.gameObject.scene);
return new{scene=manager.gameObject.scene.path,mapData=UnityEditor.AssetDatabase.GetAssetPath(data),poolItem=UnityEditor.AssetDatabase.GetAssetPath(data.mapItem),
    managerPosition=manager.transform.position.ToString(),surfaceCenter=surface.Center.ToString(),poolItems=pool.itemList.Select(i=>i.name).ToArray(),
    repeatLevels=new UnityEditor.SerializedObject(selector).FindProperty("repeatLevelCount").intValue,
    saved=!manager.gameObject.scene.isDirty};
