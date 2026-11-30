// Replace only Winter visual assets, retaining existing stage GUIDs and gameplay.
if(UnityEngine.Application.isPlaying)throw new System.Exception("Run in Edit Mode.");
var graphics="Assets/_Project/_Graphics/EarthTower/Winter";var props="Assets/_Project/_Prefabs/EarthTower/Winter/Props";
var baseStage=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/_Prefabs/EarthTower/Winter/Winter_EarthTower_Stage.prefab");
var manifest=Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(graphics+"/WinterManifest.json"));
var propByName=manifest["instances"].ToDictionary(i=>(string)i["name"],i=>(string)i["prop"]);
var material=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(graphics+"/WinterKit_Shared.mat");
var physics=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.PhysicsMaterial>("Assets/_Project/_Mat/Physics Material/Non Friction.physicMaterial");
var meshPath=graphics+"/WinterBlock_EarthBody_8x8x50.asset";
var modelPath=graphics+"/Models/WinterBlock_EarthBody.fbx";var importer=(UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath(modelPath);bool readable=importer.isReadable;
try{
    if(!readable){importer.isReadable=true;importer.SaveAndReimport();}
    var model=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(modelPath);var source=model.GetComponentInChildren<UnityEngine.MeshFilter>().sharedMesh;
    var mesh=UnityEngine.Object.Instantiate(source);mesh.name="WinterBlock_EarthBody_8x8x50";var vs=mesh.vertices;for(int i=0;i<vs.Length;i++)vs[i].y*=50f/30f;mesh.vertices=vs;mesh.RecalculateBounds();
    var existing=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(meshPath);
    if(existing){UnityEditor.EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);UnityEditor.EditorUtility.SetDirty(existing);}else UnityEditor.AssetDatabase.CreateAsset(mesh,meshPath);
}finally{if(!readable){importer.isReadable=false;importer.SaveAndReimport();}}
var scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try{
var body=new UnityEngine.GameObject("WinterBlock_EarthBody_50m");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(body,scene);body.layer=UnityEngine.LayerMask.NameToLayer("Ground");
body.AddComponent<UnityEngine.MeshFilter>().sharedMesh=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(meshPath);body.AddComponent<UnityEngine.MeshRenderer>().sharedMaterial=material;
var collider=body.AddComponent<UnityEngine.BoxCollider>();collider.center=new UnityEngine.Vector3(0,25,0);collider.size=new UnityEngine.Vector3(8,50,8);collider.sharedMaterial=physics;
UnityEditor.PrefabUtility.SaveAsPrefabAsset(body,props+"/WinterBlock_EarthBody_50m.prefab");UnityEngine.Object.DestroyImmediate(body);
}finally{UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);}
void Apply(UnityEngine.Transform target,UnityEngine.Matrix4x4 matrix){target.localPosition=matrix.GetColumn(3);target.localRotation=matrix.rotation;target.localScale=matrix.lossyScale;}
var results=new System.Collections.Generic.List<object>();
foreach(var path in UnityEditor.AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/_Project/_Prefabs/EarthTower/Winter/Stages50m"}).Select(UnityEditor.AssetDatabase.GUIDToAssetPath)){
    var root=UnityEditor.PrefabUtility.LoadPrefabContents(path);
    try{
        UnityEngine.GameObject Spawn(string asset,UnityEngine.Transform parent){var go=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(asset),root.scene);go.transform.SetParent(parent,false);return go;}
        var bodyGroup=root.transform.Find("Body");foreach(var child in bodyGroup.Cast<UnityEngine.Transform>().ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
        Spawn(props+"/WinterBlock_EarthBody_50m.prefab",bodyGroup);
        var landingSignatures=new System.Collections.Generic.List<string>();
        foreach(UnityEngine.Transform landing in root.transform.Find("Platforms")){
            landingSignatures.Add(landing.name+"|"+landing.localPosition.ToString("F5")+"|"+landing.localRotation.ToString("F5"));
            var oldPlate=landing.Cast<UnityEngine.Transform>().First(t=>t.GetComponent<UnityEngine.BoxCollider>());
            var matrix=UnityEngine.Matrix4x4.TRS(oldPlate.localPosition,oldPlate.localRotation,oldPlate.localScale);float width=oldPlate.localScale.x;
            var newPlate=Spawn(props+"/WinterBlock_Platform.prefab",landing);newPlate.name=oldPlate.name;Apply(newPlate.transform,matrix);
            // Preserve the existing enemy instance, overrides, state and patrol setup.
            foreach(var enemy in oldPlate.GetComponentsInChildren<_Project._Scripts.Enemy.HedgehogEnemy>(true))enemy.transform.SetParent(newPlate.transform,true);
            UnityEngine.Object.DestroyImmediate(oldPlate.gameObject);
            foreach(var decoration in landing.Cast<UnityEngine.Transform>().Where(t=>t.name.StartsWith("WinterProps_")||t.name.StartsWith("GrassStones_")).ToArray())UnityEngine.Object.DestroyImmediate(decoration.gameObject);
            var parts=landing.name.Split('_');int face=int.Parse(parts[1].Substring(1));int row=int.Parse(parts[2]);string suffix="F"+face+"_"+(((row-1)%6)+1).ToString("00");
            var template=baseStage.transform.Find("Platforms/Platform_"+suffix);
            foreach(var group in new[]{"WinterProps","GrassAndStones"})foreach(UnityEngine.Transform decoration in baseStage.transform.Find(group)){
                if(!decoration.name.EndsWith(suffix))continue;
                var item=Spawn(props+"/"+propByName[decoration.name]+".prefab",landing);item.name=decoration.name;
                Apply(item.transform,template.worldToLocalMatrix*decoration.localToWorldMatrix);var p=item.transform.localPosition;p.x*=width;item.transform.localPosition=p;
            }
        }
        foreach(var oldTree in root.GetComponentsInChildren<UnityEngine.Transform>().Where(t=>t.name.StartsWith("SnowPine_")).ToArray())UnityEngine.Object.DestroyImmediate(oldTree.gameObject);
        var wall=root.transform.Find("WallTrees");
        foreach(UnityEngine.Transform template in baseStage.transform.Find("SnowPines")){
            var item=Spawn(props+"/"+propByName[template.name]+".prefab",wall);item.name=template.name;Apply(item.transform,template.localToWorldMatrix);var p=item.transform.localPosition;p.y*=50f/30f;item.transform.localPosition=p;
        }
        var legacyWallSnow=root.transform.Find("WallSnowDecor");if(legacyWallSnow)UnityEngine.Object.DestroyImmediate(legacyWallSnow.gameObject);
        foreach(var oldSnow in root.GetComponentsInChildren<UnityEngine.Transform>().Where(t=>t.name.StartsWith("WallSnow_")).ToArray())UnityEngine.Object.DestroyImmediate(oldSnow.gameObject);
        var wallSnow=root.transform.Find("WallSnow");if(wallSnow)UnityEngine.Object.DestroyImmediate(wallSnow.gameObject);
        var wallSnowGo=new UnityEngine.GameObject("WallSnow");wallSnowGo.transform.SetParent(root.transform,false);
        foreach(UnityEngine.Transform template in baseStage.transform.Find("WallSnow")){
            var item=Spawn(props+"/"+propByName[template.name]+".prefab",wallSnowGo.transform);item.name=template.name;Apply(item.transform,template.localToWorldMatrix);var p=item.transform.localPosition;p.y*=50f/30f;item.transform.localPosition=p;
        }
        var strata=root.transform.Find("SoilStrata");if(strata)UnityEngine.Object.DestroyImmediate(strata.gameObject);
        var strataGo=new UnityEngine.GameObject("SoilStrata");strataGo.transform.SetParent(root.transform,false);
        foreach(UnityEngine.Transform template in baseStage.transform.Find("SoilStrata")){
            var item=Spawn(props+"/"+propByName[template.name]+".prefab",strataGo.transform);item.name=template.name;Apply(item.transform,template.localToWorldMatrix);var p=item.transform.localPosition;p.y*=50f/30f;item.transform.localPosition=p;
        }
        var oldBackground=root.transform.Find("WinterBlock_Backdrop");if(oldBackground)UnityEngine.Object.DestroyImmediate(oldBackground.gameObject);
        var background=Spawn("Assets/_Project/_Prefabs/EarthTower/Winter/Background/WinterBlock_Backdrop.prefab",root.transform);background.name="WinterBlock_Backdrop";
        foreach(UnityEngine.Transform item in background.transform){var p=item.localPosition;p.y*=50f/30f;item.localPosition=p;}
        var after=root.transform.Find("Platforms").Cast<UnityEngine.Transform>().Select(t=>t.name+"|"+t.localPosition.ToString("F5")+"|"+t.localRotation.ToString("F5")).ToArray();
        if(!landingSignatures.SequenceEqual(after))throw new System.Exception("Landing layout changed: "+path);
        var env=root.GetComponentsInChildren<UnityEngine.MeshFilter>().Where(f=>!f.GetComponentInParent<_Project._Scripts.Enemy.HedgehogEnemy>()).ToArray();
        if(env.Any(f=>!f.sharedMesh||!f.GetComponent<UnityEngine.Renderer>()||f.GetComponent<UnityEngine.Renderer>().sharedMaterial!=material))throw new System.Exception("Missing/shared material check failed: "+path);
        UnityEditor.PrefabUtility.SaveAsPrefabAsset(root,path);
        results.Add(new{path,landingLayoutPreserved=true,platforms=after.Length,trees=wall.childCount,enemies=root.GetComponentsInChildren<_Project._Scripts.Enemy.HedgehogEnemy>().Length,triangles=env.Sum(f=>f.sharedMesh.GetIndexCount(0)/3),guid=UnityEditor.AssetDatabase.AssetPathToGUID(path)});
    }finally{UnityEditor.PrefabUtility.UnloadPrefabContents(root);}
}
UnityEditor.AssetDatabase.SaveAssets();System.IO.File.WriteAllText("ArtSource/EarthTower/Winter/BlockStyle_v1/Replacement_Maps.json",Newtonsoft.Json.JsonConvert.SerializeObject(results,Newtonsoft.Json.Formatting.Indented));return results;
