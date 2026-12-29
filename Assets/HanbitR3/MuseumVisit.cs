using System;
using UnityEngine;

namespace HanbitPlans {
[DefaultExecutionOrder(80),DisallowMultipleComponent]
public sealed partial class MuseumVisit : MonoBehaviour {
    const string Key="Hanbit.R3.Visit.v1";
    [Serializable] sealed class Pass {
        public int[] stands=new int[3];
        public Hatchling[] pets=new Hatchling[0];
        public int active;
        public int coins=600;
        public bool map;
        public int[] counts=new int[4];
    }
    enum View { Walk, Talk, Directions, Guide, Store, Check, Receipt, Bag, Fossils, Display, Incubator, Nursery }
    static readonly string[] Names={"티라노사우루스","디플로도쿠스","아르헨티노사우루스","공룡알"};
    static readonly string[] English={"TYRANNOSAURUS","DIPLODOCUS","ARGENTINOSAURUS","DINOSAUR EGG"};
    static readonly int[] Prices={150,130,160,60};
    static readonly Color Ink=C(12,44,46),Deep=C(6,28,32),Ivory=C(253,243,213),Gold=C(241,193,106),Mint=C(162,213,198),Slate=C(25,68,67);
    static Color C(int r,int g,int b)=>new Color32((byte)r,(byte)g,(byte)b,255);
    R2Walker walker;
    FirstEncounter encounter;
    Transform host;
    Quaternion neutral,priorCamera;
    Font font;
    Pass pass;
    View view,returnFromGuide;
    int zone,selected;
    bool resume,loadingError;
    float angle;
    Camera studio;
    RenderTexture portrait;
    GameObject model;
    Renderer display;
    MeshFilter filter;
    readonly Mesh[] meshes=new Mesh[4];
    readonly Material[] finishes=new Material[4];
    readonly Light[] lamps=new Light[2];
    GUIStyle label;
    Texture2D white;
    int Total=>Available(0)+Available(1)+Available(2)+Available(3);

    void Awake(){
        walker=GetComponent<R2Walker>();encounter=GetComponent<FirstEncounter>();
        font=Resources.Load<Font>("NotoSansKR-Bold");
        host=GameObject.Find("Guest services host")?.transform;
        if(host)neutral=host.rotation;
        pass=new Pass();
        if(PlayerPrefs.HasKey(Key)){
            try{
                var saved=JsonUtility.FromJson<Pass>(PlayerPrefs.GetString(Key));
                if(saved==null||saved.counts==null||saved.counts.Length!=4||saved.coins<0||saved.coins>600)throw new FormatException();
                int sum=saved.coins;
                for(int i=0;i<4;i++){
                    if(saved.counts[i]<0||saved.counts[i]>10)throw new FormatException();
                    sum+=Prices[i]*saved.counts[i];
                }
                if(sum!=600)throw new FormatException();
                ValidateCollection(saved);pass=saved;
            }catch(Exception e){Debug.LogWarning("Could not load museum pass: "+e.Message);loadingError=true;}
        }
    }
    void Start(){if(!loadingError)BuildGallery();}
    Pass Copy()=>JsonUtility.FromJson<Pass>(JsonUtility.ToJson(pass));
    bool Save(Pass next){
        if(loadingError)return false;
        try{
            PlayerPrefs.SetString(Key,JsonUtility.ToJson(next));PlayerPrefs.Save();
            pass=next;return true;
        }catch(PlayerPrefsException){loadingError=true;return false;}
    }
    void Receive(){
        if(view!=View.Talk&&view!=View.Directions)return;
        if(!pass.map){var next=Copy();next.map=true;if(!Save(next))return;}
        Guide(View.Talk);
    }
    void Buy(){
        if(view!=View.Check||zone!=2||pass.coins<Prices[selected])return;
        var next=Copy();next.coins-=Prices[selected];
        next.counts[selected]++;
        if(Save(next))view=View.Receipt;
    }
    void Guide(View from){if(pass.map){returnFromGuide=from;Open(View.Guide);}}
    void Open(View page){
        if(view==View.Walk){
            if(!walker.enabled)return;
            priorCamera=walker.eye.transform.localRotation;
            priorPosition=walker.eye.transform.localPosition;priorFov=walker.eye.fieldOfView;
            walker.enabled=false;resume=true;
        }
        RestoreView();view=page;
        if(page==View.Store||page==View.Bag){
            if(page==View.Bag&&Total>0&&Available(selected)==0)for(int j=0;j<4;j++)if(Available(j)>0){selected=j;break;}
            if(page==View.Store||Total>0)Choose(selected);
        }
    }
    void Close(){
        view=View.Walk;
        if(resume&&walker){
            RestoreView();
            walker.enabled=true;
        }
        resume=false;
    }
    void Back(){
        switch(view){
            case View.Fossils:case View.Display:case View.Nursery:case View.Incubator:Open(View.Bag);break;
            case View.Directions:view=View.Talk;break;
            case View.Check:case View.Receipt:view=View.Store;break;
            case View.Guide:if(returnFromGuide==View.Walk)Close();else Open(returnFromGuide);break;
            default:Close();break;
        }
    }
    void Interact(){
        if(zone==1){
            Open(View.Talk);

        }
        if(zone==2)Open(View.Store);
        if(zone==3){placing=-1;Open(View.Display);}
        if(zone==4)Open(pass.pets.Length>0?View.Nursery:View.Incubator);
    }
    void Update(){
        if(!encounter.Ready)return;
        var p=walker.player.transform.position;
        zone=p.y<1.1f&&p.x< -7.36f&&p.x> -13.25f?
            (p.z> -8.86f&&p.z< -2.32f?1:p.z>=-2.32f&&p.z<6.03f?2:0):0;
        if(!loadingError&&p.y<1.2f&&p.x>9.02f&&p.x<13.4f&&p.z> -1.1f&&p.z<6)zone=p.z>1.95f?3:4;
        if(host){
            var d=p-host.position;d.y=0;
            Quaternion target=neutral;
            if(zone==1&&d.x>0)target=Quaternion.RotateTowards(neutral,Quaternion.LookRotation(d),37);
            host.rotation=Quaternion.Slerp(host.rotation,target,1-Mathf.Exp(-Time.deltaTime*5));
        }
        if(view==View.Walk){
            if(!walker.enabled)return;
            if(Input.GetKeyDown(KeyCode.E))Interact();
            else if(Input.GetKeyDown(KeyCode.B))Open(View.Bag);
            else if(Input.GetKeyDown(KeyCode.G))Guide(View.Walk);
        }else if(Input.GetKeyDown(KeyCode.Escape))Back();
        else if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)){
            switch(view){
                case View.Talk:case View.Directions:Receive();break;
                case View.Check:Buy();break;
                case View.Receipt:view=View.Store;break;
                case View.Store:if(pass.coins>=Prices[selected])view=View.Check;break;
                default:Back();break;
            }
        }else if(view==View.Store||view==View.Bag){
            int change=Input.GetKeyDown(KeyCode.RightArrow)?1:Input.GetKeyDown(KeyCode.LeftArrow)?-1:0;
            if(change!=0)for(int i=1;i<=4;i++){
                int n=(selected+i*change+4)%4;
                if(view==View.Store||Available(n)>0){Choose(n);break;}
            }
        }
    }
    // Only render a small isolated turntable while a souvenir is visible.
    void Studio(){
        var g=new GameObject("Museum catalogue");
        studio=g.AddComponent<Camera>();studio.enabled=false;
        g.transform.position=new Vector3(0,-600,0);studio.clearFlags=CameraClearFlags.SolidColor;
        studio.backgroundColor=Deep;studio.orthographic=true;studio.orthographicSize=1.07f;
        studio.nearClipPlane=.1f;studio.farClipPlane=10;studio.allowHDR=false;
        portrait=new RenderTexture(768,480,24);studio.targetTexture=portrait;
        model=new GameObject("Turntable",typeof(MeshFilter),typeof(MeshRenderer));
        model.transform.SetParent(g.transform,false);
        display=model.GetComponent<Renderer>();display.enabled=false;filter=model.GetComponent<MeshFilter>();
        foreach(Transform t in GameObject.Find("Visitor services").transform){
            for(int j=0;j<3;j++)if(t.name.Equals("Replica "+English[j],StringComparison.OrdinalIgnoreCase)){
                meshes[j]=t.GetComponent<MeshFilter>().sharedMesh;finishes[j]=t.GetComponent<Renderer>().sharedMaterial;
            }
            if(t.name=="Welcome Vellum")finishes[3]=t.GetComponent<Renderer>().sharedMaterial;
        }
        var shell=GameObject.Find("Gate Speckle");
        if(shell)finishes[3]=shell.GetComponent<Renderer>().sharedMaterial;
        meshes[3]=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        for(int j=0;j<2;j++){
            var l=new GameObject("Product light").AddComponent<Light>();lamps[j]=l;
            l.transform.SetParent(g.transform,false);l.transform.localPosition=j==0?new Vector3(-1,2,2):new Vector3(1,1,5);
            l.range=7;l.intensity=j==0?3.5f:2.7f;l.color=j==0?new Color(1,.88f,.72f):new Color(.64f,.88f,1);l.enabled=false;
        }
    }
    void Choose(int index){
        if(!studio)Studio();
        selected=index;angle=0;
        filter.sharedMesh=meshes[index];display.sharedMaterial=finishes[index];
    }
    void LateUpdate(){
        TickGallery();
        if(host&&(view==View.Talk||view==View.Directions))walker.eye.transform.LookAt(host.position+Vector3.up*1.12f);
        if(!studio||!filter.sharedMesh||!(view==View.Store||view==View.Check||view==View.Receipt||view==View.Bag&&Total>0))return;
        var bounds=filter.sharedMesh.bounds;angle+=Time.unscaledDeltaTime*26;
        var tr=model.transform;
        tr.localRotation=Quaternion.Euler(-9,angle,selected==3?12:0);
        tr.localScale=selected==3?new Vector3(1.16f,1.63f,1.16f)/bounds.size.x:Vector3.one*(2.87f/bounds.size.x);
        tr.localPosition=Vector3.forward*3.7f-tr.localRotation*Vector3.Scale(bounds.center,tr.localScale);
        try{display.enabled=true;foreach(var l in lamps)l.enabled=true;studio.Render();}
        finally{display.enabled=false;foreach(var l in lamps)l.enabled=false;}
    }
    void OnDisable(){Close();if(host)host.rotation=neutral;}
    void OnDestroy(){DisposeGallery();if(studio)Destroy(studio.gameObject);if(portrait){portrait.Release();Destroy(portrait);}}
    void Fill(float x,float y,float w,float h,Color c){
        GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),white);GUI.color=Color.white;
    }
    void Text(float x,float y,float w,float h,string text,int size,Color c,bool center=false){
        label.fontSize=size;label.normal.textColor=label.hover.textColor=label.active.textColor=label.focused.textColor=c;label.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
        GUI.Label(new Rect(x,y,w,h),text,label);
    }
    bool Btn(float x,float y,float w,float h,string text,bool accent=false,bool usable=true){
        var rect=new Rect(x,y,w,h);bool over=rect.Contains(Event.current.mousePosition);
        Fill(x,y,w,h,!usable?Deep:accent?(over?Ivory:Gold):over?C(44,100,98):Slate);
        Text(x,y,w,h,text,20,!usable?C(123,153,149):accent?Deep:Ivory,true);
        return usable&&GUI.Button(rect,GUIContent.none,GUIStyle.none);
    }
    void OnGUI(){
        if(!encounter.Ready||view==View.Walk&&!walker.enabled)return;
        var old=GUI.matrix;var color=GUI.color;
        float scale=Mathf.Min(Screen.width/1100f,Screen.height/640f);
        float dx=(Screen.width/scale-1100)/2,dy=(Screen.height/scale-640)/2;
        GUI.matrix=Matrix4x4.TRS(new Vector3(dx*scale,dy*scale,0),Quaternion.identity,new Vector3(scale,scale,1));
        white=Texture2D.whiteTexture;
        if(label==null)label=new GUIStyle(GUI.skin.label){font=font,padding=new RectOffset(),wordWrap=false};
        Draw(dx,dy);GUI.matrix=old;GUI.color=color;
    }
    void Draw(float dx,float dy){
        if(view==View.Walk){
            if(Btn(938,18,146,48,"가방  B  ·  "+(Total+DigLab.FossilCollection.InBag)))Open(View.Bag);
            if(pass.pets.Length>0&&Btn(635,18,136,48,"돌봄실"))Open(View.Nursery);
            if(pass.map&&Btn(785,18,146,48,"안내도  G"))Guide(View.Walk);
            if(zone!=0&&Btn(392,552,316,60,zone==1?"안내 직원과 대화하기  E":zone==2?"기념품 살펴보기  E":zone==3?"내 전시대  E":"공룡 돌봄실  E",true))Interact();
            return;
        }
        if(!loadingError&&view==View.Fossils){FossilPanel();return;}
        if(!loadingError&&(view==View.Display||view==View.Nursery||view==View.Incubator)){CollectionUI();return;}
        bool talk=view==View.Talk||view==View.Directions;
        float top=talk?341:40;
        Fill(-dx,-dy,1100+dx*2,640+dy*2,new Color(.01f,.05f,.07f,talk?.17f:.64f));
        Fill(74,top,952,601-top,Ink);Fill(74,top,952,4,Gold);
        Text(106,top+17,510,30,"HANBIT    /    "+(talk?"INFORMATION":view==View.Guide?"VISITOR GUIDE":view==View.Bag?"COLLECTION":"MUSEUM SHOP"),17,Gold);
        if(Btn(916,top+14,91,42,"닫기")){Close();return;}
        if(loadingError){Text(110,top+88,860,69,"저장 정보를 확인할 수 없어 구매와 안내도 발급을 중단했어요.",24,Ivory);return;}
        if(talk){
            Text(106,402,650,38,"안내 직원",27,Ivory);
            string speech=view==View.Directions?"중앙 티라노 홀에서 오른쪽 뒤편 통로로 가시면 거대 공룡 전시실이에요.":
                pass.map?"다시 오셨네요! 안내도를 펼치거나 관람 순서를 물어보세요.":"한빛 공룡박물관에 오신 걸 환영해요! 관람 안내도를 드릴까요?";
            Text(106,444,895,42,speech,23,Ivory);
            Text(106,485,890,30,"기념품 매장은 데스크 옆에 있어요. 현재 보유한 박물관 코인은 "+pass.coins+"개예요.",18,Mint);
            if(Btn(106,529,292,52,pass.map?"안내도 펼치기":"관람 안내도 받기",true))Receive();
            if(Btn(413,529,293,52,view==View.Directions?"다시 물어보기":"어디부터 볼까요?"))view=view==View.Directions?View.Talk:View.Directions;
            if(Btn(721,529,265,52,"감사합니다"))Close();
            return;
        }
        if(view==View.Guide){Map();return;}
        bool bag=view==View.Bag;
        Text(106,91,545,53,bag?"내 기념품  ·  "+Total+"개":"한빛 기념품 매장",31,Ivory);
        Text(678,92,307,45,"보유 코인   "+pass.coins,24,Gold,true);
        if(bag&&Btn(619,top+14,278,42,"발굴 가방  ·  "+DigLab.FossilCollection.InBag+"점",true)){Open(View.Fossils);return;}
        if(bag&&Total==0){
            Text(105,226,890,58,"보관 중인 기념품이 없어요.",28,Ivory,true);
            Text(105,284,890,48,"상단 발굴 가방에서 화석을 전시하거나 절벽으로 이동할 수 있어요.",21,Mint,true);
        }else{
            for(int i=0;i<4;i++){
                float y=161+i*86;
                bool owned=Available(i)>0;
                if(Btn(105,y,365,75,"",i==selected,view!=View.Check&&view!=View.Receipt&&(!bag||owned)))Choose(i);
                var tint=i==selected&&(view==View.Store||bag)?Deep:Ivory;
                Text(123,y+5,345,33,Names[i]+(i==3?"":" 피규어"),21,tint);
                Text(123,y+39,345,26,(bag?"":Prices[i]+" 코인    /    ")+(bag?"가방 "+Available(i)+"개"+(pass.counts[i]>Available(i)?(i==3?"   ·   부화실 ":"   ·   전시 중 ")+(pass.counts[i]-Available(i)):""):"구매 "+pass.counts[i]+"개"),16,tint);
            }
            GUI.DrawTexture(new Rect(495,160,490,298),portrait,ScaleMode.ScaleToFit);
            Text(495,455,490,38,English[selected],16,Mint,true);
        }
        Fill(105,503,880,1,Slate);
        if(view==View.Check){
            Text(105,516,510,31,Names[selected]+" 1개를 구매할까요?",21,Ivory);
            Text(105,549,510,30,Prices[selected]+" 코인 사용   ·   남은 코인 "+(pass.coins-Prices[selected]),18,Gold);
            if(Btn(620,523,132,54,"취소"))view=View.Store;
            if(Btn(765,523,220,54,"구매 확정",true))Buy();
        }else if(view==View.Receipt){
            Text(105,517,496,59,"가방에 "+Names[selected]+" 1개를 담았어요.",21,Ivory);
            if(Btn(595,523,177,54,"가방 보기"))Open(View.Bag);
            if(Btn(785,523,200,54,"계속 둘러보기",true))view=View.Store;
        }else if(bag){
            if(Btn(105,523,143,54,"안내도",false,pass.map))Guide(View.Bag);
            if(Btn(258,523,155,54,"내 전시대")){placing=-1;Open(View.Display);}
            if(Btn(423,523,151,54,"돌봄실"))Open(View.Nursery);
            if(Btn(584,523,133,54,zone==2?"매장":"닫기")){if(zone==2)Open(View.Store);else Close();}
            if(Btn(727,523,258,54,selected==3?"알 부화시키기":"전시하기",true,Total>0)){
                placing=selected<3?selected:-1;Open(selected==3?View.Incubator:View.Display);
            }
        }else{
            Text(105,518,415,60,"박물관 전용 코인으로 구매합니다.",18,Mint);
            if(Btn(540,523,158,54,"가방 보기"))Open(View.Bag);
            bool ok=pass.coins>=Prices[selected];
            if(Btn(712,523,273,54,ok?Prices[selected]+" 코인에 구매":"코인 부족",true,ok))view=View.Check;
        }
    }
    void Map(){
        Text(105,90,830,55,"관람 안내도",32,Ivory);
        Fill(106,151,444,418,Deep);
        Fill(130,165,396,119,Slate);Fill(217,296,222,128,Slate);
        Fill(391,279,27,26,Slate);Fill(309,422,38,71,Slate);
        Fill(317,445,50,21,Slate);Fill(349,454,18,23,Slate);
        Fill(237,493,182,60,Slate);
        Text(130,176,396,43,"03   거대 공룡 전시실",21,Ivory,true);
        Text(130,217,396,40,"디플로도쿠스  ·  아르헨티노사우루스",16,Mint,true);
        Text(217,299,222,28,"쉼터",16,Mint,true);
        Text(217,334,222,35,"02   티라노 홀",21,Ivory,true);
        Text(110,344,102,37,"매장",17,Gold,true);Text(110,377,102,37,"안내",17,Gold,true);
        Text(369,439,170,38,"01   화석 동굴",17,Ivory,true);Text(237,504,182,36,"정문 광장",19,Ivory,true);
        var p=walker.player.transform.position;
        float px=328+Mathf.Clamp(p.x,-24,24)*8.12f,py=359-Mathf.Clamp(p.z,-36,42)*4.53f;
        Fill(px-9,py-9,18,18,Deep);Fill(px-6,py-6,12,12,Gold);
        Fill(588,164,13,13,Gold);Text(614,151,360,39,"현재 위치  ·  "+(zone==1?"안내 데스크":zone==2?"기념품 매장":p.z>12?"거대 공룡 전시실":p.z< -22?"정문 광장":p.z< -12?"화석 동굴":"티라노 홀"),19,Gold);
        Text(588,220,395,44,"추천 관람 순서",24,Ivory);
        Text(588,273,405,38,"01   발자국을 따라 화석 동굴로",19,Mint);
        Text(588,321,405,38,"02   중앙 홀에서 티라노와 만나기",19,Mint);
        Text(588,369,405,38,"03   오른쪽 뒤편 통로로 이동하기",19,Mint);
        Text(588,417,405,38,"04   2층 데크에서 긴 목 관찰하기",19,Mint);
        Text(588,467,405,30,"G 키 또는 가방에서 다시 열 수 있어요.",16,Ivory);
        if(Btn(588,516,397,53,"관람 계속하기",true))Close();
    }
}
}

