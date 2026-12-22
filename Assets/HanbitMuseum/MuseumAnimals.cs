using DinoPark;
using UnityEngine;

namespace HanbitMuseum
{
    // Exhibition controls. Use a common reference size so the buttons stay readable
    // even when a UHD Game view is scaled down in the editor.
    public sealed partial class MuseumAnimals : MonoBehaviour
    {
        MuseumExpansion museum;
        Park tour => museum.Tour;
        static readonly string[] names={"티라노사우루스","디플로도쿠스","흰수염고래","아르젠티노사우루스"};
        static readonly int[] land={0,1,3};
        static readonly Color ink=new Color(.035f,.105f,.145f,.93f);
        static readonly Color jade=new Color(.045f,.39f,.39f,.98f);
        static readonly Color gold=new Color(1,.8f,.44f);
        GUIStyle type;
        Vector2 previous,origin;
        int gesture;
        float Scale => Mathf.Min(Screen.width/1080f,Screen.height/560f);
        bool collapsed;
        void Awake() => museum=GetComponent<MuseumExpansion>();

        void Update()
        {
            if(kitOpen)
            {
                gesture=0;
                if(museum.Inside) tour.SetStick(Vector2.zero);
                UpdateKit();
                return;
            }
            if(museum.AtRiver) { gesture=0; return; }
            if(Input.GetKeyDown(KeyCode.Tab)) collapsed=!collapsed;
            if(!museum.Inside) { gesture=0; return; }
            if(Input.GetMouseButtonDown(0))
            {
                previous=origin=Input.mousePosition;
                if(origin.y<124*Scale||origin.y>Screen.height-118*Scale) gesture=0;
                else gesture=Input.touchCount>0 && origin.x<Screen.width*.36f?1:2;
            }
            if(!Input.GetMouseButton(0)||tour.IsFeeding) {gesture=0;tour.SetStick(Vector2.zero);return;}
            Vector2 p=Input.mousePosition;
            if(gesture==1)tour.SetStick(Vector2.ClampMagnitude((p-origin)/(90*Scale),1));
            if(gesture==2)tour.Look(Vector2.Scale(p-previous,new Vector2(1,-1))/Scale);
            previous=p;
        }

        static void Fill(Rect area,Color color)
        {
            var old=GUI.color;
            GUI.color=color;
            GUI.DrawTexture(area,Texture2D.whiteTexture);
            GUI.color=old;
        }
        bool Button(float x,float y,float width,string title,bool active=false,int size=19)
        {
            var rect=new Rect(x,y,width,43);
            bool hover=rect.Contains(Event.current.mousePosition);
            Fill(rect,active?jade:hover?new Color(.15f,.29f,.32f,.98f):ink);
            if(active)Fill(new Rect(x,y+40,width,3),gold);
            type.fontSize=size;
            type.normal.textColor=active?gold:Color.white;
            GUI.Label(rect,title,type);
            return GUI.Button(rect,GUIContent.none,GUIStyle.none);
        }
        void OnGUI()
        {
            if(!museum||Scale<=0)return;
            if(type==null)type=new GUIStyle(GUI.skin.label){font=museum.Letters,alignment=TextAnchor.MiddleCenter,padding=new RectOffset()};
            var before=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(Scale,Scale,1));
            float w=Screen.width/Scale,h=Screen.height/Scale;
            try { if(kitOpen) DrawKit(w,h); else Draw(w,h); }
            finally { GUI.matrix=before; }
        }
        void Draw(float w,float h)
        {
            if(museum.AtRiver)
            {
                var aquarium=museum.River.Aquarium;
                if(aquarium.Opening)
                {
                    Fill(new Rect(0,0,w,h),new Color(.01f,.06f,.1f,aquarium.Fade));
                    return;
                }
                if(Button(800,16,186,"아쿠아리움 앞")) museum.River.EntranceView();
                if(museum.River.AtEntrance)
                {
                    if(Button(w/2-149,h*.66f,298,Application.isMobilePlatform?
                        "아쿠아리움 문 열기":"아쿠아리움 문 열기   [E]",true,21))
                        museum.OpenAquariumDoor();
                }
                if(Button(642,16,150,"탐험 도구",true)) { OpenKit(); return; }
                if(Button(18,16,174,museum.FromHall?"본관으로":"공룡관으로",true)) { museum.CloseRiver(); return; }
                if(Button(198,16,140,"전체 보기")) museum.River.Overview();
                if(Button(344,16,140,"발밑 보기")) museum.River.Near();
                if(Button(490,16,140,"한강 조망")) museum.River.Deck();
                var bar=new Rect(w/2-350,h-62,700,43);
                Fill(bar,ink);
                type.fontSize=18;
                type.normal.textColor=gold;
                GUI.Label(bar,museum.River.AtEntrance ? "한강 아쿠아리움   ·   흰수염고래 전시관" : Application.isMobilePlatform
                    ? "티라노사우루스  ·  약 12 m      |      왼쪽 드래그 이동     오른쪽 드래그 둘러보기"
                    : "티라노사우루스  ·  약 12 m      |      WASD / 방향키 이동     드래그 둘러보기",type);
                return;
            }
            if(museum.LabelPoint(out var point))
            {
                float bx=Mathf.Clamp(point.x/Scale-81,12,w-174);
                float by=Mathf.Clamp(h-point.y/Scale-21,72,h-118);
                if(Button(bx,by,162,"실물 보기",true,22)) { museum.OpenRiver(); return; }
            }
            int door=museum.Nearby;
            if(door>=0 && Button(w/2-134,h*.64f,268,(door==0?"공룡관 입장":door==1?"해양생물관 입장":"본관으로 돌아가기")+"    [E]",true))
            { museum.Travel(door); return; }
            if(Button(w-106,16,90,collapsed?"메뉴":"접기",false,17)) collapsed=!collapsed;
            if(collapsed)return;
            if(Button(18,16,132,"한빛 본관",!museum.Inside)){if(museum.Inside)museum.Travel(2);return;}
            if(Button(153,16,130,"공룡관",museum.Inside&&!museum.Marine)){museum.Travel(0);return;}
            if(museum.VisitingAquarium)
            {
                if(Button(286,16,152,"한강으로",true)){museum.ExitAquarium();return;}
            }
            else if(Button(286,16,152,"해양생물관",museum.Marine)){museum.Travel(1);return;}
            if((!museum.Inside || !tour.IsFeeding) && Button(448,16,150,"탐험 도구",true))
            { OpenKit(); return; }
            if(!museum.Inside)
            {
                var tip=new Rect(w/2-323,h-65,646,43);
                Fill(tip,ink);
                type.fontSize=17;
                type.normal.textColor=Color.white;
                GUI.Label(tip,"WASD  이동      드래그  둘러보기      1~4  관람 위치      Space  포효",type);
                return;
            }
            if(tour.IsFeeding)
            {
                Button(w/2-232,h-66,311,tour.FeedMessage,true);
                if(Button(w/2+82,h-66,150,"그만두기"))tour.ToggleFeed();
                return;
            }
            if(museum.Marine)
            {
                var label=new Rect(18,62,177,43);
                Fill(label,ink);
                type.normal.textColor=gold;
                GUI.Label(label,names[2],type);
            }
            else
            {
                float x=18;
                foreach(int i in land)
                {
                    float span=i==3?183:154;
                    if(Button(x,62,span,names[i],tour.Index==i))tour.Choose(i);
                    x+=span+3;
                    if(i==Animal.Rex)
                    {
                        if(Button(x,62,112,"실제크기",true)) { museum.OpenRiver(); return; }
                        x+=115;
                    }
                }
                if(!tour.BonesOn && tour.Index!=1)
                {
                    int v=tour.VariantChoice;
                    string model=v<0?"기본":v==0?"실사형":v==1?"저폴리":"텍스처";
                    if(Button(x,62,176,"모델  ·  "+model+"  ›",false,17))
                    {
                        tour.ChooseVariant(tour.Index==3?(v<0?2:-1):(v<1?v+1:-1));
                        tour.GoTo(Park.View.Start);
                    }
                }
            }
            if(Button(w-254,16,145,tour.Quiet?"소리 켜기":"소리 끄기",false,17))tour.ToggleSound();
            if(Button(w-402,16,145,tour.Adult?"어린이 시점":"어른 시점",false,17))tour.ToggleEyeHeight();
            if(!museum.Marine&&!tour.BonesOn&&Button(w-254,62,238,"배경  ·  "+(tour.Urban?"도시":tour.Habitat==Place.Museum?"박물관":"자연")+"  ›",false,17))
                tour.ToggleCity();
            float y=h-110;
            float left=w/2-286;
            if(Button(left,y,141,museum.VisitingAquarium?"수중 관찰":"처음 위치"))tour.GoTo(Park.View.Start);
            if(Button(left+144,y,141,museum.Marine?"아래에서":"발밑 보기"))tour.GoTo(Park.View.Feet);
            if(Button(left+288,y,141,museum.VisitingAquarium?"수조 앞":"전체 보기"))tour.GoTo(Park.View.Whole);
            if(Button(left+432,y,141,"얼굴 관찰",tour.FaceView))tour.GoTo(Park.View.Face);
            y+=46;
            left=w/2-(museum.Marine?214:286);
            if(!tour.BonesOn)
            {
                if(Button(left,y,141,tour.Calling?"멈추기":museum.Marine?"고래 소리":"포효",tour.Calling))tour.ToggleCall();
                if(Button(left+144,y,141,tour.Walking?"정지":museum.Marine?"헤엄치기":"걷기",tour.Walking))tour.TogglePatrol();
                if(Button(left+288,y,141,"먹이 주기",true))tour.ToggleFeed();
            }
            if(!museum.Marine && Button(tour.BonesOn?w/2-71:left+432,y,141,tour.BonesOn?"살아 있는 모습":"골격 보기",tour.BonesOn,17))tour.ToggleBones();
        }
    }
}
