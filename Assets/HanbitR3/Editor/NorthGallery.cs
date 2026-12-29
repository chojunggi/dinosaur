using static UnityEngine.Mathf;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using HanbitPlans;
public static partial class GalleryFinish {
 public static void NorthDetails(){
    var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    if(GameObject.Find("North furnishings"))return;
    group=new GameObject("North furnishings").transform;
    cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");ball=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
    Material Load(string id)=>AssetDatabase.LoadAssetAtPath<Material>(D+id+".mat");
    var trim=Load("Champagne");var bronze=Load("Dark bronze");var cove=Load("Cove");
    var oak=Load("Deck boards");var teal=Load("Viridian");var stone=Load("Travertine");
    var posts=GameObject.Find("Giants_Brushed bronze0").GetComponent<MeshFilter>();
    var vertices=posts.sharedMesh.vertices;
    foreach(float z in new[]{20f,34f}){
        var ring=new System.Collections.Generic.List<Vector3>();
        for(int i=0;i<vertices.Length;i+=36){
            var b=new Bounds(vertices[i],Vector3.zero);
            for(int j=1;j<36;j++)b.Encapsulate(vertices[i+j]);
            var p=posts.transform.TransformPoint(b.center);
            if(Mathf.Abs(p.z-z)>4.12f)continue;
            ring.Add(V(p.x,1.063f,p.z));
        }
        ring.Sort((a,b)=>Atan2(a.z-z,a.x).CompareTo(Atan2(b.z-z,b.x)));
        for(int j=0;j<ring.Count;j++){
            Vector3 a=ring[j],b=ring[(j+1)%ring.Count];
            Line(trim,a,b,.082f);
            Line(bronze,a-Vector3.up*.062f,b-Vector3.up*.062f,.043f);
            Line(trim,a-Vector3.up*.37f,b-Vector3.up*.37f,.022f);
            B(trim,a,V(.102f,.103f,.102f),0,0,true);
        }
        Debug.Log("POSTS "+ring.Count);
    }
    void Bench(Vector3 p,bool along){
        Vector3 At(float x,float y,float z)=>p+(along?V(z,y,x):V(x,y,z));
        void Part(Material m,float x,float y,float z,float w,float h,float d){
            B(m,At(x,y,z),along?V(d,h,w):V(w,h,d));
        }
        for(int j=-3;j<=3;j++)Part(oak,0,.48f,j*.089f,3.62f,.082f,.078f);
        foreach(int s in new[]{-1,1}){
            Part(bronze,s*1.49f,.24f,0,.16f,.46f,.52f);
            Part(trim,s*1.49f,.071f,0,.19f,.051f,.56f);
        }
        Part(bronze,0,.399f,0,3.56f,.09f,.59f);
        Block(At(0,.26f,0),along?V(.62f,.52f,3.6f):V(3.6f,.52f,.62f));
    }
    foreach(int s in new[]{-1,1}){
        Bench(V(s*7.5f,0,40.68f),false);
        Bench(V(s*21.8f,0,27),true);
    }
    Plants(stone,trim,true);
    // Deep teal standards with a three-toed track in relief, matching the entrance.
    var enamel=M("Museum teal","09505A",.46f);
    var gold=M("Cast gold","F5BD58",.68f,.29f);
    foreach(float x in new[]{-16f,0f,16f})foreach(int s in new[]{-1,1}){
       float z=s>0?41.22f:12.76f;
       B(enamel,V(x,12.49f,z),V(2.85f,6.91f,.08f));
       B(trim,V(x,15.99f,z),V(3.37f,.14f,.16f));
       foreach(int side in new[]{-1,1}){
          B(gold,V(x+side*1.33f,12.49f,z-s*.05f),V(.039f,6.9f,.021f));
          B(gold,V(x,12.49f+side*3.31f,z-s*.05f),V(2.68f,.045f,.021f));
       }
       Vector3 center=V(x,12.77f,z-s*.1f);
       for(int j=0;j<56;j++){
          Vector3 Circle(int n)=>center+V(Cos(n*PI/28),Sin(n*PI/28),0)*1.056f;
          Line(gold,Circle(j),Circle(j+1),.033f);
       }
       B(gold,center+V(0,-.31f,0),V(.67f,.68f,.108f),0,0,true);
       for(int j=-1;j<=1;j++)B(gold,center+V(j*.397f,j==0?.265f:.09f,0),V(.291f,j==0?1.15f:.99f,.125f),-j*38,0,true);
       for(int j=-1;j<=1;j++)B(gold,center+V(j*.21f,-2.21f,0),V(.111f,.111f,.041f),45);
    }
    Flush("Promenade");AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
 }
 public static void North(){
    var scene=EditorSceneManager.OpenScene("Assets/HanbitR3/HanbitR3.unity");
    if(GameObject.Find("North gallery fittings"))return;
    group=new GameObject("North gallery fittings").transform;
    cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
    Material Load(string name)=>AssetDatabase.LoadAssetAtPath<Material>(D+name+".mat");
    var trim=Load("Champagne");var bronze=Load("Dark bronze");var cove=Load("Cove");
    var teal=Load("Viridian");
    var steel=M("Truss charcoal","34393C",.26f,.45f);
    var daylight=M("Diffusing panes","D0E4FF",1.48f);
    var opal=M("Opal tube","FFE1A5",2.24f);
    Material Make(string name,int mode){
        var m=new Material(Shader.Find("Hanbit/North Gallery")){name=name,mainTexture=Load("Honed stone").mainTexture};
        m.SetFloat("_Finish",mode);AssetDatabase.CreateAsset(m,D+name+".mat");return m;
    }
    var lime=Make("Travertine",0);var oak=Make("Walnut fins",1);var deck=Make("Deck boards",2);var bed=Make("Exhibit base",3);
    void Fit(string name,Material m){
        var r=GameObject.Find(name).GetComponent<MeshRenderer>();r.sharedMaterial=m;
        PrefabUtility.RecordPrefabInstancePropertyModifications(r);
    }
    Fit("Giants_Toplight0",daylight);Fit("Giants_Graphite0",steel);Fit("Giants_Ivory0",lime);
    Fit("Giants_M030",lime);Fit("Giants_Amber0",opal);Fit("Giants_Brushed bronze0",trim);
    Fit("Giants_M040",bed);Fit("Terrace_M030",deck);Fit("Terrace_Iron0",bronze);
    Fit("Terrace_Brushed bronze0",trim);Fit("Terrace_Amber0",cove);
    var floor=Panel("North promenade",V(0,.008f,27),47.56f,29.95f,Load("Honed stone"),90);
    var reflection=Object.FindObjectOfType<GalleryReflection>();reflection.northTiles=floor;
    EditorUtility.SetDirty(reflection);PrefabUtility.RecordPrefabInstancePropertyModifications(reflection);
    // Rear wall bays and the solid portions of the entrance wall. Keep both portals clear.
    foreach(int s in new[]{-1,1}){
      float z=s>0?41.74f:12.26f;
      for(int j=-5;j<=5;j++){
        float x=j*4;bool door=s<0&&Mathf.Abs(j)>=2&&Mathf.Abs(j)<=3;
        float low=door?8.18f:.16f;
        B(oak,V(x,(16.86f+low)/2,z),V(3.62f,16.86f-low,.18f));
        for(int k=0;k<7;k++)B(oak,V(x+(k-3)*.48f,(16.86f+low)/2,z-s*.105f),V(.09f,16.86f-low,.092f));
      }
      for(int j=-11;j<=11;j+=2){
        float x=j*2;bool door=s<0&&Mathf.Abs(j)==5;
        float low=door?8.18f:0;
        B(lime,V(x,(17+low)/2,z-s*.15f),V(.43f,17-low,.27f));
        foreach(float h in new[]{4f,13f}){
            if(h<low)continue;
            B(bronze,V(x,h,z-s*.325f),V(.34f,2.35f,.12f));
            B(opal,V(x,h,z-s*.405f),V(.172f,2.05f,.064f));
        }
      }
      for(int k=0;k<5;k++){
        float zz=15+k*6;
        B(oak,V(s*23.77f,8.5f,zz),V(.07f,16.9f,5.42f));
        foreach(float h in new[]{3.34f,12.46f}){
           B(bronze,V(s*23.68f,h,zz),V(.085f,2.1f,.33f));
           B(opal,V(s*23.61f,h,zz),V(.082f,1.94f,.18f));
        }
      }
      foreach(float h in new[]{8.3f,16.73f}){
        B(bronze,V(0,h,z-s*.26f),V(47.4f,.29f,.39f));
        B(cove,V(0,h+.16f,z-s*.36f),V(47.38f,.044f,.15f));
        B(trim,V(0,h-.12f,z-s*.47f),V(47.38f,.047f,.041f));
      }
      for(int k=0;k<4;k++)LightAt(V(s*(k%2==0?5.9f:17.5f),k<2?5.9f:12.7f,39.66f),10,k<2?2.31f:1.8f,new Color(1,.79f,.55f));
      foreach(float h in new[]{4.7f,11.1f})LightAt(V(s*20.94f,h,26.8f),13,2.62f,new Color(1,.845f,.7f));
    }
    // Steel Warren trusses and skylight glazing bars.
    for(int j=0;j<=5;j++){
        float z=12.14f+j*5.94f;
        B(steel,V(0,16.34f,z),V(47.65f,.19f,.19f));
        B(steel,V(0,17.67f,z),V(47.65f,.17f,.19f));
        for(int k=0;k<32;k++){
            float x=-23.68f+k*1.48f;
            Line(steel,V(x,k%2==0?16.34f:17.67f,z),V(x+1.48f,k%2==0?17.67f:16.34f,z),.084f);
        }
    }
    for(int j=-10;j<=10;j++)B(steel,V(j*2,17.743f,27),V(.071f,.1f,29.78f));
    foreach(int x in new[]{-20,-12,-4,4,12,20}){
        B(steel,V(x,16.31f,27),V(.21f,.23f,29.7f));
        for(int k=0;k<5;k++)B(opal,V(x,16.17f,15+k*6),V(.087f,.048f,4.81f));
    }
    foreach(float z in new[]{16,26,36})foreach(float x in new[]{-12,0,12})
        LightAt(V(x,7.92f,z),15,2.72f,new Color(.87f,.923f,1));
    foreach(float x in new[]{-12,-4,4,12})LightAt(V(x,3.25f,14.57f),8.3f,1.8f,new Color(1,.83f,.67f));
    Flush("North");
    AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
 }
}
