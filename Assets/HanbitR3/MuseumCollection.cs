using System;
using UnityEngine;
namespace HanbitPlans {
public sealed partial class MuseumVisit {
    [Serializable] sealed class Hatchling {
        public int species,care;
        public long readyAt;
        public bool born;
    }
    static long Now=>DateTime.UtcNow.Ticks/TimeSpan.TicksPerSecond;
    Hatchling Pet=>pass.pets.Length==0?null:pass.pets[pass.active];
    int placing=-1,action=-1;
    float until;
    Vector3 priorPosition;
    float priorFov;
    void RestoreView(){
        var eye=walker.eye;
        eye.transform.localPosition=priorPosition;
        eye.transform.localRotation=priorCamera;
        eye.fieldOfView=priorFov;
    }
    static int Remaining(Pass p,int i){
        if(i==3)return p.counts[3]-p.pets.Length;
        int n=p.counts[i];
        foreach(int id in p.stands)if(id==i+1)n--;
        return n;
    }
    int Available(int i)=>Remaining(pass,i);
    void ValidateCollection(Pass p){
        if(p.stands==null||p.stands.Length==0)p.stands=new int[3];
        if(p.pets==null)p.pets=new Hatchling[0];
        if(p.stands.Length!=3)throw new FormatException();
        foreach(int id in p.stands)if(id<0||id>3)throw new FormatException();
        for(int i=0;i<4;i++)if(Remaining(p,i)<0)throw new FormatException();
        foreach(var pet in p.pets)if(pet==null||pet.species<0||pet.species>2||pet.care<0||pet.care>11)throw new FormatException();
        p.active=Mathf.Clamp(p.active,0,Math.Max(0,p.pets.Length-1));
    }
    void Place(int slot){
        if(view!=View.Display||placing>=0&&Available(placing)<1)return;
        var p=Copy();p.stands[slot]=placing+1;
        if(Save(p)){placing=-1;RefreshStands();}
    }
    void BeginHatch(int species){
        if(view!=View.Incubator||Available(3)<1||species<0||species>2)return;
        var p=Copy();p.active=p.pets.Length;
        Array.Resize(ref p.pets,p.active+1);
        p.pets[p.active]=new Hatchling{species=species,readyAt=Now+15};
        if(Save(p)){RefreshPet();Open(View.Nursery);}
    }
    void SwitchPet(int dir){
        var p=Copy();p.active=(p.active+dir+p.pets.Length)%p.pets.Length;
        if(Save(p))RefreshPet();
    }
    void Hatch(){
        if(view!=View.Nursery||Pet==null||Pet.born||Pet.readyAt>Now)return;
        var p=Copy();p.pets[p.active].born=true;
        if(Save(p)){RefreshPet();action=3;until=Time.unscaledTime+1.5f;}
    }
    void Care(int kind){
        if(view!=View.Nursery||Pet==null||!Pet.born||Pet.care%3!=kind||Time.unscaledTime<until)return;
        var p=Copy();var pet=p.pets[p.active];
        if(++pet.care==12)pet.care=9;
        if(Save(p)){fromGrowth=growth;growthStart=Time.unscaledTime;action=kind;until=Time.unscaledTime+1.5f;}
    }
    static readonly string[] Wishes={"배가 고파요!","같이 놀아 줘요!","졸려요…","냠냠!","신난다!","새근새근…","알에서 깨어났어요!"};
    void CollectionUI(){
        bool stand=view==View.Display;
        Fill(50,19,1000,65,Deep);Fill(50,82,1000,2,Gold);
        Text(75,25,655,51,stand?"내 전시대    /    티라노 홀 오른쪽":view==View.Incubator?"부화실    /    가방 속 알 "+Available(3)+"개":"공룡 돌봄실    /    "+(Pet==null?"빈 둥지":(pass.active+1)+" / "+pass.pets.Length),23,Ivory);
        if(Btn(752,29,145,43,"가방")){Open(View.Bag);return;}
        if(Btn(909,29,117,43,"닫기")){Close();return;}
        Fill(50,490,1000,133,Ink);
        if(stand){
            Text(76,498,950,44,placing<0?"전시 중인 피규어를 누르면 가방에 넣어요. 가방에서 새 피규어를 골라 보세요.":Names[placing]+" 전시 위치를 골라 주세요. 기존 피규어는 가방으로 돌아가요.",20,Ivory);
            for(int i=0;i<3;i++){
                int id=pass.stands[i];
                if(Btn(75+320*i,549,308,54,(i+1)+"   "+(id==0?"빈 자리":Names[id-1]),placing>=0,placing>=0||id!=0))Place(i);
            }
        }else if(view==View.Incubator||Pet==null){
            bool has=Available(3)>0;
            Text(76,498,950,44,has?"키울 공룡을 선택하면 알 1개를 사용해요. 15초 뒤 직접 깨워 주세요.":"기념품 매장에서 공룡알을 구매한 뒤 가방에서 꺼내 주세요.",20,Ivory);
            for(int i=0;i<3;i++)if(Btn(75+320*i,549,308,54,Names[i],true,has)){view=View.Incubator;BeginHatch(i);return;}
        }else{
            if(pass.pets.Length>1){
                if(Btn(59,109,105,50,"이전")){SwitchPet(-1);return;}
                if(Btn(936,109,105,50,"다음")){SwitchPet(1);return;}
            }
            if(Btn(808,503,213,44,"다른 알 부화",false,Available(3)>0)){Open(View.Incubator);return;}
            Text(77,499,690,45,Names[Pet.species]+(Pet.born?"    ·    성장 "+Math.Min(Pet.care,9)+" / 9"+(Pet.care>=9?"   성장 완료":""):"    ·    부화 준비 중"),22,Ivory);
            if(!Pet.born){
                long left=Math.Max(0,Pet.readyAt-Now);
                if(Btn(76,555,945,49,left==0?"알 깨우기":"부화까지 "+left+"초",true,left==0))Hatch();
            }else{
                bool busy=Time.unscaledTime<until;
                Text(77,554,320,50,Wishes[busy?action+3:Pet.care%3],23,Gold);
                for(int i=0;i<3;i++){
                    bool can=!busy&&Pet.care%3==i;
                    if(Btn(415+205*i,555,196,49,i==0?"먹이 주기":i==1?"놀아 주기":"재우기",can,can))Care(i);
                }
            }
        }
    }
    Transform gallery,nest,baby,head,tail,egg;
    readonly Transform[] eyes=new Transform[2],stands=new Transform[3];
    Mesh sphere,cube,cylinder;
    readonly System.Collections.Generic.Dictionary<Color,Material> palette=new System.Collections.Generic.Dictionary<Color,Material>();
    Transform Node(Transform parent,string name,float x,float y,float z){
        var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=new Vector3(x,y,z);return t;
    }
    Transform Part(Transform parent,Color color,float x,float y,float z,float w,float h,float d,Mesh mesh=null){
        var t=Node(parent,"Detail",x,y,z);
        var shape=mesh?mesh:sphere;
        var size=shape.bounds.size;
        t.localScale=new Vector3(w/size.x,h/size.y*(shape==cylinder?2:1),d/size.z);
        if(!palette.TryGetValue(color,out var mat)){
            mat=new Material(Shader.Find("Standard"));mat.color=color;
            mat.SetFloat("_Glossiness",.34f);
            mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",color.linear*.19f);
            palette.Add(color,mat);
        }
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh?mesh:sphere;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;return t;
    }
    void BuildGallery(){
        cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        sphere=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        cylinder=Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
        gallery=Node(null,"Hanbit | Collections",12.12f,.008f,2.55f);
        gallery.rotation=Quaternion.Euler(0,90,0);
        var hit=gallery.gameObject.AddComponent<BoxCollider>();hit.center=new Vector3(0,.54f,0);hit.size=new Vector3(6.7f,1.08f,1.46f);
        var oak=C(119,68,40);
        Part(gallery,Ink,0,1.54f,.78f,6.8f,3.08f,.15f,cube);
        Part(gallery,oak,0,.42f,0,6.8f,.84f,1.48f,cube);
        for(int i=-33;i<=33;i++)Part(gallery,Deep,i*.1f,1.9f,.694f,.014f,2.18f,.02f,cube);
        foreach(float x in new[]{-3.34f,-1.94f,-.66f,.62f,3.34f})
            Part(gallery,Gold,x,1.9f,.65f,.036f,2.27f,.08f,cube);
        foreach(float y in new[]{.09f,.82f,3.02f})
            Part(gallery,Gold,0,y,0,6.84f,.058f,1.52f,cube);
        Part(gallery,Ink,0,.88f,0,6.88f,.085f,1.54f,cube);
        for(int i=0;i<3;i++){
            float x=-2.58f+1.28f*i;
            Part(gallery,Gold,x,.96f,0,1.11f,.04f,1.11f,cylinder);
            Part(gallery,Ivory,x,1.01f,0,1.07f,.038f,1.07f,cylinder);
            stands[i]=Node(gallery,"Replica "+(i+1),x,1.05f,0);
            stands[i].gameObject.AddComponent<MeshFilter>();stands[i].gameObject.AddComponent<MeshRenderer>();
        }
        nest=Node(gallery,"Hatchery",1.97f,1.02f,0);
        Part(nest,Gold,0,-.06f,0,1.44f,.05f,1.44f,cylinder);
        Part(nest,C(107,152,80),0,-.052f,0,1.41f,.14f,1.41f);
        for(int i=0;i<22;i++){
            float a=i*Mathf.PI/11;
            Part(nest,i%2==0?Mint:C(69,139,87),.61f*Mathf.Cos(a),.015f,.61f*Mathf.Sin(a),.19f,.085f,.15f);
        }
        for(int i=0;i<4;i++){
            float x=i==3?1.97f:stands[i].localPosition.x;
            var l=Node(gallery,"Showcase light",x,2.18f,-.76f).gameObject.AddComponent<Light>();
            l.range=2.75f;l.intensity=2.4f;l.color=new Color(1,.86f,.68f);
        }
        BuildFossils();RefreshStands();RefreshPet();
    }
    void RefreshStands(){
        for(int i=0;i<3;i++){
            var t=stands[i];int j=pass.stands[i]-1;
            t.gameObject.SetActive(j>=0);if(j<0)continue;
            if(!studio)Studio();
            var m=meshes[j];var b=m.bounds;
            t.GetComponent<MeshFilter>().sharedMesh=m;t.GetComponent<MeshRenderer>().sharedMaterial=finishes[j];
            float s=1.17f/b.size.x;t.localScale=Vector3.one*s;
            t.localPosition=new Vector3(-2.58f+1.28f*i,1.05f,0)-new Vector3(b.center.x,b.min.y,b.center.z)*s;
        }
    }
    float growth,fromGrowth,growthStart;
    int shapeIndex;
    Vector3 hingeShift,centerShift;
    // Integral of a linear ramp. Changing the slope shortens long bones without
    // folding the transition between the neck and the enlarged cranium.
    static float Ramp(float x,float start,float end){
        float d=Mathf.Max(0,x-start);
        return x>=end?x-(start+end)*.5f:d*d/(2*(end-start));
    }
    static Vector3 HatchShape(Vector3 p,bool big){
        float sign=big?-1:1,x=p.x*sign;
        float hinge=big?16.66f:11.12f;
        float skull=Mathf.SmoothStep(0,1,Mathf.InverseLerp(hinge-1.34f,hinge-.18f,x));
        float neck=Mathf.SmoothStep(0,1,Mathf.InverseLerp(big?11.6f:4.5f,hinge-.65f,x));
        float torso=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,5,Mathf.Abs(x-(big?9:1.55f))));
        float flesh=torso*Mathf.SmoothStep(0,1,Mathf.InverseLerp(1,3,p.y));
        float shorten=big?.45f:.48f;
        float along=x+.43f*Ramp(-x,big?-6:1.6f,big?-3:3.6f)
            -shorten*Ramp(x,big?11.5f:4,big?12.8f:5.4f)
            +(shorten+.85f)*Ramp(x,hinge-1,hinge-.24f);
        float y=p.y-(big?1.83f:.62f)*neck
            +skull*(p.y-(big?10.69f:6.19f))*1.12f
            +flesh*(p.y-(big?4:3.4f))*.17f;
        return new Vector3(sign*along,y,p.z*(1+.2f*flesh+1.02f*skull));
    }
    void MakeGrowthShape(bool big){
        var v=juvenileMesh.vertices;
        var n=juvenileMesh.normals;
        var bounds=new Bounds(HatchShape(v[0],big),Vector3.zero);
        for(int i=0;i<v.Length;i++){
            var p=v[i];var young=HatchShape(p,big);
            bounds.Encapsulate(young);
            v[i]=young-p;
            // Transform authored smooth normals by the local inverse transpose.
            var dx=HatchShape(p+Vector3.right*.002f,big)-young;
            var dy=HatchShape(p+Vector3.up*.002f,big)-young;
            var dz=HatchShape(p+Vector3.forward*.002f,big)-young;
            var normal=Vector3.Cross(dy,dz)*n[i].x+Vector3.Cross(dz,dx)*n[i].y+Vector3.Cross(dx,dy)*n[i].z;
            n[i]=(normal*1000000).normalized-n[i];
        }
        shapeIndex=juvenileMesh.blendShapeCount;
        juvenileMesh.AddBlendShapeFrame("Hatchling",100,v,n,null);
        var hinge=big?new Vector3(-16.66f,10.69f,0):new Vector3(11.12f,6.19f,0);
        hingeShift=HatchShape(hinge,big)-hinge;
        centerShift=Vector3.right*(bounds.center.x-juvenileMesh.bounds.center.x);
        growth=fromGrowth=Mathf.Clamp01(Pet.care/9f);
    }
    DinosaurRig juvenile;
    Mesh juvenileMesh;
    MaterialPropertyBlock expression;
    void ReleaseJuvenile(){
        juvenile=null;
        if(juvenileMesh)Destroy(juvenileMesh);
        juvenileMesh=null;
    }
    void BuildJuvenile(bool big){
        var source=encounter.NurserySource(big);
        // DinosaurRig writes bind poses and weights. Keep the exhibit mesh untouched.
        juvenileMesh=Instantiate(source.sharedMesh);
        var b=juvenileMesh.bounds;
        var t=Node(baby,big?"Argentinosaurus":"Diplodocus",0,0,0);
        float s=1.58f/b.size.x;
        t.localScale=Vector3.one*s;
        t.localPosition=-new Vector3(b.center.x,b.min.y,b.center.z)*s;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=source.sharedMaterials;
        MakeGrowthShape(big);
        juvenile=new DinosaurRig(t,juvenileMesh,big?3:2);
        expression=new MaterialPropertyBlock();
    }
    void AnimateJuvenile(float t,float u,float nap){
        float sign=Pet.species==1?1:-1;
        float chew=action==0?Mathf.Abs(Mathf.Sin(u*3*Mathf.PI)):0;
        baby.localEulerAngles=new Vector3(0,sign*(19+4*Mathf.Sin(t)),0);
        var q=Quaternion.Euler(0,sign*(8+5*Mathf.Sin(t*1.5f)),sign*(3*Mathf.Sin(t*1.9f)-15*chew-27*nap));
        juvenile.Head(q,Vector3.down*(.24f*chew+.55f*nap));
        juvenile.Step(-sign*5*chew,.009f*chew,chew,0);
        float young=1-Mathf.SmoothStep(0,1,growth);
        juvenile.skin.SetBlendShapeWeight(shapeIndex,100*young);
        juvenile.AlignJaw(hingeShift*young);
        baby.localPosition-=baby.localRotation*centerShift*(young*baby.localScale.x*1.58f/juvenileMesh.bounds.size.x);
        expression.SetVector("_Chew",new Vector4(chew,chew,chew,0));
        expression.SetVector("_Skull",new Vector4(q.x,q.y,q.z,q.w));
        juvenile.skin.SetPropertyBlock(expression);
    }
    void RefreshPet(){
        ReleaseJuvenile();
        until=0;
        if(baby)Destroy(baby.gameObject);
        if(egg)Destroy(egg.gameObject);
        if(Pet==null)return;
        if(!Pet.born){
            egg=Node(nest,"Egg",0,.34f,0);
            Part(egg,Ivory,0,0,0,.46f,.66f,.46f);
            for(int i=0;i<29;i++){
                float a=i*2.4f,y=i/15f-.94f,r=.211f*Mathf.Sqrt(1-y*y);
                Part(egg,C(170,100,51),r*Mathf.Sin(a),y*.309f,r*Mathf.Cos(a),.047f,.055f,.047f);
            }
            return;
        }
        int species=Pet.species;
        Color skin=C(219,112,57);
        var dark=Color.Lerp(skin,Deep,.42f);
        baby=Node(nest,"Hatchling",0,0,0);
        if(species!=0){BuildJuvenile(species==2);return;}
        Part(baby,skin,0,.32f,0,.49f,.49f,.64f);
        Part(baby,Ivory,0,.301f,-.086f,.445f,.432f,.54f);
        tail=Node(baby,"Tail",0,.32f,.18f);
        for(int i=0;i<9;i++){
            float r=.29f-i*.03f;
            Part(tail,i%3==1?dark:skin,0,.003f*i*i,.075f*i,r,r,.23f);
        }
        const float neck=0;
        Part(baby,skin,0,.48f+neck*.5f,-.21f,.27f,.41f+neck,.26f);
        head=Node(baby,"Head",0,.62f+neck,-.285f);
        Part(head,skin,0,0,0,.545f,.485f,.51f);
        Part(head,Ivory,0,-.132f,-.184f,.401f,.146f,.32f);
        Part(head,Deep,0,-.106f,-.2f,.407f,.066f,.33f);
        Part(head,skin,0,-.048f,-.193f,.453f,.189f,.373f);
        for(int i=-1;i<=1;i++)Part(head,dark,i*.078f,.19f,0,.081f,.165f,.13f);
        for(int i=0;i<2;i++){
            int k=i*2-1;
            Part(baby,skin,k*.172f,.215f,.078f,.231f,.343f,.29f);
            Part(baby,dark,k*.182f,.089f,-.02f,.21f,.15f,.302f);
            Part(baby,skin,k*.208f,.339f,-.21f,.119f,.213f,.121f).localEulerAngles=new Vector3(35,0,k*23);
            Part(head,dark,k*.082f,-.021f,-.361f,.038f,.048f,.033f);
            var e=eyes[i]=Node(head,"Eye",k*.161f,.048f,-.177f);
            Part(e,Gold,0,0,0,.145f,.164f,.119f);
            Part(e,Deep,0,0,-.017f,.132f,.149f,.121f);
            Part(e,Color.white,-.021f,.029f,-.072f,.041f,.041f,.025f);
            for(int j=0;j<3;j++)Part(head,dark,k*.232f,.087f-j*.033f,-.081f+j*.053f,.069f,.046f,.046f);
        }
    }
    void TickGallery(){
        if(!gallery)return;
        if(view==View.Fossils)FrameFossils();
        if(view==View.Display||view==View.Nursery||view==View.Incubator){
            bool wide=view==View.Display;
            float x=wide?-1.3f:1.97f;
            bool tall=!wide&&Pet!=null&&Pet.born&&Pet.species!=0;
            var cam=walker.eye;cam.fieldOfView=tall?34:40;
            cam.transform.position=gallery.TransformPoint(new Vector3(x,wide?1.81f:1.62f,wide?-3.43f:-2.42f));
            cam.transform.LookAt(gallery.TransformPoint(new Vector3(x,wide?1.28f:tall?1.31f:1.43f,0)));
        }
        float t=Time.unscaledTime;
        if(Pet==null)return;
        if(!Pet.born){
            egg.localEulerAngles=new Vector3(0,0,Mathf.Sin(12*t)*(Now>=Pet.readyAt?10:3));return;
        }
        float u=Mathf.Clamp01(1-(until-t)/1.5f),pulse=Mathf.Sin(Mathf.PI*u);
        float hop=action==1?Mathf.Abs(Mathf.Sin(u*2*Mathf.PI))*.105f:0;
        float nap=action==2?pulse:0;
        if(juvenile!=null)growth=Mathf.SmoothStep(fromGrowth,Mathf.Clamp01(Pet.care/9f),(t-growthStart)/1.45f);
        float scale=juvenile!=null?Mathf.Lerp(.84f,1.026f,growth):.72f+.034f*Math.Min(Pet.care,9);
        if(action==3)scale*=Mathf.SmoothStep(.01f,1,u*2)+pulse*.13f;
        baby.localScale=new Vector3(1,1+.019f*Mathf.Sin(t*3)-nap*.19f,1)*scale;
        baby.localPosition=new Vector3(0,hop,0);
        if(juvenile!=null){AnimateJuvenile(t,u,nap);return;}
        baby.localEulerAngles=new Vector3(0,-31+6*Mathf.Sin(t*1.6f),0);
        head.localEulerAngles=new Vector3(-nap*25-(action==0?Mathf.Abs(Mathf.Sin(u*9.425f))*20:0),19+9*Mathf.Sin(t),5*Mathf.Sin(t*2));
        tail.localEulerAngles=new Vector3(0,-28+18*Mathf.Sin(t*3),0);
        foreach(var e in eyes)e.localScale=new Vector3(1,nap>.22f||t%3.7f<.13f?.08f:1,1);
    }
    void DisposeGallery(){
        ReleaseJuvenile();
        foreach(var m in fossilMeshes)if(m)Destroy(m);
        if(gallery)Destroy(gallery.gameObject);
        foreach(var m in palette.Values)Destroy(m);
    }
}
}








