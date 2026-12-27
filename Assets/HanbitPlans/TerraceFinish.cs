#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace HanbitPlans {
public sealed class TerraceFinish {
    public Transform transform;
    public Texture2D rock,rockN,tile,tileN,leaf,leafN,wood,woodN;
    const int N=512;
    static float Noise(float x,float y,int f){
        float a=x*f+13.21f,b=y*f+49.42f;
        x=SmoothStep(0,1,x);y=SmoothStep(0,1,y);
        return Lerp(Lerp(PerlinNoise(a,b),PerlinNoise(a-f,b),x),Lerp(PerlinNoise(a,b-f),PerlinNoise(a-f,b-f),x),y);
    }
    // Build seamless albedo and tangent normal maps once in the editor.
#if UNITY_EDITOR
    public void Bake(){
        for(int k=0;k<4;k++){
            var al=new Color32[N*N];var nm=new Color32[N*N];var heights=new float[N*N];
            var rng=new System.Random(74);
            for(int i=0;i<al.Length;i++){
                float u=(i%N)/(float)N,v=(i/N)/(float)N;
                float a=Noise(u,v,4),b=Noise(u,v,13),c=Noise(u,v,44),d=Noise(u,v,143);
                float grit=(float)rng.NextDouble()-.5f;
                float stone=.47f*a+.26f*b+.17f*c+.10f*d;
                Color col;float h;
                if(k==0){
                    float y=v+.105f*a+.022f*b+.006f*c;
                    float seam=Pow(.5f+.5f*Cos(2*PI*(y*9+u*2)),12);
                    float pore=Max(0,.35f-d)*1.3f;
                    h=stone*5+.23f*c+.17f*d-.26f*seam-pore+.075f*grit;
                    col=Color.Lerp(new Color(.165f,.138f,.12f),new Color(.72f,.64f,.52f),Clamp01((stone-.24f)*1.93f-.14f*seam-pore+grit*.14f));
                }else if(k==1){
                    float x=u*3,z=v*4;
                    float joint=Min(Abs(x-Round(x))/3,Abs(z-Round(z))/4);
                    float bevel=SmoothStep(0,1,Clamp01(joint*390));
                    float shift=Repeat(Sin(Floor(x)*17+Floor(z)*32)*981,1)-.5f;
                    float vein=Pow(Clamp01(1-Abs(.53f-stone)*24),3);
                    float f=.59f+.22f*(stone-.5f)+shift*.067f-.037f*vein+.045f*(d-.5f)+grit*.032f;
                    col=new Color(f,f*.957f,f*.87f)*Lerp(.45f,1,bevel);
                    h=.085f*bevel+.018f*c+.008f*d-.009f*vein;
                }else if(k==2){
                    float x=Abs(u-.5f);
                    float vein=Pow(.5f+.5f*Cos((v-x*.44f-.08f*x*x+.009f*b)*PI*36),11);
                    float rib=Exp(-x*95);
                    col=Color.Lerp(new Color(.13f,.29f,.115f),new Color(.56f,.74f,.28f),Clamp01(v*.37f+.29f*b+.13f*c+.12f*vein+.55f*rib+grit*.07f));
                    h=rib*.45f+.09f*vein+.07f*d;
                }else{
                    float line=Sin(PI*2*(u*55+3*a+b+.19f*c));
                    float f=.5f+.17f*(a-.5f)+.09f*(c-.5f)+line*.037f+grit*.035f;
                    col=new Color(f,f*.63f,f*.37f);h=.033f*line+.055f*c;
                }
                col.a=1;al[i]=col;heights[i]=h;
            }
            for(int i=0;i<al.Length;i++){
                int row=i/N*N;
                var n=new Vector3(heights[row+(i+N-1)%N]-heights[row+(i+1)%N],heights[(i+al.Length-N)%al.Length]-heights[(i+N)%al.Length],1).normalized;
                nm[i]=new Color(.5f+.5f*n.x,.5f+.5f*n.y,.5f+.5f*n.z,1);
            }
            string name=new[]{"Gneiss","Limestone","Leaf","Oak"}[k];
            var rgb=Map(al,name,false);var norm=Map(nm,name+"Normal",true);
            if(k==0){rock=rgb;rockN=norm;}if(k==1){tile=rgb;tileN=norm;}
            if(k==2){leaf=rgb;leafN=norm;}if(k==3){wood=rgb;woodN=norm;}
        }
    }
    static Texture2D Map(Color32[] px,string n,bool normal){
        string path="Assets/HanbitPlans/Exhibition/"+n+".png";
        var t=new Texture2D(N,N,TextureFormat.RGBA32,false);t.SetPixels32(px);t.Apply();
        System.IO.File.WriteAllBytes(path,t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);
        UnityEditor.AssetDatabase.ImportAsset(path,UnityEditor.ImportAssetOptions.ForceSynchronousImport);
        var imp=(UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
        imp.textureType=normal?UnityEditor.TextureImporterType.NormalMap:UnityEditor.TextureImporterType.Default;
        imp.sRGBTexture=!normal;imp.anisoLevel=8;imp.mipmapEnabled=true;imp.SaveAndReimport();
        return UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
#endif
    readonly List<Material> owned=new List<Material>();
    readonly List<Mesh> foliage=new List<Mesh>();
    Material Surface(Texture2D tex,Texture2D normal,float gloss,Color tint){
        var m=new Material(Shader.Find("Standard")){mainTexture=tex,color=tint,name="Hanbit "+tex.name};
        m.SetTexture("_BumpMap",normal);m.EnableKeyword("_NORMALMAP");m.SetFloat("_Glossiness",gloss);
        owned.Add(m);return m;
    }
    static void Project(Mesh mesh,float scale,bool stone){
        var v=mesh.vertices;var normals=mesh.normals;var uv=new Vector2[v.Length];
        var sums=new Dictionary<Vector3,Vector3>();
        if(stone)for(int i=0;i<v.Length;i++){Vector3 n;sums.TryGetValue(v[i],out n);sums[v[i]]=n+normals[i];}
        for(int i=0;i<v.Length;i++){
            var p=v[i];var n=normals[i];
            var t=Abs(n.y)>.68f?new Vector2(p.x,p.z):Abs(n.x)>Abs(n.z)?new Vector2(p.z,p.y):new Vector2(p.x,p.y);
            uv[i]=t/scale;
            if(stone&&p.z< -11.9f){
                var soft=sums[p].normalized;
                normals[i]=Vector3.Lerp(n,soft,.64f).normalized;
                if(p.y<2.51f)v[i]+=soft*(.19f*(PerlinNoise(p.z*3+p.x,p.y*4)-.5f));
            }
        }
        mesh.vertices=v;mesh.normals=normals;mesh.uv=uv;mesh.RecalculateTangents();mesh.RecalculateBounds();
    }
    readonly List<Vector3> verts=new List<Vector3>();
    readonly List<Vector2> uv0=new List<Vector2>();
    readonly List<int> ids=new List<int>();
    readonly System.Random seed=new System.Random(574);
    float Rand(float a,float b)=>Lerp(a,b,(float)seed.NextDouble());
    static Vector3 Ray(float a)=>new Vector3(Cos(a),0,Sin(a));
    void Blade(Vector3 p,Vector3 d,float lift,float bow,float width,int steps){
        var side=Vector3.Cross(d,Vector3.up).normalized;
        int start=verts.Count,tri=ids.Count;
        for(int j=0;j<=steps;j++){
            float t=j/(float)steps;
            float w=width*(.016f+Pow(Sin(PI*t)*.999f+.0001f,.78f)*(1.18f-.42f*t));
            var mid=p+d*t+Vector3.up*(lift*t+bow*Sin(PI*t));
            for(int c=-1;c<=1;c++){
                int i=verts.Count;
                verts.Add(mid+side*(w*c)+Vector3.up*(w*(c*.19f*Sin(t*6+p.x)-Abs(c)*.28f)));
                uv0.Add(new Vector2((c+1)*.5f,t));
                if(c==-1||j==0)continue;
                ids.Add(i-4);ids.Add(i);ids.Add(i-3);ids.Add(i-4);ids.Add(i-1);ids.Add(i);
            }
        }
        int end=verts.Count, last=ids.Count;
        for(int j=start;j<end;j++){verts.Add(verts[j]);uv0.Add(uv0[j]);}
        for(int j=last-1;j>=tri;j--)ids.Add(ids[j]+end-start);
    }
    void Garden(float z,float w,float depth,float y,int count,Material m){
        verts.Clear();uv0.Clear();ids.Clear();
        for(int j=0;j<count;j++){
            float a=2*PI*(j+Rand(-.24f,.24f))/count;
            float height=Rand(.42f,.89f)*(Abs(Cos(a))<.31f?.33f:1);
            var root=new Vector3((w-Rand(.72f,1.1f))*Cos(a),y,(depth-Rand(.58f,.84f))*Sin(a)+z);
            for(int i=0;i<10;i++){
                var axis=Ray(i*2.4f+a);float len=Rand(.64f,1.13f)*height;
                Blade(root,axis*len*(.21f+.067f*i),len*(1-.091f*i),len*.26f,len*Rand(.054f,.138f),8);
            }
            for(int i=0;i<3;i++){
                var axis=Ray(i*2.09f+a+.85f);var side=Vector3.Cross(axis,Vector3.up);
                float l=height*Rand(.85f,1.24f);var basePt=root+axis*.14f;
                Blade(basePt,axis*l*.6f,l*.82f,l*.21f,l*.014f,9);
                for(int k=2;k<11;k++){
                    float t=k/11f;var origin=basePt+axis*(l*t*.6f)+Vector3.up*l*(.82f*t+.21f*Sin(PI*t));
                    foreach(int sign in new[]{-1,1})Blade(origin,(axis*.47f+side*sign)*l*(1-t*.82f)*.24f,l*.058f,l*.024f,l*.024f,3);
                }
            }
        }
        var mesh=new Mesh{name="Fern and broadleaf",indexFormat=IndexFormat.UInt32};
        mesh.SetVertices(verts);mesh.SetUVs(0,uv0);mesh.SetTriangles(ids,0);mesh.RecalculateNormals();mesh.RecalculateTangents();
        foliage.Add(mesh);
        var g=new GameObject("Understorey");g.transform.SetParent(transform,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=m;r.shadowCastingMode=ShadowCastingMode.TwoSided;
    }
    public void Generate(){
        var foliageMat=Surface(leaf,leafN,.26f,new Color(.74f,.92f,.72f));
        var wall=Surface(rock,rockN,.12f,Color.white);
        var floor=Surface(tile,tileN,.41f,Color.white);
        var oak=Surface(wood,woodN,.26f,Color.white);
        var rocks=Surface(rock,rockN,.14f,new Color(.7f,.76f,.69f));
        foreach(var f in transform.GetComponentsInChildren<MeshFilter>()){
            if(f.transform.parent!=transform)continue;
            var r=f.GetComponent<MeshRenderer>();if(!r)continue;
            var mesh=f.sharedMesh;
            switch(mesh.name){
                case "986D50":Project(mesh,1.55f,true);r.sharedMaterial=wall;break;
                case "DCCFB5":Project(mesh,3.6f,false);r.sharedMaterial=floor;break;
                case "AF7449":case "905431":Project(mesh,2.3f,false);r.sharedMaterial=oak;break;
                case "827363":case "503C2E":Project(mesh,.86f,false);r.sharedMaterial=rocks;break;
                case "163F30":case "255D3A":case "437C40":case "6A9848":case "93B956":r.enabled=false;break;
                case "E4F4FF":case "9DDADA":case "EEE5D4":case "FFCE83":r.shadowCastingMode=ShadowCastingMode.Off;break;
                case "CF984E":r.sharedMaterial.SetFloat("_Metallic",.62f);r.sharedMaterial.SetFloat("_Glossiness",.56f);break;
            }
        }
        Garden(1,8.5f,4.2f,.38f,65,foliageMat);Garden(20,16,4,.42f,88,foliageMat);Garden(34,19.5f,4,.42f,105,foliageMat);
        verts.Clear();ids.Clear();uv0.Clear();
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.56f,.61f,.66f);
        RenderSettings.ambientEquatorColor=new Color(.39f,.4f,.41f);
        RenderSettings.ambientGroundColor=new Color(.24f,.2f,.16f);
        foreach(var light in transform.GetComponentsInChildren<Light>()){
            if(light.type==LightType.Directional){
                light.transform.rotation=Quaternion.Euler(61,-24,0);
                light.intensity=1.04f;light.color=new Color(1,.92f,.8f);
                light.shadows=LightShadows.Soft;light.shadowStrength=.84f;light.shadowBias=.026f;
                light.shadowNormalBias=.24f;light.shadowResolution=LightShadowResolution.High;
            }else if(light.name=="Amber"){
                light.intensity=1.28f;light.range=3.25f;
                light.transform.position+=new Vector3(Sin(light.transform.position.z)*.65f,-.59f,0);
            }
        }
        foreach(var p in new[]{new Vector3(-3,6,-3),new Vector3(12,9,23),new Vector3(-18,14,31)}){
            var go=new GameObject("Exhibit fill");go.transform.SetParent(transform,false);go.transform.position=p;
            var l=go.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.905f,.77f);l.range=8;l.intensity=1.5f;
        }
        var probe=new GameObject("Stone reflections");probe.transform.SetParent(transform,false);probe.transform.position=new Vector3(0,2,0);
        var pr=probe.AddComponent<ReflectionProbe>();pr.mode=ReflectionProbeMode.Realtime;pr.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
        pr.size=new Vector3(30,16,25);pr.resolution=128;pr.boxProjection=true;pr.intensity=.53f;

    }
}
}
#endif
