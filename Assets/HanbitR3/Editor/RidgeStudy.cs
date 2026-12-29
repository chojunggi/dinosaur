using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using HanbitPlans;
public static class RidgeStudy {
 const string D="Assets/HanbitR3/",F=D+"Ridge/";
 static Texture2D Tex(string name)=>AssetDatabase.LoadAssetAtPath<Texture2D>(D+name+".png");
 static Material Mineral(string name,int mode,Color tint){
   var m=new Material(Shader.Find("Hanbit/Ridge")){name=name,mainTexture=Tex(mode==0||mode==3?"Ridge/RedRock":"Bone")};
   m.SetTexture("_Grain",Tex("FossilPath/Rock"));m.SetFloat("_Mode",mode);m.SetColor("_Tint",tint);
   AssetDatabase.CreateAsset(m,F+name+".mat");return m;
 }
 static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
 static float Noise(Vector3 p)=>PerlinNoise(p.x+.52f*p.z,p.y+.37f*p.z)-.5f;
 // Reconnect the triangle soup before Loop subdivision so creases receive continuous normals.
 static void Subdivide(Mesh mesh){
    var verts=new List<Vector3>();var indices=new List<int>();var lookup=new Dictionary<Vector3Int,int>();
    var points=mesh.vertices;
    foreach(var i in mesh.triangles){
       var k=Vector3Int.RoundToInt(points[i]*5000);
       if(!lookup.TryGetValue(k,out int n)){lookup[k]=n=verts.Count;verts.Add(points[i]);}
       indices.Add(n);
    }
    var links=new HashSet<int>[verts.Count];for(int i=0;i<links.Length;i++)links[i]=new HashSet<int>();
    var edges=new Dictionary<(int,int),int>();var result=new List<int>();
    int Mid(int a,int b,int c){
       links[a].Add(b);links[b].Add(a);
       var k=(Min(a,b),Max(a,b));
       if(edges.TryGetValue(k,out int j)){verts[j]+=(verts[c]-(verts[a]+verts[b])*.5f)*.125f;return j;}
       edges[k]=j=verts.Count;verts.Add((verts[a]+verts[b])*.4375f+verts[c]*.125f);return j;
    }
    for(int j=0;j<indices.Count;j+=3){
       int a=indices[j],b=indices[j+1],c=indices[j+2];
       if(a==b||a==c||b==c)continue;
       int ab=Mid(a,b,c),bc=Mid(b,c,a),ca=Mid(c,a,b);
       result.AddRange(new[]{a,ab,ca,ab,b,bc,ca,bc,c,ab,bc,ca});
    }
    var original=verts.ToArray();
    for(int j=0;j<links.Length;j++)foreach(int k in links[j])verts[j]+=(original[k]-original[j])*(.375f/links[j].Count);
    mesh.Clear();mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.SetVertices(verts);mesh.SetTriangles(result,0);
    var uv=new List<Vector2>();foreach(var p in verts)uv.Add(new Vector2(p.x+p.z*.33f,p.y+p.z*.58f));mesh.SetUVs(0,uv);
 }
 static void Jaw(Transform parent,Material bone,Material enamel){
    var jaw=new Batch();var tooth=new Batch();
    foreach(int side in new[]{-1,1}){
       Vector3 Center(float u)=>V(side*(2.53f+1.42f*Sin(u*1.89f)),.41f+.84f*u+2.76f*Pow(u,4),-25.61f+2.24f*u);
       for(int k=0;k<=56;k++){
          float u=k/56f;var c=Center(u);
          var q=Quaternion.FromToRotation(Vector3.up,(Center(u+.002f)-Center(u-.002f)).normalized);
          for(int j=0;j<=28;j++){
             float a=j*PI/14;
             float radius=(.385f+.105f*Cos(u*6)+.08f*Sin(a*3+u*5))*(1-.43f*SmoothStep(0,1,InverseLerp(.57f,1,u)))*(1+.08f*Sin(13*u+5*a))*Sqrt(Clamp01(u*16));
             var p=c+q*V(Cos(a)*radius,0,Sin(a)*radius);
             p.y=Max(.07f,p.y);jaw.Point(p,j/28f,u,Color.white);int n=jaw.v.Count-1;
             if(j>0&&k>0)jaw.Quad(n-30,n-1,n,n-29);
          }
       }
       for(int j=0;j<5;j++){
          var p=Center(.13f+.082f*j);
          for(int k=0;k<=16;k++){
             float u=k/16f;float radius=.18f*Pow(1-u,.65f);
             for(int l=0;l<=20;l++){
                float a=l*PI*.1f;
                tooth.Point(p+V(radius*Cos(a)-side*.10f*u*u,.22f+u*(.65f+.04f*j),radius*Sin(a)-.11f),l/20f,u,Color.white);
                int n=tooth.v.Count-1;if(k>0&&l>0)tooth.Quad(n-22,n-1,n,n-21);
             }
          }
       }
    }
    jaw.Bake(parent,"Mandible",bone);tooth.Bake(parent,"Lower teeth",enamel);
 }
 static void Shape(MeshRenderer r,bool skull){
   var filter=r.GetComponent<MeshFilter>();var m=Object.Instantiate(filter.sharedMesh);
   if(skull)Subdivide(m);
   var v=m.vertices;
   for(int j=0;j<v.Length;j++){
     var p=r.transform.TransformPoint(v[j]);float x=Abs(p.x),y=p.y;
     if(skull){
       float top=SmoothStep(0,1,InverseLerp(4.7f,6.9f,y));
       float nose=Exp(-x*x*.93f);
       if(y>5.22f&&x<1.6f)p.y+=.33f*nose*Exp(-Pow((y-5.62f)/.56f,2));
       float brow=Exp(-Pow((x-2.38f)/.82f,2));
       p.x*=1+top*(.085f-.54f*nose);
       p.y+=top*(.37f*brow+.22f*nose)-.22f*top*top*Exp(-Pow((x-2.4f)/.49f,2))-.17f*Exp(-Pow((y-4.6f)/.65f,2))*x*.12f;
       p.z-=top*(.35f*brow+.56f*nose)+.035f*Noise(p*4)+.09f*Noise(p*1.7f);
       if(r.name.Contains("Fossil"))p.z-=.17f*Exp(-Pow((y-5.12f)/.35f,2));
     }else{
       p.y+=.08f*Noise(p*1.2f);
       p.z+=.15f*Noise(p*1.9f)+.08f*Sin(p.y*11+p.x*.17f);
     }
     v[j]=r.transform.InverseTransformPoint(p);
   }
   m.vertices=v;m.RecalculateBounds();m.RecalculateNormals();m.RecalculateTangents();
   AssetDatabase.CreateAsset(m,F+r.name+".asset");filter.sharedMesh=m;
 }
 static void Trim(MeshRenderer r){
   var filter=r.GetComponent<MeshFilter>();var m=Object.Instantiate(filter.sharedMesh);

   var v=m.vertices;var tri=m.triangles;var keep=new List<int>();
   for(int j=0;j<tri.Length;j+=3){
     var p=(v[tri[j]]+v[tri[j+1]]+v[tri[j+2]])/3;
     if(r.name=="Gate Bracken"?p.y>2.4f:Abs(p.x)>6&&p.y>1.4f)continue;
     keep.Add(tri[j]);keep.Add(tri[j+1]);keep.Add(tri[j+2]);
   }
   m.SetTriangles(keep,0);AssetDatabase.CreateAsset(m,F+r.name+".asset");filter.sharedMesh=m;
 }
 class Batch {
   public List<Vector3> v=new List<Vector3>();public List<Vector2> uv=new List<Vector2>();public List<Color> col=new List<Color>();public List<int> t=new List<int>();
   public void Point(Vector3 p,float u,float y,Color c){v.Add(p);uv.Add(new Vector2(u,y));col.Add(c);}
   public void Quad(int a,int b,int c,int d){t.AddRange(new[]{a,b,c,c,d,a});}
   public void Tube(Vector3 a,Vector3 b,float start,float end){
     int k=v.Count;var rot=Quaternion.FromToRotation(Vector3.up,b-a);
     for(int j=0;j<=10;j++){
       var dir=rot*V(Cos(j*PI/5),0,Sin(j*PI/5));
       Point(a+dir*start,j*.1f,0,Color.white);Point(b+dir*end,j*.1f,1,Color.white);
       if(j>0){int i=k+2*j;Quad(i-2,i-1,i+1,i);}
     }
   }
   public void Bake(Transform parent,string name,Material mat){
     var m=new Mesh{name=name};m.SetVertices(v);m.SetUVs(0,uv);m.SetColors(col);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateTangents();
     AssetDatabase.CreateAsset(m,F+name+".asset");
     var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(parent,true);
     g.GetComponent<MeshFilter>().sharedMesh=m;g.GetComponent<MeshRenderer>().sharedMaterial=mat;
   }
 }
 public static void Build(Transform root){
   var port=root.Find("Portico");
   if(port.Find("Pines"))throw new System.Exception("Already fitted");
   var bone=Mineral("Calcium",1,new Color(.87f,.76f,.65f));
   var teeth=Mineral("Dentine",2,new Color(.88f,.76f,.63f));
   var stone=Mineral("Mesa",0,new Color(1.03f,.98f,.92f));
   var bark=Mineral("Cedar",3,new Color(.43f,.28f,.19f));
   foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
     if(r.name=="Gate Enamel"||r.name=="Gate Grout")r.enabled=false;
     if(r.name.StartsWith("D01_Skull")){
        Shape(r,true);
        if(!r.name.Contains("Graphite"))r.sharedMaterial=r.name.Contains("Ivory")?teeth:bone;
     }
     if(r.name=="Gate Bracken"||r.name=="Gate Walnut")Trim(r);
     if(r.name=="Gate Sandstone"||r.name=="D01_Court_M010"||r.name.StartsWith("Cave rock ")&&r.bounds.center.z< -22){
        r.sharedMaterial=stone;if(r.name=="Gate Sandstone")Shape(r,false);
     }
   }
   Jaw(port,bone,teeth);
   var ledges=new Batch();
   foreach(int side in new[]{-1,1}){
     for(int row=0;row<10;row++){
       float start=4.15f+row*.019f;
       for(int j=0;j<=80;j++){
         float x=start+j*.122f;
         float h=.6f*row+.13f*Sin(.79f*x+row*.55f)+.08f*Sin(2*x+.13f*row);
         float z=-24.23f+row*.105f+.22f*Sin(1.65f*x+row*.44f)+.1f*Sin(5*x+row)+Max(0,5-x)*1.38f;
         float fall=Clamp01((x-4.5f)*.067f);
         for(int k=0;k<=8;k++){
            float a=k*PI/8;
            var p=V(side*x,(h+.3f-.48f*Cos(a))*(1-fall),z-.4f*Sin(a)+.11f*Sin(11*x+k*.35f));
            ledges.Point(p,x,p.y,Color.white);
            int i=ledges.v.Count-1;
            if(j>0&&k>0){
               if(side>0)ledges.Quad(i-10,i-9,i,i-1);else ledges.Quad(i-10,i-1,i,i-9);
            }
         }
       }
     }
   }
   ledges.Bake(port,"Bedding planes",stone);
   var socket=Mineral("Patina",1,new Color(.13f,.068f,.026f));
   foreach(int s in new[]{-1,1}){

      var cup=new Batch();
      for(int y=0;y<=24;y++)for(int x=0;x<=24;x++){
         float u=x/12f-1,v=y/12f-1;
         float z=-22.08f+.38f*(1-Min(1,u*u+v*v))+.033f*Sin(7*v+5*u);
         cup.Point(V(s*2.34f+u*.96f*Sqrt(1-v*v*.5f),5.99f+v*.95f*Sqrt(1-u*u*.5f),z),u,v,Color.white);
         int i=cup.v.Count-1;if(x*y>0)cup.Quad(i-26,i-1,i,i-25);
      }
      cup.Bake(port,"Orbit"+s,socket);
   }
   var paving=Mineral("Plaza stone",4,new Color(.77f,.76f,.74f));
   root.Find("01_Cave/D01_Court_M020").GetComponent<Renderer>().sharedMaterial=paving;

   var pine=new Material(Shader.Find("Hanbit/Pine")){mainTexture=Tex("Ridge/Pine")};AssetDatabase.CreateAsset(pine,F+"Sprays.mat");
   var wood=new Batch();var foliage=new Batch();var rng=new System.Random(189);
   float R()=>(float)rng.NextDouble();
   void Spray(Vector3 pos,float width,float yaw,float tilt){
     var q=Quaternion.Euler(-16+R()*38,yaw,tilt);
     var c=Color.Lerp(new Color(.62f,.69f,.48f),new Color(1.16f,1.06f,.83f),R());
     for(int l=0;l<=3;l++)for(int j=0;j<=4;j++){
        float u=j*.25f,y=l/3f;
        foliage.Point(pos+q*V(u-.5f,y,.34f*(u-.5f)*(u-.5f)-.13f*y*y)*width,u,y,c*(.65f+.35f*y));
        int i=foliage.v.Count-1;if(l>0&&j>0)foliage.Quad(i-6,i-1,i,i-5);
     }
   }
   foreach(int s in new[]{-1,1})for(int j=0;j<9;j++){
     var foot=j==0?V(s*6.92f,0,-27.18f):V(s*(4.4f+R()*9),0,-18-R()*3);
     float h=j==0?6.27f:5.85f+R()*1.86f;
     var last=foot;
     for(int k=1;k<=10;k++){
       float u=.1f*k;
       Vector3 tip=foot+V(s*(.23f*Sin(6*u)-.39f*u),u*h,.2f*Sin(u*4));
       wood.Tube(last,tip,.22f*(1.13f-u),.22f*(1.03f-u));last=tip;
       if(k<5)continue;
       for(int l=0;l<3;l++){
          float a=(k*2.4f+l*2.094f);
          var dir=V(Cos(a),.27f,Sin(a));var end=tip+dir*(1.05f+R()*1.02f);
          var elbow=Vector3.Lerp(tip,end,.52f)+Vector3.down*.13f;
          wood.Tube(tip,elbow,.08f,.055f);wood.Tube(elbow,end,.055f,.023f);
          for(int n=0;n<3;n++)Spray(end-Vector3.up*.07f,1.03f+R()*.84f,47*n+R()*23,-dir.x*27+R()*22);
       }
     }
   }
   for(int s=-1;s<=1;s+=2){
     var p=V(5.95f*s,0,-31);
     wood.Tube(p,p+Vector3.up*6,.27f,.13f);
     for(int j=0;j<14;j++){
       var end=p+V(-s*(1.7f+R()*2.8f),5+R()*2,R()*3-1.5f);
       wood.Tube(p+Vector3.up*4.8f,end,.088f,.034f);
       Spray(end,2.66f,22*j,37*s);
     }
   }
   wood.Bake(port,"Pine bark",bark);foliage.Bake(port,"Pines",pine);
   foreach(var l in port.GetComponentsInChildren<Light>()){
       var p=l.transform.position;if(p.z< -27)l.intensity*=.62f;
       if(p.z> -24&&p.z< -19)l.color=new Color(1,.62f,.28f);
   }
   foreach(var l in root.GetComponentsInChildren<Light>())if(l.name=="Reflected light"&&l.transform.position.z< -26)l.intensity*=.43f;
   var halo=new GameObject("Honey light").AddComponent<Light>();halo.transform.SetParent(port);
   halo.type=LightType.Point;halo.color=new Color(1,.54f,.21f);halo.range=4.25f;halo.intensity=2.1f;halo.transform.position=V(0,2.54f,-22.42f);
   var sun=new GameObject("Courtyard sun").AddComponent<Light>();sun.transform.SetParent(port);
   sun.type=LightType.Spot;sun.transform.position=V(-9,15,-34);
   sun.transform.LookAt(V(0,1,-25));sun.range=42;sun.spotAngle=76;sun.innerSpotAngle=55;
   sun.color=new Color(1,.83f,.63f);sun.intensity=3.68f;sun.shadows=LightShadows.Soft;
   sun.shadowBias=.018f;sun.shadowNormalBias=.2f;sun.shadowStrength=.81f;sun.shadowCustomResolution=2048;
 }
}

