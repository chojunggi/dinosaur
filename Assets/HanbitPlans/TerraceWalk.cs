#if UNITY_EDITOR
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace HanbitPlans {
public sealed class TerraceWalk {
    public Transform transform;
    public TextAsset shell;
    public GameObject rex;
    public Material skin;
    public CharacterController player;
    Camera eye;
    const float Low=5.42f, High=10.084f;
    static Vector3 P(float x,float h,float z)=>new Vector3(x,h,z);
    static Vector3 up=Vector3.up;
    readonly List<Material> palette=new List<Material>();
    readonly List<List<Vector3>> points=new List<List<Vector3>>();
    readonly List<List<int>> faces=new List<List<int>>();
    GameObject Node(string n){
        var o=new GameObject(n);o.transform.SetParent(transform,false);return o;
    }
    int Paint(string hex,bool lit=false){
        Color c;ColorUtility.TryParseHtmlString("#"+hex,out c);
        var m=new Material(Shader.Find("Standard")){color=c,name=hex};
        m.SetFloat("_Glossiness",.19f);
        if(lit){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*1.35f);}
        palette.Add(m);points.Add(new List<Vector3>());faces.Add(new List<int>());return palette.Count-1;
    }
    void Quad(int k,Vector3 a,Vector3 b,Vector3 c,Vector3 d,bool both=false){
        var v=points[k];var f=faces[k];int i=v.Count;
        v.Add(a);v.Add(b);v.Add(c);v.Add(d);
        f.Add(i);f.Add(i+1);f.Add(i+2);f.Add(i);f.Add(i+2);f.Add(i+3);
        if(both)Quad(k,d,c,b,a);
    }
    void Box(int k,Vector3 a,Vector3 x,Vector3 y,Vector3 z){
        if(Vector3.Dot(Vector3.Cross(x,y),z)<0){a+=z;z=-z;}
        for(int i=0;i<3;i++){
            Quad(k,a,a+y,a+y+x,a+x);var t=a+z;Quad(k,t,t+x,t+x+y,t+y);
            var q=x;x=y;y=z;z=q;
        }
    }
    void Block(Vector3 mid,Vector3 size,float angle=0,float turn=0){
        var o=Node("Walk boundary");o.transform.position=mid;o.transform.rotation=Quaternion.Euler(angle,turn,0);
        o.AddComponent<BoxCollider>().size=size;
    }
    void Finish(){
        for(int i=0;i<points.Count;i++){
            if(points[i].Count==0)continue;
            var o=Node(i>=13?"Botanical bed":"Terrace shell");
            var m=new Mesh{name=palette[i].name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            m.SetVertices(points[i]);m.SetTriangles(faces[i],0);m.RecalculateNormals();m.RecalculateBounds();
            o.AddComponent<MeshFilter>().sharedMesh=m;o.AddComponent<MeshRenderer>().sharedMaterial=palette[i];
        }
        points.Clear();faces.Clear();
    }
    static Vector3 Read(BinaryReader b)=>P(b.ReadInt32(),b.ReadInt32(),b.ReadInt32())*.001f;
    static Vector3 Short(BinaryReader b)=>P(b.ReadInt16(),b.ReadInt16(),b.ReadInt16())*.001f;
    void Architecture(){
        foreach(string c in "AF7449 166466 29383D FFCE83 6B5543 E4F4FF CF984E 986D50 DCCFB5 EEE5D4 34444A 905431 9DDADA".Split(' '))Paint(c,c=="FFCE83"||c=="E4F4FF");
        var g=palette[12];g.color=new Color(.38f,.8f,.85f,.065f);g.SetFloat("_Mode",2);g.SetInt("_SrcBlend",5);g.SetInt("_DstBlend",10);g.SetInt("_ZWrite",0);g.EnableKeyword("_ALPHABLEND_ON");g.renderQueue=3000;
        using(var stream=new GZipStream(new MemoryStream(shell.bytes),CompressionMode.Decompress))
        using(var b=new BinaryReader(stream)){
            int k;
            while((k=stream.ReadByte())>=0){
                int flag=b.ReadByte();
                if(flag==2){var p=Short(b);var d=Short(b);Stone(p,d*.5f,7);continue;}
                var a=Read(b);var x=Read(b);var y=Read(b);var z=Read(b);
                Box(k,a,x,y,z);
                if(flag==1||k==12){
                    var d=x+y+z;
                    Block(a+d*.5f,P(Mathf.Max(.09f,Mathf.Abs(d.x)),k==12?2.2f:Mathf.Abs(d.y),Mathf.Max(.09f,Mathf.Abs(d.z))));
                }
            }
        }
        Block(P(0,-.15f,10),P(48,.3f,65));Block(P(0,1,-22),P(4,3,.2f));
        foreach(int s in new[]{-1,1})Block(P(s*1.27f,1,-17),P(.2f,3,10));
        Block(P(14,2,-5),P(.3f,4,4));Box(1,P(13.9f,0,-7),Vector3.right*.1f,up*4.8f,Vector3.forward*4);
        Deck(-23.7f,23.7f,12.3f,15.3f,Low);Deck(-23.7f,23.7f,38.7f,41.7f,High);
        Deck(10,20.7f,22.25f,25.25f,Low);Deck(-20.7f,-14.5f,30.65f,32.45f,High);
        Ramp(18.75f,2.5f,15.3f,24.9f,Low,0);
        foreach(int s in new[]{-1,1}){
            Deck(s*22.2f-1.5f,s*22.2f+1.5f,15.3f,25.25f,Low);
            Deck(s*22.2f-1.5f,s*22.2f+1.5f,30.65f,38.7f,High);
            Ramp(s*22.2f,3,25.25f,30.65f,Low,High);
            Block(P(s*23.8f,8,27),P(.25f,16,30));
        }
        Block(P(0,Low+1,12.22f),P(48,2,.16f));Block(P(0,High+1,41.8f),P(48,2,.16f));
    }
    void Deck(float x,float X,float z,float Z,float h){
        Block(P((x+X)/2,h-.21f,(z+Z)/2),P(X-x,.42f,Z-z));
    }
    void Ramp(float x,float w,float a,float b,float h,float H){
        float angle=-Mathf.Atan2(H-h,b-a)*Mathf.Rad2Deg;
        var c=P(x,(H+h)/2,(a+b)/2);var r=Quaternion.Euler(angle,0,0);
        float l=Vector2.Distance(new Vector2(a,h),new Vector2(b,H));
        Block(c-r*up*.12f,P(w,.24f,l),angle);
        foreach(int s in new[]{-1,1})Block(c+P(w*.5f*s,1,0),P(.09f,1.85f,l),angle);
    }
    System.Random random=new System.Random(837);
    float R(float a,float b)=>a+(float)random.NextDouble()*(b-a);
    static Vector3 Rad(float a)=>P(Mathf.Cos(a),0,Mathf.Sin(a));
    void Stone(Vector3 p,Vector3 size,int k){
        Vector3[] prev=new Vector3[9];
        for(int j=0;j<6;j++){
            float lat=(j/5f-.5f)*Mathf.PI;
            Vector3[] row=new Vector3[9];
            for(int i=0;i<9;i++)row[i]=p+Vector3.Scale(size,Rad(i*6.283185f/9+j*.25f)*Mathf.Cos(lat)*R(.87f,1.1f)+up*Mathf.Sin(lat));
            if(j>0)for(int i=0;i<9;i++){int n=(i+1)%9;Quad(k,prev[i],row[i],row[n],prev[n]);}
            prev=row;
        }
    }
    void Plant(Vector3 root,float scale,bool fern){
        float rot=R(0,6.28f);int tone=random.Next(0,3);
        for(int j=0;j<(fern?7:10);j++){
            var dir=Rad(rot+j*2.4f);var side=Vector3.Cross(dir,up);
            float len=scale*R(.63f,1.14f),reach=len*(.2f+.072f*j),rise=len*(1.1f-.065f*j);
            Vector3 old=root,left=root,right=root;
            for(int n=1;n<=7;n++){
                float t=n/7f,w=Mathf.Sin(t*Mathf.PI);
                var mid=root+dir*(reach*t*t)+up*(rise*t+len*.25f*w)+side*(.055f*len*w);
                float wide=len*(fern?.009f:.102f*w);
                var l=mid-side*wide-up*wide*.34f;var r=mid+side*wide-up*wide*.34f;
                Quad(13+tone,left,old,mid,l,true);Quad(14+tone,old,right,r,mid,true);
                if(fern&&n>1&&n<7)foreach(int sign in new[]{-1,1}){
                    var tip=mid+side*(sign*w*len*.17f)+dir*len*.105f+up*.035f*len;
                    Quad(14+tone,mid,Vector3.Lerp(mid,tip,.48f)+up*.028f*len,tip,Vector3.Lerp(old,mid,.57f),true);
                }
                left=l;right=r;old=mid;
            }
        }
    }
    void Bed(float z,float w,float d,float h,int count){
        for(int i=0;i<count;i++){
            float a=i*6.283185f/count,b=(i+1)*6.283185f/count;
            var p=P(w*Mathf.Cos(a),h,z+d*Mathf.Sin(a));var q=P(w*Mathf.Cos(b),h,z+d*Mathf.Sin(b));
            var v=q-p;var side=Vector3.Cross(v.normalized,up);
            Quad(18,p,q,P(0,h,z),P(0,h,z),true);Quad(19,p,q,q-up*h,p-up*h,true);
            Box(6,p+up*(1-h)-side*.025f,v,up*.045f,side*.05f);
            Block((p+q)*.5f+up*(.84f-h),P(.12f,1.68f,v.magnitude+.04f),0,Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg);
            if(Mathf.Abs(Mathf.Cos(a))<.34f)continue;
            var root=P((w-.94f)*Mathf.Cos(a),h,z+(d-.74f)*Mathf.Sin(a));
            Stone(root,P(.47f,R(.16f,.41f),.44f),19);
            Plant(root+Rad(a)*.27f,R(.52f,1.12f),i%2==0);
            Plant(root+v*.43f,R(.24f,.53f),false);
        }
    }
    void Exhibit(string name,Vector3 at,float length,bool headRight){
        var model=name=="rex"&&rex?rex:Resources.Load<GameObject>("MuseumAnimals/"+name);
        if(!model)throw new System.Exception("Missing "+name);var o=UnityEngine.Object.Instantiate(model,transform);o.name=name;
        foreach(var a in o.GetComponentsInChildren<Animator>())a.enabled=false;
        var rs=o.GetComponentsInChildren<Renderer>();
        if(name=="rex"&&skin)foreach(var r in rs)if(r is SkinnedMeshRenderer)r.sharedMaterial=skin;
        var bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);
        if(bounds.size.z>bounds.size.x)o.transform.Rotate(0,90,0,Space.World);
        bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);
        if(name!="rex"){
            float best=-1;float head=0;
            foreach(var r in rs)if(r.bounds.center.y>best){best=r.bounds.center.y;head=r.bounds.center.x;}
            if((head>bounds.center.x)!=headRight)o.transform.Rotate(0,180,0,Space.World);
        }
        o.transform.localScale*=length/bounds.size.x;
        bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);
        o.transform.position+=at-P(bounds.center.x,bounds.min.y,bounds.center.z);
    }
    public void Generate(){
        Architecture();
        foreach(string c in "163F30 255D3A 437C40 6A9848 93B956 503C2E 827363".Split(' '))Paint(c);
        Bed(1,8.5f,4.2f,.36f,54);Bed(20,16,4,.4f,86);Bed(34,19.5f,4,.4f,104);
        Finish();Exhibit("rex",P(0,.36f,1),12,false);Exhibit("diplodocus",P(0,.4f,20),24,true);Exhibit("titan",P(0,.4f,34),35,false);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.9f,.94f,1);RenderSettings.ambientEquatorColor=new Color(.67f,.65f,.6f);RenderSettings.ambientGroundColor=new Color(.42f,.37f,.31f);
        var sun=Node("Atrium sunlight").AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(47,-33,0);sun.intensity=.86f;
        for(int j=0;j<4;j++){var l=Node("Amber").AddComponent<Light>();l.type=LightType.Point;l.range=4;l.intensity=1.9f;l.color=new Color(1,.56f,.21f);l.transform.position=P(0,1.6f,-21+j*3);}
        var body=Node("Child");body.transform.position=P(0,.035f,-21);
        player=body.AddComponent<CharacterController>();player.height=1.45f;player.center=up*.725f;player.radius=.24f;player.skinWidth=.02f;player.stepOffset=.26f;player.slopeLimit=50;player.minMoveDistance=0;
        eye=Node("Child view").AddComponent<Camera>();eye.tag="MainCamera";eye.transform.SetParent(body.transform,false);eye.transform.localPosition=up*1.1f;eye.nearClipPlane=.03f;eye.fieldOfView=68;eye.gameObject.AddComponent<AudioListener>();
    }
}
}
#endif
