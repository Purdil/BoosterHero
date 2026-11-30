// Delete only superseded Winter project assets after every incoming reference
// has been replaced. Dependency audit is completed before any deletion.
if(UnityEngine.Application.isPlaying)throw new System.Exception("Run in Edit Mode.");
var graphics="Assets/_Project/_Graphics/EarthTower/Winter";var props="Assets/_Project/_Prefabs/EarthTower/Winter/Props";
var manifest=Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(graphics+"/WinterManifest.json"));
var keep=new System.Collections.Generic.HashSet<string>();
foreach(var name in manifest["unique_props"].Select(t=>(string)t)){
    keep.Add(graphics+"/Models/"+name+".fbx");keep.Add(props+"/"+name+".prefab");
}
foreach(var path in new[]{graphics+"/Models/WinterBlock_AssemblyReference.fbx",graphics+"/Textures/WinterBlockKit_Albedo_1024.png",graphics+"/Textures/WinterBlockKit_Normal_1024.png",graphics+"/WinterKit_Shared.mat",graphics+"/WinterManifest.json",graphics+"/WinterBlock_EarthBody_8x8x50.asset",props+"/WinterBlock_EarthBody_50m.prefab"})keep.Add(path);
var candidates=new System.Collections.Generic.HashSet<string>(UnityEditor.AssetDatabase.GetAllAssetPaths().Where(p=>(p.StartsWith(graphics+"/")||p.StartsWith(props+"/"))&&!UnityEditor.AssetDatabase.IsValidFolder(p)&&!keep.Contains(p)));
foreach(var path in new[]{"Assets/_Project/_Prefabs/EarthTower/EarthTower_Winter_Approval.prefab","Assets/_Project/_Graphics/EarthTower/Winter_Cap.asset","Assets/_Project/_Graphics/EarthTower/Winter_Foliage.mat"})if(UnityEditor.AssetDatabase.LoadMainAssetAtPath(path))candidates.Add(path);
var blockers=new System.Collections.Generic.List<object>();
foreach(var path in UnityEditor.AssetDatabase.GetAllAssetPaths().Where(p=>p.StartsWith("Assets/")&&!candidates.Contains(p)&&!UnityEditor.AssetDatabase.IsValidFolder(p))){
    var extension=System.IO.Path.GetExtension(path).ToLowerInvariant();
    if(!new[]{".prefab",".unity",".asset",".mat",".controller",".overridecontroller",".rendertexture",".playable"}.Contains(extension))continue;
    var dependencies=UnityEditor.AssetDatabase.GetDependencies(path,false).Where(candidates.Contains).ToArray();
    if(dependencies.Length>0)blockers.Add(new{owner=path,dependencies});
}
System.IO.File.WriteAllText("ArtSource/EarthTower/Winter/BlockStyle_v1/Replacement_DependencyAudit.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{candidates=candidates.OrderBy(p=>p).ToArray(),blockers},Newtonsoft.Json.Formatting.Indented));
if(blockers.Count>0)throw new System.Exception("Superseded Winter assets still have "+blockers.Count+" external owners; see dependency audit.");
var deleted=new System.Collections.Generic.List<string>();
foreach(var path in candidates.OrderBy(p=>System.IO.Path.GetExtension(p)==".prefab"?0:System.IO.Path.GetExtension(p)==".mat"?1:System.IO.Path.GetExtension(p)==".asset"?2:System.IO.Path.GetExtension(p)==".fbx"?3:4).ThenBy(p=>p)){
    if(!UnityEditor.AssetDatabase.DeleteAsset(path))throw new System.Exception("Could not delete "+path);
    deleted.Add(path);
}
UnityEditor.AssetDatabase.SaveAssets();
System.IO.File.WriteAllText("ArtSource/EarthTower/Winter/BlockStyle_v1/Replacement_DeletedAssets.json",Newtonsoft.Json.JsonConvert.SerializeObject(deleted,Newtonsoft.Json.Formatting.Indented));
return new{deleted=deleted.Count,remainingModels=System.IO.Directory.GetFiles(graphics+"/Models","*.fbx").Length,remainingProps=System.IO.Directory.GetFiles(props,"*.prefab").Length};
