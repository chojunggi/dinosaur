using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Collections.Generic;
namespace HanbitPlans {
public static class R3CaveBuilder {
 const string Folder="Assets/HanbitR3/FossilPath";
 static Transform cave,group;
 static Material stone,brass,glow,iron,tile,leaf;
 static System.Random random;
 static float R(float v){return ((float)random.NextDouble()*2-1)*v;}
 static Transform Node(string label,Transform parent){
  var t=new GameObject(label).transform;t.SetParent(parent,false);return t;
 }
 static Material Mat(int i){return cave.GetChild(i).GetComponent<Renderer>().sharedMaterial;}
 static void Box(string n,Vector3 p,Vector3 size,Material m,float yaw=0){
   var t=GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
   Object.DestroyImmediate(t.GetComponent<Collider>());t.SetParent(group,false);t.name=n;
   t.position=p;t.localScale=size;t.rotation=Quaternion.Euler(0,yaw,0);t.GetComponent<Renderer>().sharedMaterial=m;
 }
 static void Lamp(Transform t,Vector3 p,float power,float reach){
   var l=Node("Amber wash",t).gameObject.AddComponent<Light>();l.transform.localPosition=p;l.type=LightType.Point;
   l.color=new Color(1,.793f,.544f);l.intensity=power;l.range=reach;
 }
 static void Guard(Vector3 a,Vector3 b){
  var t=Node("Walk boundary",group);t.position=(a+b)*.5f+Vector3.up;
  t.rotation=Quaternion.LookRotation(b-a);t.gameObject.AddComponent<BoxCollider>().size=new Vector3(.13f,2.6f,(b-a).magnitude+.09f);
 }
 class Skin {
  readonly List<Vector3> v=new List<Vector3>(); readonly List<Vector2> uv=new List<Vector2>();
  readonly List<int> tri=new List<int>();
  public void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float scale=1){
   int i=v.Count;
   var n=Vector3.Cross(b-a,c-a).normalized;
   int axis=Mathf.Abs(n.y)>.63f?1:Mathf.Abs(n.x)>.7f?0:2;
   foreach(var p in new[]{a,b,c,d}){
    v.Add(p);uv.Add(new Vector2(axis==0?p.z:p.x,axis==1?p.z:p.y)*scale);
   }
   tri.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
  }
  public Transform Bake(string name,Material m){
   var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.RecalculateTangents();
   AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+name+".asset"));
   var t=Node(name,group);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=m;
   return t;
  }
 }
 static float X(float z){return FirstEncounter.CaveX(z);}
 static float Width(float z){
   float a=Mathf.Abs(X(z+.15f)-X(z-.15f))/.30f;
   return Mathf.Lerp(2.02f+Mathf.Min(.75f,a*.61f),1.2f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(-14.7f,-12,z)));
 }
 static Vector3 At(float z,float s,float h){return new Vector3(X(z)+s,h,z);}
 static void BuildBend(){
   var shell=new Skin();var ground=new Skin();var bands=new Skin();var curb=new Skin();var line=new Skin();
   Vector3[] prev=null;
   const int count=44;
   for(int i=0;i<=count;i++){
    float z=-22.45f+i*10.5f/count;
    float w=Width(z),h=3.55f+.35f*Mathf.Sin(i*.17f);
    var now=new Vector3[23];
    for(int j=0;j<23;j++){
     float ang=Mathf.PI*Mathf.Clamp01((j-5)/12f);
     float y=j<5?j*.365f-.18f:j>17?(22-j)*.365f-.18f:1.65f+(h-1.65f)*Mathf.Sin(ang);
     now[j]=At(z,-Mathf.Cos(ang)*(w+.18f+R(.14f)),y+R(.11f))+Vector3.forward*R(.074f);
    }
    if(i>0)for(int j=0;j<22;j++)shell.Face(prev[j],prev[j+1],now[j+1],now[j],.405f);
    prev=now;
   }
   shell.Bake("Stratified passage",stone);
   for(int i=0;i<40;i++){
    float z=-22+i*.25f,b=z+.25f;
    ground.Face(At(z,-4,0),At(b,-4,0),At(b,4,0),At(z,4,0),.38f);
    foreach(int s in new[]{-1,1}){
     float a1=Width(z)*s,b1=Width(b)*s;
     Guard(At(z,a1-.13f*s,0),At(b,b1-.13f*s,0));
     Vector3 a=At(z,a1-.16f*s,.115f),d=At(b,b1-.16f*s,.115f);
     Vector3 e=Vector3.right*.68f*s;
     if(s==1){curb.Face(a,d,d+e,a+e);curb.Face(a,a-Vector3.up*.13f,d-Vector3.up*.13f,d);}
     else{curb.Face(a,a+e,d+e,d);curb.Face(a,d,d-Vector3.up*.13f,a-Vector3.up*.13f);}
     a-=Vector3.right*.078f*s;d-=Vector3.right*.078f*s;
     a.y=d.y=.009f;
     line.Face(a,d,d+Vector3.right*.03f,a+Vector3.right*.03f);
     a=At(z,s*.86f,.006f);d=At(b,s*.86f,.006f);
     bands.Face(a,d,d+Vector3.right*.016f,a+Vector3.right*.016f);
    }
   }
   for(int i=0;i<10;i++){
    float z=-22+i;
    bands.Face(At(z,-3,.004f),At(z+.012f,-3,.004f),At(z+.012f,3,.004f),At(z,3,.004f));
   }
   ground.Bake("Paving",tile);bands.Bake("Brass inlay",brass);curb.Bake("Basalt kerbs",iron);line.Bake("Trail light",glow);
   for(int i=0;i<14;i++){
    float z=-21.8f+i*.66f;float sign=i%2==0?1:-1;
    float yaw=Mathf.Atan2(X(z+.15f)-X(z-.15f),.3f)*Mathf.Rad2Deg;
    var centre=At(z,sign*.135f,.014f);
    for(int j=-1;j<=1;j++){
      float angle=yaw+30*j;
      Box("Trail print",centre+Quaternion.Euler(0,angle,0)*Vector3.forward*.065f,new Vector3(.04f,.009f,.17f),brass,angle);
    }
   }
   for(int i=0;i<6;i++){
    float z=-21.6f+i*1.46f;int side=i%2==0?-1:1;
    Vector3 p=At(z,(Width(z)-.23f)*side,.23f);
    Box("Path lantern",p,new Vector3(.18f,.42f,.18f),iron);
    Box("Frosted glass",p+Vector3.up*.30f,new Vector3(.15f,.20f,.15f),glow);
    Box("Hood",p+Vector3.up*.415f,new Vector3(.23f,.035f,.23f),brass);
    Lamp(group,p+new Vector3(-side*.21f,.35f,0),.88f,2.45f);
   }
 }
 static void Exhibit(int id,Vector3 p,float yaw,float size){
   var item=R3FossilRelief.Place(group,id,p,yaw).transform;item.localScale=Vector3.one*size;
   PrefabUtility.RecordPrefabInstancePropertyModifications(item);
   Lamp(group,p+item.rotation*new Vector3(-.43f,.49f,-.91f),1.44f,2.63f);
 }
 static void Passage(){
   var shell=new Skin();var floor=new Skin();
   // The inner rock lip and flanks limit the first sightline. Centre clearance stays above the child capsule.
   Vector3[] prev=null;
   for(int i=0;i<=16;i++){
    float u=i/16f,z=-12.11f+u*4.36f;
    float w=Mathf.Lerp(1.15f,.865f,u),h=1.535f+.56f*(1-u)*(1-u);
    var row=new Vector3[17];
    for(int j=0;j<17;j++){
      float a=Mathf.PI*Mathf.Clamp01((j-5)/6f);
      float y=j<5?j*.28f-.09f:j>11?(16-j)*.28f-.09f:1.315f+(h-1.315f)*Mathf.Sin(a);
      row[j]=new Vector3(-Mathf.Cos(a)*(w+R(.035f)),y+R(.025f),z);
    }
    if(i>0)for(int j=0;j<16;j++)shell.Face(prev[j],prev[j+1],row[j+1],row[j],.52f);
    if(i==16)for(int j=0;j<16;j++){
      Vector3 a=row[j],b=row[j+1];Vector3 c=b,d=a;
      c.x*=1.92f;d.x*=1.92f;c.y*=1.62f;d.y*=1.62f;
      shell.Face(a,b,c,d,.52f);shell.Face(d,c,c-Vector3.forward*4.5f,d-Vector3.forward*4.5f,.52f);
    }
    prev=row;
   }
   shell.Bake("D02_Vault_M010",stone);
   foreach(int s in new[]{-1,1}){
    Guard(new Vector3(1.02f*s,0,-12),new Vector3(.83f*s,0,-7.78f));
    Guard(new Vector3(1.02f*s,0,-12),new Vector3(2*s,0,-12));
    Box("Sill light",new Vector3(.725f*s,.021f,-9.9f),new Vector3(.028f,.018f,4.23f),glow);
    Box("Stone jamb",new Vector3(1.61f*s,1.52f,-12.23f),new Vector3(.95f,3.06f,.32f),stone);
   }
   Box("Lintel",new Vector3(0,2.92f,-12.2f),new Vector3(4.2f,1.65f,.32f),stone);
   Box("Passage paving",new Vector3(0,-.037f,-9.9f),new Vector3(2.4f,.104f,4.2f),tile);
 }
 public static string Apply(){
   var sc=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
   if(sc.path!="Assets/HanbitR3/HanbitR3.unity"||Application.isPlaying||sc.isDirty)throw new System.Exception("Please open clean R3 in edit mode.");
   var root=GameObject.Find("Hanbit Museum R3").transform;
   cave=root.Find("01_Cave");var col=root.Find("08_Collision");
   if(cave.childCount!=136||col.childCount!=327||cave.GetChild(127).name!="D02_West_M03"||root.Find("01_FossilPath"))throw new System.Exception("Unexpected R3 layout");
   if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/HanbitR3","FossilPath");
   random=new System.Random(123);stone=Mat(87);glow=Mat(122);brass=Mat(124);iron=Mat(123);tile=Mat(94);leaf=Mat(92);
   group=Node("01_FossilPath",root);
   for(int i=0;i<136;i++){
    Transform t=cave.GetChild(i);
    if(i>=87&&i<=95||i==118||i>=122&&i<=125||i>=131)t.gameObject.SetActive(false);
    else if(t.gameObject.activeSelf)t.position-=Vector3.up*1.1f;
    if(i==111||i==119||i==120||i==121||i==110){
      var f=t.GetComponent<MeshFilter>();var m=Object.Instantiate(f.sharedMesh);var v=m.vertices;
      for(int j=0;j<v.Length;j++)if(v[j].x>0)v[j].x+=Mathf.SmoothStep(0,3.35f,Mathf.InverseLerp(-22.6f,-20.6f,v[j].z));
      m.vertices=v;m.RecalculateBounds();m.RecalculateNormals();m.RecalculateTangents();
      AssetDatabase.CreateAsset(m,AssetDatabase.GenerateUniqueAssetPath(Folder+"/Court"+i+".asset"));f.sharedMesh=m;
    }
   }
   foreach(int i in new[]{10,17,39,40,321,322,323,324,325,326})col.GetChild(i).gameObject.SetActive(false);
   for(int i=308;i<=320;i++)col.GetChild(i).position-=Vector3.up*1.1f;
   foreach(Transform t in root.Find("04_Visitors"))if(t.name.StartsWith("Guide "))t.position-=Vector3.up*1.1f;
   foreach(Transform t in root.Find("06_Lights")){
    var i=t.GetSiblingIndex();
    if(i>=31&&i<=38||i==42)t.gameObject.SetActive(false);
    if(t.position.z< -11.5f)t.position-=Vector3.up*1.1f;
    if(i>=1&&i<=4)t.position=At(t.position.z,0,1.94f);
   }
   root.GetComponent<R2Walker>().player.transform.position=new Vector3(0,.04f,-33.2f);
   BuildBend();Passage();
   Exhibit(0,new Vector3(-.29f,1.32f,-20.00f),-37,.91f);
   Exhibit(1,new Vector3(4.28f,1.27f,-18.18f),65,.86f);
   Exhibit(2,new Vector3(2.39f,1.17f,-15.76f),34,.83f);
   EditorSceneManager.MarkSceneDirty(sc);
   return group.childCount+" objects; inspect before saving";
 }
}
}
