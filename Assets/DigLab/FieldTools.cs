using UnityEngine;
namespace DigLab {
public sealed partial class CliffDig {
    readonly float[] soil=new float[W*H];
    readonly float[] uncovered=new float[3];
    readonly System.Collections.Generic.List<Material> tools=new System.Collections.Generic.List<Material>();
    Transform pick,brush;
    bool brushing,bag;
    string note;
    float noteUntil;
    void Notice(string text){note=text;noteUntil=Time.time+2;}
    void PrepareTools(){
        // A protective layer follows each bone's curved centreline.
        for(int i=0;i<soil.Length;i++)soil[i]=2;
        foreach(var line in samples)foreach(var p in line){
            int center=Index(p);
            for(int y=-7;y<=7;y++)for(int x=-7;x<=7;x++){
                int i=center+x+y*W;
                float r=Mathf.Sqrt(x*x+y*y)*Cell;
                if(r<.41f)soil[i]=Mathf.Min(soil[i],p.z-.105f+.58f*Mathf.SmoothStep(0,1,r/.41f));
            }
        }
        Material Finish(Color c,float metal=0){
            var m=new Material(ivory){color=c};m.SetFloat("_Metallic",metal);tools.Add(m);return m;
        }
        var iron=Finish(new Color(.16f,.42f,.64f),.18f);
        var brass=Finish(new Color(.93f,.57f,.19f),.46f);
        var wood=Finish(new Color(.9f,.43f,.105f));
        var hide=Finish(new Color(.05f,.31f,.42f));
        var hair=Finish(new Color(.93f,.72f,.42f));
        var red=Finish(new Color(.91f,.221f,.073f));
        void Rod(Transform parent,Material mat,Vector3 a,Vector3 b,float width,float depth,bool box=false){
            var t=Child("Detail",parent);
            var m=Resources.GetBuiltinResource<Mesh>(box?"Cube.fbx":"Cylinder.fbx");
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
            t.localPosition=(a+b)*.5f;
            t.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
            t.localScale=new Vector3(width/m.bounds.size.x,(a-b).magnitude/m.bounds.size.y,depth/m.bounds.size.z);
        }
        pick=Child("Rock pick",transform);brush=Child("Dust brush",transform);
        Vector3 eye=PickEye;
        Vector3 Handle(float t)=>eye+PickAxis*t;
        Rod(pick,wood,Handle(-.078f),Handle(1),.091f,.091f);
        Rod(pick,hide,Handle(.58f),Handle(1.02f),.094f,.094f);
        for(int j=0;j<8;j++)Rod(pick,wood,Handle(.60f+j*.055f),Handle(.612f+j*.055f),.098f,.098f);
        Rod(pick,iron,Handle(-.058f),Handle(.071f),.19f,.17f,true);
        Rod(pick,brass,Handle(.08f),Handle(.119f),.107f,.107f);
        Vector3 Edge(float t)=>eye*t+Vector3.up*(.13f*t*(1-t));
        // A rounded, rubber-ended junior rock hammer.
        void Cap(Vector3 at,float diameter,Material mat){
            var t=Child("Soft end",pick);
            var m=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
            t.localPosition=at;t.localScale=Vector3.one*diameter/m.bounds.size.x;
        }
        Cap(Edge(.09f),.09f,hide);
        for(int j=1;j<10;j++)Rod(pick,iron,Edge(j/10f),Edge((j+1.22f)/10),.08f+.008f*j,.08f+.008f*j);
        Rod(pick,iron,eye,Edge(1.67f),.157f,.157f);
        Rod(pick,hide,Edge(1.6f),Edge(1.81f),.185f,.185f);
        Cap(Handle(.003f),.211f,brass);
        Cap(Handle(1.02f),.104f,hide);
        Vector3 Shaft(float t)=>BrushAxis*t;
        Rod(brush,red,Shaft(.31f),Shaft(1.03f),.09f,.09f);
        Rod(brush,brass,Shaft(.23f),Shaft(.43f),.235f,.104f,true);
        Rod(brush,iron,Shaft(.37f),Shaft(.395f),.24f,.11f,true);
        for(int i=-7;i<=7;i++){
            var v=new Vector3(.75f,.66f,0)*i*.018f;
            Rod(brush,i%4==0?wood:hair,v+Shaft(.012f*Mathf.Sin(i*7)),v*.77f+Shaft(.26f),.021f,.075f,true);
            tufts[i+7]=brush.GetChild(brush.childCount-1);
            tuftRest[i+7]=tufts[i+7].localRotation;
            tuftOrigin[i+7]=tufts[i+7].localPosition;
            tuftLever[i+7]=v*.77f+Shaft(.26f)-tuftOrigin[i+7];
        }
        BuildHands();RigArm();
    }
    const float Stroke=.74f;
    float strokeTime=-1,brushTime,pressure;
    bool struck;
    Vector3 aim,impactPoint;
    void RestHands(){
        pick.gameObject.SetActive(false);brush.gameObject.SetActive(false);
        arm.gameObject.SetActive(false);shoulder.gameObject.SetActive(false);
        gripForce=shock=shockSpeed=0;motion=default;
        strokeTime=-1;pressure=brushTime=0;aim=Vector3.zero;next=0;
    }
    void UseTool(Ray ray){
        var pointer=new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y)/UiScale;
        if(ToolButton(0).Contains(pointer)||ToolButton(1).Contains(pointer)){
            RestHands();
            if(Input.GetMouseButtonDown(0))brushing=ToolButton(1).Contains(pointer);
            return;
        }
        if(Input.GetMouseButtonDown(0)){
            int id=Target(ray);
            if(id>=0&&exposed[id]>=.8f){Collect(id);RestHands();return;}
        }
        bool mode=Input.GetKeyDown(KeyCode.Alpha2)||brushing&&!Input.GetKeyDown(KeyCode.Alpha1);
        if(mode!=brushing){RestHands();brushing=mode;}
        AnimateTool(ray,Input.GetMouseButton(0),Time.deltaTime);
        if(Input.GetMouseButtonDown(1))Collect(Target(ray));
    }
    static float Ease(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
    void AnimateTool(Ray ray,bool held,float dt){
        if(bag||found>=3||!surface.Raycast(ray,out var hit,24)){RestHands();return;}
        pick.gameObject.SetActive(!brushing);brush.gameObject.SetActive(brushing);
        arm.gameObject.SetActive(true);shoulder.gameObject.SetActive(true);
        var tool=brushing?brush:pick;
        if(held&&!brushing&&strokeTime<0){
            strokeTime=0;struck=false;impactPoint=hit.point;
        }
        // Hold the target in world space through impact, then follow the next aim.
        float lift=0,recoil=0,sweep=0,tension=0,contact=0;
        bool impact=false;
        if(strokeTime>=0){
            strokeTime+=dt;
            float u=strokeTime/Stroke;
            float phase=u<.46f?.54545f*u/.46f:Mathf.Lerp(.54545f,1,(u-.46f)/.22f);
            motion=FieldCapture.Read(false,phase);
            lift=motion.rise*(1-Ease(.59f,.68f,u));
            contact=Ease(.43f,.68f,u)*(1-Ease(.71f,1,u));
            tension=Ease(.02f,.5f,u)*(1-Ease(.72f,1,u));
            recoil=Ease(.68f,.78f,u)*(1-Ease(.78f,1,u));
            if(u>=.68f&&!struck){
                struck=impact=true;lift=0;contact=1;recoil=0;
                Dig(impactPoint);
            }
        }
        bool locked=strokeTime>=0&&(!struck||impact);
        var target=transform.InverseTransformPoint(locked?impactPoint:hit.point);
        // Camera-space work plane keeps the fist out of deep cavities.
        float plane=Mathf.Min(4.15f,target.z*.80f);
        target*=plane/target.z;
        aim=aim==Vector3.zero||impact?target:Vector3.Lerp(aim,target,1-Mathf.Exp(-dt*28));
        float size=plane*.195f;
        var tip=aim;
        if(brushing){
            pressure=Mathf.MoveTowards(pressure,held?1:0,dt*9);
            brushTime=Mathf.Repeat(brushTime+dt*1.35f*pressure,1);
            motion=FieldCapture.Read(true,brushTime);
            sweep=-motion.side*pressure;
            float speed=motion.rise*pressure;
            Vector3 offset=new Vector3(.118f*sweep,.073f*sweep+.047f*speed,-.041f*motion.depth*pressure);
            tip+=size*offset;
            tool.localRotation=Quaternion.Euler(3*speed+motion.tilt*pressure*3,6*sweep,-9*sweep-3*speed);
            tension=pressure*(.5f+.24f*motion.depth);
            next-=dt;
            if(held&&next<=0){
                var strokeRay=new Ray(transform.position,transform.TransformDirection(tip.normalized));
                if(surface.Raycast(strokeRay,out var soilHit,24))Dig(soilHit.point);
                next=.084f;
            }
        }else{
            Damping(dt,tension,impact);
            recoil+=shock;
            float angle=lift*.64f+.36f*motion.tilt*Ease(0,.2f,lift);
            var grip=PickEye+PickAxis*.779f;
            var rot=Quaternion.Euler(-8*lift,-24*lift-4*recoil,-27*angle-4*recoil);
            var travel=new Vector3(.13f*lift+.09f*motion.side*lift,.205f*lift+.037f*recoil,-.11f*lift+.19f*motion.depth*lift-.08f*recoil);
            tip+=size*(grip-rot*grip+travel);
            tool.localRotation=rot;
            if(strokeTime>=Stroke)strokeTime=-1;
        }
        float idle=(1-pressure)*(1-contact)*(1-lift)*(1-recoil);
        tip+=size*idle*new Vector3(.012f*Mathf.Sin(Time.time*1.8f),.034f+.014f*Mathf.Sin(Time.time*2.3f),-.055f);
        tool.localPosition=tip;
        tool.localScale=Vector3.one*size;
        if(brushing)Damping(dt,tension,false);
        PoseHand(tool,gripForce,lift,sweep);
    }
    void FieldBag(float w,float h){
        float x=w/2-302,y=h/2-177;
        Box(x,y,604,354,ink);Box(x,y,604,4,gold);
        Label(x,y+17,604,50,"발굴 가방    /    "+FossilCollection.InBag+"점",25,gold);
        for(int i=0;i<3;i++){
            Box(x+32,y+78+i*61,540,53,new Color(.1f,.23f,.22f));
            Label(x+40,y+78+i*61,520,53,names[i]+"     ·     "+(!FossilCollection.Has(i)?"미발굴":FossilCollection.Mounted(i)?"박물관 전시 중":"가방 보관 중"),20,Color.white);
        }
        Label(x,y+274,604,56,"B   닫기       /       M   박물관으로 이동",19,gold);
    }
}
}
