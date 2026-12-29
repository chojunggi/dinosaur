using UnityEngine;
namespace DigLab {
public sealed partial class CliffDig {
    // Local +Y points up the shaft. The glove and handle share the same pivot.
    Transform wrist,arm,glove,thumb;
    readonly Transform[] fingers=new Transform[4];
    readonly Transform[] tufts=new Transform[15];
    Material sleeve;
    Shader wear;
    Material Leather(float r,float g,float b,float shine=.22f){
        var m=new Material(wear){color=new Color(r,g,b)};
        m.SetFloat("_Glossiness",shine);tools.Add(m);return m;
    }
    // A sequence of elliptical cross sections along the limb. The fourth
    // component is the radius, with an optional flattened section for the palm.
    Transform Loft(Transform parent,string title,Material mat,Vector3 across,float flat,params Vector4[] path){
        var t=Child(title,parent);
        var mesh=Geometry(t,mat);
        const int sides=20;
        var vertices=new Vector3[path.Length*sides];
        var triangles=new int[(path.Length-1)*sides*6];
        int k=0;
        for(int j=0;j<path.Length;j++){
            Vector3 center=path[j];
            Vector3 axis=((Vector3)path[Mathf.Min(j+1,path.Length-1)]-(Vector3)path[Mathf.Max(j-1,0)]).normalized;
            var a=Vector3.ProjectOnPlane(across,axis).normalized;
            var b=Vector3.Cross(axis,a);
            for(int i=0;i<sides;i++){
                float angle=i*(2*Mathf.PI/sides);
                int n=j*sides+i,m=j*sides+(i+1)%sides;
                vertices[n]=center+path[j].w*(a*Mathf.Cos(angle)+b*(flat*Mathf.Sin(angle)));
                if(j==0)continue;
                triangles[k++]=n-sides;triangles[k++]=m-sides;triangles[k++]=n;
                triangles[k++]=n;triangles[k++]=m-sides;triangles[k++]=m;
            }
        }
        mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();
        return t;
    }
    static Vector4 P(float x,float y,float z,float r)=>new Vector4(x,y,z,r);
    static Vector4 Ring(float z,float r)=>P(0,0,z,r);
    void BuildHands(){
        wear=Resources.Load<Shader>("FieldWear");
        var tan=Leather(.96f,.51f,.072f);
        var light=Leather(1f,.69f,.15f);
        var seam=Leather(.78f,.356f,.045f);
        var rubber=Leather(.06f,.22f,.42f);
        sleeve=Leather(.10f,.48f,.74f,.12f);
        sleeve.SetFloat("_Fabric",1);
        var edging=Leather(.27f,.72f,.91f);
        var thread=Leather(1,.94f,.74f);
        glove=Child("Right hand",transform);
        wrist=Child("Wrist",glove);
        wrist.localPosition=new Vector3(.167f,-.066f,-.079f);
        Loft(glove,"Palm",tan,Vector3.up,.87f,
            P(.021f,.012f,.066f,.007f),P(.052f,.013f,.054f,.115f),
            P(.085f,0,.019f,.157f),P(.115f,-.01f,-.027f,.15f),
            P(.16f,-.052f,-.068f,.116f),P(.203f,-.08f,-.096f,.102f),
            P(.227f,-.1f,-.11f,.014f));
        for(int i=0;i<4;i++){
            var finger=fingers[i]=Child(new[]{"Index","Middle","Ring","Little"}[i],glove);
            finger.localPosition=new Vector3(.086f,.101f-.068f*i,-.014f);
            float length=i==3?.77f:i==1?.905f:.875f;
            finger.localScale=new Vector3(length,i==3?1.01f:1.12f,.94f);
            Loft(finger,"Curled leather",i==3?tan:light,Vector3.up,1.02f,
                P(.023f,0,.018f,.008f),P(.004f,0,-.019f,.042f),
                P(-.022f,0,-.05f,.04f),P(-.041f,0,-.06f,.035f),
                P(-.048f,0,-.063f,.037f),P(-.079f,0,-.071f,.037f),
                P(-.116f,0,-.07f,.035f),P(-.133f,0,-.064f,.031f),
                P(-.151f,0,-.053f,.034f),P(-.17f,0,-.033f,.032f),
                P(-.181f,0,-.003f,.03f),P(-.181f,0,.024f,.026f),
                P(-.176f,0,.04f,.014f),P(-.174f,0,.044f,.001f));
            Loft(finger,"Welt",seam,Vector3.up,1,
                P(-.046f,0,-.062f,.035f),P(-.043f,0,-.061f,.036f),P(-.04f,0,-.06f,.035f));
        }
        thumb=Child("Thumb",glove);
        thumb.localPosition=new Vector3(.132f,.011f,-.038f);
        thumb.localScale=new Vector3(.87f,.97f,1.04f);
        Loft(thumb,"Thumb pad",tan,Vector3.forward,.91f,
            P(.014f,-.03f,0,.019f),P(-.002f,.014f,-.031f,.065f),
            P(-.03f,.073f,-.064f,.055f),P(-.067f,.108f,-.092f,.049f),
            P(-.101f,.118f,-.102f,.041f),P(-.135f,.115f,-.105f,.043f),
            P(-.16f,.104f,-.108f,.036f),P(-.18f,.091f,-.107f,.022f),
            P(-.186f,.085f,-.105f,.001f));
        Loft(thumb,"Thumb stitching",thread,Vector3.forward,1,
            P(-.055f,.099f,-.132f,.003f),P(-.083f,.114f,-.143f,.003f),
            P(-.122f,.119f,-.148f,.003f),P(-.154f,.113f,-.144f,.002f));
        arm=Child("Forearm",transform);
        Loft(arm,"Gauntlet",tan,Vector3.right,.91f,
            Ring(-.073f,.061f),Ring(-.008f,.109f),Ring(.062f,.127f),Ring(.19f,.14f));
        Loft(arm,"Wrist strap",rubber,Vector3.right,.92f,
            Ring(.018f,.117f),Ring(.026f,.132f),Ring(.102f,.143f),Ring(.111f,.133f));
        Loft(arm,"Cuff seam",thread,Vector3.right,.93f,Ring(.082f,.141f),Ring(.088f,.142f));
        Loft(arm,"Canvas sleeve",sleeve,Vector3.right,.94f,
            Ring(.11f,.129f),Ring(.145f,.15f),Ring(.195f,.171f),Ring(.24f,.156f),
            Ring(.28f,.182f),Ring(.36f,.175f),Ring(.46f,.206f),Ring(.53f,.198f),
            Ring(.58f,.187f),Ring(.62f,.207f),Ring(.75f,.216f),Ring(.94f,.203f),
            Ring(1.02f,.222f),Ring(1.12f,.209f),Ring(1.32f,.247f),Ring(1.56f,.236f),
            Ring(1.91f,.251f),Ring(2.15f,.222f),Ring(2.27f,.193f),Ring(2.35f,.13f),Ring(2.39f,.001f));
        Loft(arm,"Cream stripe",thread,Vector3.right,.95f,Ring(.292f,.183f),Ring(.319f,.182f));
        Loft(arm,"Sun stripe",light,Vector3.right,.95f,Ring(.342f,.181f),Ring(.38f,.186f));
        Loft(arm,"Rolled cuff",edging,Vector3.right,.95f,
            Ring(.109f,.14f),Ring(.12f,.158f),Ring(.168f,.175f),Ring(.18f,.167f));
    }
    static readonly Vector3 PickEye=new Vector3(.294f,.18f,-.095f);
    static readonly Vector3 PickAxis=new Vector3(.64f,-.93f,-.38f)*.74f;
    static readonly Vector3 BrushAxis=new Vector3(.64f,-.72f,-.29f)*.85f;
    void PoseHand(Transform tool,float tension,float lift,float sweep){
        if(glove.parent!=tool)glove.SetParent(tool,false);
        var axis=brushing?BrushAxis:PickAxis;
        glove.localPosition=brushing?axis*.697f:PickEye+axis*.779f;
        glove.localRotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward,axis),-axis)
            *Quaternion.Euler(0,brushing?-14+4*sweep:7,0);
        for(int i=0;i<4;i++){
            float spread=brushing?(i==0?14+4*sweep:i==3?-8+2*sweep:0):0;
            fingers[i].localRotation=Quaternion.Euler(0,3*tension,spread*(1-.35f*tension));
        }
        thumb.localRotation=Quaternion.Euler(3*tension,0,brushing?-13+4*tension:2*tension);
        sleeve.SetFloat("_Flex",lift+.24f*sweep);
        FlexDigits(sweep);
        SolveArm(tool.localScale.x,lift,sweep);
        for(int i=0;i<tufts.Length;i++)if(brushing)
            {
                var bend=Quaternion.AngleAxis(12*sweep,Vector3.forward);
                tufts[i].localRotation=bend*tuftRest[i];
                tufts[i].localPosition=tuftOrigin[i]+tuftLever[i]-bend*tuftLever[i];
            }
    }
    readonly Vector3[] tuftOrigin=new Vector3[15],tuftLever=new Vector3[15];
    readonly Quaternion[] tuftRest=new Quaternion[15];
}
}
