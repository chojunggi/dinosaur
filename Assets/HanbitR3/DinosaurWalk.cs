using UnityEngine;

namespace HanbitPlans {
sealed partial class DinosaurRig {
    const int StrideBones=7;
    const int Legs=Tail+Links;
    const float Tau=2*Mathf.PI;
    float gait;
    Leg[] legs;
    Spring settling;
    public Vector3 BodyOffset=>bone[0].localPosition;
    sealed class Leg {
        public int first;
        public Vector3 hip,knee,ankle,bend;
        public float upper,lower,phase,load,sole=float.PositiveInfinity,air;
        public bool front;
        public Vector3 goal;
        public Muscle extensor,flexor,calf;
    }

    // Reduced muscle-tendon unit. Length and velocity come from the two moving attachment points.
    // The normalized tension drives soft tissue only. Joint angles are solved by IK.
    struct Muscle {
        Vector3 origin,insertion;
        float rest,previous,active;
        Spring radial;
        public Muscle(Vector3 a,Vector3 b,Vector3 start,Vector3 end){
            this=default;
            origin=a-start;insertion=b-end;
            rest=Vector3.Distance(a,b);previous=1;
        }
        public float Solve(Transform a,Transform b,float command,float mass,float dt){
            float len=Vector3.Distance(a.TransformPoint(origin),b.TransformPoint(insertion))/rest;
            float velocity=Mathf.Clamp((len-previous)/Mathf.Max(.001f,dt),-2,2);
            previous=len;
            active=Mathf.Lerp(active,command,1-Mathf.Exp(-dt*(command>active?16:7)));
            float stretch=Mathf.Max(0,len-1.02f);
            float force=active*Mathf.Exp(-9*(len-1)*(len-1))*Mathf.Clamp(1+.36f*velocity,.38f,1.36f)+4*stretch*stretch;
            float radius=Mathf.Clamp(1/Mathf.Sqrt(Mathf.Max(.5f,len))-1+.082f*force,-.055f,.14f);
            return radial.Solve(radius,mass,214,21,dt);
        }
    }

    void BindLegs(){
        legs=new Leg[rex?2:4];
        if(rex){
            LegAt(0,new Vector3(-.43f,2.68f,-.8f),new Vector3(-1.2f,1.59f,-.96f),new Vector3(-.93f,.38f,-1.17f),0);
            LegAt(1,new Vector3(-.17f,2.7f,.91f),new Vector3(-.09f,1.62f,1),new Vector3(.58f,.38f,1.14f),.5f);
            for(int j=0;j<2;j++){
                int k=Legs+2*StrideBones+3*j;float z=j==0?-.34f:.79f;
                Joint(k,"Humerus "+j,0,new Vector3(-2.26f,2.24f,z));
                Joint(k+1,"Ulna "+j,k,new Vector3(-2.09f,1.78f,z));
                Joint(k+2,"Wrist "+j,k+1,new Vector3(-2.54f,1.43f,z));
            }
        }else if(big){
            for(int j=0;j<2;j++){
                float z=j==0?-1:1;
                LegAt(j,new Vector3(-7.29f,3.94f,z*1.09f),new Vector3(-7.65f,2.05f,z*1.2f),new Vector3(-6.86f,.61f,z*1.22f),j*.5f);
                LegAt(j+2,new Vector3(-10.87f,3.93f,z),new Vector3(-10.38f,2.06f,z*1.14f),new Vector3(-11.02f,.53f,z),.25f+j*.5f);
            }
        }else{
            LegAt(0,new Vector3(.46f,3.12f,-1.01f),new Vector3(.99f,1.61f,-1.57f),new Vector3(.63f,.43f,-1.56f),0);
            LegAt(1,new Vector3(-.75f,3.1f,.18f),new Vector3(-.46f,1.62f,.1f),new Vector3(-1.02f,.43f,.03f),.5f);
            LegAt(2,new Vector3(3.61f,3.13f,-.21f),new Vector3(3.38f,1.47f,-.31f),new Vector3(3.88f,.37f,-.39f),.25f);
            LegAt(3,new Vector3(2.73f,3.1f,1.28f),new Vector3(2.29f,1.53f,1.64f),new Vector3(2.83f,.37f,1.82f),.75f);
        }
    }

    void LegAt(int i,Vector3 a,Vector3 b,Vector3 c,float phase){
        int k=Legs+StrideBones*i;
        var l=legs[i]=new Leg{first=k,hip=a,knee=b,ankle=c,phase=phase,front=i>=2};
        l.upper=(a-b).magnitude;l.lower=(b-c).magnitude;
        l.bend=Vector3.ProjectOnPlane(b-a,c-a).normalized;
        Joint(k,l.front?"Scapula / humerus "+i:"Hip / femur "+i,0,a);
        Joint(k+1,l.front?"Elbow "+i:"Knee "+i,k,b);
        Joint(k+2,l.front?"Carpus "+i:"Ankle "+i,k+1,c);
        Joint(k+3,"Digits "+i,k+2,c+new Vector3(sign*.26f,-c.y*.68f,0));
        Joint(k+4,l.front?"Triceps "+i:"Femoral extensors "+i,k,(a+b)*.5f);
        Joint(k+5,l.front?"Biceps "+i:"Femoral flexors "+i,k,(a+b)*.5f);
        Joint(k+6,l.front?"Forearm flexors "+i:"Gastrocnemius "+i,k+1,(b+c)*.5f);
        var lever=Vector3.right*sign*l.upper*.22f;
        l.extensor=new Muscle(a+lever,b+lever*.38f+(c-b)*.14f,Vector3.zero,b);
        l.flexor=new Muscle(a-lever,b-lever*.4f+(c-b)*.12f,Vector3.zero,b);
        l.calf=new Muscle(b-lever*.65f,c-lever*.33f,a,c);
    }

    BoneWeight LimbWeights(Vector3 p,BoneWeight body){
        if(rex&&p.x< -1.94f&&p.x> -2.88f&&p.y<2.26f&&p.y>1.1f&&Mathf.Abs(p.z-.22f)>.36f){
            int k=Legs+2*StrideBones+(p.z<.2f?0:3);
            if(p.y>1.91f)return Mix(k,0,S(1.91f,2.26f,p.y));
            return p.y>1.59f?Mix(k,k+1,S(1.91f,1.59f,p.y)):Mix(k+1,k+2,S(1.59f,1.35f,p.y));
        }
        float closest=float.MaxValue;Leg l=null;
        foreach(var leg in legs){
            if(p.y>leg.hip.y)continue;
            var mid=p.y<leg.knee.y?Vector3.Lerp(leg.ankle,leg.knee,Mathf.InverseLerp(leg.ankle.y,leg.knee.y,p.y)):
                Vector3.Lerp(leg.knee,leg.hip,Mathf.InverseLerp(leg.knee.y,leg.hip.y,p.y));
            float d=new Vector2(mid.x-p.x,mid.z-p.z).sqrMagnitude;
            if(d<closest){closest=d;l=leg;}
        }
        if(l==null)return body;
        float radius=big?1.36f:rex?1.02f:1.16f;
        float top=S(l.hip.y,l.hip.y*.58f,p.y)*S(radius,radius*.52f,Mathf.Sqrt(closest));
        if(p.y<l.hip.y*.41f&&closest<radius*radius*1.68f)top=1;
        if(top<.001f)return body;
        int b=l.first;
        l.sole=Mathf.Min(l.sole,p.y);
        if(p.y<l.ankle.y*.83f)return Mix(b+2,b+3,S(.14f,.53f,sign*(p.x-l.ankle.x)));
        float band=rex?.48f:big?.83f:.62f;
        float knee=S(l.knee.y+band,l.knee.y-band,p.y);
        float ankle=S(l.ankle.y+.27f,l.ankle.y*.83f,p.y);
        if(knee>=1||ankle>0){
            float belly=.63f*S(l.knee.y-band,l.knee.y-band-.19f,p.y)*(1-ankle);
            return Blend(b+1,1-ankle-belly,b+2,ankle,b+6,belly);
        }
        var center=Vector3.Lerp(l.knee,l.hip,Mathf.InverseLerp(l.knee.y,l.hip.y,p.y));
        float side=sign*(p.x-center.x);
        float bellyWeight=.85f*S(.01f,.35f,Mathf.Abs(side))*S(l.knee.y+band,l.knee.y+band+.21f,p.y);
        if(knee>0)return Blend(b,top*(1-knee),b+1,top*knee,0,1-top);
        return Blend(b,top*(1-bellyWeight),b+(side>0?4:5),top*bellyWeight,0,1-top);
    }
    float Travel(float cycle){
        // A short out-and-back on the exhibit bed. Sample future stance midpoints for foot locks.
        return sign*(rex?.43f:big?.62f:.51f)*Mathf.Sin(Tau*cycle/4);
    }
    static readonly int Prints=Shader.PropertyToID("_ExhibitFeet");
    void WalkCycle(float dt,float mass){
        gait=Mathf.Repeat(gait+dt/(rex?2.36f:big?4.16f:3.32f),4);
        float swing=rex?.39f:.229f;
        float sway=0,load=0;
        foreach(var l in legs){
            float u=Mathf.Repeat(gait-l.phase,1);
            float k=Mathf.Clamp01(u/swing);
            float lift=Mathf.Sin(k*Mathf.PI);
            lift*=lift;
            float mid=gait-u+(1+swing)*.5f;
            float a=Travel(mid-1),b=Travel(mid);
            float height=(rex?.206f:big?.191f:.165f)*lift*(.57f+.43f*Mathf.Abs(b-a));
            l.air=height;
            l.goal=l.ankle+new Vector3(Mathf.Lerp(a,b,S(0,1,k)),height-l.sole,0);
            l.load=S(swing-.028f,swing+.054f,u)*(1-S(.91f,1,u));
            load+=l.load;
            sway+=(l.phase>=.5f?1:-1)*l.load;
        }
        float shift=settling.Solve(sway/Mathf.Max(1,load),mass,111,19,dt);
        var pelvis=new Vector3(Travel(gait),-.029f-(rex?.048f:.036f)*(.5f+.5f*Mathf.Cos(Tau*gait*(rex?2:4))),shift*(rex?.12f:.089f));
        // Constrain the pelvis to the reach of every planted limb before solving either knee.
        foreach(var l in legs){
            Vector3 d=l.hip+pelvis-l.goal;
            float reach=l.upper+l.lower-.003f;
            pelvis.y-=Mathf.Max(0,d.y-Mathf.Sqrt(Mathf.Max(0,reach*reach-d.x*d.x-d.z*d.z)));
        }
        bone[0].localPosition=pelvis;
        foreach(var l in legs){
            int b=l.first;
            var d=l.goal-pelvis-l.hip;
            float span=d.magnitude;
            float along=(l.upper*l.upper-l.lower*l.lower+span*span)/(2*span);
            float rise=Mathf.Sqrt(Mathf.Max(0,l.upper*l.upper-along*along));
            var upper=d.normalized*along+Vector3.ProjectOnPlane(l.bend,d).normalized*rise;
            var qa=Quaternion.FromToRotation(l.knee-l.hip,upper);
            var qb=Quaternion.FromToRotation(l.ankle-l.knee,d-upper);
            bone[b].localRotation=qa;
            bone[b+1].localRotation=Quaternion.Inverse(qa)*qb;
            bone[b+2].localRotation=Quaternion.Inverse(qb);
            float air=l.air;
            bone[b+3].localRotation=Quaternion.AngleAxis(-sign*air*22,Vector3.forward);
            float brace=l.load*.81f+.15f;
            float flex=l.extensor.Solve(bone[0],bone[b+1],brace,mass,dt);
            float curl=l.flexor.Solve(bone[0],bone[b+1],1-brace,mass,dt);
            float push=l.calf.Solve(bone[b],bone[b+2],.64f*l.load+air,mass,dt);
            Bulge(b+4,flex);Bulge(b+5,curl);Bulge(b+6,push);
        }
        if(rex){
            Shader.SetGlobalVector(Prints,new Vector4(legs[1].goal.x-legs[1].ankle.x,legs[0].goal.x-legs[0].ankle.x,
                legs[1].goal.y-legs[1].ankle.y,legs[0].goal.y-legs[0].ankle.y));
        }
        if(rex)for(int j=0;j<2;j++){
            int k=Legs+StrideBones*2+j*3;
            float pump=(j==0?1:-1)*Mathf.Sin(Tau*gait+.52f);
            bone[k].localRotation=Quaternion.AngleAxis(6*pump,Vector3.forward);
            bone[k+1].localRotation=Quaternion.AngleAxis(-4*pump,Vector3.forward);
            bone[k+2].localRotation=Quaternion.AngleAxis(2*pump,Vector3.forward);
        }
    }
    void Bulge(int index,float amount){
        float r=1+.49f*amount;
        bone[index].localScale=new Vector3(r,1/(r*r),r);
    }
}
}
