using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using HanbitPlans;
using System.Collections.Generic;
using static UnityEngine.Mathf;
public static partial class GalleryFinish {
 const string D="Assets/HanbitR3/Gallery/";
 static Transform group;
 static Dictionary<Material,List<CombineInstance>> batches=new Dictionary<Material,List<CombineInstance>>();
 static Mesh cube,ball;
 static Material M(string name,string hex,float emit=0,float metal=0){
    ColorUtility.TryParseHtmlString("#"+hex,out var c);
    var m=new Material(Shader.Find("Standard")){color=c,name=name};
    m.SetFloat("_Glossiness",.31f);m.SetFloat("_Metallic",metal);
    if(emit>0){m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*emit);}
    AssetDatabase.CreateAsset(m,D+name+".mat");return m;
 }
 static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
 static void B(Material m,Vector3 p,Vector3 size,float z=0,float y=0,bool round=false){
    Add(m,round?ball:cube,p,round?size/ball.bounds.size.x:size,Quaternion.Euler(0,y,z));
 }
 static void Add(Material m,Mesh mesh,Vector3 p,Vector3 size,Quaternion q){
    if(!batches.ContainsKey(m))batches[m]=new List<CombineInstance>();
    batches[m].Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(p,q,size)});
 }
 static void Line(Material m,Vector3 a,Vector3 b,float w,float depth=0){
    Add(m,cube,(a+b)/2,V(w,depth==0?w:depth,(a-b).magnitude),Quaternion.FromToRotation(Vector3.forward,b-a));
 }
 static void LightAt(Vector3 p,float range,float power,Color color){
    var l=new GameObject("Bounce").AddComponent<Light>();l.transform.SetParent(group);l.transform.position=p;
    l.type=LightType.Point;l.range=range;l.intensity=power;l.color=color;
 }
 static void Flush(string zone){
    foreach(var pair in batches){
       var mesh=new Mesh{name=zone+" "+pair.Key.name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
       mesh.CombineMeshes(pair.Value.ToArray());AssetDatabase.CreateAsset(mesh,D+mesh.name+".asset");
       var g=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(group);
       g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=pair.Key;
    }
    batches.Clear();
 }
 static void Block(Vector3 p,Vector3 size,float pitch=0){
    var box=new GameObject("Furniture").AddComponent<BoxCollider>();box.transform.SetParent(group);
    box.transform.position=p;box.size=size;box.transform.rotation=Quaternion.Euler(pitch,0,0);
 }
 static Material Surface(string name,bool wood){
    var m=new Material(Shader.Find("Hanbit/Gallery stone")){name=name};
    m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/HanbitR3/Ridge/RedRock.png");
    m.SetFloat("_Wood",wood?1:0);AssetDatabase.CreateAsset(m,D+name+".mat");return m;
 }
 static Renderer Panel(string name,Vector3 center,float width,float height,Material mat,float tilt=0){
    var q=Quaternion.Euler(tilt,0,0);var dx=Vector3.right*width*.5f;var dy=q*Vector3.up*height*.5f;
    var mesh=new Mesh{name=name,vertices=new[]{center-dx-dy,center-dx+dy,center+dx+dy,center+dx-dy},
       uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right},triangles=new[]{0,1,2,0,2,3}};
    mesh.RecalculateNormals();mesh.RecalculateTangents();AssetDatabase.CreateAsset(mesh,D+name+".asset");
    var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(group);
    g.GetComponent<MeshFilter>().sharedMesh=mesh;var r=g.GetComponent<Renderer>();r.sharedMaterial=mat;return r;
 }
 static void Sign(string name,Vector3 pos,float yaw,float width,Material trim){
    var label=new Material(Shader.Find("Unlit/Texture")){name=name};
    label.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(D+name+".png");
    AssetDatabase.CreateAsset(label,D+name+".mat");
    var sign=Panel(name+" board",Vector3.zero,width,width/6,label);
    sign.transform.position=pos;sign.transform.rotation=Quaternion.Euler(0,yaw,0);
    B(trim,pos+sign.transform.forward*.042f,V(width+.056f,width/6+.056f,.076f),0,yaw);
 }
 static void Plants(Material stone,Material trim,bool north=false){
    var leaves=new List<Vector3>();var uv=new List<Vector2>();var colors=new List<Color>();var ids=new List<int>();
    var rng=new System.Random(718);
    float R()=>(float)rng.NextDouble();
    void Pot(Vector3 p,float scale){
       B(stone,p+Vector3.up*.385f*scale,V(.93f,.99f,.93f)*scale,0,0,true);
       B(trim,p+Vector3.up*.68f*scale,V(.83f,.078f,.83f)*scale,0,0,true);
       Block(p+Vector3.up*.42f*scale,V(.84f,.84f,.84f)*scale);
       for(int i=0;i<25;i++){
          float reach=.32f+.68f*R(),length=scale*(1.07f+.81f*R());
          var q=Quaternion.Euler(0,i*137.5f+R()*18,0);
          var color=Color.Lerp(new Color(.42f,.76f,.57f),new Color(1.08f,1.14f,.67f),R());
          for(int k=0;k<=8;k++){
             float u=k/8f;
             for(int j=-1;j<=1;j++){
               var h=V(j*.194f,u*(1.82f-reach*1.35f*u)-.049f*Abs(j),reach*u*u*.77f);
               leaves.Add(p+Vector3.up*.65f*scale+q*h*length);
               colors.Add(color*(.46f+.61f*u));uv.Add(new Vector2(.5f+.5f*j,u));
               int a=leaves.Count-1;if(k>0&&j>-1)ids.AddRange(new[]{a-4,a-1,a,a,a-3,a-4});
             }
          }
       }
    }
    if(north){
       foreach(int s in new[]{-1,1}){
           foreach(int j in new[]{-1,1}){
               Pot(V(s*7.5f+j*2.48f,.008f,40.78f),1.19f);
               Pot(V(s*21.83f,.008f,26.94f+j*2.59f),1.34f);
           }
           Pot(V(s*14.31f,.008f,13.59f),1.09f);
           Pot(V(s*2.35f,.008f,13.19f),1.12f);
       }
    }else{
    foreach(int s in new[]{-1,1}){
       Pot(V(s*7.64f,0,8.95f),1.21f);Pot(V(s*2.61f,0,8.94f),.84f);
       Pot(V(s*11.92f,0,-8.7f),1.18f);Pot(V(s*11.91f,0,6.87f),1.22f);
       Pot(V(s*2.58f,0,-9.57f),.88f);
    }
    Pot(V(12.45f,0,-1.87f),.92f);Pot(V(-12.32f,0,-2.01f),1.03f);
    }
    var mesh=new Mesh{name=north?"North ferns":"Conservatory"};mesh.SetVertices(leaves);mesh.SetColors(colors);mesh.SetUVs(0,uv);
    mesh.SetTriangles(ids,0);mesh.RecalculateNormals();mesh.RecalculateTangents();
    AssetDatabase.CreateAsset(mesh,D+mesh.name+".asset");
    var g=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(group);
    g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/HanbitR3/Bracken.mat");
 }
 public static void Build(Transform root){
    if(root.Find("Gallery fittings"))throw new System.Exception("Already built");
    group=new GameObject("Gallery fittings").transform;group.SetParent(root,true);
    cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");ball=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
    var stone=M("Ivory ashlar","D5C4AA",.23f);
    var trim=M("Champagne","CF944C",.18f,.64f);trim.SetFloat("_Glossiness",.64f);
    var bronze=M("Dark bronze","493427",.1f,.46f);
    var teal=M("Viridian","0C3936",.16f);
    var warm=M("Cove","FFBA62",1.85f);
    var wood=Surface("Oiled oak",true);
    var floor=Panel("Polished floor",V(0,.008f,2),27.54f,19.55f,Surface("Honed stone",false),90);
    var cam=root.GetComponent<R2Walker>().eye;
    cam.gameObject.AddComponent<GalleryReflection>().tiles=floor;

    foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){

       if(r.name=="Gallery Oak"||r.name=="Gallery Walnut"||r.name=="Gallery Steel"){
          var filter=r.GetComponent<MeshFilter>();var mesh=Object.Instantiate(filter.sharedMesh);
          var verts=mesh.vertices;var ids=mesh.triangles;var kept=new List<int>();
          for(int i=0;i<ids.Length;i+=3){
             var p=(verts[ids[i]]+verts[ids[i+1]]+verts[ids[i+2]])/3;
             if(p.z>10.75f && p.x>7.9f && p.x<12.1f && p.y<6.5f)continue;
             kept.Add(ids[i]);kept.Add(ids[i+1]);kept.Add(ids[i+2]);
          }
          mesh.SetTriangles(kept,0);filter.sharedMesh=mesh;
          AssetDatabase.CreateAsset(mesh,D+r.name+".asset");
       }
       if(r.name=="Hall_M030"||r.name=="Gallery Oak"||r.name=="Gallery Walnut")r.sharedMaterial=wood;
       if(r.name=="Hall_Brushed bronze0"||r.name=="E01_Atrium_Brushed_bronze0")r.sharedMaterial=trim;
       if(r.name=="Hall_M040")r.sharedMaterial=M("Fossil bed","AA987D",.16f);
       if(r.name=="Gallery Opal"||r.name=="Gallery Travertine")r.enabled=false;
    }
    // A continuous timber screen sits in front of the older overlapping rear panels.
    B(wood,V(-2.86f,4.04f,10.69f),V(21.7f,8.08f,.22f));
    for(int i=-112;i<=65;i++)B(wood,V(i*.12f,4,10.55f),V(.09f,7.79f,.094f));
    for(int j=-3;j<=2;j++){
       float x=3.72f*j;
       B(stone,V(x,4.13f,10.44f),V(.52f,8.26f,.25f));
       B(bronze,V(x,3.82f,10.25f),V(.36f,1.61f,.22f));
       B(warm,V(x,3.82f,10.11f),V(.235f,1.35f,.12f));
       B(trim,V(x,1.01f,10.29f),V(.54f,.045f,.06f));
       LightAt(V(x,3.84f,9.52f),4.65f,.95f,new Color(1,.67f,.37f));
    }
    for(int i=0;i<3;i++)B(bronze,V(0,7.03f+.39f*i,10.33f),V(27.38f,.14f,.21f));
    B(warm,V(-2.86f,.22f,10.22f),V(21.32f,.041f,.06f));
    Block(V(-2.86f,3.9f,10.47f),V(21.64f,7.8f,.69f));
    for(int s=-1;s<=1;s+=2){
       for(int i=0;i<20;i++){
         float x=6.21f+.38f*i;
         B(wood,V(x*s,11.55f-.248f*x,0),V(.366f,.11f,23.8f),-s*14);
       }
       // Close the gaps above the entrance and beneath the lateral roof eaves.
       for(int i=0;i<28;i++){
         float x=(i+.5f)*.49f;float h=11.68f-.258f*x;
         B(wood,V(s*x,(h+7.79f)*.5f,-11.75f),V(.5f,h-7.79f,.27f));
       }
       B(stone,V(s*13.67f,7.97f,0),V(.36f,.86f,23.8f));
       for(int j=-1;j<=1;j++){
          var p=V(j*5.1f,0,s>0?8.65f:-10.46f);
          if(s<0&&j==0)continue;
          for(int k=0;k<6;k++){
             B(wood,p+V(0,.474f,k*.089f),V(3.17f,.068f,.081f));
             B(wood,p+V(0,.61f+k*.085f,s>0?.53f:-.12f),V(3.17f,.078f,.066f));
          }
          foreach(int end in new[]{-1,1}) {
             B(bronze,p+V(end*1.26f,.25f,.21f),V(.09f,.48f,.49f));
             B(bronze,p+V(end*1.26f,.7f,s>0?.56f:-.16f),V(.058f,.74f,.08f));
          }
          Block(p+V(0,.53f,.2f),V(3.2f,1.06f,.72f));
       }
    }
    // Stone skirt and inset brass reveals following the ellipse.
    for(int i=0;i<160;i++){
       Vector3 Rim(int k,float y)=>V(8.53f*Cos(k*PI/80),y,1+4.23f*Sin(k*PI/80));
       Line(stone,Rim(i,.176f),Rim(i+1,.176f),.322f,.305f);
       Line(bronze,Rim(i,.052f),Rim(i+1,.052f),.32f,.068f);
       Line(trim,Rim(i,.325f),Rim(i+1,.325f),.34f,.027f);
       Line(warm,Rim(i,.094f),Rim(i+1,.094f),.317f,.017f);
    }
    var label=new Material(Shader.Find("Unlit/Texture")){name="Didactic"};
    label.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(D+"Label.png");
    AssetDatabase.CreateAsset(label,D+"Didactic.mat");
    var lectern=V(3.25f,.84f,-4.49f);
    B(teal,lectern-V(0,.405f,0),V(1.23f,.821f,.479f));
    foreach(float y in new[]{.06f,.71f,.795f})B(trim,V(3.25f,y,-4.49f),V(1.25f,.024f,.49f));
    var rot=Quaternion.Euler(32,0,0);
    Add(trim,cube,lectern+V(0,.15f,0),V(1.35f,.49f,.05f),rot);
    Panel("Tyrannosaurus label",lectern+V(0,.15f,0)+rot*Vector3.back*.028f,1.29f,.43f,label,32);
    Plants(stone,trim);
    // Recessed fossil display on the east wall.
    foreach(int s in new[]{-1,1}){
       float z=-5+2.17f*s;
       B(wood,V(13.43f,2.39f,z),V(.57f,4.78f,.32f));
       B(trim,V(13.13f,2.39f,z),V(.038f,4.76f,.086f));
       B(warm,V(13.07f,2.8f,z),V(.071f,1.19f,.126f));
       B(wood,V(s*1.93f,2.01f,-8.38f),V(.23f,4.02f,.32f));
       B(trim,V(s*1.93f,2.01f,-8.19f),V(.074f,4.02f,.065f));
       for(int j=0;j<7;j++){
          float x=s*(2.34f+j*1.71f);
          B(wood,V(x,3.95f,-11.43f),V(1.68f,7.9f,.25f));
          B(stone,V(x,3.87f,-11.16f),V(.21f,7.74f,.34f));
          if(j%2==0){
             B(bronze,V(x,3.12f,-10.94f),V(.37f,1.46f,.21f));
             B(warm,V(x,3.12f,-10.8f),V(.23f,1.34f,.11f));
          }
       }
       LightAt(V(6.6f*s,3.72f,-8.92f),9,1.87f,new Color(1,.78f,.57f));
       LightAt(V(8.2f*s,2.93f,7.88f),7,1.16f,new Color(1,.86f,.63f));
       LightAt(V(7.5f*s,3.1f,-3.56f),7,.82f,new Color(1,.82f,.66f));
    }
    B(wood,V(13.44f,5.24f,-5),V(.6f,1.04f,4.67f));
    B(warm,V(13.38f,4.704f,-5),V(.061f,.045f,4.15f));

    B(wood,V(10.9f,6.59f,10.67f),V(5.84f,3.08f,.28f));
    B(wood,V(12.92f,2.54f,10.67f),V(1.82f,5.08f,.3f));
    Block(V(12.92f,2.54f,10.67f),V(1.82f,5.08f,.3f));
    foreach(float x in new[]{7.89f,12.11f}){
       B(stone,V(x,2.58f,10.47f),V(.23f,5.14f,.49f));
       B(trim,V(x,2.58f,10.2f),V(.063f,5.14f,.07f));
    }
    B(wood,V(10,4.79f,10.4f),V(4.21f,.87f,.32f));
    Sign("Giants",V(10,4.76f,10.18f),0,3.82f,trim);
    B(warm,V(10,4.33f,10.27f),V(4,.045f,.12f));
    LightAt(V(10,3.18f,11.4f),6,1.3f,new Color(.48f,.71f,1));
    LightAt(V(10,3.4f,14.5f),9,2.32f,new Color(.69f,.84f,1));
    LightAt(V(10,5.95f,19.6f),13,2.6f,new Color(1,.83f,.61f));
    B(teal,V(13.86f,2.56f,-5),V(.26f,5.16f,4.52f));
    Block(V(13.86f,2.56f,-5),V(.26f,5.16f,4.52f));
    B(wood,V(13.55f,.47f,-5),V(.74f,.94f,4.02f));
    B(trim,V(13.5f,.97f,-5),V(.86f,.05f,4.05f));
    Block(V(13.55f,.47f,-5),V(.74f,.94f,4.02f));
    var fish=R3FossilRelief.Place(group,1,V(13.48f,2.33f,-5),90).transform;
    fish.localScale=Vector3.one*1.72f;
    PrefabUtility.RecordPrefabInstancePropertyModifications(fish);
    Sign("Fossil",V(13.08f,1.18f,-5),90,2.04f,trim);
    B(wood,V(0,3.99f,-8.42f),V(4.1f,.92f,.42f));
    Sign("Cave",V(0,4.02f,-8.15f),180,3.54f,trim);
    LightAt(V(11.6f,3.44f,-5),6,2.46f,new Color(.5f,.78f,1));
    LightAt(V(0,3.6f,-7.03f),6,1.06f,new Color(1,.75f,.48f));
    // Directional pool of light reveals the feet and casts a shadow onto the plinth.
    var spot=new GameObject("Specimen key").AddComponent<Light>();spot.transform.SetParent(group);
    spot.transform.position=V(-1,9,-2.1f);spot.transform.LookAt(V(0,.39f,1));
    spot.type=LightType.Spot;spot.spotAngle=88;spot.innerSpotAngle=62;spot.intensity=1.35f;spot.range=16;
    spot.shadows=LightShadows.Soft;spot.shadowBias=.017f;spot.shadowNormalBias=.18f;
    spot.shadowCustomResolution=2048;spot.color=new Color(1,.92f,.78f);
    Flush("Atrium");
 }
}
