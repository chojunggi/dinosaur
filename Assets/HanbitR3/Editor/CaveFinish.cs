using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Collections.Generic;
using HanbitPlans;
public static class CaveFinish {
 const string D="Assets/HanbitR3/FossilPath/";
 static Material Mat(string n,string shader,Color c,string tex=null){
    var m=new Material(Shader.Find(shader));if(m.HasProperty("_Color"))m.color=c;
    if(n.StartsWith("Sedge")){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*.27f);}
    if(tex!=null)m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(D+tex+".png");
    if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",.12f);
    AssetDatabase.CreateAsset(m,D+n+".mat");return m;
 }
 static Transform Bake(Transform parent,string name,List<Vector3> v,List<int> t,Material mat,List<Vector2> uv=null){
    var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetTriangles(t,0);
    if(uv!=null)mesh.SetUVs(0,uv);
    mesh.RecalculateNormals();AssetDatabase.CreateAsset(mesh,D+name+".asset");
    var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
    g.transform.SetParent(parent,false);g.GetComponent<MeshFilter>().sharedMesh=mesh;
    g.GetComponent<MeshRenderer>().sharedMaterial=mat;return g.transform;
 }
 static void Bed(Transform path,int k){
    var v=new List<Vector3>();var tri=new List<int>();
    var rng=new System.Random(134+k);
    float R()=> (float)rng.NextDouble();
    for(int s=-1;s<=1;s+=2)for(int a=0;a<24;a++){
       float z=-21.9f+a*.39f+R()*.26f;
       float slope=Mathf.Abs(FirstEncounter.CaveX(z+.15f)-FirstEncounter.CaveX(z-.15f))/.3f;
       float width=Mathf.Lerp(2.02f+Mathf.Min(.75f,slope*.61f),1.2f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(-14.7f,-12,z)));
       var root=new Vector3(FirstEncounter.CaveX(z)+s*(width-.12f-R()*.22f),.09f,z);
       for(int j=0;j<13;j++){
          var dir=Quaternion.Euler(0,R()*360,0)*Vector3.forward;
          var side=Vector3.Cross(dir,Vector3.up)*(.008f+R()*.017f);
          float h=.18f+R()*.55f, span=.08f+R()*.32f;
          for(int l=0;l<=5;l++){
             float f=l*.2f;
             var p=root+dir*(span*f*f)+Vector3.up*(h*f*(1.65f-f));
             var d=side*(1-f*f);
             int i=v.Count;v.Add(p-d);v.Add(p+d);
             if(l>0)tri.AddRange(new[]{i-2,i,i+1,i+1,i-1,i-2,i+1,i,i-2,i-2,i-1,i+1});
          }
       }
    }

    // Curved compound fronds along the bedding edge.
    for(int a=0;a<32;a++){
       int s=a%2==0?1:-1;
       float z=-21.8f+(a/2)*.56f;
       var basePoint=a<26?v[(a/2*2+(a%2)*24)*13*12]:new Vector3(s*(3.45f+R()*1.6f),.22f,-26-R()*2);
       float size=a<26?.53f:1.35f;
       for(int j=0;j<5;j++){
          var fwd=Quaternion.Euler(0,72*j+R()*46,0)*Vector3.forward;
          var side=Vector3.Cross(fwd,Vector3.up);
          float h=size*(.65f+R()*.48f);
          Vector3 Stem(float u)=>basePoint+h*(fwd*u*.66f+Vector3.up*u*(2.4f-1.65f*u));
          for(int l=0;l<14;l++){
             float u=l/14f;
             var p=Stem(u);var q=Stem(u+1/14f);
             void Quad(Vector3 A,Vector3 B,Vector3 C,Vector3 E){
                int i=v.Count;v.AddRange(new[]{A,B,C,E});
                tri.AddRange(new[]{i,i+1,i+2,i,i+2,i+3,i+2,i+1,i,i+3,i+2,i});
             }
             Quad(p,q,q+side*.006f,p+side*.006f);
             if(l<3)continue;
             for(int b=-1;b<=1;b+=2){
                var tip=p+h*(side*b*.19f+fwd*.09f-Vector3.up*.04f)*Mathf.Sin(u*3);
                var mid=(p+tip)*.5f+Vector3.up*.017f;
                Quad(p,mid+(q-p)*.42f,tip,mid-(q-p)*.42f);
             }
          }
       }
    }
    string n="Sedge"+k;
    Bake(path,n,v,tri,Mat(n,"Standard",k==0?new Color(.23f,.37f,.105f):new Color(.43f,.51f,.16f)));
 }
 public static void Build(){
    var scene=EditorSceneManager.OpenScene("Assets/HanbitR3/HanbitR3.unity");
    var root=GameObject.Find("Hanbit Museum R3").transform;
    var path=root.Find("01_FossilPath");
    if(path.Find("Theropod bed"))throw new System.Exception("Already baked");
    var rock=Mat("Karst","Hanbit/Strata",Color.white,"Rock");
    foreach(var r in root.GetComponentsInChildren<MeshRenderer>())
       if(r.name.StartsWith("Cave rock ")||r.name=="D01_Court_M010"||r.name=="Entry M01"||r.name=="Cave_M010"||(r.name.StartsWith("Border rock ")&&r.bounds.center.z< -12)||r.name=="Stratified passage"||r.name=="D02_Vault_M010"||r.name=="Stone jamb"||r.name=="Lintel")r.sharedMaterial=rock;
    var fish=path.Find("FossilFish");
    fish.gameObject.SetActive(false);
    PrefabUtility.RecordPrefabInstancePropertyModifications(fish.gameObject);
    var tex=new Texture2D(2,2);tex.LoadImage(System.IO.File.ReadAllBytes(D+"Theropod.png"));
    var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
    const int N=180,M=120;
    for(int y=0;y<=M;y++)for(int x=0;x<=N;x++){
       float u=x/(float)N,b=y/(float)M;
       float a=2*u-1,c=2*b-1;
       float edge=Mathf.Max(Mathf.Abs(a),Mathf.Abs(c));
       float noise=Mathf.PerlinNoise(u*9,b*7);
       float scale=1+Mathf.Pow(edge,5)*(.12f*(noise-.5f)-.12f*a*a*c*c);
       float depth=.038f*noise+.018f*tex.GetPixelBilinear(u,b).grayscale+.06f*Mathf.Pow(edge,8);
       int i=v.Count;
       v.Add(new Vector3(a*.89f*scale,c*.89f*scale*tex.height/tex.width,depth));
       uv.Add(new Vector2(u,b));
       if(x*y>0)t.AddRange(new[]{i-N-2,i-1,i,i,i-N-1,i-N-2});
    }
    var slab=Bake(path,"Theropod bed",v,t,Mat("Skeleton","Standard",Color.white,"Theropod"),uv);
    slab.SetPositionAndRotation(fish.position,fish.rotation);

    var rim=new List<Vector3>();var sides=new List<int>();
    void Edge(int i,int j){
       int n=rim.Count;
       foreach(int q in new[]{i,j}){
          rim.Add(v[q]);rim.Add(v[q]*1.09f+Vector3.forward*.24f);rim.Add(v[q]*1.22f+Vector3.forward*1.32f);
       }
       for(int k=n;k<n+2;k++)sides.AddRange(new[]{k,k+1,k+3,k+3,k+1,k+4,k+3,k+1,k,k+4,k+1,k+3});
    }
    for(int i=0;i<N;i++){Edge(i,i+1);Edge(v.Count-1-i,v.Count-2-i);}
    for(int i=0;i<M;i++){int q=i*(N+1);Edge(q,q+N+1);Edge(q+N,q+2*N+1);}
    Bake(slab,"Outcrop",rim,sides,rock);
    foreach(Transform child in path)if(child.name.StartsWith("Ferns "))child.gameObject.SetActive(false);
    Bed(path,0);Bed(path,1);
    AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
    var cam=new GameObject().AddComponent<Camera>();cam.nearClipPlane=.03f;
    cam.targetTexture=new RenderTexture(960,540,24);
    void Shot(string n,Vector3 pos,Vector3 target){
       cam.transform.position=pos;cam.transform.LookAt(target);cam.Render();
       RenderTexture.active=cam.targetTexture;var img=new Texture2D(960,540);
       img.ReadPixels(new Rect(0,0,960,540),0,0);img.Apply();
       System.IO.File.WriteAllBytes("Captures/"+n+".png",img.EncodeToPNG());
    }
    Shot("Stone",new Vector3(2.48f,1.12f,-19.22f),fish.position);
    Shot("Gate",new Vector3(0,1.1f,-33),new Vector3(0,2,-23));
 }
}



