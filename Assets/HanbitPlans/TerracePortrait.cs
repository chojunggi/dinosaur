#if UNITY_EDITOR
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace HanbitPlans {
public sealed class TerracePortrait {
    public Transform transform;
 public Shader skinShader,visitorShader;
 public Texture2D scales;
 readonly List<Material> materials=new List<Material>();
 readonly List<Mesh> meshes=new List<Mesh>();
 bool done;
#if UNITY_EDITOR
 public void Bake(){
  const int n=1024,cells=39;
  var h=new float[n*n];var pixels=new Color32[n*n];
  var rng=new System.Random(521);
  var sites=new Vector2[cells*cells];var offsets=new float[sites.Length];
  for(int i=0;i<sites.Length;i++){
   sites[i]=new Vector2(.12f+.76f*(float)rng.NextDouble(),.12f+.76f*(float)rng.NextDouble());
   offsets[i]=(float)rng.NextDouble();
  }
  for(int j=0;j<n*n;j++){
   float u=(j%n)/(float)n,v=(j/n)/(float)n;
   float Lo(float f){
    float x=u*f+26,y=v*f+72;
    return Lerp(Lerp(PerlinNoise(x,y),PerlinNoise(x-f,y),u),Lerp(PerlinNoise(x,y-f),PerlinNoise(x-f,y-f),u),v);
   }
   float broad=Lo(5),fine=Lo(71),ripple=Lo(17);
   float a=u*cells+.65f*broad+.14f*fine,b=v*cells+.55f*ripple+.06f*fine;
   float first=100,second=100,shade=0;
   for(int y=FloorToInt(b)-1;y<=FloorToInt(b)+1;y++)for(int x=FloorToInt(a)-1;x<=FloorToInt(a)+1;x++){
    int k=(x+cells)%cells+(y+cells)%cells*cells;
    var delta=sites[k]+new Vector2(x-a,y-b);float dist=delta.sqrMagnitude;
    if(dist<first){second=first;first=dist;shade=offsets[k];}else second=Min(second,dist);
   }
   float edge=SmoothStep(0,1,Clamp01((Sqrt(second)-Sqrt(first))*6));
   float pore=(float)rng.NextDouble()-.5f;
   float fold=Pow(Abs(Sin(PI*(v*11+1.5f*broad+.42f*ripple))),.34f);
   h[j]=edge*(.5f+.23f*shade)-first*.32f+.27f*fine+.69f*fold+.068f*pore;
   pixels[j]=new Color(0,0,.15f+.52f*edge+.13f*shade+.18f*fold-.14f*first+.08f*pore,.62f*broad+.28f*ripple+.1f*fine);
  }
  for(int j=0;j<h.Length;j++){
   int row=j/n*n;
   Vector3 d=new Vector3(h[row+(j+n-1)%n]-h[row+(j+1)%n],h[(j+h.Length-n)%h.Length]-h[(j+n)%h.Length],1.36f).normalized;
   pixels[j].r=(byte)(127.5f*(1+d.x));pixels[j].g=(byte)(127.5f*(1+d.y));
  }
  var map=new Texture2D(n,n,TextureFormat.RGBA32,true,true){name="Scale field",anisoLevel=6,wrapMode=TextureWrapMode.Repeat};
  map.SetPixels32(pixels);map.Apply(true,true);
  string path="Assets/HanbitPlans/Exhibition/ScaleField.asset";
  if(UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path))throw new System.Exception("Scale field exists");
  UnityEditor.AssetDatabase.CreateAsset(map,path);scales=map;
 }
#endif
 public void Apply(){
  if(done)return;
  done=true;
  foreach(string name in new[]{"rex","diplodocus","titan"}){
   var animal=transform.Find(name);if(!animal)throw new System.Exception("Missing "+name);
   bool rex=name=="rex",titan=name=="titan";
   foreach(var r in animal.GetComponentsInChildren<Renderer>()){
    var slots=r.sharedMaterials;
    for(int i=0;i<slots.Length;i++){
     var prev=slots[i];if(!prev)continue;
     bool skin=rex?r is SkinnedMeshRenderer:prev.name.StartsWith("part")||r.bounds.size.magnitude>.94f;
     if(!skin)continue;
     var m=new Material(skinShader){name=name+" natural hide"};
     m.SetTexture("_Hide",scales);m.SetFloat("_Freq",rex?1.7f:(titan?.84f:1.26f));
     m.SetFloat("_Rex",rex?1:0);
     if(rex){
      m.mainTexture=prev.mainTexture;
      if(prev.HasProperty("_BumpMap"))m.SetTexture("_BumpMap",prev.GetTexture("_BumpMap"));
      m.SetColor("_Tint",prev.color*1.05f);
     }else{
      Color c=titan?new Color(.50f,.37f,.27f):new Color(.34f,.435f,.32f);
      m.SetColor("_Tint",Color.Lerp(c,prev.color,.22f));
     }
     slots[i]=m;materials.Add(m);
    }
    r.sharedMaterials=slots;
   }
  }
  var cloth=new Material(visitorShader){name="Linen and skin"};cloth.SetTexture("_Grain",scales);materials.Add(cloth);
  int id=0;
  foreach(var r in transform.GetComponentsInChildren<SkinnedMeshRenderer>()){
   if(!r.sharedMesh||r.sharedMesh.name!="Museum visitor")continue;
   var mesh=new PortraitBuilder().Make(r,id++);meshes.Add(mesh);r.sharedMesh=mesh;r.sharedMaterial=cloth;
  }
  Debug.Log("Portrait detail: "+id+" visitors; "+(materials.Count-1)+" hide slots.");
 }

}
sealed class PortraitBuilder {
 readonly List<Vector3> vs=new List<Vector3>();
 readonly List<Vector2> uv=new List<Vector2>();
 readonly List<int> ids=new List<int>();
 readonly List<Color> colors=new List<Color>();
 readonly List<BoneWeight> weights=new List<BoneWeight>();
 int bone;
 static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
 static Color C(int h,float gloss=.22f)=>new Color(((h>>16)&255)/255f,((h>>8)&255)/255f,(h&255)/255f,gloss);
 static Color Tint(Color c,float v)=>new Color(c.r*v,c.g*v,c.b*v,c.a);
 void Grid(Color c,int cols,int rows,System.Func<float,float,Vector3> point,float contrast=0){
  int start=vs.Count;
  for(int i=0;i<=rows;i++)for(int j=0;j<=cols;j++){
   float t=i/(float)rows,u=j/(float)cols,a=u*2*PI;
   int v=vs.Count;
   vs.Add(point(a,t));uv.Add(new Vector2(u,t));
   colors.Add(Tint(c,1+contrast*(Cos(a*11+t*4)*.37f+Sin(a*5-t)+.35f*Cos(29*a))));
   weights.Add(new BoneWeight{boneIndex0=bone,weight0=1});
   if(i>0&&j>0){int q=v-cols-2;ids.Add(q);ids.Add(q+1);ids.Add(v);ids.Add(q);ids.Add(v);ids.Add(v-1);}
  }
 }
 void Oval(Color c,Vector3 p,float w,float h,float d,float angle=0,float roll=0,int sides=10){
  var rot=Quaternion.Euler(angle,0,roll);
  Grid(c,sides,7,(a,t)=>{var b=PI*(t-.5f);return p+rot*V(w*Sin(a)*Cos(b),h*Sin(b),d*Cos(a)*Cos(b));});
 }
 void Span(Color c,Vector3 a,Vector3 b,float w,float end,float depth=1,bool cloth=false){
  var rot=Quaternion.FromToRotation(Vector3.up,b-a);
  Grid(c,cloth?18:9,cloth?14:5,(u,t)=>{
   float r=Lerp(w,end,t)*(.86f+.14f*Sin(t*PI));
   if(cloth)r*=1+.04f*Sin(t*26+2*Cos(3*u))+.025f*Sin(u*6+t*3);
   if(t<=0||t>=1)r*=.05f;
   return Vector3.Lerp(a,b,t)+rot*V(r*Sin(u),0,r*depth*Cos(u));
  },cloth?.054f:.012f);
 }
 void Face(int id,Color skin,bool kid,bool longHair){
  float s=kid?1.13f:1f;
  Vector3 F(float x,float y,float z)=>V(x*s,.900f+y*s,.007f+z*s);
  Color hair=C(new[]{0x31221e,0x251d1d,0x50392d,0x211d1c}[id%4],.31f);
  Color shadow=Tint(skin,.69f),lip=Color.Lerp(skin,C(0x9c493e),.55f);
  Grid(skin,40,30,(a,t)=>{
    float h=t*2-1, r=Sqrt(Max(0,1-h*h)), x=.062f*Sin(a)*r*(1+.13f*h);
    float z=Cos(a)*.078f*r;
    if(Cos(a)>0){
      z+=.009f*Exp(-Pow((h+.61f)/.3f,2))+.005f*Exp(-Pow((h-.12f)/.11f,2));
      z-=.004f*Exp(-Pow((Abs(x)-.026f)/.015f,2)-Pow(h/.09f,2));
    }
    return F(x,h*.088f,z);
  });
  for(int side=-1;side<=1;side+=2){
    float x=side*.026f;
    Oval(skin,F(.061f*side,-.009f,-.002f),.011f*s,.018f*s,.012f*s);
    Oval(shadow,F(.066f*side,-.008f,.005f),.005f*s,.009f*s,.005f*s);
    Oval(shadow,F(x,.0005f,.071f),.015f*s,.0067f*s,.0048f*s,0,side*4);
    Oval(C(0xddd2c0,.4f),F(x,0,.073f),.012f*s,.0044f*s,.0039f*s);
    Oval(C(0x34221a,.49f),F(x,0,.0763f),.0044f*s,.0046f*s,.0018f*s);
    Oval(C(0xfff7ea),F(x-.001f,.0015f,.078f),.0011f*s,.0011f*s,.0006f*s);
    Span(hair,F(.011f*side,.012f,.082f),F(.033f*side,.015f,.072f),.0023f*s,.0028f*s);
    Span(hair,F(.031f*side,.015f,.073f),F(.045f*side,.011f,.059f),.0027f*s,.0008f*s);
    Oval(skin,F(.006f*side,-.022f,.081f),.0056f*s,.004f*s,.005f*s);
    Oval(shadow,F(.005f*side,-.024f,.085f),.002f*s,.0013f*s,.0017f*s);
    Span(lip,F(0,-.039f,.080f),F(side*.016f,-.037f,.073f),.0025f*s,.0011f*s);
  }
  Span(skin,F(0,.012f,.078f),F(0,-.023f,.087f),.0045f*s,.008f*s,1.14f);
  Oval(lip,F(0,-.042f,.078f),.012f*s,.0027f*s,.0029f*s);
  Grid(hair,42,15,(a,t)=>{
   float b=Lerp(-.28f+.84f*Cos(a)+.08f*Sin(4*a)+.03f*Sin(11*a),1.571f,t);
   return F(.069f*Sin(a)*Cos(b),.097f*Sin(b)+.002f,.088f*Cos(a)*Cos(b)-.005f);
  },.115f);
  for(int j=0;j<13;j++){
   float x=(j-6)*.0077f;
   Oval(Tint(hair,.9f+.17f*Sin(j*2)),F(x,.057f-.018f*Abs(x)/.047f,.048f-.015f*Abs(x)/.047f),.009f*s,.028f*s,.016f*s,-28,24);
  }
  if(longHair){
    Oval(hair,F(0,-.012f,-.084f),.036f*s,.034f*s,.03f*s);
    for(int j=-3;j<=3;j++)Span(Tint(hair,1+j*.043f),F(0,0,-.082f),F(j*.009f,-.14f+.004f*Abs(j),-.118f),.017f*s,.008f*s);
  }
 }
 public Mesh Make(SkinnedMeshRenderer renderer,int id){
  var old=renderer.sharedMesh;var originals=old.colors;bool kid=renderer.transform.localScale.y<1.45f;
  bool photo=renderer.name.Contains("Photo"),longHair=renderer.name.Contains("Parent")||id%4==2;
  Color coat=originals[162];coat.a=.19f;
  var skin=C(new[]{0xd69d7c,0xe7b18b,0xb57d5b,0xe4ae8f}[id%4],.285f);
  var pants=C(id%3==0?0x354152:id%3==1?0x675642:0x293542);
  Color sole=C(0xddd4bf),ink=C(0x282827),leather=C(id%2==0?0x77442d:0x495a5a);
  float hip=kid?.458f:.506f;
  bone=0;
  Oval(pants,V(0,hip,0),.098f,.067f,.067f);
  Span(skin,V(0,.754f,0),V(0,.866f,0),.038f,.033f);
  Grid(coat,32,26,(a,t)=>{
   float w=.098f-.011f*Sin(t*PI)+.027f*Pow(t,2)-.075f*Pow(t,14);
   float d=.071f+.006f*Sin(t*PI)-.025f*Pow(t,9);
   float fold=1+.026f*Sin(7*a+2*t)+.022f*Sin(33*t+2*Cos(3*a));
   return V(w*Sin(a)*fold,Lerp(hip-.038f,.805f,t),d*Cos(a)*fold);
  },.07f);
  Span(Tint(coat,.7f),V(0,.774f,0),V(0,.821f,0),.063f,.044f);
  Span(Tint(coat,.61f),V(0,hip-.036f,.074f),V(0,.782f,.065f),.0026f,.002f);
  for(int j=0;j<5;j++)Oval(C(0xb8ad91),V(.004f,.535f+j*.05f,.076f),.0026f,.0031f,.002f);
  if(kid||id%3==0){
   Oval(leather,V(0,.661f,-.087f),.087f,.119f,.058f);
   Oval(Tint(leather,1.26f),V(0,.62f,-.132f),.069f,.05f,.024f);
   Span(ink,V(-.058f,.643f,-.153f),V(.058f,.643f,-.153f),.0025f,.0025f);
   for(int k=-1;k<=1;k+=2){
    Oval(leather,V(.069f*k,.725f,0),.013f,.083f,.09f);
    Span(leather,V(.068f*k,.72f,.072f),V(.088f*k,.567f,.045f),.012f,.008f,.6f);
   }
  }
  bone=1;Face(id,skin,kid,longHair);
  for(int i=0;i<2;i++){
   float sign=2*i-1,x=.053f*sign,arm=.119f*sign;
   bone=2+i*3;
   Span(pants,V(x,hip+.04f,0),V(x,hip*.51f,.009f),.061f,.044f,1.14f,true);
   bone++;
   Span(pants,V(x,hip*.59f,.005f),V(x,.044f,0),.047f,.034f,1.09f,true);
   Oval(sole,V(x,.019f,.023f),.044f,.016f,.085f);
   Oval(Tint(coat,.72f),V(x,.039f,.021f),.042f,.031f,.078f,7);
   for(int j=0;j<4;j++)Span(sole,V(x-.023f,.069f-j*.003f,.016f+j*.011f),V(x+.023f,.069f-j*.003f,.016f+j*.011f),.002f,.002f);
   bone++;
   var elbow=V(arm,.608f,0);var dir=Quaternion.Euler(photo?-78:-12,0,0)*Vector3.down;
   var wrist=elbow+dir*.132f;
   Oval(coat,V(arm,.751f,0),.043f,.047f,.049f);
   Span(coat,V(arm,.781f,0),elbow-Vector3.up*.029f,.045f,.034f,1.1f,true);
   Span(coat,elbow-dir*.034f,wrist,.038f,.025f,1.03f,true);
   Span(Tint(coat,.75f),wrist-dir*.026f,wrist+dir*.004f,.029f,.026f);
   Oval(skin,wrist+dir*.019f,.018f,.03f,.021f,photo?-78:-12);
   for(int k=0;k<4;k++){
    var o=V(0,0,(k-1.5f)*.009f);
    Span(skin,wrist+dir*.026f+o,wrist+dir*(.062f-.004f*Abs(k-1)) +o+V(-sign*.006f,0,0),.0056f,.004f);
   }
   Span(skin,wrist+dir*.014f,wrist+dir*.041f+V(-sign*.016f,0,.018f),.009f,.006f);
   if(photo&&i==1){
    var p=wrist+dir*.038f-V(arm,0,0);
    Oval(ink,p,.111f,.048f,.034f);Oval(ink,p+V(0,0,.033f),.037f,.037f,.037f);
    Oval(C(0x29404d,.75f),p+V(0,0,.065f),.028f,.028f,.005f);
   }
  }
  var m=new Mesh{name="Portrait visitor"};m.SetVertices(vs);m.SetTriangles(ids,0);m.SetUVs(0,uv);m.SetColors(colors);
  m.boneWeights=weights.ToArray();m.bindposes=old.bindposes;m.RecalculateNormals();m.RecalculateBounds();return m;
 }
}
}

#endif
