// Editor authoring recipe: retain spring and register the approved summer beach map.
if(UnityEditor.EditorApplication.isPlaying)throw new System.InvalidOperationException("Exit Play Mode before scene wiring.");
var stagePath="Assets/_Project/_Prefabs/EarthTower/Summer/Summer_EarthTower_Stage.prefab";
var summer=UnityEditor.AssetDatabase.LoadAssetAtPath<_Project._Scripts.MapSystem.MapData>("Assets/_Project/_Data/_SO/MapData/Summer_EarthTower_MapData.asset");
var spring=UnityEditor.AssetDatabase.LoadAssetAtPath<_Project._Scripts.MapSystem.MapData>("Assets/_Project/_Data/_SO/MapData/Spring_EarthTower_MapData.asset");
if(!summer?.mapItem?.prefab||!spring?.mapItem?.prefab)throw new System.InvalidOperationException("Both seasonal map assets are required.");
var root=UnityEditor.PrefabUtility.LoadPrefabContents(stagePath);
try{
    if(!root.GetComponentInChildren<_Project._Scripts.Enemy.HedgehogEnemy>()){
        var asset=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/_Prefabs/Enemy/HedgehogEnemy.prefab");
        if(asset){
            var group=new UnityEngine.GameObject("Enemies");group.transform.SetParent(root.transform,false);
            var enemy=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(asset,root.scene);enemy.name="HedgehogEnemy";enemy.transform.SetParent(group.transform,false);
            var platform=root.transform.Find("Platforms/Platform_F2_04");var collider=platform.GetComponent<UnityEngine.BoxCollider>();
            enemy.transform.localPosition=platform.localPosition+new UnityEngine.Vector3(-1f,collider.center.y+collider.size.y*.5f+.02f,0);
            enemy.transform.localRotation=UnityEngine.Quaternion.identity;
        }
    }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root,stagePath);
}finally{UnityEditor.PrefabUtility.UnloadPrefabContents(root);}
var manager=UnityEngine.Object.FindFirstObjectByType<_Project._Scripts.MapSystem.MapManager>();
var selector=manager.GetComponent<_Project._Scripts.MapSystem.MapSelector>();
var managerSO=new UnityEditor.SerializedObject(manager);
var pool=(DevLib.ObjectPool.Runtime.PoolManagerSO)managerSO.FindProperty("poolManager").objectReferenceValue;
UnityEditor.Undo.RecordObjects(new UnityEngine.Object[]{manager,selector,pool},"Register spring summer map cycle");
var selectorSO=new UnityEditor.SerializedObject(selector);var list=selectorSO.FindProperty("mapDataList");
foreach(var data in new[]{spring,summer}){
    bool registered=false;for(int i=0;i<list.arraySize;i++)if(list.GetArrayElementAtIndex(i).objectReferenceValue==data)registered=true;
    if(!registered){int i=list.arraySize;list.arraySize++;list.GetArrayElementAtIndex(i).objectReferenceValue=data;}
    if(!pool.itemList.Contains(data.mapItem))pool.itemList.Add(data.mapItem);
}
// Existing level lookup and per-type random selection stay in MapSelector.
// Both level-zero datasets repeat at higher requested levels.
if(selectorSO.FindProperty("repeatLevelCount").intValue<1)selectorSO.FindProperty("repeatLevelCount").intValue=1;
selectorSO.ApplyModifiedProperties();
var cycle=managerSO.FindProperty("mapTypeCycle");
if(cycle==null)throw new System.InvalidOperationException("MapManager compilation is not ready.");
cycle.arraySize=2;cycle.GetArrayElementAtIndex(0).enumValueIndex=(int)_Project._Scripts.MapSystem.MapType.Spring;cycle.GetArrayElementAtIndex(1).enumValueIndex=(int)_Project._Scripts.MapSystem.MapType.Summer;
managerSO.ApplyModifiedProperties();
UnityEditor.EditorUtility.SetDirty(pool);UnityEditor.AssetDatabase.SaveAssets();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(manager.gameObject.scene);
return new{maps=Enumerable.Range(0,list.arraySize).Select(i=>list.GetArrayElementAtIndex(i).objectReferenceValue.name).ToArray(),
    cycle=new[]{"Spring","Summer"},chunksPerLevel=managerSO.FindProperty("chunksPerMapLevel").intValue,
    poolItems=pool.itemList.Select(i=>i.name).ToArray(),saved=!manager.gameObject.scene.isDirty};
