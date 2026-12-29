using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using HanbitPlans;
using System.Collections.Generic;
using static UnityEngine.Mathf;
public static class MuseumFinish {
 const string D="Assets/HanbitR3/Portico/";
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
    var box=new GameObject("Walking surface").AddComponent<BoxCollider>();box.transform.SetParent(group);
    box.transform.position=p;box.size=size;box.transform.rotation=Quaternion.Euler(pitch,0,0);
 }
 public static void Build(Transform root){
    if(root.Find("Portico"))throw new System.Exception("Already built");
    if(!AssetDatabase.IsValidFolder("Assets/HanbitR3/Portico"))AssetDatabase.CreateFolder("Assets/HanbitR3","Portico");
    group=new GameObject("Portico").transform;group.SetParent(root,true);
    cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");ball=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");

    var sand=M("Travertine","B89167",.19f);var pale=M("Limestone","CEBCA7",.24f);
    var teal=M("Peacock","00364C",.25f);var gold=M("Gilt","C68626",.28f,.48f);
    var oak=M("Oak","A35727",.27f);var walnut=M("Walnut","602D18",.27f);
    var iron=M("Steel","211D1B",.14f,.35f);var lamp=M("Opal","FFCD72",3.1f);
    var glass=M("Clerestory","C3DDFA",1.2f);var blue=M("Smoked","17364D",.26f,.36f);
    var warm=new Color(1,.73f,.46f);
    var sky=new Material(Shader.Find("Hanbit/DecemberSky"));
    
    AssetDatabase.CreateAsset(sky,D+"Day.mat");
    var cam=root.GetComponent<R2Walker>().eye;var sb=cam.GetComponent<Skybox>();
    if(!sb)sb=cam.gameObject.AddComponent<Skybox>();sb.material=sky;cam.fieldOfView=62;
    foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
       string n=r.name;
       if(n=="Entry Sign"||n.StartsWith("D01_Court_")&&n!="D01_Court_M010"&&n!="D01_Court_M020"||n.StartsWith("D02_Tunnel_")&&(n.Contains("Leaf")||n.Contains("Canopy")||n.Contains("Fern")))r.enabled=false;
       if(n.StartsWith("D01_Skull")){var tr=r.transform;tr.localScale=Vector3.Scale(tr.localScale,V(1.12f,.85f,1));}
       if(n=="D01_Court_M010"){var mat=new Material(r.sharedMaterial);mat.SetColor("_Tint",new Color(1.19f,.91f,.7f));AssetDatabase.CreateAsset(mat,D+"Sandstone.mat");r.sharedMaterial=mat;}
       if(n=="E01_Atrium_Toplight0")r.sharedMaterial=glass;
       if(n=="Hall_M030"||n=="E01_Atrium_M030")r.sharedMaterial=oak;
       if(n=="Hall_M040"||n=="Hall_M020"||n=="E01_Atrium_M020")r.sharedMaterial=pale;
       if(n.Contains("Atrium_Amber")||n=="Hall_Amber0")r.sharedMaterial=lamp;
       if(n=="Hall_Brushed bronze0"||n=="E01_Atrium_Brushed_bronze0")r.sharedMaterial=gold;
    }
    // Three shallow risers lead to a level landing and a return slope to the cave.
    for(int k=0;k<3;k++){
       float z=-26.7f+k*.38f;
       B(pale,V(0,.05f+k*.1f,z),V(7.6f-k*.41f,.1f,.39f));
       B(sand,V(0,.067f+k*.1f,z-.196f),V(7.6f-k*.41f,.048f,.012f));
    }
    Block(V(0,.091f,-26.32f),V(7,.114f,1.19f),-14.74f);
    B(pale,V(0,.15f,-24.86f),V(6.85f,.30f,1.78f));Block(V(0,.15f,-24.86f),V(6.85f,.30f,1.78f));
    Add(pale,cube,V(0,.09f,-23),V(6.85f,.12f,2.01f),Quaternion.Euler(8.53f,0,0));
    Block(V(0,.09f,-23),V(6.85f,.12f,2.01f),8.53f);
    for(int j=0;j<13;j++){
       float z=-33+j*.8f;float y=FirstEncounter.PorchHeight(z)+.013f;
       for(int l=-1;l<=1;l++)B(walnut,V((j%2==0?.14f:-.14f)+l*.097f,y,z),V(.147f,.024f,.34f),0,33*l,true);
    }
    for(int k=0;k<4;k++){
       float rx=2.35f+k*.245f,ry=1.18f+k*.245f;
       for(int j=0;j<33;j++){
          float a=(j+.5f)*PI/33;
          B(k==1?gold:k%2==0?sand:pale,V(rx*Cos(a),2.36f+ry*Sin(a),-22.97f-k*.095f),V(.102f*new Vector2(rx*Sin(a),ry*Cos(a)).magnitude,k==1?.032f:.26f,.83f),Atan2(ry*Cos(a),-rx*Sin(a))*Rad2Deg);
       }
    }
    foreach(int s in new[]{-1,1}){
       for(int k=0;k<8;k++)B(k%2==0?pale:sand,V(2.91f*s,.15f+.30f*k,-23.07f),V(1.11f,.297f,1.18f));
       float x=4.94f*s;
       B(gold,V(x,2.18f,-25.14f),V(.058f,4.36f,.058f));
       B(gold,V(x,4.29f,-25.14f),V(1.06f,.069f,.07f));
       for(int j=-1;j<=1;j++){
          B(j==0?teal:gold,V(x+j*.36f,3.26f,-25.18f),V(j==0?.69f:.036f,1.93f,.044f));
          B(gold,V(x+j*.10f,3.39f,-25.23f),V(.105f,.39f,.049f),-j*34,0,true);
       }
       B(gold,V(x,3.25f,-25.23f),V(.25f,.19f,.04f),0,0,true);
       for(int j=0;j<5;j++){
          B(oak,V(s*2.48f,.79f,-24.76f+j*.09f),V(1.05f,.07f,.078f));
          B(oak,V(s*2.48f,.88f+j*.077f,-24.36f),V(1.05f,.069f,.057f));
       }
       foreach(int h in new[]{-1,1}){
          B(walnut,V(s*2.48f+h*.41f,.55f,-24.55f),V(.07f,.5f,.39f));
          B(walnut,V(s*2.48f+h*.41f,.97f,-24.31f),V(.064f,.65f,.06f));
       }
       Block(V(s*2.48f,.77f,-24.55f),V(1.05f,.94f,.46f));
       var p=V(2.72f*s,2.11f,-23.89f);
       B(lamp,p,V(.255f,.46f,.24f));
       foreach(int h in new[]{-1,1}){
          B(iron,p+V(0,h*.25f,0),V(.37f,.06f,.34f));
          B(iron,p+V(h*.14f,0,-.12f),V(.032f,.51f,.032f));
       }
       LightAt(p+Vector3.back*.45f,4,.83f,warm);
       LightAt(V(6*s,4,-28),10,1.55f,warm);
       for(int j=0;j<3;j++){
          float xx=s*(1.78f+.29f*j),zz=-22.68f-.28f*j;
          B(teal,V(xx,1.56f,zz),V(.39f,2.9f,.12f),0,44*s);
          B(gold,V(xx,1.56f,zz-.1f),V(.035f,2.82f,.042f));
       }
       for(int j=0;j<4;j++)B(gold,V(2.07f*s,.29f+j*.86f,-23.12f),V(1.25f,.042f,.054f),0,44*s);
       Block(V(2.08f*s,1.4f,-23.05f),V(.82f,2.8f,1));
    }
    LightAt(V(0,2.9f,-24.25f),5,1.14f,warm);
    LightAt(V(-2,7,-29),12,1.69f,new Color(1,.84f,.64f));
        var straw=M("Wicker","9C5725",.12f);
    var egg=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/HanbitR3/Enamel.mat"));
    egg.name="Speckle";egg.SetFloat("_Scale",1.8f);AssetDatabase.CreateAsset(egg,D+"Speckle.mat");
    Vector3 nest=V(4.55f,.72f,-27.43f);
    B(walnut,nest-V(0,.26f,0),V(1.87f,.59f,1.34f),0,0,true);
    for(int i=0;i<15;i++){
       Vector3 Twig(float a)=>nest+V((.88f+.021f*i)*Cos(a),i*.031f+.052f*Sin(a*5+i*2),(.64f+.012f*i)*Sin(a));
       for(int j=0;j<29;j++)Line(i%3==0?walnut:straw,Twig(j*PI*2/29),Twig((j+1)*PI*2/29),.052f);
    }
    for(int i=-1;i<=1;i++)B(egg,nest+V(i*.56f,i==0?.64f:.48f,i==0?.26f:-.14f),V(.72f,1,.72f),-i*19,0,true);
    Block(nest,V(2.4f,1.45f,1.65f));
    // Yellow school shuttle with dark glazing and wheel hubs.
    var yellow=M("Ochre","F49B0A",.3f);
    Vector3 bus=V(-6.71f,0,-27.37f);
    B(yellow,bus+V(0,.83f,0),V(2.3f,1.06f,4.68f));
    B(blue,bus+V(0,1.79f,0),V(2.24f,.88f,4.52f));
    B(yellow,bus+V(0,2.29f,0),V(2.35f,.17f,4.75f));
    B(iron,bus+V(0,.51f,0),V(2.36f,.12f,4.78f));
    for(int k=0;k<=5;k++)B(yellow,bus+V(1.13f,1.77f,-2.26f+k*.904f),V(.06f,1,.075f));
    foreach(int s in new[]{-1,1}){
       B(iron,bus+V(1.11f,.44f,1.49f*s),V(.34f,.89f,.89f),0,0,true);
       B(sand,bus+V(1.258f,.44f,1.49f*s),V(.09f,.47f,.47f),0,0,true);
    }
    Block(bus+Vector3.up*1.18f,V(2.35f,2.36f,4.75f));
    var leaves=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/HanbitR3/Understory.asset");
    var fern=AssetDatabase.LoadAssetAtPath<Material>("Assets/HanbitR3/Bracken.mat");
    // Reuse individual curved fronds from the existing foliage mesh.
    var crown=new Mesh();var verts=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();var colors=new List<Color>();
    var source=leaves.vertices;var tex=leaves.uv;var col=leaves.colors;
    for(int i=0;i<300;i++){
       verts.Add(source[i+10800]-source[10801]);uv.Add(tex[i+10800]);colors.Add(col[i+10800]);
       if(i%30>=3&&i%3!=0)tris.AddRange(new[]{i-4,i-1,i,i,i-3,i-4});
    }
    crown.SetVertices(verts);crown.SetUVs(0,uv);crown.SetColors(colors);crown.SetTriangles(tris,0);crown.RecalculateNormals();crown.RecalculateTangents();
    foreach(int s in new[]{-1,1}){
       for(int j=0;j<17;j++){
          if(s==1&&j<7)continue;
          float size=.52f+.27f*Sin(j*1.7f);
          Add(fern,crown,V(s*(3.55f+j*.28f),.04f,-26.7f+.59f*Sin(j)),Vector3.one*size,Quaternion.Euler(0,137*j,0));
       }
       for(int i=0;i<4;i++){
          var trunk=V(s*(7.4f+1.13f*i),0,-26.6f+i*.73f);
          Line(walnut,trunk,trunk+V(.4f*s,6.9f,0),.32f);
          for(int j=0;j<10;j++){
             var p=trunk+V(1.28f*Sin(j*2.4f),4.6f+.32f*j,.91f*Cos(j*2.4f));
             Line(walnut,trunk+V(.31f*s,p.y-1,0),p,.12f);
             Add(fern,crown,p,V(1.48f,.72f,1.48f),Quaternion.Euler(0,j*137,0));
          }
       }
    }

        var joint=M("Grout","93775E",.05f);
    for(int i=-15;i<=15;i++)B(joint,V(i*.81f,.004f,-31.3f),V(.009f,.003f,10.74f));
    for(int i=0;i<17;i++)B(joint,V(0,.005f,-27.1f-i*.61f),V(24,.003f,.009f));
    var enamel=AssetDatabase.LoadAssetAtPath<Material>("Assets/HanbitR3/Enamel.mat");
    foreach(int s in new[]{-1,1}){
       for(int j=0;j<5;j++){
          var toothPos=V(s*(2.86f+.239f*j),.53f+j*.119f,-25.28f+.18f*j);
          B(enamel,toothPos,V(.26f,.56f+.078f*j,.29f),s*12,0,true);
          B(egg,toothPos-V(0,.31f,0),V(.66f,.64f+.2f*j,.76f),0,0,true);
       }
       for(int j=0;j<10;j++){
          float x=s*(5.98f+j*.96f);
          for(int k=0;k<4;k++){
             B(AssetDatabase.LoadAssetAtPath<Material>(D+"Sandstone.mat"),V(x,.48f+k*1.03f,-23.78f+.19f*k+.27f*Sin(j*8f+k)),V(2.26f,1.57f+.36f*Sin(j*7f),1.64f),j%2==0?-4:6,0,true);
          }
       }
    }

    LightAt(V(.25f,2.15f,-21.9f),5.6f,2.45f,warm);
    LightAt(V(1.08f,2.35f,-20),4.6f,1.15f,warm);
    foreach(int s in new[]{-1,1}){
       var deck=V(7.12f*s,2.13f,-25.44f);
       B(walnut,deck,V(3.23f,.2f,1.58f));
       for(int k=-3;k<=3;k++){
          var post=deck+V(k*.51f,0,-.71f);
          B(oak,post+Vector3.up*.49f,V(.095f,1.02f,.095f));
          B(gold,post+Vector3.up*1.02f,V(.121f,.06f,.121f));
          if(k%2!=0)B(walnut,post-Vector3.up*1.05f,V(.17f,2.2f,.17f));
       }
       for(int j=0;j<3;j++)B(oak,deck+V(0,.28f+j*.304f,-.71f),V(3.2f,.052f,.072f));
       for(int j=-1;j<=1;j+=2){
          B(oak,deck+V(.92f*j,1.03f,-.36f),V(.16f,2.13f,.16f));
          B(walnut,deck+V(.61f*j,2.23f,0),V(1.42f,.146f,1.89f),-j*16);
          B(lamp,deck+V(.73f*j,1.64f,-.43f),V(.12f,.27f,.12f));
       }
       LightAt(deck+V(-.6f*s,1.3f,-1.35f),4,1.76f,warm);
    }
    Flush("Gate");
        for(int j=-7;j<=7;j++){
       float x=j*1.78f;
       B(sand,V(x,3.96f,11.25f),V(.29f,7.91f,.29f));
       B(iron,V(x,3.88f,11.02f),V(.31f,1.49f,.19f));
       B(lamp,V(x,3.88f,10.91f),V(.19f,1.27f,.07f));
       if(j%2==0)LightAt(V(x,3.8f,9.92f),5,1.85f,warm);
       if(j==7)continue;
       for(int k=0;k<12;k++)B(k%2==0?oak:walnut,V(x+.22f+k*.123f,4.36f,11.4f),V(.112f,8.73f,.11f));
    }
    for(int s=-1;s<=1;s+=2){
       for(int j=0;j<6;j++){
          float z=-8+j*3.55f;
          LightAt(V(s*11.3f,3.6f,z),7,1.36f,warm);
       }
       for(int j=0;j<8;j++){
          float z=-10+j*3;
          Line(iron,V(0,10.42f,z),V(s*13.4f,7.47f,z),.114f);
          Line(iron,V(0,11.44f,z),V(s*13.4f,8.49f,z),.12f);
          for(int k=0;k<16;k++){
             Vector3 Truss(int m)=>V(s*m*.8375f,10.42f-m*.184375f+(m%2)*1.02f,z);
             Line(iron,Truss(k),Truss(k+1),.062f);
          }
       }
    }
    LightAt(V(0,6,7),11,2.9f,warm);
    foreach(float z in new[]{-5f,3f,9f})foreach(float x in new[]{-5f,5f})
       LightAt(V(x,6.85f,z),13,1.46f,new Color(1,.91f,.8f));
    LightAt(V(1,4,-4.6f),11,.8f,new Color(.84f,.93f,1));


    Flush("Gallery");
 }
}
