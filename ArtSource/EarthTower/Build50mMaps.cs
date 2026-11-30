// Permanent Editor authoring: 50m maps, 100m themes, two variants per difficulty.
if(UnityEngine.Application.isPlaying)throw new System.InvalidOperationException("Author maps in Edit Mode.");
string phase="body mesh";
UnityEngine.SceneManagement.Scene authorScene=default;
try{
// Every season now owns its approved block-kit atlas UVs and 50m body.
var physics=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.PhysicsMaterial>("Assets/_Project/_Mat/Physics Material/Non Friction.physicMaterial");
var scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
authorScene=scene;
var datasets=new System.Collections.Generic.List<_Project._Scripts.MapSystem.MapData>();
var results=new System.Collections.Generic.List<object>();
var enemyAsset=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/_Prefabs/Enemy/HedgehogEnemy.prefab");
void Apply(UnityEngine.Transform tr,UnityEngine.Matrix4x4 matrix){tr.localPosition=matrix.GetColumn(3);tr.localRotation=matrix.rotation;tr.localScale=matrix.lossyScale;}
foreach(var season in new[]{"Spring","Summer","Fall","Winter"}){
    phase=season+" body prefab";
    var source=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/_Prefabs/EarthTower/"+season+"/"+season+"_EarthTower_Stage.prefab");
    var propsPath="Assets/_Project/_Prefabs/EarthTower/"+season+"/Props";
    var stagesPath="Assets/_Project/_Prefabs/EarthTower/"+season+"/Stages50m";System.IO.Directory.CreateDirectory(stagesPath);
    var manifest=Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText("Assets/_Project/_Graphics/EarthTower/"+season+"/"+season+"Manifest.json"));
    var propByName=manifest["instances"].ToDictionary(i=>(string)i["name"],i=>(string)i["prop"]);
    var mat=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/_Project/_Graphics/EarthTower/"+season+"/"+season+"Kit_Shared.mat");
    var body=new UnityEngine.GameObject(season+"_EarthBody_50m");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(body,scene);
    bool blockStyle=true;
    var seasonBodyMesh=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>("Assets/_Project/_Graphics/EarthTower/"+season+"/"+season+"Block_EarthBody_8x8x50.asset");
    body.layer=UnityEngine.LayerMask.NameToLayer("Ground");body.AddComponent<UnityEngine.MeshFilter>().sharedMesh=seasonBodyMesh;body.AddComponent<UnityEngine.MeshRenderer>().sharedMaterial=mat;
    var bodyBox=body.AddComponent<UnityEngine.BoxCollider>();bodyBox.center=new UnityEngine.Vector3(0,25,0);bodyBox.size=new UnityEngine.Vector3(8,50,8);bodyBox.sharedMaterial=physics;
    var bodyPrefab=UnityEditor.PrefabUtility.SaveAsPrefabAsset(body,propsPath+"/"+(blockStyle?season+"Block_EarthBody_50m":season+"_EarthBody_50m")+".prefab");UnityEngine.Object.DestroyImmediate(body);
    UnityEngine.GameObject Spawn(UnityEngine.Transform template,UnityEngine.Transform parent,UnityEngine.Matrix4x4 local){
        var asset=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(propsPath+"/"+propByName[template.name]+".prefab");
        var item=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(asset,scene);item.name=template.name;item.transform.SetParent(parent,false);Apply(item.transform,local);return item;
    }
    var oldPlatforms=source.transform.Find("Platforms");
    var treeGroup=source.transform.Find(season=="Spring"?"Sakura":season=="Summer"?"Palms":season=="Fall"?"Maples":"SnowPines");
    var decorationGroups=source.transform.Cast<UnityEngine.Transform>().Where(t=>t.name=="Flowers"||t.name=="BeachProps"||t.name=="AutumnProps"||t.name=="WinterProps"||t.name=="GrassAndStones"||t.name=="SeaGrass").ToArray();
    for(int difficulty=0;difficulty<2;difficulty++)for(int variant=0;variant<2;variant++){
        phase=season+" variant "+difficulty+"/"+variant;
        string name=season+"_50m_"+(difficulty==0?"Easy":"Normal")+"_"+(variant==0?"A":"B");
        // Preserve previously authored stages; delete a specific stage asset to rebuild it.
        var existingData=UnityEditor.AssetDatabase.LoadAssetAtPath<_Project._Scripts.MapSystem.MapData>("Assets/_Project/_Data/_SO/MapData/"+name+".asset");
        var existingPrefab=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(stagesPath+"/"+name+".prefab");
        if(existingData&&existingPrefab&&existingData.mapItem&&existingData.mapItem.prefab==existingPrefab){datasets.Add(existingData);results.Add(new{name,difficulty,reused=true});continue;}
        var poolPath="Assets/_Project/_Data/_SO/PoolItem/"+name+".asset";
        var pool=UnityEditor.AssetDatabase.LoadAssetAtPath<DevLib.ObjectPool.Runtime.PoolItemSO>(poolPath);
        if(!pool){pool=UnityEngine.ScriptableObject.CreateInstance<DevLib.ObjectPool.Runtime.PoolItemSO>();UnityEditor.AssetDatabase.CreateAsset(pool,poolPath);}
        pool.poolingName=name;pool.initCount=1;
        var root=new UnityEngine.GameObject(name);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,scene);
        root.AddComponent<_Project._Scripts.MapSystem.MapStage>().PoolItem=pool;
        var bodyGroup=new UnityEngine.GameObject("Body");bodyGroup.transform.SetParent(root.transform,false);
        var bodyInstance=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(bodyPrefab,scene);bodyInstance.transform.SetParent(bodyGroup.transform,false);
        var platformGroup=new UnityEngine.GameObject("Platforms");platformGroup.transform.SetParent(root.transform,false);
        var wallGroup=new UnityEngine.GameObject("WallTrees");wallGroup.transform.SetParent(root.transform,false);
        int rows=difficulty==0?10:9;float spacing=difficulty==0?5f:5.5f;float width=difficulty==0?1.10f:.85f;
        var random=new System.Random(7351+difficulty*211+variant*977);
        var landings=new UnityEngine.Transform[4,rows];
        for(int face=0;face<4;face++)for(int row=0;row<rows;row++){
            phase=season+" landing "+face+"/"+row;
            string suffix="F"+face+"_"+((row%6)+1).ToString("00");
            var template=oldPlatforms.Find("Platform_"+suffix);
            var tangent=template.localRotation*UnityEngine.Vector3.right;
            var faceCenter=template.localPosition;faceCenter.y=0;faceCenter-=tangent*UnityEngine.Vector3.Dot(faceCenter,tangent);
            float direction=(row+face+variant)%2==0?-1f:1f;
            float h=direction*(difficulty==0?1.45f:1.75f)+(float)(random.NextDouble()-.5)*.36f;
            var landing=new UnityEngine.GameObject("Landing_F"+face+"_"+(row+1).ToString("00"));landing.transform.SetParent(platformGroup.transform,false);
            landing.transform.localPosition=faceCenter+tangent*h+UnityEngine.Vector3.up*(3+row*spacing);landing.transform.localRotation=template.localRotation;
            var plate=Spawn(template,landing.transform,UnityEngine.Matrix4x4.identity);plate.name="Platform_F"+face+"_"+(row+1).ToString("00");plate.transform.localScale=new UnityEngine.Vector3(width,1,1);landings[face,row]=plate.transform;
            foreach(var group in decorationGroups)foreach(UnityEngine.Transform decoration in group){
                if(!decoration.name.EndsWith(suffix))continue;
                var item=Spawn(decoration,landing.transform,template.worldToLocalMatrix*decoration.localToWorldMatrix);
                var p=item.transform.localPosition;p.x*=width;item.transform.localPosition=p;
            }
        }
        if(treeGroup){
            phase=season+" trees";
            foreach(UnityEngine.Transform tree in treeGroup){
                if(blockStyle){
                    var item=Spawn(tree,wallGroup.transform,tree.localToWorldMatrix);var p=item.transform.localPosition;p.y*=50f/30f;item.transform.localPosition=p;continue;
                }
                if(tree.name.Contains("_Wall_")){
                    var item=Spawn(tree,wallGroup.transform,tree.localToWorldMatrix);var p=item.transform.localPosition;p.y*=50f/30f;item.transform.localPosition=p;
                }else if(tree.name.Contains("_Ledge_F")){
                    int face=int.Parse(tree.name.Substring(tree.name.Length-1));
                    var template=oldPlatforms.Cast<UnityEngine.Transform>().Where(t=>t.name.StartsWith("Platform_F"+face+"_")).OrderBy(t=>UnityEngine.Mathf.Abs(t.position.y-tree.position.y)).First();
                    int targetRow=variant==0?3:5;
                    var item=Spawn(tree,landings[face,targetRow].parent,template.worldToLocalMatrix*tree.localToWorldMatrix);
                    var p=item.transform.localPosition;p.x*=width;item.transform.localPosition=p;
                }
            }
        }
        if(blockStyle){
            var strata=new UnityEngine.GameObject("SoilStrata");strata.transform.SetParent(root.transform,false);
            foreach(UnityEngine.Transform template in source.transform.Find("SoilStrata")){
                var item=Spawn(template,strata.transform,template.localToWorldMatrix);var p=item.transform.localPosition;p.y*=50f/30f;item.transform.localPosition=p;
            }
            var backgroundAsset=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/_Prefabs/EarthTower/"+season+"/Background/"+season+"Block_Backdrop.prefab");
            var background=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(backgroundAsset,scene);background.name=season+"Block_Backdrop";background.transform.SetParent(root.transform,false);
            foreach(UnityEngine.Transform item in background.transform){var p=item.localPosition;p.y*=50f/30f;item.localPosition=p;}
        }
        if(season=="Winter"){
            var snowGroup=new UnityEngine.GameObject("WallSnow");snowGroup.transform.SetParent(root.transform,false);
            foreach(UnityEngine.Transform template in source.transform.Find("WallSnow")){
                var item=Spawn(template,snowGroup.transform,template.localToWorldMatrix);var p=item.transform.localPosition;p.y*=50f/30f;item.transform.localPosition=p;
            }
        }
        if(enemyAsset){
            phase=season+" enemy";
            var group=new UnityEngine.GameObject("Enemies");group.transform.SetParent(root.transform,false);
            var enemy=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(enemyAsset,scene);enemy.name="HedgehogEnemy";enemy.transform.SetParent(landings[2,3],false);
            // World-space size is retained even when the ledge is narrower.
            enemy.transform.localScale=new UnityEngine.Vector3(1/width,1,1);
            var box=landings[2,3].GetComponent<UnityEngine.BoxCollider>();
            enemy.transform.localPosition=new UnityEngine.Vector3((difficulty==0?-1f:-.7f)/width,box.center.y+box.size.y*.5f+.02f,0);
            var enemySO=new UnityEditor.SerializedObject(enemy.GetComponent<_Project._Scripts.Enemy.HedgehogEnemy>());
            // Parent X scale also scales local patrol movement; compensate speed.
            enemySO.FindProperty("moveSpeed").floatValue=1/width;enemySO.ApplyModifiedPropertiesWithoutUndo();
        }
        var prefab=UnityEditor.PrefabUtility.SaveAsPrefabAsset(root,stagesPath+"/"+name+".prefab");pool.prefab=prefab;UnityEditor.EditorUtility.SetDirty(pool);
        var dataPath="Assets/_Project/_Data/_SO/MapData/"+name+".asset";
        var data=UnityEditor.AssetDatabase.LoadAssetAtPath<_Project._Scripts.MapSystem.MapData>(dataPath);
        if(!data){data=UnityEngine.ScriptableObject.CreateInstance<_Project._Scripts.MapSystem.MapData>();UnityEditor.AssetDatabase.CreateAsset(data,dataPath);}
        data.mapType=(_Project._Scripts.MapSystem.MapType)System.Enum.Parse(typeof(_Project._Scripts.MapSystem.MapType),season);data.mapLevel=difficulty;data.mapItem=pool;UnityEditor.EditorUtility.SetDirty(data);datasets.Add(data);
        results.Add(new{name,difficulty,rows,platforms=4*rows,spacing,widthScale=width,height=50,environmentTriangles=root.GetComponentsInChildren<UnityEngine.MeshFilter>().Where(f=>!f.GetComponentInParent<_Project._Scripts.Enemy.HedgehogEnemy>()).Sum(f=>f.sharedMesh.GetIndexCount(0)/3)});
        UnityEngine.Object.DestroyImmediate(root);
    }
}
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
authorScene=default;
var manager=UnityEngine.Object.FindFirstObjectByType<_Project._Scripts.MapSystem.MapManager>();
var chunk=UnityEngine.Object.FindFirstObjectByType<_Project._Scripts.MapSystem.ChunkSystem>();
var selector=manager.GetComponent<_Project._Scripts.MapSystem.MapSelector>();
var chunkSO=new UnityEditor.SerializedObject(chunk);chunkSO.FindProperty("generateIntervalY").floatValue=50;chunkSO.ApplyModifiedProperties();
chunk.GetType().GetMethod("GenerateDefaultChunks",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(chunk,null);
var managerSO=new UnityEditor.SerializedObject(manager);managerSO.FindProperty("chunksPerMapLevel").intValue=1;managerSO.FindProperty("mapLevelsPerTheme").intValue=2;
var cycle=managerSO.FindProperty("mapTypeCycle");cycle.arraySize=4;
for(int i=0;i<4;i++)cycle.GetArrayElementAtIndex(i).intValue=(int)((_Project._Scripts.MapSystem.MapType)System.Enum.Parse(typeof(_Project._Scripts.MapSystem.MapType),new[]{"Spring","Summer","Fall","Winter"}[i]));
managerSO.ApplyModifiedProperties();
var selectorSO=new UnityEditor.SerializedObject(selector);var list=selectorSO.FindProperty("mapDataList");list.arraySize=datasets.Count;
for(int i=0;i<datasets.Count;i++)list.GetArrayElementAtIndex(i).objectReferenceValue=datasets[i];selectorSO.FindProperty("repeatLevelCount").intValue=2;selectorSO.ApplyModifiedProperties();
var pools=(DevLib.ObjectPool.Runtime.PoolManagerSO)managerSO.FindProperty("poolManager").objectReferenceValue;
var oldSpring=UnityEditor.AssetDatabase.LoadAssetAtPath<DevLib.ObjectPool.Runtime.PoolItemSO>("Assets/_Project/_Data/_SO/PoolItem/Spring_EarthTower_PoolItem.asset");
var oldSummer=UnityEditor.AssetDatabase.LoadAssetAtPath<DevLib.ObjectPool.Runtime.PoolItemSO>("Assets/_Project/_Data/_SO/PoolItem/Summer_EarthTower_PoolItem.asset");
var oldFall=UnityEditor.AssetDatabase.LoadAssetAtPath<DevLib.ObjectPool.Runtime.PoolItemSO>("Assets/_Project/_Data/_SO/PoolItem/Fall_EarthTower_PoolItem.asset");
var oldWinter=UnityEditor.AssetDatabase.LoadAssetAtPath<DevLib.ObjectPool.Runtime.PoolItemSO>("Assets/_Project/_Data/_SO/PoolItem/Winter_EarthTower_PoolItem.asset");
pools.itemList.RemoveAll(p=>p==oldSpring||p==oldSummer||p==oldFall||p==oldWinter);
foreach(var data in datasets)if(!pools.itemList.Contains(data.mapItem))pools.itemList.Add(data.mapItem);
UnityEditor.EditorUtility.SetDirty(pools);UnityEditor.AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(manager.gameObject.scene);
var report=new{chunkHeight=50,themeHeight=100,maps=datasets.Count,variants=results};
System.IO.File.WriteAllText("ArtSource/EarthTower/Maps50m_Report.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));
return report;
}catch(System.Exception exception){if(authorScene.IsValid())UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(authorScene);return new{phase,error=exception.ToString()};}
