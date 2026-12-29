using UnityEngine;
using System.Collections.Generic;

namespace HanbitPlans {
[RequireComponent(typeof(R2Walker))]
public sealed class FirstEncounter : MonoBehaviour {
    // All thresholds follow the visitor. Looking around and walking back are always allowed.
    [Header("Rev C • D02")]
    [SerializeField] Transform leftLeaf, leftTrim, rightLeaf, rightTrim;
    [SerializeField] BoxCollider threshold;
    public Transform ExhibitRex => rex.t;
    bool fossilPath;
    float initialFov;
    bool passed;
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
    Material red,amber;
    
    public bool MetRex {get;private set;}
    public bool MetA {get;private set;}
    public bool MetB {get;private set;}
    public bool Ate {get;private set;}
    public bool Roared {get;private set;}
    public bool Measured {get;private set;}
    public bool Ready {get;private set;}
    public bool AtExhibit => near;
    static float Ease(float a,float b,float x) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
    // Visitors use vertex poses. Dinosaurs bind their own runtime skeletons.
    sealed class Pose {
        public Transform t;
        public Mesh mesh;
        public DinosaurRig rig;
        public Vector3[] rest,v;
        readonly Vector3[] baseNormals,posedNormals;
        readonly int[] moving;
        public float[] weights;
        Renderer face;
        MaterialPropertyBlock props;
        Vector4 eyes,lips;
        Quaternion attention=Quaternion.identity;
        float phaseSeed,interest,flinch,bodyYaw;
        Vector2 gaze;
        void SetupFace(string id){
            switch(id){
                case "realistic-man": eyes=new Vector4(161,238,159,17);lips=new Vector4(238,38,6,0);break;
                case "realistic-boy": eyes=new Vector4(148,254,205,23);lips=new Vector4(272,40,7,1);break;
                case "woman-with-long-black-hair": eyes=new Vector4(163,242,158,18);lips=new Vector4(227,26,8,2);break;
                case "young-girl-character": eyes=new Vector4(130,263,218,28);lips=new Vector4(306,42,13,3);break;
                case "realistic-person": eyes=new Vector4(157,243,199,16);lips=new Vector4(276,32,7,4);break;
                default:return;
            }
            face=t.GetComponent<Renderer>(); props=new MaterialPropertyBlock();
            face.GetPropertyBlock(props);
            props.SetVector("_Eyes",eyes);props.SetVector("_Lips",lips);
            phaseSeed=Mathf.Repeat(t.position.x*.37f+t.position.z*.23f,1);
            bodyYaw=t.eulerAngles.y;
        }
        public void Watch(Vector3 target,float dt,float since,float focus,bool guide,float delight){
            if(!face)return;
            float clock=Time.time+phaseSeed*19;
            bool young=lips.w==1||lips.w==3;
            float r=since-.09f-phaseSeed*.23f;
            float shock=Ease(0,.13f,r)*(1-Ease(.22f,1.14f,r));
            flinch=shock*(young?1:.68f);
            interest=focus;
            Vector3 delta=target-t.TransformPoint(new Vector3(0,(2020-eyes.z)/2000,.04f));
            if(!guide){
                float diff=Mathf.DeltaAngle(bodyYaw,Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg);
                t.rotation=Quaternion.RotateTowards(t.rotation,Quaternion.Euler(0,bodyYaw+Mathf.Clamp(diff*.42f,-37,37),0),dt*41);
            }
            Vector3 d=t.InverseTransformDirection(delta);
            float yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
            float up=Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg;
            float scan=Ease(.67f,.89f,Mathf.Sin(clock*1.21f));
            float lift=Mathf.Clamp(up*.81f-4*scan+flinch*6, -17,young?33:31);
            var aim=Quaternion.Euler(-lift,Mathf.Clamp(yaw*.81f+3*scan,-51,51),2*Mathf.Sin(clock*1.3f)+flinch*4);
            attention=Quaternion.Slerp(attention,aim,1-Mathf.Exp(-dt*(shock>0?14:6)));
            var local=Quaternion.Inverse(attention)*d;
            float flick=Mathf.Sin(Mathf.Floor(clock*1.7f)*36.4f);
            var goal=new Vector2(-Mathf.Atan2(local.x,local.z)*.85f+.042f*flick,
                -local.normalized.y*.72f+.068f*scan);
            gaze=Vector2.Lerp(gaze,Vector2.ClampMagnitude(goal,.29f)*focus,1-Mathf.Exp(-dt*27));
            float blink=Mathf.Repeat(clock,3.1f+phaseSeed*2.4f);
            float shut=Mathf.Max(Ease(0,.063f,blink)*(1-Ease(.068f,.182f,blink)),Ease(0,.05f,r)*(1-Ease(.08f,.21f,r)));
            float smile=(.14f+delight*(young?.8f:.44f)+.12f*Mathf.Sin(clock*1.6f))*(1-shock);
            props.SetVector("_React",new Vector4(gaze.x,gaze.y,shut,shock));
            props.SetFloat("_Smile",smile);
            face.SetPropertyBlock(props);
            if(!guide)Head(new Vector3(0,young?.785f:.81f,0),attention,new Vector3(0,.002f*Mathf.Sin(clock*2),-.015f*flinch));
        }
        static readonly int ChewId=Shader.PropertyToID("_Chew");
        static readonly int SkullId=Shader.PropertyToID("_Skull");
        public void Masticate(Quaternion rotation,bool small,float attentionWeight){
            float time=Time.time;
            float cycle=time*(small?4.55f:3.34f)+(small?.54f:2.72f)+.34f*Mathf.Sin(time*.94f);
            float activity=Ease(-.78f,.12f,Mathf.Sin(time*(small?.76f:.58f)+(small?.44f:2.88f)));
            float strength=(.18f+.82f*activity)*(1-.17f*attentionWeight);
            float open=Ease(-.84f,.94f,Mathf.Sin(cycle))*strength;
            float lip=Ease(-.82f,.98f,Mathf.Sin(cycle+.39f))*strength;
            float cheek=Ease(.03f,.96f,-Mathf.Sin(cycle-.36f))*strength;
            float restPhase=Mathf.Repeat(time*(small?.76f:.58f)+(small?.44f:2.88f),2*Mathf.PI);
            float swallow=Ease(3.93f,5.03f,restPhase);
            rig.Step((small?-5.33f:4.76f)*open,.009f*lip,cheek,0);
            props.SetVector(ChewId,new Vector4(open,lip,cheek,swallow));
            props.SetVector(SkullId,new Vector4(rotation.x,rotation.y,rotation.z,rotation.w));
            face.SetPropertyBlock(props);
        }
        public Pose(Transform root,int kind){
            t=root;
            var f=t.GetComponent<MeshFilter>();
            if(kind==0)SetupFace(f.sharedMesh.name);

            mesh=f.mesh;mesh.MarkDynamic();
            if(kind>0){
                rig=new DinosaurRig(t,mesh,kind);
                face=rig.skin;props=new MaterialPropertyBlock();face.GetPropertyBlock(props);
                return;
            }
            baseNormals=mesh.normals;posedNormals=(Vector3[])baseNormals.Clone();
            rest=mesh.vertices;v=(Vector3[])rest.Clone();weights=new float[v.Length];
            for(int i=0;i<v.Length;i++){
                var p=v[i];
                weights[i]=lips.w==3||lips.w==1?Ease(.744f,.823f,p.y):Ease(.78f,.87f,p.y);
            }
            var region=new List<int>();
            for(int i=0;i<weights.Length;i++)if(weights[i]>0)region.Add(i);
            moving=region.ToArray();
        }
        public void Commit(){mesh.vertices=v;mesh.normals=posedNormals;mesh.RecalculateBounds();}
        public void Head(Vector3 pivot,Quaternion motion,Vector3 offset){
            foreach(int i in moving){
                float w=weights[i];
                posedNormals[i]=Vector3.Lerp(baseNormals[i],motion*baseNormals[i],w).normalized;
                var a=rest[i]-pivot;
                v[i]=rest[i]+(motion*a-a+offset)*w;
            }
            Commit();
        }
        public void Walk(float phase,float speed,float point,bool small){
            float stride=Mathf.Sin(phase)*speed;
            var tilt=Quaternion.Slerp(Quaternion.AngleAxis(-21*point,Vector3.right),attention,interest);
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
                posedNormals[j]=Vector3.Lerp(baseNormals[j],tilt*baseNormals[j],weights[j]).normalized;
                v[j]=Vector3.Lerp(q,neck+tilt*(p-neck),weights[j]);
            }
            Commit();
        }
    }
    internal SkinnedMeshRenderer NurserySource(bool big)=>(big?titan:diplo).rig.skin;

    Pose Bind(Transform t,int kind){
        if(!t || !t.GetComponent<MeshFilter>())throw new System.InvalidOperationException("R3 model missing");
        var p=new Pose(t,kind);all.Add(p);return p;
    }
    void Start(){
        fossilPath=transform.Find("01_FossilPath")!=null;
        walk=GetComponent<R2Walker>();player=walk.player.transform;last=player.position;walk.MoveSpeed=1.55f;
        var visitors=transform.Find("04_Visitors");
        adult=Bind(visitors.Find("Guide man"),0);child=Bind(visitors.Find("Guide boy"),0);
        if(!leftLeaf || !rightLeaf || !leftTrim || !rightTrim || !threshold)
            throw new System.InvalidOperationException("R3 D02 door references missing");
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
        rexSkin=rex.rig.skin;rexState=new MaterialPropertyBlock();
        rexSkin.GetPropertyBlock(rexState);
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
        if(fossilPath&&GameObject.Find("Visitor services"))gameObject.AddComponent<MuseumVisit>();
        Ready=true;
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
    // The aperture is built into the rock. Keep the view manually steerable.
    void FrameFirstVisit(float z){
        if(passed || walk.eye.stereoEnabled)return;
        float offset=z-threshold.transform.position.z;
        if(fossilPath){
            float focusNear=Ease(-4,-2.8f,offset)*(1-Ease(.5f,4.8f,offset));
            walk.eye.fieldOfView=Mathf.Lerp(initialFov,Mathf.Min(41,initialFov),focusNear);
            walk.FramePitch(12*Ease(-31,-23,z)*(1-Ease(-8.5f,-5,z))+2.5f*focusNear);
            if(offset>=5 && DoorOpen)passed=true;
            return;
        }
        float focus=Ease(-10,-3,offset)*(1-Ease(.1f,4.5f,offset));
        float slope=Ease(-13,-3,offset)-Ease(1.35f,4.9f,offset);
        walk.eye.fieldOfView=Mathf.Lerp(initialFov,Mathf.Min(32f,initialFov),focus);
        walk.FramePitch(17.35f*slope);
        if(offset>=4.9f && DoorOpen)passed=true;
    }
    public static float PorchHeight(float z){
        if(z< -26.89f || z>=-22)return 0;
        if(z< -25.75f)return .1f*(1+Mathf.Floor((z+26.89f)/.38f));
        return Mathf.Min(.3f,(-22-z)*.15f);
    }
    public static float CaveX(float z){
        if(z< -22.3f)return 0;
        if(z< -18.84f)return 2.74f*Ease(-22.3f,-18.84f,z);
        if(z< -15.1f)return 2.74f*(1-Ease(-18.84f,-15.1f,z));
        return -.22f*Ease(-15.1f,-14.15f,z)*(1-Ease(-14.15f,-12.65f,z));
    }
    void FossilVisitors(float dt){
        float now=Time.timeSinceLevelLoad;
        float old=guideZ;
        float zLimit=DoorOpen?-5.15f:-15.56f;
        float slope=(CaveX(guideZ+.1f)-CaveX(guideZ-.1f))*5;
        guideZ=Mathf.MoveTowards(guideZ,zLimit,dt*1.12f/Mathf.Sqrt(1+slope*slope));
        float stride=(guideZ-old)*Mathf.Sqrt(1+slope*slope);
        float k=Mathf.Clamp01(stride/Mathf.Max(.001f,dt));
        stepPhase+=stride*5.9f;
        float file=Ease(-15.56f,-13.31f,guideZ)*(1-Ease(-7.9f,-6,guideZ));
        float lane=Mathf.Lerp(-1.51f,-.62f,Ease(-29,-23,guideZ));
        lane=Mathf.Lerp(lane,-1.37f,Ease(-17.5f,-15.56f,guideZ));
        lane=Mathf.Lerp(lane,-.395f,file)-2.15f*Ease(-7.95f,-5.15f,guideZ);
        float wait=(!DoorOpen ? Ease(-16.6f,-15.56f,guideZ) : 0);
        float look=.5f+.5f*Mathf.Sin(now*1.45f);
        arm=Mathf.MoveTowards(arm,guideZ>=-5.2f?1:wait*look,.66f*dt);
        for(int i=0;i<2;i++){
            bool kid=i==1;
            var pose=kid?child:adult;
            float z=guideZ-(kid?0:.82f*file);
            float x=CaveX(z)+lane+(kid?.32f:-.32f)*(1-file);
            pose.t.position=new Vector3(x,PorchHeight(z),z);
            float turn=Mathf.Atan2(CaveX(z+.3f)-CaveX(z-.3f),.6f)*Mathf.Rad2Deg;
            turn+=wait*(52+look*13)+Ease(-7.7f,-5.2f,z)*28;
            pose.t.rotation=Quaternion.RotateTowards(pose.t.rotation,Quaternion.Euler(0,turn,0),dt*97);
            pose.Walk(stepPhase+(kid?.42f:0),k,arm,kid);
        }
    }
    static float FloorY(float z) => 1.10f*Mathf.Clamp01((-8.5f-z)/3.5f);
    static float PathX(float z){
        if(z< -21)return Mathf.Lerp(-1.51f,-.72f,Ease(-29,-21,z));
        return Mathf.Lerp(-.72f,-1.55f,Ease(-8.5f,-5,z));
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
        // Single file on the left through the narrow passage.
        float file=Ease(-18,-15.8f,guideZ)*(1-Ease(-8.5f,-6.2f,guideZ));
        float adultZ=guideZ-.65f*file;
        adult.t.position=new Vector3(Mathf.Lerp(x-.24f,-.59f,file),FloorY(adultZ),adultZ);
        child.t.position=new Vector3(Mathf.Lerp(x+.24f,-.535f,file),FloorY(guideZ),guideZ);
        adult.Walk(stepPhase,speed,arm,false);child.Walk(stepPhase,speed,arm,true);
        if(arm!=oldArm)foreach(var a in audience)a.Head(new Vector3(0,.8f,0),Quaternion.Euler(-18*arm,0,0),Vector3.zero);
    }
    static bool Close(Vector3 p,float x,float h,float z,float radius){
        return Mathf.Abs(p.y-h)<.55f && (new Vector2(p.x-x,p.z-z)).sqrMagnitude<radius*radius;
    }
    Renderer rexSkin;
    MaterialPropertyBlock rexState;
    float nextBlink=4.1f;
    static float Pulse(float t,float attack,float hold,float end){
        return Ease(0,attack,t)*(1-Ease(hold,end,t));
    }
    void AnimateRex(Quaternion turn){
        float now=Time.time,roar=now-called;
        if(now>nextBlink+.32f)nextBlink=now+3.9f+1.65f*Mathf.Sin(now*2.31f);
        float blink=Mathf.Max(Pulse(now-nextBlink,.084f,.126f,.284f),Pulse(roar-.04f,.074f,.12f,.26f));
        float callOpen=Pulse(roar,.19f,.69f,1.64f);
        float bite=eating?Pulse(feedClock-1.08f,.21f,.35f,.65f)+.48f*Pulse(feedClock-1.67f,.16f,.25f,.54f):0;
        float prepare=eating?Pulse(feedClock-.34f,.54f,.72f,.93f):0;
        float phase=now*1.47f+.22f*Mathf.Sin(.61f*now);
        float close=15.4f+1.85f*Mathf.Sin(phase-.4f)+.46f*Mathf.Sin(now*3.67f);
        close=Mathf.Lerp(close,1.2f+1.1f*Mathf.Sin(roar*14),Mathf.Max(callOpen,prepare));
        close=Mathf.Lerp(close,32,bite);
        float tongue=.013f+.012f*Mathf.Sin(phase-.8f)+callOpen*.042f;
        if(eating){
            tongue+=.061f*Pulse(feedClock-.84f,.21f,.28f,.43f)+.025f*Pulse(feedClock-1.48f,.24f,.31f,.62f);
            blink=Mathf.Max(blink,Pulse(feedClock-1.12f,.092f,.17f,.36f));
        }
        rex.rig.Step(-close,tongue,close/32f,roar);
        rexState.SetVector("_Action",new Vector4(close*Mathf.Deg2Rad,tongue,blink,roar));
        rexState.SetVector("_Turn",new Vector4(turn.x,turn.y,turn.z,turn.w));
        rexSkin.SetPropertyBlock(rexState);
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
        if(walk.enabled)FrameFirstVisit(p.z);
        if(fossilPath)FossilVisitors(dt);else Family(p,dt);
        blend=Mathf.MoveTowards(blend,Ease(-13,-8,p.z),dt*.75f);reveal.intensity=blend*.73f;
        near=p.z>=(fossilPath?-7.6f:-8.3f) && p.z< -2.8f && Mathf.Abs(p.x)<7.5f && p.y<1;
        if(!near && showLength){showLength=false;ruler.SetActive(false);}
        still=near && moved<.008f ? still+dt:0;
        if(near && still>.52f && !MetRex){MetRex=true;sound.PlayOneShot(breath,.39f);}
        if(near&&walk.enabled){
            if(Input.GetKeyDown(KeyCode.F))Feed();
            if(Input.GetKeyDown(KeyCode.R))Roar();
            if(Input.GetKeyDown(KeyCode.M))Measure();
        }
        float before=nod;
        nod=Mathf.MoveTowards(nod,near && (MetRex||eating)?1:0,dt*.6f);
        float eatingBend=eating?Mathf.Sin(Mathf.Clamp01(feedClock/2.4f)*Mathf.PI):0;
        var eyePoint=new Vector3(-4.75f,2.74f,-.36f);
        var target=rex.t.TransformPoint(eyePoint);
        Quaternion headTurn=Quaternion.identity;
        if(nod>0 || before>0){
            float w=Ease(0,1,nod);
            float yaw=Mathf.Clamp(42+(p.x+4)*2,28,60);
            var turn=Quaternion.Euler(0,-yaw*w,0)*Quaternion.AngleAxis(w*(9+6*eatingBend),Vector3.forward);
            var pivot=new Vector3(-2.65f,2.8f,0);
            var offset=new Vector3(.06f,-.09f,-.23f)*w;
            headTurn=turn;
            rex.rig.Head(turn,offset);
            target=rex.t.TransformPoint(pivot+turn*(eyePoint-pivot)+offset+rex.rig.BodyOffset);
            if(eating){
                var mouth=rex.t.TransformPoint(pivot+turn*(new Vector3(-5.63f,1.93f,.12f)-pivot)+offset+rex.rig.BodyOffset);
                float u=Ease(.15f,1.22f,feedClock);
                food.transform.position=Vector3.Lerp(launch,mouth,u)+Vector3.up*Mathf.Sin(u*Mathf.PI)*1.1f;
                if(feedClock>=1.22f && food.activeSelf){food.SetActive(false);sound.PlayOneShot(bite,.55f);Ate=true;}
                feedClock+=dt;if(feedClock>=2.4f)eating=false;
            }
        }
        AnimateRex(headTurn);
        if(fossilPath){
            if(eating && food.activeSelf)target=Vector3.Lerp(target,food.transform.position,.65f*Ease(0,.38f,feedClock));
            float since=Time.time-called;
            float joy=eating?1:nod*.51f;
            float focus=Ease(-9,-5.5f,guideZ);
            adult.Watch(target,dt,since,focus,true,joy);
            child.Watch(target,dt,since,focus,true,joy);
            foreach(var guest in audience)
                if((guest.t.position-player.position).sqrMagnitude<225)guest.Watch(target,dt,since,1,false,joy);
        }
        if(eating && !near){food.SetActive(false);eating=false;}
        bool a=Close(p,12.65f,5.42f,23.4f,3.4f),b=Close(p,-17.54f,10.084f,31.6f,2.9f);
        if((a&&!MetA)||(b&&!MetB))sound.PlayOneShot(breath,.34f);
        MetA|=a;MetB|=b;
        Greet(diplo,ref lookA,a,dt,new Vector3(8,6,0),-14,.23f);
        Greet(titan,ref lookB,b,dt,new Vector3(-13,8,0),-13,-.25f);
    }
    void Greet(Pose pose,ref float amount,bool active,float dt,Vector3 pivot,float yaw,float dz){
        bool small=pose==diplo;
        if(!active&&amount<=0&&(player.position-pose.t.position).sqrMagnitude>1156)return;
        amount=Mathf.MoveTowards(amount,active?1:0,dt*(small?.65f:.46f));
        float w=Ease(0,1,amount);
        float phase=Time.time*(small?.84f:.59f)+(small?0:2.7f);
        float lift=Mathf.Sin(phase)+.24f*Mathf.Sin(phase*2.23f);
        var q=Quaternion.Euler(.62f*Mathf.Sin(phase*.77f),yaw*w+1.52f*Mathf.Sin(phase*.63f),
            (small?1:-1)*(1.23f*lift-2.1f*w));
        var offset=new Vector3(0,-.08f*w+.023f*lift,dz*w);
        pose.rig.Head(q,offset);
        pose.Masticate(q,small,w);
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
        foreach(var item in new Object[]{foot,breath,call,bite,red,amber})if(item)Destroy(item);
    }
}
}

