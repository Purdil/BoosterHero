// Permanent authoring recipe, executed with Unity Pipeline eval_file, outside Assets.
// Uses existing MapStage/MapData/pool architecture; adds no runtime components.
if(UnityEditor.EditorApplication.isPlaying)throw new System.InvalidOperationException("Exit Play Mode before authoring Spring assets.");
var graphics="Assets/_Project/_Graphics/EarthTower/Spring";
var props="Assets/_Project/_Prefabs/EarthTower/Spring/Props";
var stagePath="Assets/_Project/_Prefabs/EarthTower/Spring/Spring_EarthTower_Stage.prefab";
System.IO.Directory.CreateDirectory(props);
UnityEditor.AssetDatabase.Refresh();
var manifest=Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(graphics+"/SpringManifest.json"));
foreach(var file in System.IO.Directory.GetFiles(graphics+"/Models","SpringBlock_*.fbx")){
    var path=file.Replace('\\','/');var importer=(UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath(path);
    importer.materialImportMode=UnityEditor.ModelImporterMaterialImportMode.None;
    importer.importAnimation=false;importer.importCameras=false;importer.importLights=false;
    importer.isReadable=false;importer.importNormals=UnityEditor.ModelImporterNormals.Import;
    importer.importTangents=UnityEditor.ModelImporterTangents.CalculateMikk;importer.SaveAndReimport();
}
foreach(var file in new[]{"SpringBlockKit_Albedo_1024.png","SpringBlockKit_Normal_1024.png"}){
    var path=graphics+"/Textures/"+file;var importer=(UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
    bool normal=file.Contains("Normal");importer.textureType=normal?UnityEditor.TextureImporterType.NormalMap:UnityEditor.TextureImporterType.Default;
    importer.sRGBTexture=!normal;importer.mipmapEnabled=true;importer.isReadable=false;importer.maxTextureSize=1024;
    importer.wrapMode=UnityEngine.TextureWrapMode.Clamp;importer.filterMode=UnityEngine.FilterMode.Bilinear;
    importer.alphaSource=UnityEditor.TextureImporterAlphaSource.None;importer.textureCompression=UnityEditor.TextureImporterCompression.CompressedHQ;
    foreach(var platform in new[]{"Android","iPhone"}){
        var settings=importer.GetPlatformTextureSettings(platform);settings.overridden=true;settings.maxTextureSize=1024;
        settings.format=UnityEditor.TextureImporterFormat.ASTC_6x6;importer.SetPlatformTextureSettings(settings);
    }
    importer.SaveAndReimport();
}
var matPath=graphics+"/SpringKit_Shared.mat";
var material=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matPath);
if(!material){material=new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit"));UnityEditor.AssetDatabase.CreateAsset(material,matPath);}
material.SetTexture("_BaseMap",UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(graphics+"/Textures/SpringBlockKit_Albedo_1024.png"));
if(material.HasProperty("_MainTex"))material.SetTexture("_MainTex",material.GetTexture("_BaseMap"));
material.SetTexture("_BumpMap",UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(graphics+"/Textures/SpringBlockKit_Normal_1024.png"));
material.SetColor("_BaseColor",UnityEngine.Color.white);material.SetFloat("_BumpScale",.85f);material.SetFloat("_Smoothness",.08f);
material.SetFloat("_Metallic",0);material.SetFloat("_Surface",0);material.SetFloat("_Cull",0);material.EnableKeyword("_NORMALMAP");
material.enableInstancing=true;UnityEditor.EditorUtility.SetDirty(material);
var physics=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.PhysicsMaterial>("Assets/_Project/_Mat/Physics Material/Non Friction.physicMaterial");
if(!physics)throw new System.InvalidOperationException("Ground physics material not found.");
var scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var propAssets=new System.Collections.Generic.Dictionary<string,UnityEngine.GameObject>();
UnityEngine.Bounds LocalBounds(UnityEngine.GameObject root){
    var points=root.GetComponentsInChildren<UnityEngine.MeshFilter>().SelectMany(f=>{
        var b=f.sharedMesh.bounds;var matrix=root.transform.worldToLocalMatrix*f.transform.localToWorldMatrix;
        return Enumerable.Range(0,8).Select(i=>matrix.MultiplyPoint3x4(b.center+UnityEngine.Vector3.Scale(b.extents,new UnityEngine.Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1))));
    }).ToArray();var bounds=new UnityEngine.Bounds(points[0],UnityEngine.Vector3.zero);foreach(var p in points)bounds.Encapsulate(p);return bounds;
}
foreach(var nameToken in manifest["unique_props"]){
    var name=(string)nameToken;var root=new UnityEngine.GameObject(name);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,scene);
    var model=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(graphics+"/Models/"+name+".fbx");
    var visual=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(model,scene);visual.name="Visual";visual.transform.SetParent(root.transform,false);
    foreach(var renderer in root.GetComponentsInChildren<UnityEngine.Renderer>())renderer.sharedMaterials=new[]{material};
    if(name=="SpringBlock_EarthBody"||name.StartsWith("SpringBlock_Platform_")){
        foreach(var t in root.GetComponentsInChildren<UnityEngine.Transform>())t.gameObject.layer=UnityEngine.LayerMask.NameToLayer("Ground");
        var bounds=LocalBounds(root);if(name.StartsWith("SpringBlock_Platform_")){var top=bounds.max;top.y=(float)manifest["walk_surface_height"];bounds.SetMinMax(bounds.min,top);}var collider=root.AddComponent<UnityEngine.BoxCollider>();collider.center=bounds.center;collider.size=bounds.size;collider.sharedMaterial=physics;
    }
    propAssets[name]=UnityEditor.PrefabUtility.SaveAsPrefabAsset(root,props+"/"+name+".prefab");UnityEngine.Object.DestroyImmediate(root);
}
var poolPath="Assets/_Project/_Data/_SO/PoolItem/Spring_EarthTower_PoolItem.asset";
var poolItem=UnityEditor.AssetDatabase.LoadAssetAtPath<DevLib.ObjectPool.Runtime.PoolItemSO>(poolPath);
if(!poolItem){poolItem=UnityEngine.ScriptableObject.CreateInstance<DevLib.ObjectPool.Runtime.PoolItemSO>();UnityEditor.AssetDatabase.CreateAsset(poolItem,poolPath);}
poolItem.poolingName="Spring Earth Tower";poolItem.initCount=3;
var assembly=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(graphics+"/"+(string)manifest["assembly"]);
var reference=assembly.GetComponentsInChildren<UnityEngine.Renderer>().ToDictionary(r=>r.name);
var stage=new UnityEngine.GameObject("Spring_EarthTower_Stage");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(stage,scene);
var stageComponent=stage.AddComponent<_Project._Scripts.MapSystem.MapStage>();stageComponent.PoolItem=poolItem;
var groups=new System.Collections.Generic.Dictionary<string,UnityEngine.Transform>();
foreach(var name in new[]{"Body","Platforms","Sakura","Flowers","GrassAndStones","SoilStrata"}){var group=new UnityEngine.GameObject(name);group.transform.SetParent(stage.transform,false);groups[name]=group.transform;}
var backdrop=new UnityEngine.GameObject("SpringBlock_Backdrop");backdrop.transform.SetParent(stage.transform,false);
float maxPlacementError=0;
foreach(var instance in manifest["instances"]){
    var name=(string)instance["name"];var prop=(string)instance["prop"];
    var prefab=propAssets[prop];var sourceRenderer=prefab.GetComponentInChildren<UnityEngine.Renderer>();var target=reference[name];
    var matrix=target.transform.localToWorldMatrix*sourceRenderer.transform.worldToLocalMatrix;
    var item=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab,scene);item.name=name;
    var group=name.StartsWith("EarthBody")?"Body":name.StartsWith("Platform_")?"Platforms":name.StartsWith("Sakura_")?"Sakura":name.StartsWith("Flowers_")?"Flowers":name.StartsWith("SoilStrata_")?"SoilStrata":"GrassAndStones";
    item.transform.SetParent((string)instance["category"]=="background"?backdrop.transform:groups[group],false);item.transform.localPosition=matrix.GetColumn(3);item.transform.localRotation=matrix.rotation;item.transform.localScale=matrix.lossyScale;
    var actual=item.GetComponentInChildren<UnityEngine.Renderer>().bounds;
    maxPlacementError=UnityEngine.Mathf.Max(maxPlacementError,UnityEngine.Vector3.Distance(actual.center,target.bounds.center),UnityEngine.Vector3.Distance(actual.size,target.bounds.size));
}
if(maxPlacementError>.003f)throw new System.InvalidOperationException("FBX placement bounds differ from approved assembly: "+maxPlacementError);
var backgroundFolder="Assets/_Project/_Prefabs/EarthTower/Spring/Background";System.IO.Directory.CreateDirectory(backgroundFolder);
// Keep distant scenery outside the orbit-camera radius on every tower face.
foreach(UnityEngine.Transform item in backdrop.transform)if(item.name.StartsWith("BG_Hill_")||item.name.StartsWith("BG_Cloud_")){
    var p=item.localPosition;p.x*=3;p.z*=3;item.localPosition=p;
}
var backgroundAsset=UnityEditor.PrefabUtility.SaveAsPrefabAsset(backdrop,backgroundFolder+"/SpringBlock_Backdrop.prefab");UnityEngine.Object.DestroyImmediate(backdrop);
var backgroundInstance=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(backgroundAsset,scene);backgroundInstance.transform.SetParent(stage.transform,false);
var stageAsset=UnityEditor.PrefabUtility.SaveAsPrefabAsset(stage,stagePath);poolItem.prefab=stageAsset;UnityEditor.EditorUtility.SetDirty(poolItem);
var dataPath="Assets/_Project/_Data/_SO/MapData/Spring_EarthTower_MapData.asset";
var data=UnityEditor.AssetDatabase.LoadAssetAtPath<_Project._Scripts.MapSystem.MapData>(dataPath);
if(!data){data=UnityEngine.ScriptableObject.CreateInstance<_Project._Scripts.MapSystem.MapData>();UnityEditor.AssetDatabase.CreateAsset(data,dataPath);}
data.mapType=_Project._Scripts.MapSystem.MapType.Spring;data.mapLevel=0;data.mapItem=poolItem;UnityEditor.EditorUtility.SetDirty(data);
// Render the actual Unity assets for material/axis review without changing the game scene.
var utility=new UnityEditor.PreviewRenderUtility();utility.AddSingleGO(stage);
utility.camera.orthographic=true;utility.camera.orthographicSize=19.4f;utility.camera.nearClipPlane=.1f;utility.camera.farClipPlane=250;
utility.camera.transform.position=new UnityEngine.Vector3(44,37,-60);utility.camera.transform.LookAt(new UnityEngine.Vector3(0,15.5f,0));
utility.camera.clearFlags=UnityEngine.CameraClearFlags.SolidColor;utility.camera.backgroundColor=new UnityEngine.Color(.76f,.86f,.80f);
utility.lights[0].intensity=1.3f;utility.lights[0].transform.rotation=UnityEngine.Quaternion.Euler(35,30,0);utility.lights[1].intensity=.55f;utility.ambientColor=new UnityEngine.Color(.55f,.55f,.55f);
utility.BeginStaticPreview(new UnityEngine.Rect(0,0,1000,1400));utility.Render(true);var image=utility.EndStaticPreview();
System.IO.File.WriteAllBytes("ArtSource/EarthTower/Spring/BlockStyle_v5/Previews/Unity_SpringBlock_30m.png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);utility.Cleanup();
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);UnityEditor.AssetDatabase.SaveAssets();
return new {props=propAssets.Count,placements=reference.Count,maxPlacementError,stage=stagePath,
    colliders=stageAsset.GetComponentsInChildren<UnityEngine.Collider>().Length,
    materials=stageAsset.GetComponentsInChildren<UnityEngine.Renderer>().SelectMany(r=>r.sharedMaterials).Distinct().Count(),
    triangles=stageAsset.GetComponentsInChildren<UnityEngine.MeshFilter>().Sum(f=>f.sharedMesh.GetIndexCount(0)/3)};

