// Authoring script: run through Unity Pipeline eval_file. No runtime components.
var assetDir = "Assets/_Project/_Graphics/EarthTower";
var prefabDir = "Assets/_Project/_Prefabs/EarthTower";
System.IO.Directory.CreateDirectory(assetDir);
System.IO.Directory.CreateDirectory(prefabDir);
System.IO.Directory.CreateDirectory("ArtSource/EarthTower/Previews");
UnityEditor.AssetDatabase.Refresh();
UnityEngine.Material Material(string name, UnityEngine.Color color) {
    var path=assetDir+"/"+name+".mat";
    var m=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if(!m){m=new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit"));UnityEditor.AssetDatabase.CreateAsset(m,path);}
    m.color=color;m.SetFloat("_Smoothness",0.08f);UnityEditor.EditorUtility.SetDirty(m);return m;
}
var earthColors=new[]{new UnityEngine.Color(.53f,.29f,.17f),new UnityEngine.Color(.57f,.32f,.19f),new UnityEngine.Color(.59f,.35f,.21f),new UnityEngine.Color(.55f,.30f,.18f)};
var soilMats=earthColors.Select((c,i)=>Material("Earth_"+i,c)).ToArray();
UnityEngine.Mesh StoreMesh(UnityEngine.Mesh source,string path){
    var existing=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(path);
    if(!existing){UnityEditor.AssetDatabase.CreateAsset(source,path);return source;}
    UnityEditor.EditorUtility.CopySerialized(source,existing);UnityEngine.Object.DestroyImmediate(source);UnityEditor.EditorUtility.SetDirty(existing);return existing;
}
// Recolor only green atlas pixels for autumn, leaving soil, bark and rocks intact.
var atlas=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>("Assets/_Project/_Graphics/kenney_platformer-kit/Models/FBX format/Textures/colormap.png");
var previousRT=UnityEngine.RenderTexture.active;
var rt=UnityEngine.RenderTexture.GetTemporary(atlas.width,atlas.height,0,UnityEngine.RenderTextureFormat.ARGB32,UnityEngine.RenderTextureReadWrite.sRGB);
UnityEngine.Graphics.Blit(atlas,rt);UnityEngine.RenderTexture.active=rt;
var autumnTexture=new UnityEngine.Texture2D(atlas.width,atlas.height,UnityEngine.TextureFormat.RGBA32,false);
autumnTexture.ReadPixels(new UnityEngine.Rect(0,0,atlas.width,atlas.height),0,0);autumnTexture.Apply();
UnityEngine.RenderTexture.active=previousRT;UnityEngine.RenderTexture.ReleaseTemporary(rt);
var pixels=autumnTexture.GetPixels();for(int p=0;p<pixels.Length;p++){var c=pixels[p];if(c.g>c.r*1.12f&&c.g>c.b*1.06f){float value=.7f+c.g*.3f;pixels[p]=new UnityEngine.Color(.95f*value,.43f*value,.09f*value,c.a);}}
autumnTexture.SetPixels(pixels);autumnTexture.Apply();System.IO.File.WriteAllBytes(assetDir+"/AutumnPalette.png",autumnTexture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(autumnTexture);
UnityEditor.AssetDatabase.ImportAsset(assetDir+"/AutumnPalette.png");
var autumnMat=Material("Autumn_Kenney",UnityEngine.Color.white);autumnMat.mainTexture=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(assetDir+"/AutumnPalette.png");
// Rounded-square perimeter, shared vertices between every ring: one closed, connected surface.
var perimeter=new System.Collections.Generic.List<UnityEngine.Vector2>();
for(int c=0;c<4;c++)for(int a=0;a<=4;a++){
    float angle=(c*90+a*22.5f)*UnityEngine.Mathf.Deg2Rad;
    float cx=(c==0||c==3)?3.66f:-3.66f;
    float cz=c<2?3.66f:-3.66f;
    perimeter.Add(new UnityEngine.Vector2(cx+UnityEngine.Mathf.Cos(angle)*.34f,cz+UnityEngine.Mathf.Sin(angle)*.34f));
}
// CCW order: corner centers correspond to quadrants 1,2,3,4.
int n=perimeter.Count;
var vertices=new System.Collections.Generic.List<UnityEngine.Vector3>();
var faces=Enumerable.Range(0,4).Select(_=>new System.Collections.Generic.List<int>()).ToArray();
var levels=new[]{0f,.10f,.35f,2.6f,5.2f,8f,10.8f,13.6f,16.8f,19.9f,23f,26f,29.65f,29.9f,30f};
for(int r=0;r<levels.Length;r++)for(int j=0;j<n;j++){
    float bevel=(r==0||r==levels.Length-1)?.92f:1f;
    float wave=(r>2&&r<levels.Length-3)?UnityEngine.Mathf.Sin(j*.81f+r*1.9f)*.16f:0;
    vertices.Add(new UnityEngine.Vector3(perimeter[j].x*bevel,levels[r]+wave,perimeter[j].y*bevel));
}
for(int r=0;r<levels.Length-1;r++)for(int j=0;j<n;j++){
    int a=r*n+j,b=r*n+(j+1)%n,c=(r+1)*n+(j+1)%n,d=(r+1)*n+j;
    var f=faces[(r<2||r>11)?0:(r/2)%4];f.AddRange(new[]{a,c,b,a,d,c});
}
vertices.Add(new UnityEngine.Vector3(0,0,0));int bottom=vertices.Count-1;
vertices.Add(new UnityEngine.Vector3(0,30,0));int top=vertices.Count-1;
for(int j=0;j<n;j++){faces[0].AddRange(new[]{bottom,j,(j+1)%n});faces[1].AddRange(new[]{top,(levels.Length-1)*n+(j+1)%n,(levels.Length-1)*n+j});}
var mesh=new UnityEngine.Mesh();mesh.name="EarthTower_8x8x30_Continuous";mesh.SetVertices(vertices);mesh.subMeshCount=4;
for(int i=0;i<4;i++)mesh.SetTriangles(faces[i],i);mesh.RecalculateNormals();mesh.RecalculateBounds();
mesh=StoreMesh(mesh,assetDir+"/EarthTower_8x8x30.asset");
var scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var core=new UnityEngine.GameObject("EarthTower_Core_8x8x30");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(core,scene);
core.AddComponent<UnityEngine.MeshFilter>().sharedMesh=mesh;core.AddComponent<UnityEngine.MeshRenderer>().sharedMaterials=soilMats;
core.layer=3;var collider=core.AddComponent<UnityEngine.BoxCollider>();collider.center=new UnityEngine.Vector3(0,15,0);collider.size=new UnityEngine.Vector3(8,30,8);
collider.sharedMaterial=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.PhysicsMaterial>("Assets/_Project/_Mat/Physics Material/Non Friction.physicMaterial");
UnityEditor.PrefabUtility.SaveAsPrefabAsset(core,prefabDir+"/EarthTower_Core.prefab");
UnityEngine.Object.DestroyImmediate(core);
var kenney="Assets/_Project/_Graphics/kenney_platformer-kit/Models/FBX format/";
UnityEngine.GameObject Model(string name, UnityEngine.Transform parent, UnityEngine.Vector3 pos, UnityEngine.Vector3 scale, float angle=0){
    var source=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(kenney+name+".fbx");
    var o=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(source,scene);o.transform.SetParent(parent,false);o.transform.localPosition=pos;o.transform.localScale=scale;o.transform.localRotation=UnityEngine.Quaternion.Euler(0,angle,0);return o;
}
var foliageColors=new[]{new UnityEngine.Color(.36f,.59f,.25f),new UnityEngine.Color(.20f,.49f,.28f),new UnityEngine.Color(.77f,.36f,.12f),new UnityEngine.Color(.85f,.91f,.95f)};
var seasonNames=new[]{"Spring","Summer","Autumn","Winter"};
var backgrounds=new[]{new UnityEngine.Color(.76f,.86f,.80f),new UnityEngine.Color(.65f,.82f,.85f),new UnityEngine.Color(.87f,.77f,.62f),new UnityEngine.Color(.69f,.78f,.88f)};
var results=new System.Collections.Generic.List<string>();
for(int season=0;season<4;season++){
    var root=new UnityEngine.GameObject("EarthTower_"+seasonNames[season]+"_Approval");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,scene);
    var body=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(prefabDir+"/EarthTower_Core.prefab"),scene);body.transform.SetParent(root.transform,false);
    var foliage=Material(seasonNames[season]+"_Foliage",foliageColors[season]);
    // Cap is separate from neutral soil, allowing seasons to change without replacing the tower body.
    var cap=UnityEngine.Object.Instantiate(mesh);cap.name="Soft_Top_Cap";
    var cv=cap.vertices;for(int i=0;i<cv.Length;i++){cv[i].y=29.62f+cv[i].y/30f*.55f;cv[i].x*=1.025f;cv[i].z*=1.025f;}cap.vertices=cv;cap.RecalculateNormals();cap.RecalculateBounds();
    cap=StoreMesh(cap,assetDir+"/"+seasonNames[season]+"_Cap.asset");
    var topObj=new UnityEngine.GameObject("Seasonal_Top");topObj.transform.SetParent(root.transform,false);topObj.AddComponent<UnityEngine.MeshFilter>().sharedMesh=cap;topObj.AddComponent<UnityEngine.MeshRenderer>().sharedMaterials=Enumerable.Repeat(foliage,4).ToArray();
    for(int face=0;face<4;face++)for(int row=0;row<6;row++){
        float angle=face*90;var rot=UnityEngine.Quaternion.Euler(0,angle,0);float x=(row%2==0?-1.65f:1.65f);
        var platform=Model(season==3?"block-snow-low-long":"block-grass-low-long",root.transform,rot*new UnityEngine.Vector3(x,2.5f+row*4.4f,-4.4f),new UnityEngine.Vector3(1.3f,1.1f,1.55f),angle);
        // The autumn platform's palette is tinted by a private material, preserving Kenney originals.
        if(season==2){foreach(var renderer in platform.GetComponentsInChildren<UnityEngine.Renderer>()){
            renderer.sharedMaterial=autumnMat;
        }}
        if(row%2==0){var decoration=Model(season==3?"rocks":(season==0?"flowers":"grass"),root.transform,rot*new UnityEngine.Vector3(x+.45f,3.04f+row*4.4f,-4.65f),UnityEngine.Vector3.one*(season==0?1.4f:1.1f),angle);}
    }
    for(int t=0;t<3;t++){
        var tree=Model(season==3?"tree-snow":"tree",root.transform,new UnityEngine.Vector3(-2+t*1.9f,30.15f,t%2==0?1.3f:-.8f),UnityEngine.Vector3.one*(1.25f+t*.15f),t*100);
        if(season==2){tree.GetComponentInChildren<UnityEngine.Renderer>().sharedMaterial=autumnMat;}
    }
    Model("rocks",root.transform,new UnityEngine.Vector3(2.1f,30.14f,-2),UnityEngine.Vector3.one*1.6f);
    if(season==0)Model("flowers-tall",root.transform,new UnityEngine.Vector3(-2.1f,30.15f,-1.8f),UnityEngine.Vector3.one*1.7f);
    var save=prefabDir+"/EarthTower_"+seasonNames[season]+"_Approval.prefab";UnityEditor.PrefabUtility.SaveAsPrefabAsset(root,save);results.Add(save);
    // Actual character used as a visual scale reference only in the approval renders.
    var character=UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/_Graphics/PlayerAnimation/Character_Female_2_Flight.fbx"));
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(character,scene);character.transform.SetParent(root.transform,false);character.transform.localPosition=new UnityEngine.Vector3(-1.65f,3.04f,-4.8f);character.transform.localRotation=UnityEngine.Quaternion.Euler(0,180,0);
    var rendererBounds=character.GetComponentsInChildren<UnityEngine.Renderer>();var cb=rendererBounds[0].bounds;foreach(var rr in rendererBounds)cb.Encapsulate(rr.bounds);
    float factor=1.5f/cb.size.y;character.transform.localScale*=factor;
    var cb2=rendererBounds[0].bounds;foreach(var rr in rendererBounds)cb2.Encapsulate(rr.bounds);character.transform.position+=new UnityEngine.Vector3(0,3.04f-cb2.min.y,0);
    var utility=new UnityEditor.PreviewRenderUtility();utility.AddSingleGO(root);utility.camera.orthographic=true;utility.camera.orthographicSize=19.4f;
    utility.camera.transform.position=new UnityEngine.Vector3(44,37,-60);utility.camera.transform.LookAt(new UnityEngine.Vector3(0,15.5f,0));utility.camera.nearClipPlane=.1f;utility.camera.farClipPlane=250;
    utility.camera.clearFlags=UnityEngine.CameraClearFlags.SolidColor;utility.camera.backgroundColor=backgrounds[season];
    utility.lights[0].intensity=1.3f;utility.lights[0].transform.rotation=UnityEngine.Quaternion.Euler(35,30,0);utility.lights[1].intensity=.55f;utility.ambientColor=new UnityEngine.Color(.55f,.55f,.55f);
    utility.BeginStaticPreview(new UnityEngine.Rect(0,0,1000,1400));utility.Render(true);var image=utility.EndStaticPreview();System.IO.File.WriteAllBytes("ArtSource/EarthTower/Previews/"+seasonNames[season]+".png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);
    if(season==0){utility.camera.orthographicSize=6.6f;utility.camera.transform.position=new UnityEngine.Vector3(13,10,-23);utility.camera.transform.LookAt(new UnityEngine.Vector3(0,6,-1));utility.BeginStaticPreview(new UnityEngine.Rect(0,0,1200,1000));utility.Render(true);var detail=utility.EndStaticPreview();System.IO.File.WriteAllBytes("ArtSource/EarthTower/Previews/Detail.png",detail.EncodeToPNG());UnityEngine.Object.DestroyImmediate(detail);}
    utility.Cleanup();
}
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);UnityEditor.AssetDatabase.SaveAssets();
return new {prefabs=results,vertices=mesh.vertexCount,triangles=mesh.triangles.Length/3,bounds=mesh.bounds.ToString(),playing=UnityEditor.EditorApplication.isPlaying};
