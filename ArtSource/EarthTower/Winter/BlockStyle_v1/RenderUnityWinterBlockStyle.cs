// Permanent preview recipe for the actual imported prefabs; no scene changes.
if(UnityEngine.Application.isPlaying)throw new System.Exception("Render previews in Edit Mode.");
void Render(string asset,string output,int height,bool detail=false){
    var scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
    var utility=new UnityEditor.PreviewRenderUtility();
    try{
        var stage=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(asset),scene);
        utility.AddSingleGO(stage);
        var bounds=stage.GetComponentsInChildren<UnityEngine.Renderer>().First().bounds;
        foreach(var renderer in stage.GetComponentsInChildren<UnityEngine.Renderer>())bounds.Encapsulate(renderer.bounds);
        utility.camera.orthographic=true;utility.camera.orthographicSize=detail?bounds.extents.magnitude*.95f:(height==1600?29.5f:19.4f);
        utility.camera.nearClipPlane=.1f;utility.camera.farClipPlane=300;
        var target=detail?bounds.center:new UnityEngine.Vector3(0,height==1600?25:15.5f,0);
        utility.camera.transform.position=target+new UnityEngine.Vector3(65,25,-88).normalized*(detail?110:22);
        utility.camera.transform.LookAt(target);
        utility.camera.clearFlags=UnityEngine.CameraClearFlags.SolidColor;
        utility.camera.backgroundColor=new UnityEngine.Color(.66f,.76f,.85f);
        utility.lights[0].intensity=1.4f;utility.lights[0].transform.rotation=UnityEngine.Quaternion.Euler(35,30,0);
        utility.lights[1].intensity=.65f;utility.ambientColor=new UnityEngine.Color(.6f,.6f,.6f);
        utility.BeginStaticPreview(new UnityEngine.Rect(0,0,1000,height));utility.Render(true);
        var image=utility.EndStaticPreview();
        try{System.IO.File.WriteAllBytes("ArtSource/EarthTower/Winter/BlockStyle_v1/Previews/"+output,image.EncodeToPNG());}
        finally{UnityEngine.Object.DestroyImmediate(image);}
    }finally{utility.Cleanup();UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);}
}
var root="Assets/_Project/_Prefabs/EarthTower/Winter/";
Render(root+"Winter_EarthTower_Stage.prefab","Unity_Winter_Prefab.png",1400);
Render(root+"Stages50m/Winter_50m_Easy_A.prefab","Unity_Winter_50m.png",1600);
Render(root+"Props/WinterBlock_SnowPineTree_A.prefab","Unity_Winter_SnowPine_Detail.png",1000,true);
return "Rendered base, 50m stage and snow pine detail from current Unity assets.";


