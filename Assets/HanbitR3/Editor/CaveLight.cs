using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;
using System.Collections.Generic;
using HanbitPlans;
public static class CaveLight {
 const string D="Assets/HanbitR3/";
 static T Load<T>(string path) where T:Object=>AssetDatabase.LoadAssetAtPath<T>(D+path);
 static Material Surface(string name,string tex,float scale){
    var m=new Material(Shader.Find(tex=="Blade"?"Hanbit/Frond":"Hanbit/Excavation"));
    m.mainTexture=Load<Texture2D>((tex=="Rock"?"FossilPath/":"")+tex+".png");
    m.SetTexture("_Relief",Load<Texture2D>(tex+"Normal.png"));
    m.SetTexture("_ORM",Load<Texture2D>(tex+"ORM.png"));
    if(tex!="Blade")m.SetFloat("_Scale",scale);
    AssetDatabase.CreateAsset(m,D+name+".mat");return m;
 }
 static void Ferns(Transform path){
    var v=new List<Vector3>();var uv=new List<Vector2>();var colors=new List<Color>();var t=new List<int>();
    var rng=new System.Random(53);
    float R()=>(float)rng.NextDouble();
    for(int s=-1;s<=1;s+=2)for(int a=0;a<46;a++){
       float z=-21.85f+a*.252f;
       float slope=Mathf.Abs(FirstEncounter.CaveX(z+.15f)-FirstEncounter.CaveX(z-.15f))/.3f;
       float width=Mathf.Lerp(2.02f+Mathf.Min(.75f,slope*.61f),1.2f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(-14.7f,-12,z)));
       bool court=a>=36;
       var center=court?new Vector3(s*(3.6f+R()*1.56f),.05f,-25-R()*2.5f):new Vector3(FirstEncounter.CaveX(z)+s*(width-.14f-R()*.23f),.08f,z);
       for(int j=0;j<10;j++){
         var f=Quaternion.Euler(0,137*j+R()*45,0)*Vector3.forward;
         var side=Vector3.Cross(Vector3.up,f);
         float h=(.29f+.37f*R())*(court?2.85f:1),bend=.35f+R()*.88f;
         var tint=Color.Lerp(new Color(.68f,.87f,.63f),new Color(1.2f,1.08f,.77f),R());
         for(int k=0;k<=9;k++){
            float u=k/9f;
            var p=center+h*(f*(bend*u*u*.76f)+Vector3.up*u*(1.62f-bend*u));
            for(int l=-1;l<=1;l++){
               int i=v.Count;
               v.Add(p+h*(side*l*.255f-Vector3.up*Mathf.Abs(l)*.069f));
               uv.Add(new Vector2(.5f+l*.5f,u));colors.Add(tint*(.43f+u*.65f));
               if(k>0&&l>-1)t.AddRange(new[]{i-4,i-1,i,i,i-3,i-4});
            }
         }
       }
    }
    var mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.SetTriangles(t,0);
    mesh.RecalculateNormals();mesh.RecalculateTangents();AssetDatabase.CreateAsset(mesh,D+"Understory.asset");
    var g=new GameObject("Understory",typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(path,false);
    g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=Surface("Bracken","Blade",1);
 }
 public static void Apply(){
    var sc=EditorSceneManager.OpenScene(D+"HanbitR3.unity");
    var root=GameObject.Find("Hanbit Museum R3").transform;
    var path=root.Find("01_FossilPath");
    if(path.Find("Understory"))throw new System.Exception("Already applied");
    foreach(string n in new[]{"Theropod bed","Sedge0","Sedge1"})path.Find(n).gameObject.SetActive(false);
    foreach(string n in new[]{"Rock","Theropod","Blade","Bone"})foreach(string suffix in new[]{"Normal","ORM"}){
       var imp=(TextureImporter)AssetImporter.GetAtPath(D+n+suffix+".png");imp.sRGBTexture=false;imp.npotScale=TextureImporterNPOTScale.None;imp.SaveAndReimport();
    }
    var stone=Surface("StrataPBR","Rock",.34f);
    var wall=Surface("Dig","Rock",.34f);
    wall.SetFloat("_Expose",1);wall.SetTexture("_Bones",Load<Texture2D>("FossilPath/Theropod.png"));
    wall.SetTexture("_Detail",Load<Texture2D>("TheropodNormal.png"));wall.SetTexture("_Mask",Load<Texture2D>("TheropodORM.png"));
    var bone=Surface("Cortex","Bone",.58f);bone.SetColor("_Tint",new Color(.81f,.83f,.86f));
    var tooth=Surface("Enamel","Bone",1.3f);
    foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
       if(r.name=="Stratified passage")r.sharedMaterial=wall;
       else if(r.sharedMaterial&&r.sharedMaterial.name=="Karst")r.sharedMaterial=stone;
       if(r.name=="D01_Skull_Fossil0")r.sharedMaterial=bone;
       if(r.name=="D01_Skull_Ivory0")r.sharedMaterial=tooth;
       if(r.name=="D01_Court_Fern0")r.enabled=false;
    }
    Ferns(path);
    var sky=new Material(Shader.Find("Skybox/Panoramic"));sky.SetTexture("_MainTex",Load<Texture2D>("Forest.hdr"));
    sky.SetFloat("_Exposure",.78f);AssetDatabase.CreateAsset(sky,D+"Woodland.mat");
    RenderSettings.skybox=sky;RenderSettings.ambientMode=AmbientMode.Skybox;RenderSettings.ambientIntensity=.9f;
    RenderSettings.reflectionIntensity=.55f;
    foreach(var l in root.GetComponentsInChildren<Light>())if(l.type==LightType.Directional){
       l.shadows=LightShadows.Soft;l.shadowBias=.025f;l.shadowNormalBias=.24f;l.shadowStrength=.77f;l.intensity*=.68f;
    }
    var rig=new GameObject("Cave lighting");rig.transform.SetParent(root,false);
    var probes=new List<Vector3>();
    for(int i=-33;i<=-12;i+=2)foreach(int side in new[]{-1,1})foreach(float y in new[]{.35f,1.8f})
       probes.Add(new Vector3(FirstEncounter.CaveX(i)+side*.85f,y,i));
    rig.AddComponent<LightProbeGroup>().probePositions=probes.ToArray();
    foreach(int z in new[]{-28,-17}){
       var g=new GameObject("Local reflections");g.transform.SetParent(rig.transform);g.transform.position=new Vector3(0,1.7f,z);
       var rp=g.AddComponent<ReflectionProbe>();rp.mode=ReflectionProbeMode.Realtime;rp.refreshMode=ReflectionProbeRefreshMode.OnAwake;
       rp.resolution=128;rp.size=new Vector3(15,8,11);rp.boxProjection=true;
    }

    void Fill(Vector3 pos,float range,float intensity,Color color){
       var g=new GameObject("Reflected light");g.transform.SetParent(rig.transform);g.transform.position=pos;
       var l=g.AddComponent<Light>();l.type=LightType.Point;l.range=range;l.color=color;l.intensity=intensity;
    }
    Fill(new Vector3(3.45f,1.01f,-18.48f),3.3f,.92f,new Color(1,.91f,.79f));
    Fill(new Vector3(3.25f,2.12f,-19.2f),4.8f,3.1f,new Color(1,.87f,.68f));
    Fill(new Vector3(-3,4,-31),12,2.2f,new Color(1,.96f,.88f));
    Fill(new Vector3(4,2,-30),10,1.55f,new Color(.85f,.91f,1));
    Fill(new Vector3(0,2.4f,-24.5f),7,1.35f,new Color(1,.88f,.74f));
    var cam=root.GetComponent<R2Walker>().eye;
    cam.allowHDR=true;cam.allowMSAA=false;cam.renderingPath=RenderingPath.DeferredShading;cam.clearFlags=CameraClearFlags.Skybox;
    var layer=cam.gameObject.AddComponent<PostProcessLayer>();
    layer.Init(AssetDatabase.LoadAssetAtPath<PostProcessResources>("Packages/com.unity.postprocessing/PostProcessing/PostProcessResources.asset"));
    layer.volumeLayer=1;layer.volumeTrigger=cam.transform;layer.antialiasingMode=PostProcessLayer.Antialiasing.TemporalAntialiasing;
    layer.temporalAntialiasing.sharpness=.31f;
    var vol=rig.AddComponent<PostProcessVolume>();vol.isGlobal=true;
    var profile=ScriptableObject.CreateInstance<PostProcessProfile>();vol.sharedProfile=profile;
    AssetDatabase.CreateAsset(profile,D+"CaveGrade.asset");
    T Fx<T>() where T:PostProcessEffectSettings {
       var effect=profile.AddSettings<T>();effect.enabled.Override(true);AssetDatabase.AddObjectToAsset(effect,profile);return effect;
    }
    Fx<CaveContact>().shader.Override(Shader.Find("Hidden/Hanbit/Contact"));
    var ao=Fx<AmbientOcclusion>();ao.intensity.Override(1.12f);ao.ambientOnly.Override(false);
    Fx<ScreenSpaceReflections>().maximumMarchDistance.Override(22);
    var bloom=Fx<Bloom>();bloom.intensity.Override(.21f);bloom.threshold.Override(1.32f);
    var grade=Fx<ColorGrading>();grade.tonemapper.Override(Tonemapper.ACES);grade.saturation.Override(-6);grade.postExposure.Override(.58f);
    Fx<MotionBlur>().shutterAngle.Override(44);
    var grain=Fx<Grain>();grain.intensity.Override(.085f);grain.size.Override(.72f);
    EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(sc);

    if(!Lightmapping.Bake())throw new System.Exception("Probe bake failed");
    EditorSceneManager.SaveScene(sc);
    cam.targetTexture=new RenderTexture(1280,720,24,RenderTextureFormat.DefaultHDR);
    void Shot(string n,Vector3 pos,Vector3 target){
       cam.transform.position=pos;cam.transform.LookAt(target);cam.fieldOfView=62;
       layer.ResetHistory();for(int i=0;i<4;i++)cam.Render();
       RenderTexture.active=cam.targetTexture;var img=new Texture2D(1280,720);
       img.ReadPixels(new Rect(0,0,1280,720),0,0);img.Apply();
       System.IO.File.WriteAllBytes("Captures/"+n+".png",img.EncodeToPNG());
    }
    Shot("Dig",new Vector3(2.44f,1.12f,-19.41f),new Vector3(5,1.3f,-18.2f));
    Shot("Forest",new Vector3(0,1.1f,-34.6f),new Vector3(0,2.75f,-23));
 }
}


