using UnityEngine;
namespace DigLab {
public sealed partial class CliffDig {
    Transform shoulder,elbow,twist,carpus;
    readonly Transform[] pip=new Transform[5],dip=new Transform[5];
    float gripForce,shock,shockSpeed;
    FieldCapture.Sample motion;
    void RigArm(){
        shoulder=Child("Right shoulder",transform);
        elbow=Child("Elbow",shoulder);
        twist=Child("Radius and ulna",elbow);
        carpus=Child("Carpus",twist);
        Loft(shoulder,"Upper arm",sleeve,Vector3.right,.98f,
             Ring(0,.27f),Ring(.55f,.29f),Ring(1.5f,.245f),Ring(2.15f,.22f),Ring(2.37f,.18f));
        for(int i=0;i<5;i++){
            bool isThumb=i==4;
            var root=isThumb?thumb:fingers[i];
            pip[i]=Child(isThumb?"MCP":"PIP",root);
            dip[i]=Child(isThumb?"IP":"DIP",pip[i]);
            pip[i].localPosition=isThumb?new Vector3(-.067f,.108f,-.092f):new Vector3(-.048f,0,-.063f);
            dip[i].localPosition=(isThumb?new Vector3(-.135f,.115f,-.105f):new Vector3(-.133f,0,-.064f))-pip[i].localPosition;
            var bones=new[]{root,pip[i],dip[i]};
            foreach(var filter in root.GetComponentsInChildren<MeshFilter>()){
                var mesh=filter.sharedMesh;
                var bind=new Matrix4x4[3];
                for(int b=0;b<3;b++)bind[b]=bones[b].worldToLocalMatrix*filter.transform.localToWorldMatrix;
                var vertices=mesh.vertices;
                var weights=new BoneWeight[vertices.Length];
                for(int j=0;j<vertices.Length;j++){
                    float x=-vertices[j].x;
                    float mid=Ease(isThumb?.042f:.025f,isThumb?.092f:.07f,x);
                    float tip=Ease(.112f,.155f,x);
                    weights[j]=new BoneWeight{boneIndex0=0,boneIndex1=1,boneIndex2=2,
                        weight0=1-mid,weight1=mid-tip,weight2=tip};
                }
                mesh.bindposes=bind;mesh.boneWeights=weights;
                var old=filter.GetComponent<MeshRenderer>();old.enabled=false;
                var skin=Child("Flex",filter.transform).gameObject.AddComponent<SkinnedMeshRenderer>();
                skin.sharedMaterial=old.sharedMaterial;skin.bones=bones;skin.rootBone=root;
                skin.sharedMesh=mesh;skin.localBounds=new Bounds(Vector3.zero,Vector3.one*.68f);
            }
        }
    }
    void SolveArm(float size,float lift,float sweep){
        // Solve in camera space. Move the shoulder girdle when reaching toward screen edges.
        var target=transform.InverseTransformPoint(wrist.position);
        float reach=size*.82f;
        float upper=2.38f*reach,lower=2.14f*reach;
        var basePos=new Vector3(.61f+target.x*.53f,-1.88f,.23f);
        var line=target-basePos;
        float d=Mathf.Clamp(line.magnitude,(upper-lower)+.12f,(upper+lower)*.977f);
        var axis=line.normalized;
        var origin=target-axis*d;
        float projection=(upper*upper-lower*lower+d*d)/(2*d);
        float height=Mathf.Sqrt(Mathf.Max(0,upper*upper-projection*projection));
        var pole=Vector3.ProjectOnPlane(new Vector3(.71f,-1.18f+.23f*motion.elbow+.11f*lift,-.27f),axis).normalized;
        var joint=origin+axis*projection+pole*height;
        shoulder.localPosition=origin;
        shoulder.localScale=Vector3.one*reach;
        shoulder.localRotation=Quaternion.LookRotation(joint-origin,Vector3.up);
        elbow.localPosition=Vector3.forward*2.38f;
        elbow.rotation=transform.rotation*Quaternion.LookRotation(target-joint,Vector3.up);
        twist.localRotation=Quaternion.AngleAxis(12*sweep-14*lift+6*motion.tilt,Vector3.forward);
        carpus.localPosition=Vector3.forward*2.14f;
        carpus.rotation=glove.rotation;
        arm.position=carpus.position;
        arm.rotation=twist.rotation*Quaternion.Euler(0,180,0);
        arm.localScale=new Vector3(.93f,.93f,.82f)*size;
    }
    void FlexDigits(float sweep){
        for(int i=0;i<5;i++){
            float load=gripForce*(1-.055f*i);
            float wave=brushing?pressure*(sweep*(1-.25f*i)+motion.tilt*.27f):shock*.22f;
            float release=brushing?(1-load)*(i==0?1.2f:.74f):.18f;
            pip[i].localRotation=Quaternion.Euler(0,release*5-load*2+wave*3,0);
            dip[i].localRotation=Quaternion.Euler(0,release*4-load*3-wave*2,0);
        }
    }
    void Damping(float dt,float tension,bool impact){
        if(impact)shockSpeed=14;
        gripForce=Mathf.Lerp(gripForce,tension,1-Mathf.Exp(-dt*23));
        float remain=impact?0:Mathf.Min(dt,.3f);
        while(remain>0){
            float h=Mathf.Min(remain,1f/180);
            shockSpeed-=h*(810*shock+25*shockSpeed);
            shock+=shockSpeed*h;remain-=h;
        }
    }
}
}

