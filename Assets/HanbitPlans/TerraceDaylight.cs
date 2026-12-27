#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Rendering;
using HanbitMuseum;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace HanbitPlans {
public sealed class TerraceDaylight {
    public Transform transform;
    readonly List<HallGuest> visitors=new List<HallGuest>();
    readonly List<float> turns=new List<float>();
    readonly List<Material> mats=new List<Material>();
    readonly List<Mesh> meshes=new List<Mesh>();
    readonly System.Random rand=new System.Random(853);
    float R(float a,float b)=>Lerp(a,b,(float)rand.NextDouble());
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    static Vector3 up=Vector3.up;
    Material limestone,oak,brass,trim,warmStrip,fabric;
    public TerraceFinish finish;
    GameObject Node(string name,Vector3 p){
        var g=new GameObject(name);g.transform.SetParent(transform,false);g.transform.localPosition=p;return g;
    }
    Material Surface(Color tint,Texture2D tex=null,Texture2D bump=null,float gloss=.26f){
        var m=new Material(Shader.Find("Standard")){color=tint,mainTexture=tex};
        m.SetFloat("_Glossiness",gloss);
        if(bump){m.EnableKeyword("_NORMALMAP");m.SetTexture("_BumpMap",bump);m.SetFloat("_BumpScale",.48f);}
        mats.Add(m);return m;
    }
    class Batch {
        public List<Vector3> v=new List<Vector3>();
        public List<Vector2> uv=new List<Vector2>();
        public List<int> t=new List<int>();
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float x,float y,float w,float h){
            int i=v.Count;v.Add(a);v.Add(b);v.Add(c);v.Add(d);
            uv.Add(new Vector2(x,y));uv.Add(new Vector2(x+w,y));uv.Add(new Vector2(x+w,y+h));uv.Add(new Vector2(x,y+h));
            t.Add(i);t.Add(i+1);t.Add(i+2);t.Add(i);t.Add(i+2);t.Add(i+3);
        }
    }
    readonly Dictionary<Material,Batch> groups=new Dictionary<Material,Batch>();
    Batch Group(Material m){Batch b;if(!groups.TryGetValue(m,out b)){b=new Batch();groups[m]=b;}return b;}
    void Build(){
        foreach(var kv in groups){
            var b=kv.Value;var mesh=new Mesh{name="Gallery "+kv.Key.name,indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(b.v);mesh.SetUVs(0,b.uv);mesh.SetTriangles(b.t,0);mesh.RecalculateNormals();mesh.RecalculateTangents();
            meshes.Add(mesh);var g=Node(mesh.name,Vector3.zero);
            g.AddComponent<MeshFilter>().sharedMesh=mesh;var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=kv.Key;
            if(kv.Key==warmStrip)r.shadowCastingMode=ShadowCastingMode.Off;
        }
        groups.Clear();
    }
    void Bar(Material m,Vector3 center,Vector3 dims){
        var b=Group(m);var a=center-dims*.5f;
        var x=Vector3.right*dims.x;var y=up*dims.y;var z=Vector3.forward*dims.z;
        for(int j=0;j<3;j++){
            float u=R(0,1),v=R(0,1),w=x.magnitude/3,h=y.magnitude/3;
            b.Quad(a+x,a,a+y,a+y+x,u,v,w,h);b.Quad(a+z,a+z+x,a+z+x+y,a+z+y,u,v,w,h);
            var t=x;x=y;y=z;z=t;
        }
    }
    void Panel(Vector3 p,bool side,float sign,float length,float height){
        Vector3 normal=side?Vector3.right*sign:Vector3.forward*sign;
        Vector3 axis=side?Vector3.forward:Vector3.right;
        void Piece(Material m,float u,float y,float deep,float w,float h,float d){
            Bar(m,p+axis*u+up*y+normal*deep,side?P(d,h,w):P(w,h,d));
        }
        int n=CeilToInt(length/3);
        float spacing=length/n;
        Piece(trim,0,height*.5f,.022f,length,height,.04f);
        for(int i=0;i<n;i++){
            float u=(i+.5f)*spacing-length*.5f;
            for(int j=0;j<(int)height;j++)Piece(limestone,u,j+.5f,.056f,spacing-.018f,.99f,.055f);
            if(i%2==0){
                for(int k=-2;k<=2;k++)Piece(oak,u+.102f*k,height*.5f,.117f,.068f,height,.09f);
                Piece(brass,u+.27f,height*.5f,.135f,.026f,height,.07f);
                Piece(warmStrip,u-.29f,height*.5f,.135f,.025f,height-.5f,.055f);
            }
        }
        foreach(float y in new[]{.19f,height-.17f,height*.5f}){
            Piece(oak,0,y,.116f,length,.20f,.076f);Piece(brass,0,y+.11f,.13f,length,.023f,.06f);
        }
        Piece(warmStrip,0,height-.34f,.105f,length,.045f,.02f);
    }
    void Label(string s,Vector3 p,float size){
        var g=Node(s,p);var txt=g.AddComponent<TextMesh>();txt.anchor=TextAnchor.MiddleCenter;
        var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.font=font;g.GetComponent<MeshRenderer>().sharedMaterial=font.material;
        txt.alignment=TextAlignment.Center;txt.fontSize=84;txt.characterSize=size/8.4f;
        txt.text=s;txt.color=new Color(1,.9f,.64f);
    }
    void Gallery(){
        Panel(P(-13.83f,0,0),true,1,23.5f,8);
        Panel(P(13.83f,0,4.5f),true,-1,14.5f,8);
        Panel(P(0,0,41.83f),false,-1,47.4f,16);
        Panel(P(0,4.9f,12.17f),false,1,47.4f,11);
        foreach(int s in new[]{-1,1}){
            Panel(P(s*23.83f,0,27),true,-s,29.5f,16);
            Panel(P(s*10,4.82f,11.83f),false,-1,3.96f,3);
            Bar(trim,P(s*10,5.68f,11.54f),P(3.93f,.86f,.12f));
            Label(s<0?"02   /   GIANTS":"03   /   TERRACE",P(s*10,5.68f,11.46f),.32f);
            for(int j=0;j<7;j++){
                float z=-20.85f+j*1.31f;
                Bar(brass,P(1.09f*s,.04f,z),P(.069f,.08f,1.25f));
                Bar(warmStrip,P(1.09f*s,.088f,z),P(.035f,.016f,1.22f));
            }
        }
        Bar(trim,P(0,6.59f,11.48f),P(12.8f,1.35f,.14f));
        Label("HANBIT     /     NATURAL HISTORY",P(0,6.6f,11.39f),.54f);
        Bar(brass,P(0,5.9f,11.4f),P(12.8f,.038f,.035f));
    }
    void Guest(float x,float y,float z,float ht,float yaw,int color,HallGuest.Action pose){
        var g=Node("Visitor",P(x,y,z));
        var visitor=new HallGuest(g.transform,fabric,pose,0,0,ht,color,visitors.Count);
        visitors.Add(visitor);turns.Add(yaw);
    }
    void Families(){
        fabric=new Material(Resources.Load<Shader>("HanbitGuests"));mats.Add(fabric);
        Guest(-3.9f,0,-3.82f,1.69f,32,0x246863,HallGuest.Action.Parent);
        Guest(-3.24f,0,-3.82f,1.14f,28,0xf1a434,HallGuest.Action.Child);
        Guest(1.94f,0,-4.15f,1.23f,-19,0xb44734,HallGuest.Action.Point);
        Guest(2.63f,0,-4.22f,1.78f,-24,0x425976,HallGuest.Action.Photo);
        Guest(-7.82f,0,-2.77f,1.72f,55,0x966e53,HallGuest.Action.Watch);
        Guest(7.29f,0,-2.52f,1.63f,-56,0x9b5547,HallGuest.Action.Watch);
        Guest(6.64f,0,-2.92f,1.08f,-52,0x257589,HallGuest.Action.Point);
        Guest(-5.5f,0,15.15f,1.75f,53,0x404e59,HallGuest.Action.Photo);
        Guest(-4.78f,0,15.2f,1.16f,55,0xcc6231,HallGuest.Action.Watch);
        Guest(10.61f,5.42f,22.74f,1.68f,165,0x46677b,HallGuest.Action.Watch);
        Guest(11.18f,5.42f,22.69f,1.19f,174,0xe89f3b,HallGuest.Action.Point);
        Guest(-15.19f,10.084f,31.96f,1.72f,-32,0x40766e,HallGuest.Action.Photo);
        Guest(-15.85f,10.084f,31.97f,1.12f,-17,0xdb6447,HallGuest.Action.Watch);
    }
    void Update(){
        for(int i=0;i<visitors.Count;i++){var g=visitors[i];g.Tick(0,0);g.root.localRotation=Quaternion.Euler(0,turns[i],0);}
    }
    void Leaf(Material m,Vector3 root,Vector3 along,float width,float bend,float roll,int n){
        var b=Group(m);var side=Vector3.Cross(up,along).normalized;
        Vector3 l=root,r=root,mid=root;
        for(int j=1;j<=n;j++){
            float t=j/(float)n,arc=Sin(PI*t);
            float w=width*(.006f+Pow(Max(0,arc),.84f))*(1+.06f*Sin(35*t));
            var c=root+t*along+up*arc*bend;
            var offset=w*(side+up*(roll+.32f*Sin(t*5)));
            var a=c-offset-up*w*.3f;var d=c+offset-up*w*.3f;
            float v=(j-1f)/n,h=1f/n;
            b.Quad(l,mid,c,a,0,v,.5f,h);b.Quad(mid,r,d,c,.5f,v,.5f,h);
            b.Quad(a,c,mid,l,0,t,.5f,-h);b.Quad(c,d,r,mid,.5f,t,.5f,-h);
            l=a;r=d;mid=c;
        }
    }
    void Planting(){
        var greens=new Material[4];
        var colors=new[]{new Color(.54f,.82f,.67f),new Color(.88f,1.14f,.72f),new Color(1.19f,1.36f,.61f),new Color(.74f,1.07f,.79f)};
        for(int i=0;i<4;i++){
            var m=greens[i]=Surface(colors[i],finish.leaf,finish.leafN,.31f);
            m.EnableKeyword("_EMISSION");m.SetTexture("_EmissionMap",finish.leaf);m.SetColor("_EmissionColor",colors[i]*.11f);
        }
        foreach(var r in transform.GetComponentsInChildren<MeshRenderer>())if(r.name=="Understorey")r.sharedMaterial=greens[0];
        void Edge(float w,float d,float z,int count){
            for(int i=0;i<count;i++){
                float a=(i+R(-.19f,.19f))*2*PI/count;
                var p=P((w-.38f)*Cos(a),z==1?.4f:.44f,z+(d-.38f)*Sin(a));
                float scale=R(.43f,.85f)*(Abs(Cos(a))<.34f?.42f:1);
                for(int k=0;k<8;k++){
                    float b=a+k*2.4f;var dir=P(Cos(b),0,Sin(b));
                    float size=scale*R(.62f,1.24f);
                    Leaf(greens[(i+k)%4],p,dir*size*(.24f+.064f*k)+up*size*(.93f-.138f*k),size*R(.04f,.10f),size*.32f,R(-.5f,.5f),9);
                }
                if(i%2==0){
                    var axis=P(Cos(a+.85f),0,Sin(a+.85f));var side=Vector3.Cross(up,axis);
                    float len=scale*1.15f;
                    Leaf(greens[1],p,axis*len*.58f+up*len*.67f,len*.01f,len*.34f,0,15);
                    for(int k=2;k<15;k++){
                        float f=k/15f;var basePt=p+axis*len*.58f*f+up*len*(.67f*f+.34f*Sin(f*PI));
                        for(int s=-1;s<=1;s+=2)
                            Leaf(greens[i%3+1],basePt,(side*s+axis*.58f+up*(.48f-.53f*f))*len*(.24f-.18f*f),len*(.037f-.02f*f),.036f*len,.24f*s,4);
                    }
                }
            }
        }
        Edge(8.5f,4.2f,1,68);Edge(16,4,20,80);Edge(19.5f,4,34,94);
    }
    public void Generate(){

        RenderSettings.ambientSkyColor=new Color(.78f,.82f,.86f);
        RenderSettings.ambientEquatorColor=new Color(.62f,.60f,.57f);
        RenderSettings.ambientGroundColor=new Color(.41f,.37f,.31f);
        foreach(var l in transform.GetComponentsInChildren<Light>()){
            if(l.type==LightType.Directional){l.shadowStrength=.56f;l.intensity=.93f;}
            else if(l.name=="Amber"){l.intensity=1.62f;l.range=4.45f;l.color=new Color(1,.72f,.43f);}
            else if(l.name=="Exhibit fill"){l.range=9.5f;l.intensity=2.25f;}
        }
        foreach(var p in new[]{P(4.6f,3,-3.9f),P(-4,3.8f,-3.4f),P(12.2f,7.8f,21.9f),P(-17.2f,12.6f,32.4f)}){
            var l=Node("Diffused gallery fill",p).AddComponent<Light>();l.type=LightType.Point;l.range=5.2f;l.intensity=1.19f;l.color=new Color(1,.94f,.82f);
        }
        limestone=Surface(new Color(1.19f,1.17f,1.12f),finish.tile,finish.tileN);
        oak=Surface(new Color(1.16f,1.09f,1),finish.wood,finish.woodN);
        brass=Surface(new Color(.78f,.55f,.27f));brass.SetFloat("_Metallic",.55f);
        trim=Surface(new Color(.10f,.22f,.23f));warmStrip=Surface(Color.white);
        warmStrip.EnableKeyword("_EMISSION");warmStrip.SetColor("_EmissionColor",new Color(1.35f,.87f,.4f));
        Gallery();Planting();Build();Families();Update();

    }
}
}
#endif
