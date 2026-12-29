using UnityEngine;
using System.Collections.Generic;

namespace DigLab {
public sealed partial class CliffDig : MonoBehaviour {
    const int W=241,H=131;
    const float Cell=.063f;
    readonly Vector3[] points=new Vector3[W*H];
    readonly Color[] colors=new Color[W*H];
    readonly List<Mesh> owned=new List<Mesh>();
    Mesh wall;
    MeshCollider surface;
    Camera cam;
    Material stone,ivory,chip;
    Font font;
    float yaw,zoom,next;
    readonly bool[] dirty=new bool[W*H];
    
    int found;
    bool hints=true;
    readonly string[] names=FossilCollection.Names;
    readonly Vector3[] sites={new Vector3(-2.12f,.31f,.39f),new Vector3(.05f,-.18f,.65f),new Vector3(2.02f,.36f,.87f)};
    readonly Transform[] relics=new Transform[3];
    readonly List<Vector3>[] samples={new List<Vector3>(),new List<Vector3>(),new List<Vector3>()};
    readonly float[] exposed=new float[3];
    readonly Transform[] dust=new Transform[48];
    readonly Vector3[] velocity=new Vector3[48];
    int cursor;
    Transform Child(string title,Transform parent){
        var t=new GameObject(title).transform;t.SetParent(parent,false);return t;
    }
    Mesh Geometry(Transform t,Material mat){
        var m=new Mesh();owned.Add(m);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;return m;
    }
    void Start(){
        font=Resources.Load<Font>("NotoSansKR-Bold");
        cam=GetComponent<Camera>();
        stone=new Material(Resources.Load<Shader>("Strata"));
        ivory=new Material(Shader.Find("Standard")){color=new Color(.97f,.8f,.53f)};
        ivory.SetFloat("_Glossiness",.27f);
        chip=new Material(ivory){color=new Color(.53f,.29f,.15f)};
        var cliff=Child("Sedimentary face",null);
        wall=Geometry(cliff,stone);wall.MarkDynamic();
        surface=cliff.gameObject.AddComponent<MeshCollider>();
        for(int i=0;i<3;i++)BuildBone(i);
        for(int i=0;i<dust.Length;i++){
            var t=dust[i]=Child("Grit",cliff);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=chip;t.gameObject.SetActive(false);
        }
        PrepareTools();ResetDig();
        for(int i=0;i<3;i++)if(FossilCollection.Has(i)){relics[i].gameObject.SetActive(false);found++;}
    }
    static float Noise(float x,float y)=>Mathf.PerlinNoise(x+31.3f,y+17.8f)-.5f;
    void ResetDig(){
        RestHands();found=0;brushing=false;noteUntil=0;zoom=yaw=0;hints=true;
        foreach(var r in relics)r.gameObject.SetActive(true);
        foreach(var t in dust)t.gameObject.SetActive(false);
        var tris=new int[(W-1)*(H-1)*6];int k=0;
        for(int y=0;y<H;y++)for(int x=0;x<W;x++){
            int i=y*W+x;
            float a=(x-W/2)*Cell,b=(y-H/2)*Cell;
            float bed=b+.17f*Noise(a*.65f,b*.6f)+.07f*a;
            float z=.43f*Noise(a*1.4f,bed*3)+.135f*Noise(a*6,b*11)+.042f*Mathf.Sin(bed*15);
            points[i]=new Vector3(a,b,z);dirty[i]=true;
            if(x==W-1||y==H-1)continue;
            tris[k++]=i;tris[k++]=i+W;tris[k++]=i+1;
            tris[k++]=i+1;tris[k++]=i+W;tris[k++]=i+W+1;
        }
        wall.vertices=points;wall.triangles=tris;
        Rebuild();Frame();
    }
    static int Index(Vector3 p)=>Mathf.Clamp(Mathf.RoundToInt(p.y/Cell)+H/2,0,H-1)*W+Mathf.Clamp(Mathf.RoundToInt(p.x/Cell)+W/2,0,W-1);
    void Rebuild(){
        for(int i=0;i<points.Length;i++){
            if(!dirty[i])continue;
            dirty[i]=false;
            var p=points[i];
            float bed=p.y+.07f*p.x+.17f*Noise(.65f*p.x,.6f*p.y)+.08f*p.z;
            float tone=.5f+.6f*Noise(.6f*p.x,bed*4)+.14f*Mathf.Sin(bed*15)+.14f*Noise(p.x*10,p.y*9);
            colors[i]=Color.Lerp(new Color(.18f,.073f,.038f),new Color(.64f,.375f,.18f),tone)*Mathf.Clamp(1-.51f*p.z,.33f,1.1f);
        }
        wall.vertices=points;wall.colors=colors;wall.RecalculateNormals();wall.RecalculateBounds();
        surface.sharedMesh=null;surface.sharedMesh=wall;
        for(int i=0;i<3;i++){
            int count=0,loose=0;
            foreach(var p in samples[i]){
                int k=Index(p);
                if(points[k].z>=soil[k]-.012f)loose++;
                if(points[k].z>=p.z+.025f)count++;
            }
            uncovered[i]=(float)loose/samples[i].Count;
            exposed[i]=(float)count/samples[i].Count;
        }
    }
    // Each strike removes a rounded layer at the ray hit. Depth is measured into the cliff.
    void Dig(Vector3 hit){
        bool changed=false;
        int center=Index(hit);
        for(int y=-10;y<=10;y++)for(int x=-10;x<=10;x++){
            int i=center+y*W+x;
            if(i<0||i>=points.Length)continue;
            var p=points[i];float r=new Vector2(p.x-hit.x,p.y-hit.y).magnitude;
            if(r>=.59f)continue;
            float cut=.215f*Mathf.SmoothStep(1,0,r/.59f)*(1+.28f*Noise(p.x*8,p.y*8));
            float limit=Mathf.Min(1.53f,soil[i]);
            if(brushing){
                if(soil[i]>1.52f||p.z<soil[i]-.015f)continue;
                limit=soil[i]+.35f;cut*=.31f;
            }
            if(p.z>=limit)continue;
            changed=true;dirty[i]=true;points[i].z=Mathf.Min(limit,p.z+cut);
        }
        if(!changed)return;
        for(int j=0;j<8;j++){
            int n=cursor++%dust.Length;var t=dust[n];t.gameObject.SetActive(true);
            t.position=hit+Vector3.back*.08f;t.localScale=Vector3.one*Random.Range(.018f,.063f)*(brushing?.28f:1);
            velocity[n]=new Vector3(Random.Range(-1.7f,1.7f),Random.Range(.3f,2.1f),-1.6f)*(brushing?.43f:1);
        }
        Rebuild();
    }
    void BuildBone(int id){
        var root=relics[id]=Child(names[id],surface.transform);
        root.position=sites[id];
        root.rotation=Quaternion.Euler(0,0,id==0?39:id==1?-26:12);
        owned.Add(FossilCollection.Build(id,root,ivory,samples[id]));
    }
    void Frame(){
        transform.rotation=Quaternion.Euler(0,yaw,0);
        transform.position=Vector3.forward*.36f-transform.forward*(7.3f-zoom);
        cam.fieldOfView=Mathf.Max(35,2*Mathf.Atan(3.95f/(cam.aspect*7.3f))*Mathf.Rad2Deg);
    }
    int Target(Ray ray){
        int target=-1;float best=.34f;
        for(int i=0;i<3;i++)if(relics[i].gameObject.activeSelf)
            foreach(var p in samples[i]){
                float d=Vector3.Cross(ray.direction,p-ray.origin).magnitude;
                if(d<best){target=i;best=d;}
            }
        return target;
    }
    void Collect(int id){
        if(id<0||!relics[id].gameObject.activeSelf)return;
        if(exposed[id]<.8f){Notice(uncovered[id]>=.8f?"2번 붓으로 주변 흙을 털어 주세요":"1번 곡괭이로 뼈 양끝까지 파 주세요");return;}
        bool repeat=FossilCollection.Has(id);
        if(!FossilCollection.Add(id)){Notice("저장 실패 · 다시 시도해 주세요");return;}
        Notice(names[id]+(repeat?"  ·  이미 등록된 표본":"  ·  가방에 담았어요"));
        relics[id].gameObject.SetActive(false);found++;
    }
    void Update(){
        if(Input.GetKeyDown(KeyCode.M)){
            UnityEngine.SceneManagement.SceneManager.LoadScene("HanbitR3");return;
        }
        if(Input.GetKeyDown(KeyCode.B))bag=!bag;
        if(bag){RestHands();return;}
        if(Input.GetKeyDown(KeyCode.R)){ResetDig();Notice("연습 재시작  ·  기존 수집 기록은 유지됩니다");}
        if(Input.GetKeyDown(KeyCode.H))hints=!hints;
        yaw=Mathf.Clamp(yaw+(Input.GetKey(KeyCode.A)?-1:Input.GetKey(KeyCode.D)?1:0)*Time.deltaTime*38,-20,20);
        zoom=Mathf.Clamp(zoom+Input.mouseScrollDelta.y*.31f,0,1.65f);
        Frame();
        var ray=cam.ScreenPointToRay(Input.mousePosition);
        UseTool(ray);
        AdvanceDust(Time.deltaTime);
    }
    void AdvanceDust(float dt){
        for(int i=0;i<dust.Length;i++){
            var t=dust[i];if(!t.gameObject.activeSelf)continue;
            velocity[i]+=Physics.gravity*dt;t.position+=velocity[i]*dt;
            t.Rotate(210*dt,0,490*dt);
            if(velocity[i].y< -3)t.gameObject.SetActive(false);
        }
    }
    GUIStyle style;
    static readonly Color ink=new Color(.035f,.085f,.091f,.94f),gold=new Color(1,.79f,.43f);
    void Box(float x,float y,float w,float h,Color c){
        GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
    }
    void Label(float x,float y,float w,float h,string s,int size,Color c){
        style.fontSize=size;style.normal.textColor=c;GUI.Label(new Rect(x,y,w,h),s,style);
    }
    float UiScale=>Mathf.Min(Screen.width/1100f,Screen.height/620f);
    Rect ToolButton(int index)=>new Rect(Screen.width/(2*UiScale)-212+index*218,22,206,62);
    void OnGUI(){
        if(!surface)return;
        if(style==null)style=new GUIStyle(GUI.skin.label){font=font,alignment=TextAnchor.MiddleCenter};
        var old=GUI.matrix;
        float scale=UiScale,w=Screen.width/scale,h=Screen.height/scale;
        GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);
        Box(24,22,238,62,ink);Box(24,22,5,62,gold);
        Label(31,22,225,62,"01   /   사암 절벽 발굴",22,gold);
        Box(w-206,22,182,62,ink);Label(w-206,22,182,62,"뼈 수집    "+found+" / 3",22,Color.white);
        for(int i=0;i<3;i++){
            if(!relics[i].gameObject.activeSelf||(!hints&&exposed[i]<.8f))continue;
            var p=cam.WorldToScreenPoint(sites[i]);
            float x=Mathf.Clamp(p.x/scale,98,w-98),y=Mathf.Max(217,h-p.y/scale);
            bool ready=exposed[i]>=.8f;
            bool clean=uncovered[i]>=.8f;
            float progress=clean?exposed[i]:uncovered[i];
            Box(x-91,y-124,182,38,ink);
            Label(x-91,y-124,182,38,ready?"눌러서 담기":(clean?"붓으로 쓱쓱":"곡괭이로 톡톡")+"   "+Mathf.FloorToInt(progress*100)+"%",16,ready?gold:Color.white);
            Box(x-91,y-86,182*Mathf.Clamp01(progress/.8f),3,gold);
            Box(x-1,y-82,2,26,gold);
            if(uncovered[i]==0){float sy=h-p.y/scale;Box(p.x/scale-9,sy-1,18,2,gold);Box(p.x/scale-1,sy-9,2,18,gold);}
        }
        for(int i=0;i<2;i++){
            var r=ToolButton(i);bool on=brushing==(i==1);
            Box(r.x,r.y,r.width,r.height,on?gold:ink);
            Label(r.x,r.y,r.width,r.height,i==0?"1   곡괭이":"2   붓",25,on?ink:Color.white);
        }
        Box(w/2-518,h-74,1036,52,ink);
        Label(w/2-518,h-74,1036,52,"꾹 눌러 파기    /    뼈를 눌러 담기    /    B   가방    /    M   박물관    /    A · D   시점    /    휠   확대    /    H   힌트    /    R   연습",16,Color.white);
        if(Time.time<noteUntil){Box(w/2-242,h-135,484,44,ink);Label(w/2-242,h-135,484,44,note,18,gold);}
        if(bag)FieldBag(w,h);
        else if(found==3){
            Box(w/2-240,h/2-72,480,144,ink);
            Label(w/2-240,h/2-61,480,58,"발굴 완료   ·   3 / 3",30,gold);
            Label(w/2-240,h/2,480,48,"B   가방 확인      /      M   박물관에서 전시하기",20,Color.white);
        }
        GUI.matrix=old;
    }
    void OnDestroy(){
        foreach(var mat in tools)Destroy(mat);
        if(surface)Destroy(surface.gameObject);
        foreach(var m in owned)Destroy(m);
        if(stone)Destroy(stone);if(ivory)Destroy(ivory);if(chip)Destroy(chip);
    }
}
}
