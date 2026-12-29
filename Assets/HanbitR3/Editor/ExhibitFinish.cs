using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using HanbitPlans;
public static class ExhibitFinish {
 const string D="Assets/HanbitR3/Exhibit/";
 static Texture2D Map(string n)=>AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TrexUnity/Textures/TRex_"+n+".png");
 // Curved edge midpoints share a position across split UV islands.
 // Bake tooth, tip and soft tissue masks by connected component (shared texture atlas).
 static void OralMasks(Mesh m){
    var points=m.vertices;var triangles=m.triangles;
    int[] parent=new int[points.Length];var masks=new Color32[points.Length];
    for(int i=0;i<parent.Length;i++)parent[i]=i;
    int Root(int i){while(i!=parent[i])i=parent[i]=parent[parent[i]];return i;}
    for(int i=0;i<triangles.Length;i+=3){
        int root=Root(triangles[i]);
        parent[Root(triangles[i+1])]=root;parent[Root(triangles[i+2])]=root;
    }
    var parts=new Dictionary<int,List<int>>();
    for(int i=0;i<points.Length;i++){
        int key=Root(i);
        if(!parts.TryGetValue(key,out var part))parts[key]=part=new List<int>();
        part.Add(i);
    }
    foreach(var part in parts.Values){
        var bounds=new Bounds(points[part[0]],Vector3.zero);
        foreach(int j in part)bounds.Encapsulate(points[j]);
        var c=bounds.center;
        if(c.x> -3.7f||c.y>2.48f||part.Count>1600)continue;
        bool tooth=part.Count<160&&c.x< -4.5f;
        bool upper=c.y>1.9f;
        foreach(int j in part){
            float h=Mathf.InverseLerp(bounds.min.y,bounds.max.y,points[j].y);
            masks[j]=new Color(tooth?1:0,upper?1-h:h,tooth?0:1,1);
        }
    }
    m.colors32=masks;
 }
 public static void RefreshOralMasks(){
    var m=AssetDatabase.LoadAssetAtPath<Mesh>(D+"Tyrannosaurus.asset");
    OralMasks(m);EditorUtility.SetDirty(m);AssetDatabase.SaveAssets();
 }
 static Mesh Refine(Mesh original,bool rex){
    var v=new List<Vector3>(original.vertices);var n=new List<Vector3>(original.normals);var uv=new List<Vector2>(original.uv);
    var triangles=original.triangles;var dest=new List<int>(triangles.Length*4);
    var normal=new Dictionary<Vector3,Vector3>();var edges=new Dictionary<(int,int),int>();
    for(int i=0;i<v.Count;i++){normal.TryGetValue(v[i],out var sum);normal[v[i]]=sum+n[i];}
    int Half(int a,int b){
       var key=(Mathf.Min(a,b),Mathf.Max(a,b));if(edges.TryGetValue(key,out int ix))return ix;
       ix=v.Count;edges.Add(key,ix);
       var m=(v[a]+v[b])*.5f;
       var na=normal[v[a]].normalized;var nb=normal[v[b]].normalized;
       float weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.38f,.91f,Vector3.Dot(na,nb)));
       var delta=(na*Vector3.Dot(v[a]-m,na)+nb*Vector3.Dot(v[b]-m,nb))*.25f;
       v.Add(m+Vector3.ClampMagnitude(delta,rex?.016f:.0027f)*weight);
       uv.Add((uv[a]+uv[b])*.5f);n.Add((n[a]+n[b]).normalized);return ix;
    }
    for(int j=0;j<triangles.Length;j+=3){
       int a=triangles[j],b=triangles[j+1],c=triangles[j+2];
       int ab=Half(a,b),bc=Half(b,c),ca=Half(c,a);
       dest.AddRange(new[]{a,ab,ca,ab,b,bc,ca,bc,c,ab,bc,ca});
    }
    var mesh=new Mesh{name=original.name};
    if(v.Count>=65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
    mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.SetUVs(2,v);mesh.SetUVs(3,n);mesh.SetTriangles(dest,0);mesh.RecalculateTangents();
    if(rex)OralMasks(mesh);
    AssetDatabase.CreateAsset(mesh,D+original.name+".asset");return mesh;
 }
 static void Fill(Transform parent,string name,Vector3 pos,float power,float range,Color color){
    var l=new GameObject(name).AddComponent<Light>();l.transform.SetParent(parent);l.transform.position=pos;
    l.type=LightType.Point;l.intensity=power;l.range=range;l.color=color;
 }
 static void SmoothGiant(Mesh m){
    var p=m.vertices;var tri=m.triangles;
    var index=new Dictionary<Vector3,int>();
    var links=new HashSet<int>[p.Length];var at=new int[p.Length];
    for(int j=0;j<p.Length;j++){
        if(!index.TryGetValue(p[j],out int key)){key=j;index.Add(p[j],key);links[j]=new HashSet<int>();}
        at[j]=key;
    }
    for(int j=0;j<tri.Length;j+=3)for(int k=0;k<3;k++){
        int a=at[tri[j+k]],b=at[tri[j+(k+1)%3]];
        links[a].Add(b);links[b].Add(a);
    }
    var next=new Vector3[p.Length];
    for(int pass=0;pass<5;pass++){
        foreach(int j in index.Values){
            Vector3 sum=Vector3.zero;
            foreach(int k in links[j])sum+=p[k]-p[j];
            next[j]=p[j]+Vector3.ClampMagnitude(sum/Mathf.Max(1,links[j].Count),.018f)*.48f;
        }
        for(int j=0;j<p.Length;j++)p[j]=next[at[j]];
    }
    m.vertices=p;m.SetUVs(2,new List<Vector3>(p));m.RecalculateNormals();
    var n=m.normals;var avg=new Vector3[p.Length];
    for(int j=0;j<p.Length;j++)avg[at[j]]+=n[j];
    for(int j=0;j<p.Length;j++)n[j]=avg[at[j]].normalized;
    m.normals=n;m.SetUVs(3,new List<Vector3>(n));m.RecalculateTangents();m.RecalculateBounds();
 }
 // Split only facial edges. Neighbouring triangles use the same midpoints at the boundary.
 static void MuzzleDetail(Mesh mesh,bool big){
    var p=new List<Vector3>(mesh.vertices);
    var n=new List<Vector3>(mesh.normals);
    var uv=new List<Vector2>(mesh.uv);
    var tr=new List<int>(mesh.triangles);
    for(int pass=0;pass<2;pass++){
        var dest=new List<int>(tr.Count);
        var edges=new Dictionary<(int,int),int>();
        int Mid(int a,int b){
            var v=(p[a]+p[b])*.5f;
            if((big?-v.x-16.61f:v.x-11.02f)<0||(p[a]-p[b]).sqrMagnitude<.000195f)return -1;
            var key=(Mathf.Min(a,b),Mathf.Max(a,b));
            if(edges.TryGetValue(key,out int j))return j;
            j=p.Count;edges[key]=j;
            p.Add(v);n.Add((n[a]+n[b]).normalized);uv.Add((uv[a]+uv[b])*.5f);
            return j;
        }
        void Tri(int a,int b,int c){dest.Add(a);dest.Add(b);dest.Add(c);}
        for(int j=0;j<tr.Count;j+=3){
            int a=tr[j],b=tr[j+1],c=tr[j+2],ab=Mid(a,b),bc=Mid(b,c),ca=Mid(c,a);
            if(ab<0&&bc<0&&ca<0){Tri(a,b,c);continue;}
            if(ab>=0&&bc>=0&&ca>=0){Tri(a,ab,ca);Tri(ab,b,bc);Tri(ca,bc,c);Tri(ab,bc,ca);continue;}
            int k=p.Count;p.Add((p[a]+p[b]+p[c])/3);n.Add((n[a]+n[b]+n[c]).normalized);uv.Add((uv[a]+uv[b]+uv[c])/3);
            void Fan(int x,int y,int mid){if(mid<0)Tri(x,y,k);else{Tri(x,mid,k);Tri(mid,y,k);}}
            Fan(a,b,ab);Fan(b,c,bc);Fan(c,a,ca);
        }
        tr=dest;
    }
    mesh.Clear();mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
    mesh.SetVertices(p);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.SetUVs(2,p);mesh.SetUVs(3,n);
    mesh.SetTriangles(tr,0);mesh.RecalculateTangents();mesh.RecalculateBounds();
 }
 public static void RefineExistingFaces(){
    foreach(string id in new[]{"diplodocus","argentinosaurus"}){
       var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(D+id+".asset");
       MuzzleDetail(mesh,id=="argentinosaurus");EditorUtility.SetDirty(mesh);
    }
    AssetDatabase.SaveAssets();
 }
 public static void BuildGiants(){
    var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/HanbitR3/HanbitR3.unity");
    var grain=AssetDatabase.LoadAssetAtPath<Material>(D+"Mottled hide.mat").GetTexture("_Hide");
    foreach(var mf in Object.FindObjectsOfType<MeshFilter>()){
        if(!mf.sharedMesh||!mf.transform.parent||mf.transform.parent.name!="03_Dinosaurs")continue;
        string id=mf.sharedMesh.name.ToLowerInvariant();
        bool big=id=="argentinosaurus";
        if(!big&&id!="diplodocus")continue;
        var r=mf.GetComponent<Renderer>();
        var src=r.sharedMaterial;
        var m=new Material(Shader.Find("Hanbit/Giants"));
        m.mainTexture=src.mainTexture;
        m.SetTexture("_BumpMap",src.GetTexture("_BumpMap"));
        m.SetTexture("_MOS",src.GetTexture("_OcclusionMap"));
        m.SetTexture("_Hide",grain);m.SetFloat("_Big",big?1:0);
        AssetDatabase.CreateAsset(m,D+id+".mat");
        r.sharedMaterial=m;mf.sharedMesh=Refine(mf.sharedMesh,false);SmoothGiant(mf.sharedMesh);MuzzleDetail(mf.sharedMesh,big);EditorUtility.SetDirty(mf.sharedMesh);
        PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        PrefabUtility.RecordPrefabInstancePropertyModifications(mf);
        var rig=new GameObject(id+" canopy").transform;
        float x=big?-16:11,y=big?11:6.6f,z=big?34:20,side=big?-1:1;
        Fill(rig,"Warm key",new Vector3(x+side*.9f,y+1.85f,z+side*2),2.7f,7,new Color(1,.9f,.76f));
        Fill(rig,"Cool rim",new Vector3(x-side*2.7f,y+1.7f,z-side*1.95f),3.9f,8,new Color(.68f,.84f,1));
        Fill(rig,"Canopy",new Vector3(x*.33f,y+1,z+side*2.1f),3.3f,13,new Color(.94f,.95f,1));
        Fill(rig,"Tail bounce",new Vector3(-x*.45f,y*.72f,z-side*2.3f),2,12,new Color(1,.82f,.65f));
    }
    AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
 }
 public static void Build(Transform root){
    if(root.Find("Skylight bounce"))throw new System.Exception("Already fitted");
    var rig=new GameObject("Skylight bounce").transform;rig.SetParent(root,true);
    int variant=0;var meshes=new Dictionary<Mesh,Mesh>();var mats=new Dictionary<Material,Material>();
    var hide=new Material(Shader.Find("Hanbit/Exhibit hide"));
    var grain=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/HanbitR3/Bone.png");
    foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true)){

       if(r.name=="Gallery Steel"){
          var mf=r.GetComponent<MeshFilter>();var beams=Object.Instantiate(mf.sharedMesh);
          var vs=beams.vertices;var ts=beams.triangles;var keep=new List<int>();
          for(int j=0;j<ts.Length;j+=3){
             var p=(vs[ts[j]]+vs[ts[j+1]]+vs[ts[j+2]])/3;
             if(p.y>7.2f)continue;
             keep.Add(ts[j]);keep.Add(ts[j+1]);keep.Add(ts[j+2]);
          }
          beams.SetTriangles(keep,0);AssetDatabase.CreateAsset(beams,D+"Wall brackets.asset");mf.sharedMesh=beams;
       }
       bool rex=r.name=="TyrannosaurusR2";
       if(!rex&&r.transform.parent!=root.Find("04_Visitors"))continue;
       if(!rex && (Mathf.Abs(r.bounds.center.x)>13.9f || r.bounds.center.z>11.8f))continue;
       var src=r.sharedMaterial;var f=r.GetComponent<MeshFilter>();
       if(!f||!src||!src.mainTexture)continue;
       if(!meshes.TryGetValue(f.sharedMesh,out var mesh)){mesh=Refine(f.sharedMesh,rex);meshes[f.sharedMesh]=mesh;}
       f.sharedMesh=mesh;
       if(rex){
          hide.mainTexture=src.mainTexture;
          foreach(string slot in new[]{"_BumpMap","_Hide"})hide.SetTexture(slot,src.GetTexture(slot));
          hide.SetTexture("_AO",Map("Occlusion"));hide.SetTexture("_Spec",Map("SpecGloss"));
          AssetDatabase.CreateAsset(hide,D+"Mottled hide.mat");r.sharedMaterial=hide;
       }else{
          if(!mats.TryGetValue(src,out var mat)){
             mat=new Material(Shader.Find("Hanbit/Visitor")){mainTexture=src.mainTexture};
             mat.SetTexture("_BumpMap",src.GetTexture("_BumpMap"));mat.SetTexture("_MOS",src.GetTexture("_OcclusionMap"));
             mat.SetTexture("_Weave",grain);
             AssetDatabase.CreateAsset(mat,D+src.name+".mat");mats[src]=mat;
          }

          if(r.transform.position.x>5 || r.transform.position.x< -5){
             var alt=new Material(mat);alt.SetColor("_Tint",new Color(.56f,.82f,.94f));
             AssetDatabase.CreateAsset(alt,D+"Cool "+(++variant)+".mat");r.sharedMaterial=alt;
          }else r.sharedMaterial=mat;
       }
    }
    foreach(var l in root.GetComponentsInChildren<Light>()){
        if(l.name=="Exhibit fill")l.intensity=1.06f;
        if(l.name=="Diffused gallery fill")l.intensity=.93f;
        if(l.name=="Specimen key")l.intensity=.84f;
    }
    var warm=new Color(1,.86f,.68f);
    foreach(int s in new[]{-1,1}){
       for(int j=-1;j<=1;j++)Fill(rig,"Roof wash",new Vector3(8.8f*s,7.18f,j*7.5f),1.29f,8.2f,warm);
       Fill(rig,"Visitor fill",new Vector3(s*3.17f,2.28f,-2.06f),.46f,4.46f,new Color(1,.89f,.79f));
       Fill(rig,"West and east cases",new Vector3(s*6.42f,2.1f,-1.1f),.57f,4.5f,warm);
    }
    Fill(rig,"Skylight rim",new Vector3(.4f,5.1f,2.4f),1.62f,8.5f,new Color(.74f,.87f,1));
    Fill(rig,"Belly fill",new Vector3(.2f,1.56f,-2.8f),.83f,6.85f,new Color(.91f,.94f,1));
    AssetDatabase.SaveAssets();
 }
}


