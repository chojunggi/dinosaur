using UnityEngine;
using System.Collections.Generic;

namespace HanbitPlans {
[RequireComponent(typeof(R2Walker))]
public sealed class FirstEncounter : MonoBehaviour {
    // All thresholds follow the visitor. Looking around and walking back are always allowed.
    [Header("Rev C • D02")]
    [SerializeField] Transform leftLeaf, leftTrim, rightLeaf, rightTrim;
    [SerializeField] BoxCollider threshold;
    [SerializeField] Transform curtain, braid;
    Vector3 clothScale, braidScale;
    float initialFov;
    bool passed;
    public bool LegsOnly => DoorOpen && curtain.gameObject.activeSelf &&
                            curtain.localScale==clothScale && braid.localScale==braidScale;
    public bool Uncovered => !curtain.gameObject.activeSelf && !braid.gameObject.activeSelf;
    float opening;
    Quaternion leftRest,rightRest;
    public bool DoorOpen => opening>=1f && !threshold.enabled;
    public bool DoorClosed => opening<=0f && threshold.enabled;
    // One reveal per visit. The passage stays clear on the return trip.
    void OpenPassage(Vector3 p,float dt){
        if(opening>=1)return;
        if(opening==0 && p.z<threshold.transform.position.z-3f)return;
        opening=Mathf.Min(1f,opening+dt*.5f);
        float angle=Mathf.SmoothStep(0,94,opening);
        leftLeaf.localRotation=leftTrim.localRotation=leftRest*Quaternion.Euler(0,-angle,0);
        rightLeaf.localRotation=rightTrim.localRotation=rightRest*Quaternion.Euler(0,angle,0);
        if(opening>=1f)threshold.enabled=false;
    }
    R2Walker walk;
    Transform player;
    Pose adult,child,rex,diplo,titan;
    readonly List<Pose> audience=new List<Pose>();
    readonly List<Pose> all=new List<Pose>();
    AudioSource sound;
    AudioClip foot,breath,call,bite;
    Light reveal;
    Vector3 last;
    float guideZ,stepPhase,blend,arm,still,nod,lookA,lookB,feedClock=-1,called=-20,travel;
    bool settled,breathed,stomped,eating,showLength,near;
    GameObject food,ruler;
    Material red,amber,iris,pupil,glint;
    Transform lowerEye,upperEye;
    public bool MetRex {get;private set;}
    public bool MetA {get;private set;}
    public bool MetB {get;private set;}
    public bool Ate {get;private set;}
    public bool Roared {get;private set;}
    public bool Measured {get;private set;}
    public bool Ready {get;private set;}
    public bool AtExhibit => near;
    static float Ease(float a,float b,float x) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
    // R2 is a set of rigid scanned meshes. Move only weighted head/limb regions on private copies.
    sealed class Pose {
        public Transform t;
        public Mesh mesh;
        public Vector3[] rest,v;
        public float[] weights;
        public Pose(Transform root,int kind){
            t=root;
            var f=t.GetComponent<MeshFilter>();
            mesh=f.mesh;mesh.MarkDynamic();
            rest=mesh.vertices;v=(Vector3[])rest.Clone();weights=new float[v.Length];
            for(int i=0;i<v.Length;i++){
                var p=v[i];
                if(kind==1)weights[i]=Ease(-2.2f,-4.1f,p.x);
                else if(kind==2)weights[i]=Ease(6,10,p.x);
                else if(kind==3)weights[i]=Ease(-11,-15.8f,p.x);
                else weights[i]=Ease(.78f,.89f,p.y);
            }
        }
        public void Commit(){mesh.vertices=v;mesh.RecalculateBounds();}
        public void Head(Vector3 pivot,Quaternion motion,Vector3 offset){
            for(int i=0;i<v.Length;i++){
                float w=weights[i];if(w<=0)continue;
                var a=rest[i]-pivot;
                v[i]=rest[i]+(motion*a-a+offset)*w;
            }
            Commit();
        }
        public void Walk(float phase,float speed,float point,bool small){
            float stride=Mathf.Sin(phase)*speed;
            var tilt=Quaternion.AngleAxis(-21*point,Vector3.right);
            for(int j=0;j<v.Length;j++){
                var p=rest[j];float side=Mathf.Sign(p.x);
                float leg=Ease(.47f,.055f,p.y);
                var q=p;
                q.z+=side*stride*leg*.128f;
                q.y+=leg*Mathf.Max(0,-side*Mathf.Cos(phase))*speed*.045f;
                float armWeight=Ease(.102f,.155f,Mathf.Abs(p.x))*Ease(.78f,.44f,p.y);
                bool inner=small?side<0:side>0;
                if(inner){
                    q.x+=side*armWeight*(small ? -.028f:0f);
                    q.y+=armWeight*(small ? .233f:-.015f);
                    q.z+=armWeight*.015f;
                }else{
                    q.z-=side*stride*.093f*armWeight;
                    if(small){
                        var joint=new Vector3(.13f,.735f,0);
                        q=Vector3.Lerp(q,joint+Quaternion.AngleAxis(-122f,Vector3.right)*(p-joint),armWeight*point);
                    }
                }
                var neck=new Vector3(0,.8f,0);
                v[j]=Vector3.Lerp(q,neck+tilt*(p-neck),weights[j]);
            }
            Commit();
        }
    }
    Pose Bind(Transform t,int kind){
        if(!t || !t.GetComponent<MeshFilter>())throw new System.InvalidOperationException("R3 model missing");
        var p=new Pose(t,kind);all.Add(p);return p;
    }
    void Start(){
        walk=GetComponent<R2Walker>();player=walk.player.transform;last=player.position;walk.MoveSpeed=1.55f;
        var visitors=transform.Find("04_Visitors");
        adult=Bind(visitors.Find("Guide man"),0);child=Bind(visitors.Find("Guide boy"),0);
        if(!leftLeaf || !rightLeaf || !leftTrim || !rightTrim || !threshold)
            throw new System.InvalidOperationException("R3 D02 door references missing");
        if(!curtain || !braid)throw new System.InvalidOperationException("Missing E01 reveal");
        clothScale=curtain.localScale;braidScale=braid.localScale;
        initialFov=walk.eye.fieldOfView;
        leftRest=leftLeaf.localRotation;rightRest=rightLeaf.localRotation;
        guideZ=adult.t.position.z;
        foreach(Transform t in visitors)
            if(t!=adult.t && t!=child.t && t.position.z<0 && t.GetComponent<MeshFilter>())audience.Add(Bind(t,0));
        foreach(Transform t in transform.Find("03_Dinosaurs")){
            var f=t.GetComponent<MeshFilter>();if(!f)continue;
            switch(f.sharedMesh.name.ToLowerInvariant()){
                case "tyrannosaurus": rex=Bind(t,1);break;
                case "diplodocus":diplo=Bind(t,2);break;
                case "argentinosaurus":titan=Bind(t,3);break;
            }
        }
        if(rex==null||diplo==null||titan==null)throw new System.InvalidOperationException("R3 needs all three dinosaurs");
        sound=walk.eye.gameObject.AddComponent<AudioSource>();sound.playOnAwake=false;sound.spatialBlend=0;
        foot=MakeSound(0,.45f);breath=MakeSound(1,2.1f);call=MakeSound(2,2.4f);bite=MakeSound(3,.38f);
        var key=new GameObject("Reveal light");key.transform.SetParent(transform,false);
        key.transform.position=new Vector3(-3,5,-3);reveal=key.AddComponent<Light>();
        reveal.color=new Color(1,.82f,.56f);reveal.range=9;reveal.intensity=0;
        red=new Material(Shader.Find("Standard")){color=new Color(.73f,.15f,.065f)};
        amber=new Material(Shader.Find("Standard")){color=new Color(1,.64f,.16f)};
        amber.EnableKeyword("_EMISSION");amber.SetColor("_EmissionColor",new Color(.6f,.26f,.02f));
        food=Prop(PrimitiveType.Sphere,"Feed",transform,red,new Vector3(.34f,.21f,.28f));food.SetActive(false);
        ruler=new GameObject("12 metres");ruler.transform.SetParent(transform,false);
        Prop(PrimitiveType.Cube,"12 m",ruler.transform,amber,new Vector3(12,.018f,.055f)).transform.position=new Vector3(0,.024f,-5.22f);
        for(int j=-6;j<=6;j++)
            Prop(PrimitiveType.Cube,"1 m",ruler.transform,amber,new Vector3(.04f,.02f,j%3==0 ? .5f:.22f)).transform.position=new Vector3(j,.024f,-5.22f);
        ruler.SetActive(false);
        iris=new Material(red){color=new Color(.39f,.23f,.07f)};
        pupil=new Material(red){color=new Color(.045f,.034f,.02f)};
        glint=new Material(red){color=Color.white};
        lowerEye=MakeEye(diplo,1); upperEye=MakeEye(titan,-1);
        Ready=true;
    }
    Transform MakeEye(Pose animal,float side){
        Transform root=new GameObject("Viewing side eye").transform;
        root.SetParent(animal.t,false);
        root.localPosition=side>0?new Vector3(11.06f,6.21f,.48f):new Vector3(-16.64f,10.8f,-.43f);
        Prop(PrimitiveType.Sphere,"Iris",root,iris,Vector3.one*.156f);
        Prop(PrimitiveType.Sphere,"Pupil",root,pupil,Vector3.one*.094f).transform.localPosition=new Vector3(0,0,.045f*side);
        Prop(PrimitiveType.Sphere,"Catchlight",root,glint,Vector3.one*.018f).transform.localPosition=new Vector3(0,.019f,.086f*side);
        return root;
    }
    static GameObject Prop(PrimitiveType type,string name,Transform parent,Material m,Vector3 scale){
        var o=GameObject.CreatePrimitive(type);o.name=name;o.transform.SetParent(parent,false);o.transform.localScale=scale;
        o.GetComponent<Collider>().enabled=false;o.GetComponent<Renderer>().sharedMaterial=m;return o;
    }
    // Short non-musical effects with a soft attack. A loud call requires explicit input.
    static AudioClip MakeSound(int type,float seconds){
        const int rate=22050;var data=new float[(int)(seconds*rate)];
        var rng=new System.Random(31+type);float noise=0,phase=0;
        for(int i=0;i<data.Length;i++){
            float t=i/(float)rate,u=t/seconds;
            noise=Mathf.Lerp(noise,(float)rng.NextDouble()*2-1,type==3 ? .32f:.065f);
            phase+=2*Mathf.PI*(type==0?64-26*u:87+23*Mathf.Sin(4*u)+4*Mathf.Sin(55*u))/rate;
            float env=type==0||type==3?Mathf.Exp(-6*u)*Mathf.Min(1,70*u):Mathf.Sin(Mathf.PI*u);
            float tone=type==1?0:Mathf.Sin(phase)*.47f+Mathf.Sin(2.04f*phase)*.18f;
            data[i]=Mathf.Clamp(env*(tone+noise*(type==0 ? .22f:1.55f)),-1,1);
        }
        var clip=AudioClip.Create("Encounter "+type,data.Length,1,rate,false);clip.SetData(data,0);return clip;
    }
    // The cloth is just behind the rail. Its hem masks the jaw and arms even
    // when looking sideways. Only lift after the child crosses the threshold.
    void FrameFirstVisit(float z){
        if(passed)return;
        float offset=z-threshold.transform.position.z;
        float lift=DoorOpen ? Ease(.3f,3.35f,offset):0f;
        var scale=new Vector3(1,Mathf.Lerp(1,.015f,lift),1);
        curtain.localScale=Vector3.Scale(clothScale,scale);
        braid.localScale=Vector3.Scale(braidScale,scale);
        bool down=lift<1;
        if(curtain.gameObject.activeSelf!=down){
            curtain.gameObject.SetActive(down);
            braid.gameObject.SetActive(down);
        }
        // Keep headset projection and tracking intact. No camera lock on desktop or touch.
        if(!walk.eye.stereoEnabled){
            float focus=Ease(-7,-3,offset)*(1-Ease(.3f,4.8f,offset));
            walk.eye.fieldOfView=Mathf.Lerp(initialFov,Mathf.Min(25f,initialFov),focus);
            if(focus>0 || !walk.enabled)walk.FramePitch(13f*focus);
        }
        if(offset>=4.8f && DoorOpen)passed=true;
    }
    static float PathX(float z){
        if(z< -21)return Mathf.Lerp(-1.51f,-.72f,Ease(-29,-21,z));
        return Mathf.Lerp(-.72f,-1.55f,Ease(-11.2f,-5,z));
    }
    void Family(Vector3 p,float dt){
        float prev=guideZ;
        float aim=Mathf.Min(-4.85f,p.z+Mathf.Lerp(6,3.1f,Ease(-35,-22,p.z)));
        if(!DoorOpen)aim=Mathf.Min(aim,threshold.transform.position.z-1f);
        guideZ=Mathf.MoveTowards(guideZ,Mathf.Max(guideZ,aim),dt*1.85f);
        float speed=Mathf.Min(1,(guideZ-prev)/Mathf.Max(dt,.001f));
        stepPhase+=(guideZ-prev)*5.5f;
        float oldArm=arm;arm=Mathf.MoveTowards(arm,guideZ> -5.1f?1:0,dt*.85f);
        if(settled && speed==0 && oldArm==arm) return;
        settled=speed==0;
        float x=PathX(guideZ);
        adult.t.position=new Vector3(x-.24f,0,guideZ);
        child.t.position=new Vector3(x+.24f,0,guideZ);
        adult.Walk(stepPhase,speed,arm,false);child.Walk(stepPhase,speed,arm,true);
        if(arm!=oldArm)foreach(var a in audience)a.Head(new Vector3(0,.8f,0),Quaternion.Euler(-18*arm,0,0),Vector3.zero);
    }
    static bool Close(Vector3 p,float x,float h,float z,float radius){
        return Mathf.Abs(p.y-h)<.55f && (new Vector2(p.x-x,p.z-z)).sqrMagnitude<radius*radius;
    }
    void LateUpdate(){
        if(!Ready)return;
        float dt=Mathf.Min(Time.deltaTime,.08f);Vector3 p=player.position;
        walk.MoveSpeed=Mathf.Lerp(1.55f,3.4f,Ease(-6,-1,p.z));
        float moved=Vector3.Distance(p,last);last=p;
        if(p.z< -11){
            travel+=moved;if(travel>.84f){travel=0;sound.PlayOneShot(foot,.18f);}
        }
        if(!breathed && p.z> -22){breathed=true;sound.PlayOneShot(breath,.29f);}
        if(!stomped && p.z> -17){stomped=true;sound.PlayOneShot(foot,.54f);}
        OpenPassage(p,Time.deltaTime);
        FrameFirstVisit(p.z);
        Family(p,dt);
        blend=Mathf.MoveTowards(blend,Ease(-13,-8,p.z),dt*.75f);reveal.intensity=blend*1.48f;
        near=p.z>=-8.3f && p.z< -2.8f && Mathf.Abs(p.x)<7.5f && p.y<1;
        if(!near && showLength){showLength=false;ruler.SetActive(false);}
        still=near && moved<.008f ? still+dt:0;
        if(near && still>.52f && !MetRex){MetRex=true;sound.PlayOneShot(breath,.39f);}
        if(near){
            if(Input.GetKeyDown(KeyCode.F))Feed();
            if(Input.GetKeyDown(KeyCode.R))Roar();
            if(Input.GetKeyDown(KeyCode.M))Measure();
        }
        float before=nod;
        nod=Mathf.MoveTowards(nod,near && (MetRex||eating)?1:0,dt*.6f);
        float eatingBend=eating?Mathf.Sin(Mathf.Clamp01(feedClock/2.4f)*Mathf.PI):0;
        if(nod>0 || before>0){
            float w=Ease(0,1,nod);
            float yaw=Mathf.Clamp(42+(p.x+4)*2,28,60);
            var turn=Quaternion.Euler(0,-yaw*w,0)*Quaternion.AngleAxis(w*(9+6*eatingBend),Vector3.forward);
            var pivot=new Vector3(-2.65f,2.8f,0);
            var offset=new Vector3(.06f,-.09f,-.23f)*w;
            rex.Head(pivot,turn,offset);
            if(eating){
                var mouth=rex.t.TransformPoint(pivot+turn*(new Vector3(-5.63f,1.93f,.12f)-pivot)+offset);
                float u=Ease(.15f,1.22f,feedClock);
                food.transform.position=Vector3.Lerp(launch,mouth,u)+Vector3.up*Mathf.Sin(u*Mathf.PI)*1.1f;
                if(feedClock>=1.22f && food.activeSelf){food.SetActive(false);sound.PlayOneShot(bite,.55f);Ate=true;}
                feedClock+=dt;if(feedClock>=2.4f)eating=false;
            }
        }
        if(eating && !near){food.SetActive(false);eating=false;}
        bool a=Close(p,12.65f,5.42f,23.4f,3.4f),b=Close(p,-17.54f,10.084f,31.6f,2.9f);
        if((a&&!MetA)||(b&&!MetB))sound.PlayOneShot(breath,.34f);
        MetA|=a;MetB|=b;
        Greet(diplo,ref lookA,a,dt,new Vector3(8,6,0),-14,.23f);
        Greet(titan,ref lookB,b,dt,new Vector3(-13,8,0),-13,-.25f);
    }
    void Greet(Pose pose,ref float amount,bool active,float dt,Vector3 pivot,float yaw,float dz){
        if(!active && amount<=0)return;
        amount=Mathf.MoveTowards(amount,active?1:0,dt*.65f);
        float w=Ease(0,1,amount);
        var q=Quaternion.Euler(0,yaw*w,0);
        var offset=new Vector3(0,-.08f*w,dz*w);
        pose.Head(pivot,q,offset);
        var centre=pose==diplo?new Vector3(11.06f,6.21f,.48f):new Vector3(-16.64f,10.80f,-.43f);
        Transform eye=pose==diplo?lowerEye:upperEye;
        eye.localPosition=pivot+q*(centre-pivot)+offset;
        var direction=pose.t.InverseTransformPoint(walk.eye.transform.position)-eye.localPosition;
        var forward=pose==diplo?Vector3.forward:Vector3.back;
        if(direction.sqrMagnitude>.001f)
            eye.localRotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(forward,direction.normalized),w);
    }
    Vector3 launch;
    public void Feed(){
        if(!near || eating)return;
        launch=walk.eye.transform.position+walk.eye.transform.forward*.65f-Vector3.up*.19f;
        food.transform.position=launch;food.SetActive(true);feedClock=0;eating=true;
    }
    public void Roar(){
        if(!near || Time.time-called<3)return;
        called=Time.time;Roared=true;sound.PlayOneShot(call,.47f);
    }
    public void Measure(){
        if(!near)return;
        showLength=!showLength;ruler.SetActive(showLength);Measured=true;
    }
    void OnGUI(){
        if(!near || !Ready || !walk.enabled)return;
        float unit=Mathf.Min(Screen.width/760f,Screen.height/500f);
        var style=new GUIStyle(GUI.skin.button){fontSize=Mathf.RoundToInt(20*unit)};
        float x=Screen.width*.5f-322*unit,y=Screen.height-76*unit;
        if(GUI.Button(new Rect(x,y,204*unit,58*unit),eating?"먹는 중":"먹이 주기  F",style))Feed();
        if(GUI.Button(new Rect(x+218*unit,y,204*unit,58*unit),"울음 듣기  R",style))Roar();
        if(GUI.Button(new Rect(x+436*unit,y,208*unit,58*unit),showLength?"눈금 끄기":"실제 크기  M",style))Measure();
        if(showLength)GUI.Label(new Rect(x,y-42*unit,644*unit,38*unit),"몸길이 12 m   ·   바닥 한 칸 1 m",style);
    }
    void OnDestroy(){
        foreach(var p in all)if(p.mesh)Destroy(p.mesh);
        foreach(var item in new Object[]{foot,breath,call,bite,red,amber,iris,pupil,glint})if(item)Destroy(item);
    }
}
}
