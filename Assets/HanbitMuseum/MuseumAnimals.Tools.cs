using System.Collections;
using System.IO;
using UnityEngine;

namespace HanbitMuseum
{
    public sealed partial class MuseumAnimals
    {
        enum Tool { None, Hand, Food, Camera, Lens, Ruler, Torch }
        static readonly string[] tools={"손","먹이","카메라","돋보기","줄자","손전등"};
        readonly ExhibitSurface surface=new ExhibitSurface();
        Tool tool;
        bool kitOpen, capturing, album;
        Camera kitCamera;
        ExplorerLens lens;
        Animator paused;
        float speed;
        Vector2 focus, startPixel, endPixel, affection;
        Vector3 first;
        float zoom=2, distance, feedbackUntil, heartTime=-5;
        int points;
        string feedback;
        Texture2D preview, heart;
        string[] photos;
        int photoIndex;
        static string Gallery => Path.Combine(Application.persistentDataPath,"HanbitPhotos");

        void OpenKit()
        {
            kitCamera=museum.ToolCamera;
            if(!kitCamera) return;
            museum.SetToolMode(true);
            kitOpen=true;
            gesture=0;
            if(museum.Inside) tour.SetStick(Vector2.zero);
            Select(Tool.None);
        }

        void CloseKit()
        {
            Select(Tool.None);
            kitOpen=false;
            if(museum) museum.SetToolMode(false);
            kitCamera=null;
        }

        void OnDisable()
        {
            if(kitOpen) CloseKit();
            StopAllCoroutines();
            capturing=false;
        }

        void OnDestroy()
        {
            if(heart) Destroy(heart);
            if(preview) Destroy(preview);
        }

        void Select(Tool next)
        {
            if(lens) lens.enabled=false;
            if(paused) paused.speed=speed;
            paused=null;
            if(preview) Destroy(preview);
            preview=null;
            album=false;
            photos=null;
            heartTime=-5;
            feedbackUntil=0;
            points=0;
            surface.Clear();
            tool=next;
            if(!museum) return;
            bool measure=next==Tool.Ruler;
            if(museum.River) museum.River.Measuring=measure;
            if(tour) tour.Measuring=measure;
            if(measure && !museum.Inside && !museum.AtRiver && museum.HallRex)
            {
                paused=museum.HallRex.animator;
                if(paused) { speed=paused.speed; paused.speed=0; }
            }
            if(measure) surface.Capture(museum);
            focus=new Vector2(Screen.width*.5f,Screen.height*.5f);
            if(next==Tool.Lens || next==Tool.Torch)
            {
                lens=kitCamera.GetComponent<ExplorerLens>();
                if(!lens) lens=kitCamera.gameObject.AddComponent<ExplorerLens>();
                lens.Aim(focus,zoom,next==Tool.Torch);
            }
        }

        void Tell(string message)
        {
            feedback=message;
            feedbackUntil=Time.unscaledTime+1.8f;
        }
        void Feed()
        {
            CloseKit();
            if(museum.AtRiver) { museum.River.ToggleFood(); return; }
            if(!museum.Inside)
            {
                museum.OpenRiver();
                if(museum.AtRiver) museum.River.ToggleFood();
                return;
            }
            if(tour.BonesOn) tour.ToggleBones();
            if(!tour.IsFeeding) tour.ToggleFeed();
        }

        void UpdateKit()
        {
            if(capturing) return;
            if(!kitCamera || !kitCamera.isActiveAndEnabled) { CloseKit(); return; }
            if(Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab))
            {
                if(album) Select(Tool.Camera); else CloseKit();
                return;
            }
            if(album) return;
            Vector2 p=Input.mousePosition;
            if(p.y<119*Scale || p.y>Screen.height-76*Scale || p.x<0 || p.x>Screen.width) return;
            if(tool==Tool.Lens || tool==Tool.Torch)
            {
                if(Input.GetMouseButton(0) || (!Application.isMobilePlatform && Input.touchCount==0))
                    focus=p;
                lens.Aim(focus,zoom,tool==Tool.Torch);
                return;
            }
            if(tool==Tool.Hand && Input.GetMouseButton(0) && Time.unscaledTime-heartTime>.65f)
            {
                if(museum.Inside && tour.BonesOn) { Tell("살아 있는 모습에서 쓰다듬어 주세요"); return; }
                if(!Input.GetMouseButtonDown(0) && Time.unscaledTime<feedbackUntil) return;
                surface.Capture(museum);
                if(!surface.Hit(kitCamera.ScreenPointToRay(p),out _))
                { Tell("동물의 몸을 눌러 주세요"); return; }
                affection=p;
                heartTime=Time.unscaledTime;
                feedbackUntil=0;
                if(museum.Inside) tour.Pet();
                else if(museum.AtRiver) museum.River.Pet();
                else if(museum.HallRex) museum.HallRex.Pet();
            }
            if(tool!=Tool.Ruler || !Input.GetMouseButtonDown(0)) return;
            if(!surface.Hit(kitCamera.ScreenPointToRay(p),out var hit))
            { Tell("전시 생물 위에 점을 찍어 주세요"); return; }
            feedbackUntil=0;
            if(points!=1) { points=1; first=hit; startPixel=p; }
            else { points=2; endPixel=p; distance=Vector3.Distance(first,hit); }
        }

        IEnumerator Shoot()
        {
            capturing=true;
            yield return null;
            yield return new WaitForEndOfFrame();
            Texture2D frame=null;
            try
            {
                frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                frame.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
                frame.Apply(false);
                Directory.CreateDirectory(Gallery);
                string id=System.DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fffffff");
                File.WriteAllBytes(Path.Combine(Gallery,id+".jpg"),frame.EncodeToJPG(92));
                Tell("앱 사진첩에 저장했어요");
            }
            catch(System.Exception e) { Debug.LogWarning(e.Message); Tell("사진을 저장하지 못했어요"); }
            finally { if(frame) Destroy(frame); capturing=false; }
        }

        void ShowPhoto(int index)
        {
            try
            {
                if(photos==null)
                {
                    photos=Directory.Exists(Gallery)?Directory.GetFiles(Gallery,"*.jpg"):new string[0];
                    System.Array.Sort(photos,System.StringComparer.Ordinal);
                    System.Array.Reverse(photos);
                }
                if(photos.Length==0) { Tell("먼저 사진을 찍어 보세요"); photos=null; return; }
                photoIndex=(index+photos.Length)%photos.Length;
                if(!preview) preview=new Texture2D(2,2);
                if(!preview.LoadImage(File.ReadAllBytes(photos[photoIndex]))) throw new IOException("JPEG");
                album=true;
            }
            catch(System.Exception e) { Debug.LogWarning(e.Message); Select(Tool.Camera); Tell("사진을 열 수 없어요"); }
        }

        void Caption(Rect rect,string msg,int size=19)
        {
            Fill(rect,ink);
            type.normal.textColor=Color.white;
            type.fontSize=size;
            GUI.Label(rect,msg,type);
        }

        Vector2 GuiPoint(Vector2 p) => new Vector2(p.x,Screen.height-p.y)/Scale;

        void DrawMeasure()
        {
            if(points==0) return;
            Vector2 a=GuiPoint(startPixel), b=GuiPoint(endPixel);
            if(points==2)
            {
                var save=GUI.matrix;
                float angle=Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg;
                GUIUtility.RotateAroundPivot(angle,a);
                Fill(new Rect(a.x,a.y-2,(b-a).magnitude,4),gold);
                GUI.matrix=save;
                Fill(new Rect(b.x-7,b.y-7,14,14),Color.white);
            }
            Fill(new Rect(a.x-7,a.y-7,14,14),gold);
        }

        void DrawHeart()
        {
            float age=Time.unscaledTime-heartTime;
            if(age<0 || age>=1) return;
            if(!heart)
            {
                heart=new Texture2D(64,64,TextureFormat.RGBA32,false);
                for(int y=0;y<64;y++) for(int x=0;x<64;x++)
                {
                    float u=(x-31.5f)/25,v=(y-29)/25f;
                    float k=u*u+v*v-1;
                    heart.SetPixel(x,y,k*k*k<u*u*v*v*v ? new Color(1,.25f,.34f) : Color.clear);
                }
                heart.Apply(false,true);
            }
            Vector2 c=GuiPoint(affection);
            var old=GUI.color;
            GUI.color=new Color(1,1,1,Mathf.Clamp01((1-age)*3));
            GUI.DrawTexture(new Rect(c.x-32,c.y-74-age*64,64,64),heart);
            GUI.color=old;
        }

        // Simple shapes keep the controls readable without an emoji font.
        bool ToolButton(Rect rect,Tool choice,string label)
        {
            bool selected=choice==tool;
            bool hover=rect.Contains(Event.current.mousePosition);
            Color bg=selected?jade:hover?new Color(.15f,.29f,.32f,.98f):ink;
            Fill(rect,bg);
            if(selected) Fill(new Rect(rect.x,rect.yMax-3,rect.width,3),gold);
            Color fg=selected?gold:Color.white;
            float x=rect.x+13,y=rect.y+11;
            void Box(float a,float b,float w,float h,Color c) => Fill(new Rect(x+a,y+b,w,h),c);
            void Disc(float a,float b,float d,Color c) =>
                GUI.DrawTexture(new Rect(x+a,y+b,d,d),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,d*.5f);
            switch(choice)
            {
                case Tool.Hand:
                    Disc(5,9,18,fg);
                    for(int j=0;j<4;j++) Box(5+j*5,Mathf.Abs(j-1)*2,3.6f,15,fg);
                    Disc(0,12,8,fg);
                    break;
                case Tool.Food:
                    Box(11,5,3,19,fg);
                    Box(3,0,20,5,fg);
                    Disc(0,5,17,fg); Disc(9,5,17,fg);
                    Disc(7,9,3,bg); Disc(16,9,3,bg);
                    break;
                case Tool.Camera:
                    Box(0,5,27,18,fg); Box(7,1,12,5,fg);
                    Disc(6,7,14,bg); Disc(9,10,8,fg);
                    break;
                case Tool.Lens:
                    Disc(0,0,20,fg); Disc(3,3,14,bg);
                    for(int j=0;j<8;j++) Box(15+j,15+j,4,4,fg);
                    break;
                case Tool.Ruler:
                    Box(0,5,28,15,fg);
                    for(int j=0;j<5;j++) Box(3+j*5,5,2,j%2==0?8:4,bg);
                    break;
                case Tool.Torch:
                    Box(1,9,15,8,fg); Box(15,5,5,16,fg);
                    Box(22,12,6,2,fg); Box(23,5,4,2,fg); Box(23,19,4,2,fg);
                    break;
            }
            type.normal.textColor=fg;
            type.fontSize=21;
            GUI.Label(new Rect(rect.x+40,rect.y,rect.width-45,rect.height),label,type);
            return GUI.Button(rect,GUIContent.none,GUIStyle.none);
        }

        void DrawKit(float w,float h)
        {
            if(capturing) return;
            if(album)
            {
                Fill(new Rect(0,0,w,h),Color.black);
                GUI.DrawTexture(new Rect(0,62,w,h-136),preview,ScaleMode.ScaleToFit);
                Caption(new Rect(w/2-120,10,240,41),$"사진첩    {photoIndex+1} / {photos.Length}");
                if(Button(w/2-231,h-60,150,"이전")) ShowPhoto(photoIndex-1);
                if(Button(w/2-75,h-60,150,"카메라",true)) Select(Tool.Camera);
                if(Button(w/2+81,h-60,150,"다음")) ShowPhoto(photoIndex+1);
                return;
            }
            if(Button(w-174,16,156,"도구 닫기",true)) { CloseKit(); return; }
            Caption(new Rect(18,16,152,43),"탐험 도구",21);
            string hint="사용할 도구를 골라 주세요";
            switch(tool)
            {
                case Tool.Hand:
                    hint="동물의 몸을 살살 쓰다듬어 보세요";
                    DrawHeart();
                    break;
                case Tool.Food:
                    hint=museum.AtRiver ? "한강에서 티라노를 불러 고기를 줘요" : !museum.Inside ? "본관 티라노와 한강으로 나가 먹이를 줘요" :
                        tour.BonesOn ? "살아 있는 모습으로 바꿔서 먹이를 줘요" :
                        museum.Marine ? "흰수염고래에게 크릴을 줘요" :
                        "초식 공룡에게 잎을 줘요";
                    if(Button(w/2-116,h-111,232,(museum.AtRiver || museum.Inside)?"먹이 주기":"한강에서 먹이 주기",true))
                    { Feed(); return; }
                    break;
                case Tool.Camera:
                    hint="화면의 버튼은 사진에 나오지 않아요";
                    if(Button(w/2-161,h-111,158,"사진 찍기",true)) { StartCoroutine(Shoot()); return; }
                    if(Button(w/2+3,h-111,158,"사진첩")) { ShowPhoto(0); return; }
                    break;
                case Tool.Lens:
                    hint="보고 싶은 곳으로 돋보기를 움직여 보세요";
                    for(int i=2;i<=4;i++)
                        if(Button(w/2-153+(i-2)*103,h-111,100,i+"배",zoom==i)) zoom=i;
                    break;
                case Tool.Ruler:
                    DrawMeasure();
                    hint=points==0?"동물 위에 첫 번째 점을 찍어 주세요":points==1?"끝점을 찍어 주세요":
                        $"두 점 사이 약 {distance:0.00} m   ·   키 1.2 m 어린이의 {distance/1.2f:0.0}배";
                    if(Button(w/2-76,h-111,152,"다시 재기")) points=0;
                    break;
                case Tool.Torch:
                    hint="어두운 곳에 손전등을 비춰 보세요";
                    break;
            }
            Caption(new Rect(w/2-332,16,664,43),Time.unscaledTime<feedbackUntil?feedback:hint);
            for(int i=0;i<tools.Length;i++)
            {
                var choice=(Tool)(i+1);
                if(ToolButton(new Rect(w/2-438+i*146,h-62,141,52),choice,tools[i]))
                { Select(choice==tool?Tool.None:choice); return; }
            }
        }
    }
}
