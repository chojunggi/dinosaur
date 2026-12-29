using UnityEngine;
namespace HanbitPlans {
// Built on the private runtime mesh so the original exhibits remain editable.
sealed partial class DinosaurRig {
    const int Tail=10, Links=8;
    readonly Transform[] bone;
    readonly Vector3[] bind;
    readonly Spring[] tissue=new Spring[Tail+Links];
    readonly Transform owner;
    readonly bool rex,big;
    readonly float sign,baseX,length;
    readonly Vector3 pivot,axis;
    public readonly SkinnedMeshRenderer skin;
    struct Spring {
        public float x,v;
        // Semi-implicit Euler with bounded substeps, force = active tension - elastic and viscous losses.
        public float Solve(float target,float mass,float stiffness,float damping,float dt){
            int count=Mathf.Max(1,Mathf.CeilToInt(dt*120));
            float h=dt/count;
            for(int k=0;k<count;k++){
                v+=(stiffness*(target-x)-damping*v)*h/mass;
                x+=v*h;
            }
            return x;
        }
    }
    void Joint(int index,string name,int parent,Vector3 point){
        var t=new GameObject(name).transform;
        t.SetParent(parent<0?owner:bone[parent],false);
        t.position=owner.TransformPoint(point);
        bind[index]=t.localPosition;bone[index]=t;
    }
    public DinosaurRig(Transform t,Mesh m,int kind){
        owner=t;rex=kind==1;big=kind==3;sign=kind==2?1:-1;
        int count=Tail+Links+(rex?2*StrideBones+6:4*StrideBones);
        bone=new Transform[count];bind=new Vector3[count];
        baseX=rex?1.06f:2.8f;length=rex?4.94f:big?14.7f:9.2f;
        pivot=rex?new Vector3(-2.65f,2.8f,0):big?new Vector3(-13,8,0):new Vector3(8,6,0);
        var hinge=rex?new Vector3(-3.91f,2.12f,.09f):big?new Vector3(-16.66f,10.69f,0):new Vector3(11.12f,6.19f,0);
        axis=rex?new Vector3(-.0345f,-.2152f,.5585f).normalized:Vector3.forward;
        Joint(0,"Pelvis",-1,Vector3.zero);
        Joint(1,"Cervical",0,pivot);
        Joint(2,"Skull",1,hinge+Vector3.up*.25f);
        Joint(3,"Mandible",2,hinge);
        Joint(4,rex?"Tongue":"Lower lip",3,hinge+Vector3.right*sign*.47f);
        Joint(5,"Thorax",0,new Vector3(rex?-1.58f:big?-9:1.36f,rex?2.6f:big?4.09f:3.6f,rex?.19f:0));
        for(int j=0;j<2;j++){
            float side=j==0?-1:1;
            Joint(6+j,"Shoulder "+j,5,bone[5].localPosition+new Vector3(sign*(rex?.42f:2.36f),0,side*.65f));
            Joint(8+j,"Adductor "+j,2,hinge+new Vector3(sign*.14f,0,side*.31f));
        }
        for(int j=0;j<Links;j++){
            float u=j/(float)Links;
            Joint(Tail+j,"Caudal "+(j+1),j==0?0:Tail+j-1,new Vector3(-sign*(baseX+length*u),rex?2.7f:big?4:2.85f,0));
        }
        BindLegs();
        var matrices=new Matrix4x4[bone.Length];
        for(int j=0;j<bone.Length;j++)matrices[j]=bone[j].worldToLocalMatrix*t.localToWorldMatrix;
        var vertices=m.vertices;var colors=m.colors32;var uv=m.uv;
        var weights=new BoneWeight[vertices.Length];
        for(int j=0;j<vertices.Length;j++)weights[j]=LimbWeights(vertices[j],Weight(vertices[j],rex?colors[j]:default,uv[j],hinge));
        m.bindposes=matrices;m.boneWeights=weights;
        var source=t.GetComponent<MeshRenderer>();
        skin=new GameObject("Articulated exhibit").AddComponent<SkinnedMeshRenderer>();
        skin.transform.SetParent(t,false);skin.sharedMaterials=source.sharedMaterials;
        skin.bones=bone;skin.rootBone=bone[0];skin.sharedMesh=m;skin.quality=SkinQuality.Bone4;
        var bounds=m.bounds;bounds.Expand(new Vector3(2,3,6));skin.localBounds=bounds;
        skin.shadowCastingMode=source.shadowCastingMode;skin.receiveShadows=source.receiveShadows;
        source.enabled=false;
    }
    static float S(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
    static BoneWeight Mix(int a,int b,float w){
        if(w>.5f)return new BoneWeight{boneIndex0=b,boneIndex1=a,weight0=w,weight1=1-w};
        return new BoneWeight{boneIndex0=a,boneIndex1=b,weight0=1-w,weight1=w};
    }
    static BoneWeight Blend(int a,float wa,int b,float wb,int c,float wc){
        if(wb>wa){(a,b)=(b,a);(wa,wb)=(wb,wa);}
        if(wc>wb){(b,c)=(c,b);(wb,wc)=(wc,wb);}
        if(wb>wa){(a,b)=(b,a);(wa,wb)=(wb,wa);}
        return new BoneWeight{boneIndex0=a,boneIndex1=b,boneIndex2=c,weight0=wa,weight1=wb,weight2=wc};
    }
    BoneWeight Weight(Vector3 p,Color32 c,Vector2 uv,Vector3 hinge){
        float x=sign*p.x;
        if(x< -baseX){
            float f=Mathf.Clamp01((-x-baseX)/length)*Links;
            int j=Mathf.Min(Links-1,(int)f);
            return Mix(j==0?0:Tail+j-1,Tail+j,f-j);
        }
        float neck=rex?S(2.2f,4.1f,x):big?S(11,15.8f,x):S(6,10,x);
        int side=p.z<0?0:1;
        if(neck>0){
            float d=x-sign*hinge.x;
            if(d<-.39f){
                float u=rex?S(2.2f,3.52f,x):neck;
                float root=(1-u)*(1-u);
                return Blend(0,root,1,2*u*(1-u),2,u*u);
            }
            float jaw,tip=0;
            if(rex){
                float h=Vector3.Dot(p-hinge,new Vector3(0,axis.z,-axis.y).normalized);
                jaw=S(-.065f,-.35f,h)*S(-.39f,.15f,d);
                if(c.r>127)jaw=x>=4.5f&&x<=5.04f?1:0;
                if(c.b>127&&uv.x>=.52f&&uv.x<=.72f&&uv.y<=.25f){jaw=1;tip=S(4.21f,4.83f,x);}
            }else{
                float u=x-(big?16.84f:11.29f);
                float h=p.y-(big?10.51f-.087f*u+.045f*Mathf.Sin(9*u):6.034f-.36f*u+.055f*Mathf.Sin(8*u));
                jaw=S(-.09f,.24f,d)*S(.023f,-.03f,h);
                tip=S(.25f,.65f,d)*S(-.115f,-.03f,h);
            }
            if(jaw>=.999f)return Mix(3,4,tip);
            float cheek=S(-.39f,.09f,d)*S(.55f,.18f,d)*S(.4f,.08f,Mathf.Abs(p.y-hinge.y))*S(.1f,.32f,Mathf.Abs(p.z));
            return Blend(2,(1-jaw)*(1-cheek),3,jaw,8+side,(1-jaw)*cheek);
        }
        if(!rex)x-=big?9:1.36f;
        float chest=(rex?S(-.38f,1.46f,x)*S(2.2f,1.82f,x):S(4.5f,1,Mathf.Abs(x)))*S(1.22f,rex?2.18f:3,p.y);
        float shoulder=S(1.22f,.24f,Mathf.Abs(x-(rex?1.98f:2.36f)))*S(.12f,.61f,Mathf.Abs(p.z))*S(1.4f,2.45f,p.y);
        if(rex)shoulder*=S(2.2f,1.96f,x);
        float total=Mathf.Max(chest,shoulder);
        return Blend(0,1-total,5,total-shoulder,6+side,shoulder);
    }
    Quaternion turn=Quaternion.identity;
    float lastYaw;
    public void Head(Quaternion rotation,Vector3 offset){
        turn=rotation;
        bone[1].localRotation=Quaternion.Slerp(Quaternion.identity,turn,.52f);
        bone[1].localPosition=bind[1]+offset*.52f;
        bone[2].localRotation=Quaternion.Inverse(bone[1].localRotation)*turn;
        bone[2].localPosition=Quaternion.Inverse(bone[1].localRotation)*(turn*bind[2]+offset*.48f);
    }
    // Correct the pivot of the morphed jaw without changing its bind pose.
    public void AlignJaw(Vector3 delta){
        bone[3].localPosition=bind[3]+delta-bone[3].localRotation*delta;
    }
    public void Step(float jaw,float tip,float activation,float roar){
        float t=Time.time,dt=Mathf.Min(Time.deltaTime,.1f);
        float mass=big?2.3f:rex?1:1.42f;
        float yaw=Mathf.DeltaAngle(0,turn.eulerAngles.y);
        float speed=Mathf.Clamp(Mathf.DeltaAngle(lastYaw,yaw)/Mathf.Max(dt,.001f),-65,65);
        lastYaw=yaw;
        bone[3].localRotation=Quaternion.AngleAxis(jaw,axis);
        bone[4].localPosition=bind[4]+Vector3.up*tissue[4].Solve(tip,.55f,205,16,dt);
        float phase=t*(rex?1.47f:big?.77f:1.07f)+(big?3:0)+.21f*Mathf.Sin(.61f*t);
        float inhale=.48f+.46f*Mathf.Sin(phase)-.084f*Mathf.Sin(phase*2);
        float expansion=tissue[5].Solve(inhale,mass*3,109,23,dt);
        bone[5].localScale=new Vector3(1,1+.021f*expansion,1+.057f*expansion);
        bone[5].localPosition=bind[5]+Vector3.up*(rex?.026f:.052f)*expansion;
        for(int j=0;j<2;j++){
            float side=j==0?-1:1;
            float force=.031f*Mathf.Sin(phase-.35f)+side*.00043f*speed;
            float pull=tissue[6+j].Solve(force,mass,145,14,dt);
            bone[6+j].localPosition=bind[6+j]+new Vector3(sign*.27f,.26f,side)*pull;
            float tension=tissue[8+j].Solve(.032f*activation+side*.00013f*speed,mass,282,22,dt);
            bone[8+j].localPosition=bind[8+j]+new Vector3(-sign*.23f,.31f,side)*tension;
        }
        WalkCycle(dt,mass);
        float wave=t*(rex?.91f:big?.54f:.73f);
        float drive=.19f*Mathf.Sin(gait*2*Mathf.PI)+Mathf.Sin(wave)+.23f*Mathf.Sin(wave*1.68f)+.005f*speed;
        if(rex)drive+=.66f*Mathf.Sin(4.4f*roar)*Mathf.Exp(-1.52f*roar);
        for(int j=0;j<Links;j++){
            float u=j/(float)Links;
            drive=tissue[Tail+j].Solve(drive,mass+u,103,14,dt);
            bone[Tail+j].localRotation=Quaternion.Euler(0,sign*drive*(rex?1.46f:big?.78f:1.15f),.19f*Mathf.Sin(wave*1.5f-u*2));
        }
    }
}
}

