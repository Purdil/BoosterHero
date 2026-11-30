using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using _Project._Scripts.Player;
using Object=UnityEngine.Object;

// Permanent scene authoring source; does not run in a build.
public static class ConfigurePixelBoostEffects
{
 public static object Main()
 {
  if(Application.isPlaying)throw new InvalidOperationException("Run in Edit Mode.");
  var player=Object.FindFirstObjectByType<Player>();
  if(player==null || player.gameObject.scene.path!="Assets/_Project/_Scenes/_GameScene.unity")throw new InvalidOperationException("Open _GameScene.");
  AssetDatabase.ImportAsset("Assets/_Project/_Shaders/PixelBoost.shader",ImportAssetOptions.ForceUpdate);
  AssetDatabase.ImportAsset("Assets/_Project/_Shaders/PixelBoostParticle.shader",ImportAssetOptions.ForceUpdate);
  Material MaterialAt(string path,string shaderName){var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find(shaderName));AssetDatabase.CreateAsset(m,path);}return m;}
  var jetMaterial=MaterialAt("Assets/_Project/_Mat/Player_PixelBoost.mat","BoosterHero/PixelBoost");
  var particleMaterial=MaterialAt("Assets/_Project/_Mat/Player_PixelBoostParticles.mat","BoosterHero/PixelBoostParticle");
  var effect=player.GetComponent<PlayerBoostEffects>() ?? Undo.AddComponent<PlayerBoostEffects>(player.gameObject);
  var old=player.transform.Find("PixelBoostEffects");if(old!=null)Object.DestroyImmediate(old.gameObject);
  var root=new GameObject("PixelBoostEffects");root.transform.SetParent(player.transform,false);
  var feet=player.GetComponentInChildren<Animator>().GetComponentsInChildren<Transform>(true);
  var footTransforms=new[]{feet.Single(t=>t.name=="Foot.L"),feet.Single(t=>t.name=="Foot.R")};
  var jets=new Renderer[2];var embers=new ParticleSystem[2];
  ParticleSystem MakeParticles(string name,int maximum,float rate,float lifetime,float size,Color start,Color end,float downSpeed,float spread)
  {
   var go=new GameObject(name);go.transform.SetParent(root.transform,false);
   var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   var main=ps.main;main.playOnAwake=false;main.loop=true;main.duration=1;main.simulationSpace=ParticleSystemSimulationSpace.World;
   main.useUnscaledTime=false;main.maxParticles=maximum;main.startSpeed=new ParticleSystem.MinMaxCurve(downSpeed*.8f,downSpeed*1.2f);main.startLifetime=new ParticleSystem.MinMaxCurve(lifetime*.7f,lifetime);
   main.startSize=new ParticleSystem.MinMaxCurve(size*.6f,size);main.startRotation=0;main.gravityModifier=0;main.startColor=Color.white;
   main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
   var emission=ps.emission;emission.enabled=true;emission.rateOverTime=rate;emission.rateOverDistance=0;emission.SetBursts(Array.Empty<ParticleSystem.Burst>());
   var shape=ps.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(.16f,.025f,.06f);
   shape.randomDirectionAmount=Mathf.Clamp01(spread/downSpeed*.55f);
   var velocity=ps.velocityOverLifetime;velocity.enabled=false;
   var color=ps.colorOverLifetime;color.enabled=true;
   var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(start,0),new GradientColorKey(end,1)},new[]{new GradientAlphaKey(start.a,0),new GradientAlphaKey(start.a,.55f),new GradientAlphaKey(0,1)});color.color=gradient;
   var scale=ps.sizeOverLifetime;scale.enabled=true;scale.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.8f),new Keyframe(.25f,1),new Keyframe(1,.15f)));
   var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=particleMaterial;renderer.renderMode=ParticleSystemRenderMode.Billboard;
   renderer.alignment=ParticleSystemRenderSpace.View;renderer.allowRoll=false;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
   return ps;
  }
  for(int i=0;i<2;i++) {
   var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.name=i==0?"PixelJet Left":"PixelJet Right";quad.transform.SetParent(root.transform,false);
   Object.DestroyImmediate(quad.GetComponent<Collider>());
   var renderer=quad.GetComponent<MeshRenderer>();renderer.sharedMaterial=jetMaterial;renderer.enabled=false;
   renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;jets[i]=renderer;
   embers[i]=MakeParticles(i==0?"Pixel Embers Left":"Pixel Embers Right",64,24,.44f,.13f,new Color(1,.86f,.34f,1),new Color(.92f,.3f,.08f,0),2.5f,.6f);
  }
  var smoke=MakeParticles("Block Smoke",32,14,.48f,.22f,new Color(.73f,.64f,.5f,.27f),new Color(.40f,.34f,.28f,0),1.6f,.35f);
  var burst=MakeParticles("Ignition Chips",32,0,.3f,.14f,new Color(1,.96f,.73f,1),new Color(1,.47f,.1f,0),2.0f,2.1f);
  var so=new SerializedObject(effect);
  void SetArray(string field,Object[] values){var array=so.FindProperty(field);array.arraySize=values.Length;for(int i=0;i<values.Length;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=values[i];}
  SetArray("feet",footTransforms);SetArray("jets",jets);SetArray("embers",embers);
  so.FindProperty("thrustOrientation").objectReferenceValue=new SerializedObject(player.GetComponentInChildren<PlayerRenderer>()).FindProperty("leanPivot").objectReferenceValue;
  so.FindProperty("launchBurst").objectReferenceValue=burst;so.FindProperty("smoke").objectReferenceValue=smoke;so.ApplyModifiedPropertiesWithoutUndo();
  EditorSceneManager.MarkSceneDirty(player.gameObject.scene);EditorSceneManager.SaveScene(player.gameObject.scene);AssetDatabase.SaveAssets();
  return new{jets=2,particleSystems=4,maximumParticles=192,colliders=root.GetComponentsInChildren<Collider>(true).Length};
 }
}
